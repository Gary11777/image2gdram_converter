using System.Runtime.InteropServices;

namespace Image2Gdram.Video.Mf.Interop;

/// <summary>
/// MFVideoArea (mfobjects.h): два MFOffset { WORD fract; short value; } и SIZE { LONG cx; LONG cy; } — 16 байт.
/// Целые части смещений и размеры области — в пикселях кадра.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
internal struct MfVideoArea
{
    internal ushort OffsetXFract;
    internal short OffsetXValue;
    internal ushort OffsetYFract;
    internal short OffsetYValue;
    internal int AreaCx;
    internal int AreaCy;
}
