using System.Runtime.InteropServices;
using Image2Gdram.Core.Video;
using Image2Gdram.Video.Mf.Interop;
using Xunit;

namespace Image2Gdram.Video.Mf.Tests;

/// <summary>
/// Отображение HRESULT Media Foundation в коды <see cref="VideoLoadError"/> (этап V4, аудит N-88):
/// каждая ветка <see cref="MfErrors.MapHResult"/> проверяется напрямую, без реальных роликов,
/// чтобы таблица маппинга не оставалась непроверенной между сценариями с файлами.
/// </summary>
public class MfErrorsTests
{
    private const string Path = "clip.mp4";

    [Fact]
    public void Codec_not_found_maps_to_codec_missing_and_keeps_the_fourcc()
    {
        VideoLoadException error = MfErrors.MapHResult(MfConstants.MF_E_TOPO_CODEC_NOT_FOUND, Path, "hvc1");

        Assert.Equal(VideoLoadError.CodecMissing, error.Error);
        Assert.Equal("hvc1", error.FourCC);
        Assert.Equal(Path, error.Path);
    }

    [Theory]
    [InlineData(MfConstants.MF_E_INVALIDSTREAMNUMBER)]
    [InlineData(MfConstants.MF_E_NO_MORE_TYPES)]
    public void Missing_video_stream_maps_to_no_video_stream(int hr)
    {
        VideoLoadException error = MfErrors.MapHResult(hr, Path, null);

        Assert.Equal(VideoLoadError.NoVideoStream, error.Error);
        Assert.Equal(Path, error.Path);
    }

    [Theory]
    [InlineData(MfConstants.MF_E_CANNOT_PARSE_BYTESTREAM)]
    [InlineData(MfConstants.MF_E_UNSUPPORTED_BYTESTREAM_TYPE)]
    [InlineData(MfConstants.MF_E_INVALID_POSITION)]
    public void Unparseable_content_maps_to_corrupted(int hr)
    {
        VideoLoadException error = MfErrors.MapHResult(hr, Path, null);

        Assert.Equal(VideoLoadError.Corrupted, error.Error);
        Assert.Equal(Path, error.Path);
    }

    [Theory]
    [InlineData(MfConstants.HRESULT_FILE_NOT_FOUND)]
    [InlineData(MfConstants.HRESULT_PATH_NOT_FOUND)]
    public void Missing_file_maps_to_io_error(int hr)
    {
        VideoLoadException error = MfErrors.MapHResult(hr, Path, null);

        Assert.Equal(VideoLoadError.IoError, error.Error);
        Assert.Equal(Path, error.Path);
    }

    [Theory]
    [InlineData(MfConstants.MF_E_INVALIDMEDIATYPE)]
    [InlineData(MfConstants.E_INVALIDARG)]
    public void Invalid_media_type_maps_to_unsupported(int hr)
    {
        VideoLoadException error = MfErrors.MapHResult(hr, Path, null);

        Assert.Equal(VideoLoadError.Unsupported, error.Error);
        Assert.Equal(Path, error.Path);
    }

    [Fact]
    public void Unknown_hresult_maps_to_unsupported_with_the_code_in_the_message()
    {
        const int hr = unchecked((int)0xC00D0001);

        VideoLoadException error = MfErrors.MapHResult(hr, Path, null);

        Assert.Equal(VideoLoadError.Unsupported, error.Error);
        Assert.Contains("C00D0001", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Map_open_takes_the_hresult_from_the_com_exception()
    {
        var com = new COMException("MF failed", MfConstants.MF_E_TOPO_CODEC_NOT_FOUND);

        VideoLoadException error = MfErrors.MapOpen(com, Path, "hev1");

        Assert.Equal(VideoLoadError.CodecMissing, error.Error);
        Assert.Equal("hev1", error.FourCC);
        Assert.Same(com, error.InnerException);
    }
}
