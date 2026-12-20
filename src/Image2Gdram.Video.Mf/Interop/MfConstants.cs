namespace Image2Gdram.Video.Mf.Interop;

/// <summary>Числовые константы Media Foundation из заголовков SDK (mfreadwrite.h, mfapi.h, mfobjects.h, mferror.h, propidl.h).</summary>
internal static class MfConstants
{
    // Индексы потоков (mfreadwrite.h).
    internal const uint AllStreams = 0xfffffffe;
    internal const uint FirstAudioStream = 0xfffffffd;
    internal const uint FirstVideoStream = 0xfffffffc;
    internal const uint MediaSource = 0xffffffff;

    // Флаги ReadSample (MF_SOURCE_READER_FLAG, mfreadwrite.h).
    internal const uint ReaderFlagError = 0x1;
    internal const uint ReaderFlagEndOfStream = 0x2;
    internal const uint ReaderFlagNewStream = 0x4;
    internal const uint ReaderFlagNativeMediaTypeChanged = 0x10;
    internal const uint ReaderFlagCurrentMediaTypeChanged = 0x20;
    internal const uint ReaderFlagStreamTick = 0x100;

    // MFStartup (mfapi.h): MF_VERSION = (MF_SDK_VERSION 2 << 16) | MF_API_VERSION 0x70; MFSTARTUP_FULL = 0.
    internal const uint MfVersion = 0x00020070;
    internal const uint MfStartupFull = 0;

    // MFVideoInterlaceMode (mfobjects.h).
    internal const uint VideoInterlaceProgressive = 2;

    // Типы PROPVARIANT (propidl.h).
    internal const ushort VtEmpty = 0;
    internal const ushort VtUI4 = 19;
    internal const ushort VtI8 = 20;
    internal const ushort VtUI8 = 21;
    internal const ushort VtLpwstr = 31;

    // HRESULT (mferror.h, winerror.h); значения с старшим битом записаны через unchecked.
    internal const int MF_E_PLATFORM_NOT_INITIALIZED = unchecked((int)0xc00d36b0);
    internal const int MF_E_INVALIDSTREAMNUMBER = unchecked((int)0xc00d36b3);
    internal const int MF_E_INVALIDMEDIATYPE = unchecked((int)0xc00d36b4);
    internal const int MF_E_NO_MORE_TYPES = unchecked((int)0xc00d36b9);
    internal const int MF_E_UNSUPPORTED_BYTESTREAM_TYPE = unchecked((int)0xc00d36c4);
    internal const int MF_E_UNSUPPORTED_CAPTION = unchecked((int)0xc00d36e4);
    internal const int MF_E_INVALID_POSITION = unchecked((int)0xc00d36e5);
    internal const int MF_E_ATTRIBUTENOTFOUND = unchecked((int)0xc00d36e6);
    internal const int MF_E_CANNOT_PARSE_BYTESTREAM = unchecked((int)0xc00d36f0);
    internal const int MF_E_TOPO_CODEC_NOT_FOUND = unchecked((int)0xc00d5212);
    internal const int HRESULT_FILE_NOT_FOUND = unchecked((int)0x80070002);
    internal const int HRESULT_PATH_NOT_FOUND = unchecked((int)0x80070003);
    internal const int E_INVALIDARG = unchecked((int)0x80070057);
}
