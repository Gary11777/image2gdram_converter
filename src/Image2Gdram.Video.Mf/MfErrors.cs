using System.Runtime.InteropServices;
using Image2Gdram.Core.Video;
using Image2Gdram.Video.Mf.Interop;

namespace Image2Gdram.Video.Mf;

/// <summary>Отображение HRESULT Media Foundation в <see cref="VideoLoadException"/> (N-88).</summary>
internal static class MfErrors
{
    internal static VideoLoadException MapOpen(COMException ex, string path, string? fourCC) =>
        MapHResult(ex.HResult, path, fourCC, ex);

    internal static VideoLoadException MapHResult(int hr, string path, string? fourCC, Exception? inner = null)
    {
        if (hr == MfConstants.MF_E_TOPO_CODEC_NOT_FOUND)
        {
            return new VideoLoadException(VideoLoadError.CodecMissing, $"No decoder found (HRESULT 0x{hr:X8}).", path, fourCC, inner);
        }

        if (hr == MfConstants.MF_E_INVALIDSTREAMNUMBER || hr == MfConstants.MF_E_NO_MORE_TYPES)
        {
            return new VideoLoadException(VideoLoadError.NoVideoStream, "No video stream found.", path, null, inner);
        }

        if (hr == MfConstants.MF_E_CANNOT_PARSE_BYTESTREAM || hr == MfConstants.MF_E_UNSUPPORTED_BYTESTREAM_TYPE || hr == MfConstants.MF_E_INVALID_POSITION)
        {
            return new VideoLoadException(VideoLoadError.Corrupted, "File content cannot be parsed.", path, null, inner);
        }

        if (hr == MfConstants.HRESULT_FILE_NOT_FOUND || hr == MfConstants.HRESULT_PATH_NOT_FOUND)
        {
            return new VideoLoadException(VideoLoadError.IoError, inner?.Message ?? "File not found.", path, null, inner);
        }

        if (hr == MfConstants.MF_E_INVALIDMEDIATYPE || hr == MfConstants.E_INVALIDARG)
        {
            return new VideoLoadException(VideoLoadError.Unsupported, $"Unsupported media (HRESULT 0x{hr:X8}).", path, null, inner);
        }

        return new VideoLoadException(VideoLoadError.Unsupported, $"Media Foundation error 0x{hr:X8}.", path, null, inner);
    }
}
