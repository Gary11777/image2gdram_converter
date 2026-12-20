using System.Runtime.InteropServices;

namespace Image2Gdram.Video.Mf.Interop;

/// <summary>
/// IMFSourceReader (mfreadwrite.h). Порядок методов — как в заголовке SDK (N-82).
/// SetCurrentMediaType имеет параметр reserved, который должен быть NULL.
/// </summary>
[ComImport]
[Guid("70ae66f2-c809-4e4f-8915-bdcb406b7993")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMFSourceReader
{
    void GetStreamSelection(uint dwStreamIndex, out bool pbSelected);

    void SetStreamSelection(uint dwStreamIndex, bool bSelected);

    void GetNativeMediaType(uint dwStreamIndex, uint dwMediaTypeIndex, out IMFMediaType? ppMediaType);

    void GetCurrentMediaType(uint dwStreamIndex, out IMFMediaType? ppMediaType);

    void SetCurrentMediaType(uint dwStreamIndex, IntPtr pdwReserved, IMFMediaType pMediaType);

    void SetCurrentPosition(ref Guid guidTimeFormat, ref PropVariant varPosition);

    void ReadSample(uint dwStreamIndex, uint dwControlFlags, out uint pdwActualStreamIndex, out uint pdwStreamFlags, out long pllTimestamp, out IMFSample? ppSample);

    void Flush(uint dwStreamIndex);

    void GetServiceForStream(uint dwStreamIndex, ref Guid guidService, ref Guid riid, out IntPtr ppv);

    void GetPresentationAttribute(uint dwStreamIndex, ref Guid guidAttribute, out PropVariant pvarAttribute);
}
