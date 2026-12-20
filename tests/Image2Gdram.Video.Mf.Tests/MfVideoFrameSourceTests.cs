using Image2Gdram.Core.Video;
using Xunit.Abstractions;

namespace Image2Gdram.Video.Mf.Tests;

/// <summary>
/// Методы этапа V2 (N-85): <see cref="IVideoFrameSource.ReadNextFrame"/>,
/// <see cref="IVideoFrameSource.ReadKeyFrameNear"/> и быстрый путь ReadFrameAt
/// (цель впереди меньше чем на 2 с — дочитывание без перехода).
/// Коллекция «Video» общая с <see cref="MfVideoDecoderTests"/>: тесты не идут параллельно,
/// потому что <c>File_is_free_after_dispose</c> требует исключительного доступа к файлу.
/// </summary>
[Collection("Video")]
public class MfVideoFrameSourceTests
{
    private const long TimestampToleranceTicks = 1000; // мкс; muxer округляет метки до сетки timescale

    private readonly ITestOutputHelper _output;

    public MfVideoFrameSourceTests(ITestOutputHelper output)
    {
        _output = output;
    }

    private string? RequireVideo(Lazy<string?> lazy, string name)
    {
        string? path = lazy.Value;
        if (path is null)
        {
            _output.WriteLine($"SKIP: {name} video could not be generated on this machine (N-91).");
        }

        return path;
    }

    private static void AssertTimestamp(long expectedTicks, VideoFrame frame)
    {
        Assert.True(
            Math.Abs(frame.Timestamp.Ticks - expectedTicks) <= TimestampToleranceTicks,
            $"timestamp {frame.Timestamp.Ticks} differs from expected {expectedTicks}");
    }

    [Fact]
    public void ReadNextFrame_on_fresh_source_returns_the_first_frame()
    {
        string? path = RequireVideo(SharedVideo.Path, "test");
        if (path is null)
        {
            return;
        }

        using IVideoFrameSource source = new MfVideoDecoder().Open(path);

        VideoFrame? frame = source.ReadNextFrame();

        Assert.NotNull(frame);
        Assert.Equal(0, TestFrames.ReadNumber(frame.Image));
        AssertTimestamp(0, frame);
    }

    [Fact]
    public void ReadNextFrame_walks_frames_in_stream_order()
    {
        string? path = RequireVideo(SharedVideo.Path, "test");
        if (path is null)
        {
            return;
        }

        using IVideoFrameSource source = new MfVideoDecoder().Open(path);
        Assert.Equal(0, TestFrames.ReadNumber(source.ReadFrameAt(TimeSpan.Zero).Image));

        for (int k = 1; k <= 3; k++)
        {
            VideoFrame? frame = source.ReadNextFrame();
            Assert.NotNull(frame);
            Assert.Equal(k, TestFrames.ReadNumber(frame.Image));
            AssertTimestamp(VideoGenerator.FrameTimeTicks(k), frame);
        }
    }

    [Fact]
    public void ReadNextFrame_returns_null_at_end_of_stream()
    {
        string? path = RequireVideo(SharedVideo.Path, "test");
        if (path is null)
        {
            return;
        }

        using IVideoFrameSource source = new MfVideoDecoder().Open(path);

        int count = 0;
        while (source.ReadNextFrame() is { } frame)
        {
            Assert.Equal(count, TestFrames.ReadNumber(frame.Image));
            count++;
        }

        Assert.Equal(VideoGenerator.FrameCount, count);
    }

    [Fact]
    public void ReadNextFrame_after_ReadFrameAt_returns_the_overshoot_frame()
    {
        // ReadFrameAt(кадр 15) дочитывает кадр 16 вперёд и откладывает его; ReadNextFrame обязан его отдать.
        string? path = RequireVideo(SharedVideo.Path, "test");
        if (path is null)
        {
            return;
        }

        using IVideoFrameSource source = new MfVideoDecoder().Open(path);
        VideoFrame at = source.ReadFrameAt(TimeSpan.FromTicks(VideoGenerator.FrameTimeTicks(15)));
        Assert.Equal(15, TestFrames.ReadNumber(at.Image));

        VideoFrame? next = source.ReadNextFrame();

        Assert.NotNull(next);
        Assert.Equal(16, TestFrames.ReadNumber(next.Image));
    }

    [Fact]
    public void ReadKeyFrameNear_returns_the_keyframe_at_or_before_the_position_with_one_decode()
    {
        // Длинный ролик: дефолтный GOP кодировщика 3 с, ключевые кадры на 0, 3, 6, 9 с (N-97).
        string? path = RequireVideo(SharedVideo.LongPath, "long");
        if (path is null)
        {
            return;
        }

        using IVideoFrameSource source = new MfVideoDecoder().Open(path);
        var mf = (MfVideoFrameSource)source;

        VideoFrame frame = source.ReadKeyFrameNear(TimeSpan.FromMilliseconds(4500));

        AssertTimestamp(VideoGenerator.FrameTimeTicks(90), frame); // ключевой кадр на 3 с
        Assert.Equal(90, TestFrames.ReadNumber(frame.Image));
        Assert.Equal(1, mf.DecodedCount);
        Assert.Equal(1, mf.SeekCount);

        VideoFrame early = source.ReadKeyFrameNear(TimeSpan.FromMilliseconds(2900));
        AssertTimestamp(0, early); // до 3 с единственный ключевой кадр — нулевой
        Assert.Equal(0, TestFrames.ReadNumber(early.Image));
    }

