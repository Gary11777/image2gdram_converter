using System.Runtime.InteropServices;

namespace Image2Gdram.Video.Mf.Interop;

/// <summary>
/// IMF2DBuffer (mfobjects.h). Lock2D возвращает scanline0 — указатель на верхнюю строку изображения
/// при любом знаке pitch (MSDN); строка r находится по адресу scanline0 + r * pitch (N-89).
/// </summary>
[ComImport]
[Guid("7dc9d5f9-9ed9-44ec-9bbf-0600bb589fbb")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMF2DBuffer
{
    void Lock2D(out IntPtr ppbScanline0, out int plPitch);

    void Unlock2D();

    void GetScanline0AndPitch(out IntPtr pbScanline0, out int plPitch);

    void IsContiguousFormat(out bool pfIsContiguous);

    void GetContiguousLength(out uint pcbLength);

    void ContiguousCopyTo(IntPtr pbDestBuffer, uint cbDestBuffer);

    void ContiguousCopyFrom(IntPtr pbSrcBuffer, uint cbSrcBuffer);
}
