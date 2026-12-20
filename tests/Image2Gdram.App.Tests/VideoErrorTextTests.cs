using Image2Gdram.Core.Imaging;
using Image2Gdram.Core.Video;
using image2gdram_converter;

namespace Image2Gdram.App.Tests;

/// <summary>
/// Полнота отображения кодов <see cref="VideoLoadError"/> в фразы словаря через
/// <see cref="UserText.VideoLoad"/> (этап V4, аудит N-88): каждый код даёт свою фразу,
/// CodecMissing с FourCC называет кодек, а без FourCC — отдельную фразу без подстановки (N-100).
/// </summary>
public class VideoErrorTextTests
{
    private static readonly Dictionary<string, string> Text = TestFiles.LoadUiStrings();

    [Fact]
    public void Every_video_load_error_maps_to_its_dictionary_phrase()
    {
        var text = new MapText(Text);
        var cases = new (VideoLoadError Code, string Key)[]
        {
            (VideoLoadError.Unsupported, "Error.Video.Unsupported"),
            (VideoLoadError.NoVideoStream, "Error.Video.NoVideoStream"),
            (VideoLoadError.Corrupted, "Error.Video.Corrupted"),
            (VideoLoadError.MediaFoundationUnavailable, "Error.Video.MediaFoundationUnavailable"),
        };

        foreach ((VideoLoadError code, string key) in cases)
        {
            var error = new VideoLoadException(code, "developer text", "clip.mp4");
            Assert.Equal(Text[key], UserText.VideoLoad(text, error));
        }
    }

    [Fact]
    public void Codec_missing_names_the_fourcc_when_it_is_known()
    {
        var text = new MapText(Text);
        var error = new VideoLoadException(VideoLoadError.CodecMissing, "no decoder", "clip.mp4", fourCC: "hvc1");

        string message = UserText.VideoLoad(text, error);

        Assert.Equal(string.Format(System.Globalization.CultureInfo.InvariantCulture, Text["Error.Video.CodecMissing"], "hvc1"), message);
        Assert.Contains("hvc1", message, StringComparison.Ordinal);
    }

    [Fact]
    public void Codec_missing_without_fourcc_uses_the_unknown_codec_phrase()
    {
        var text = new MapText(Text);
        var error = new VideoLoadException(VideoLoadError.CodecMissing, "no decoder", "clip.mp4");

        string message = UserText.VideoLoad(text, error);

        Assert.Equal(Text["Error.Video.CodecMissingUnknown"], message);
        Assert.DoesNotContain("?", message, StringComparison.Ordinal);
    }

    [Fact]
    public void Too_large_reports_the_frame_size_and_the_limit()
    {
        var text = new MapText(Text);
        var error = new VideoLoadException(VideoLoadError.TooLarge, "too large", "clip.mp4")
        {
            Width = 9000,
            Height = 9000,
        };

        string message = UserText.VideoLoad(text, error);

        Assert.Equal(
            string.Format(System.Globalization.CultureInfo.InvariantCulture, Text["Error.Video.TooLarge"], 9000, 9000, ImageLimits.MaxSide),
            message);
    }

    [Fact]
    public void Io_error_names_the_reason_once()
    {
        var text = new MapText(Text);
        var error = new VideoLoadException(
            VideoLoadError.IoError,
            "Cannot read the file.",
            "clip.mp4",
            inner: new IOException("Отказано в доступе."));

        string message = UserText.VideoLoad(text, error);

        Assert.Equal(
            string.Format(System.Globalization.CultureInfo.InvariantCulture, Text["Error.Video.IoError"], "Отказано в доступе."),
            message);
    }
}