    [Fact]
    public void ReadKeyFrameNear_at_zero_returns_the_first_frame()
    {
        string? path = RequireVideo(SharedVideo.Path, "test");
        if (path is null)
        {
            return;
        }

        using IVideoFrameSource source = new MfVideoDecoder().Open(path);

        VideoFrame frame = source.ReadKeyFrameNear(TimeSpan.Zero);

        AssertTimestamp(0, frame);
        Assert.Equal(0, TestFrames.ReadNumber(frame.Image));
    }

    [Fact]
    public void Keyframe_then_exact_frame_at_release_reads_forward_without_a_new_seek()
    {
        // Поток диалога (N-85): при драге — ReadKeyFrameNear, после отпускания — ReadFrameAt;
        // цель впереди меньше чем на 2 с, поэтому точный кадр дочитывается без нового перехода.
        string? path = RequireVideo(SharedVideo.LongPath, "long");
        if (path is null)
        {
            return;
        }

        using IVideoFrameSource source = new MfVideoDecoder().Open(path);
        var mf = (MfVideoFrameSource)source;

        VideoFrame keyframe = source.ReadKeyFrameNear(TimeSpan.FromMilliseconds(7500));
        Assert.Equal(180, TestFrames.ReadNumber(keyframe.Image)); // ключевой кадр на 6 с
        int seeks = mf.SeekCount;

        VideoFrame exact = source.ReadFrameAt(TimeSpan.FromMilliseconds(7500));

        Assert.Equal(225, TestFrames.ReadNumber(exact.Image)); // 7.5 с × 30 fps
        Assert.Equal(seeks, mf.SeekCount);
    }

    [Fact]
    public void ReadFrameAt_forward_within_two_seconds_reads_without_a_seek()
    {
        string? path = RequireVideo(SharedVideo.Path, "test");
        if (path is null)
        {
            return;
        }

        using IVideoFrameSource source = new MfVideoDecoder().Open(path);
        var mf = (MfVideoFrameSource)source;
        Assert.Equal(0, TestFrames.ReadNumber(source.ReadFrameAt(TimeSpan.Zero).Image));
        int seeks = mf.SeekCount;
        Assert.True(seeks > 0);

        // 0.5 с впереди кадра 0 — меньше 2 с: дочитывание без перехода (N-85).
        VideoFrame forward = source.ReadFrameAt(TimeSpan.FromTicks(VideoGenerator.FrameTimeTicks(15)));

        Assert.Equal(15, TestFrames.ReadNumber(forward.Image));
        Assert.Equal(seeks, mf.SeekCount);

        // Далеко впереди — снова переход.
        VideoFrame far = source.ReadFrameAt(TimeSpan.FromSeconds(60));
        Assert.Equal(VideoGenerator.FrameCount - 1, TestFrames.ReadNumber(far.Image));
        Assert.True(mf.SeekCount > seeks);

        // Назад — тоже переход.
        int beforeBackward = mf.SeekCount;
        VideoFrame backward = source.ReadFrameAt(TimeSpan.FromTicks(VideoGenerator.FrameTimeTicks(30)));
        Assert.Equal(30, TestFrames.ReadNumber(backward.Image));
        Assert.True(mf.SeekCount > beforeBackward);
    }

    [Fact]
    public void ReadFrameAt_at_the_same_position_returns_the_last_frame_without_decoding()
    {
        string? path = RequireVideo(SharedVideo.Path, "test");
        if (path is null)
        {
            return;
        }

        using IVideoFrameSource source = new MfVideoDecoder().Open(path);
        var mf = (MfVideoFrameSource)source;
        TimeSpan position = TimeSpan.FromTicks(VideoGenerator.FrameTimeTicks(45));
        VideoFrame first = source.ReadFrameAt(position);
        int decoded = mf.DecodedCount;
        int seeks = mf.SeekCount;

        VideoFrame second = source.ReadFrameAt(position);

        Assert.Same(first, second);
        Assert.Equal(decoded, mf.DecodedCount);
        Assert.Equal(seeks, mf.SeekCount);
    }

    [Fact]
    public void ReadFrameAt_between_frames_picks_the_earlier_one()
    {
        // Правило «наибольшая метка ≤ позиции» (N-92) — оно же делает выбор VFR-безопасным.
        string? path = RequireVideo(SharedVideo.Path, "test");
        if (path is null)
        {
            return;
        }

        using IVideoFrameSource source = new MfVideoDecoder().Open(path);
        long at45 = VideoGenerator.FrameTimeTicks(45);

        Assert.Equal(45, TestFrames.ReadNumber(source.ReadFrameAt(TimeSpan.FromTicks(at45 + (VideoGenerator.FrameDurationTicks / 2))).Image));
        Assert.Equal(44, TestFrames.ReadNumber(source.ReadFrameAt(TimeSpan.FromTicks(at45 - 1)).Image));
    }
}
