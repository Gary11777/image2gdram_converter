using Image2Gdram.Core.Video;

namespace Image2Gdram.Core.Tests.Video;

public class VideoLoadExceptionTests
{
    [Fact]
    public void Exception_keeps_error_code_path_and_fourcc()
    {
        var inner = new InvalidOperationException("mf");
        var exception = new VideoLoadException(VideoLoadError.CodecMissing, "no decoder", "clip.mp4", "hvc1", inner);

        Assert.Equal(VideoLoadError.CodecMissing, exception.Error);
        Assert.Equal("clip.mp4", exception.Path);
        Assert.Equal("hvc1", exception.FourCC);
        Assert.Same(inner, exception.InnerException);
        Assert.Equal("no decoder", exception.Message);
    }

    [Fact]
    public void Optional_values_default_to_null()
    {
        var exception = new VideoLoadException(VideoLoadError.Unsupported, "not video");

        Assert.Null(exception.Path);
        Assert.Null(exception.FourCC);
        Assert.Null(exception.InnerException);
    }
}
