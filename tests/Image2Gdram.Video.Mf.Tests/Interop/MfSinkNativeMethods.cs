using System.Runtime.InteropServices;
using Image2Gdram.Video.Mf.Interop;

namespace Image2Gdram.Video.Mf.Tests.Interop;

/// <summary>Функции для генерации тестовых роликов (mfreadwrite.h, mfapi.h).</summary>
internal static class MfSinkNativeMethods
{
    [DllImport("mfreadwrite.dll", ExactSpelling = true)]
    internal static extern int MFCreateSinkWriterFromURL(
        [MarshalAs(UnmanagedType.LPWStr)] string pwszOutputURL,
        IntPtr pByteStream,
        IMFAttributes? pAttributes,
        out IMFSinkWriter? ppSinkWriter);

    [DllImport("mfplat.dll", ExactSpelling = true)]
    internal static extern int MFCreateSample(out IMFSample? ppIMFSample);

    [DllImport("mfplat.dll", ExactSpelling = true)]
    internal static extern int MFCreateMemoryBuffer(uint cbMaxLength, out IMFMediaBuffer? ppBuffer);
}
