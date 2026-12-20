using System.Runtime.InteropServices;

namespace Image2Gdram.Video.Mf.Interop;

/// <summary>
/// Функции Media Foundation (mfapi.h, mfreadwrite.h). mfplat.dll и mfreadwrite.dll входят в Windows;
/// их отсутствие обнаруживается при первом обращении (N-88).
/// HRESULT возвращается как int и проверяется вызывающим кодом.
/// </summary>
internal static class MfNativeMethods
{
    [DllImport("mfplat.dll", ExactSpelling = true)]
    internal static extern int MFStartup(uint version, uint dwFlags);

    [DllImport("mfplat.dll", ExactSpelling = true)]
    internal static extern int MFShutdown();

    [DllImport("mfplat.dll", ExactSpelling = true)]
    internal static extern int MFCreateAttributes(out IMFAttributes? ppMFAttributes, uint cInitialSize);

    [DllImport("mfplat.dll", ExactSpelling = true)]
    internal static extern int MFCreateMediaType(out IMFMediaType? ppMFType);

    [DllImport("mfreadwrite.dll", ExactSpelling = true)]
    internal static extern int MFCreateSourceReaderFromURL(
        [MarshalAs(UnmanagedType.LPWStr)] string pwszURL,
        IMFAttributes? pAttributes,
        out IMFSourceReader? ppSourceReader);
}
