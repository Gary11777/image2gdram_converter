using Image2Gdram.Core.Video;
using Xunit;
using Xunit.Abstractions;

namespace Image2Gdram.Video.Mf.Tests;

[Collection("Video")]
public class MfVideoDecoderTests
{
    private readonly ITestOutputHelper _output;

    public MfVideoDecoderTests(ITestOutputHelper output)
    {
        _output = output;
    }

    // xUnit 2.9 не позволяет динамический skip с текстом (SkipException без публичных конструкторов),
    // поэтому при отсутствии кодировщика тест завершается с сообщением SKIP в логе (N-91).
    private string? RequireVideo()
    {
        string? path = SharedVideo.Path.Value;
        if (path is null)
        {
            _output.WriteLine("SKIP: test H.264 video could not be generated on this machine (N-91).");
        }

        return path;
    }

    [Fact]
    public void Info_matches_generated_video()
    {
        string? path = RequireVideo();
        if (path is null)
        {
            return;
        }

        using IVideoFrameSource source = new MfVideoDecoder().Open(path);
        VideoInfo info = source.Info;

        Assert.Equal("H264", info.CodecFourCC);
        Assert.Equal(VideoGenerator.Width, info.Width);
        Assert.Equal(VideoGenerator.Height, info.Height);
        Assert.Equal(0, info.Rotation);
        Assert.NotNull(info.FrameRate);
        Assert.Equal((double)VideoGenerator.Fps, info.FrameRate.Value, 3);
        Assert.True(info.Duration > TimeSpan.FromSeconds(2.5), $"duration {info.Duration}");
        Assert.True(info.Duration < TimeSpan.FromSeconds(3.5), $"duration {info.Duration}");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(45)]
    [InlineData(89)]
    public void Exact_frame_number_at_timestamp(int k)
    {
        string? path = RequireVideo();
        if (path is null)
        {
            return;
        }

        using IVideoFrameSource source = new MfVideoDecoder().Open(path);
        long ticks = VideoGenerator.FrameTimeTicks(k) + VideoGenerator.FrameDurationTicks / 2;
        VideoFrame frame = source.ReadFrameAt(TimeSpan.FromTicks(ticks));

        Assert.Equal(k, TestFrames.ReadNumber(frame.Image));
    }

    [Fact]
    public void Marker_corners_survive_roundtrip()
    {
        string? path = RequireVideo();
        if (path is null)
        {
            return;
        }

        using IVideoFrameSource source = new MfVideoDecoder().Open(path);
        VideoFrame frame = source.ReadFrameAt(TimeSpan.FromSeconds(1));

        Assert.True(TestFrames.CornersOk(frame.Image), "corner colors mismatch: stride, row order or BGRA swap");
    }

    [Fact]
    public void Alpha_is_255_everywhere()
    {
        string? path = RequireVideo();
        if (path is null)
        {
            return;
        }

        using IVideoFrameSource source = new MfVideoDecoder().Open(path);
        VideoFrame frame = source.ReadFrameAt(TimeSpan.FromSeconds(1));
        ReadOnlySpan<byte> pixels = frame.Image.Pixels;
        for (int i = 3; i < pixels.Length; i += 4)
        {
            Assert.Equal(255, pixels[i]);
        }
    }

    [Fact]
    public void Position_beyond_end_returns_last_frame()
    {
        string? path = RequireVideo();
        if (path is null)
        {
            return;
        }

        using IVideoFrameSource source = new MfVideoDecoder().Open(path);
        VideoFrame frame = source.ReadFrameAt(TimeSpan.FromSeconds(60));

        Assert.Equal(VideoGenerator.FrameCount - 1, TestFrames.ReadNumber(frame.Image));
    }

    [Fact]
    public void Position_zero_returns_first_frame()
    {
        string? path = RequireVideo();
        if (path is null)
        {
            return;
        }

        using IVideoFrameSource source = new MfVideoDecoder().Open(path);
        VideoFrame frame = source.ReadFrameAt(TimeSpan.Zero);

        Assert.Equal(0, TestFrames.ReadNumber(frame.Image));
    }

    [Fact]
    public void File_is_free_after_dispose()
    {
        string? path = RequireVideo();
        if (path is null)
        {
            return;
        }

        IVideoFrameSource source = new MfVideoDecoder().Open(path);
        source.ReadFrameAt(TimeSpan.Zero);
        source.Dispose();

        using FileStream stream = new(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        Assert.True(stream.Length > 0);
    }

    [Fact]
    public void Renamed_text_file_is_unsupported()
    {
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".mp4");
        File.WriteAllText(path, "this is not a video");
        try
        {
            VideoLoadException error = Assert.Throws<VideoLoadException>(() => new MfVideoDecoder().Open(path));
            Assert.Equal(VideoLoadError.Unsupported, error.Error);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Truncated_mp4_is_corrupted()
    {
        string? source = RequireVideo();
        if (source is null)
        {
            return;
        }

        byte[] bytes = File.ReadAllBytes(source);
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".mp4");
        File.WriteAllBytes(path, bytes.AsSpan(0, bytes.Length / 2).ToArray());
        try
        {
            VideoLoadException error = Assert.Throws<VideoLoadException>(() =>
            {
                using IVideoFrameSource src = new MfVideoDecoder().Open(path);
                src.ReadFrameAt(TimeSpan.Zero);
            });
            Assert.Equal(VideoLoadError.Corrupted, error.Error);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Missing_file_is_io_error()
    {
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".mp4");

        VideoLoadException error = Assert.Throws<VideoLoadException>(() => new MfVideoDecoder().Open(path));
        Assert.Equal(VideoLoadError.IoError, error.Error);
    }
}
