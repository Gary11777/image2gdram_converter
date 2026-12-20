using System.Runtime.InteropServices;

namespace Image2Gdram.Video.Mf.Interop;

/// <summary>
/// IMFMediaBuffer (mfobjects.h). Порядок методов — как в заголовке SDK (N-82).
/// </summary>
[ComImport]
[Guid("045fa593-8799-42b8-bc8d-8968c6453507")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMFMediaBuffer
{
    void Lock(out IntPtr ppbBuffer, out int pcbMaxLength, out int pcbCurrentLength);

    void Unlock();

    void GetCurrentLength(out int pcbCurrentLength);

    void SetCurrentLength(int cbCurrentLength);

    void GetMaxLength(out int pcbMaxLength);
}
