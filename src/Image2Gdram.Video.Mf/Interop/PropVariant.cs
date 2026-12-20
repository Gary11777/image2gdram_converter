using System.Runtime.InteropServices;

namespace Image2Gdram.Video.Mf.Interop;

/// <summary>
/// PROPVARIANT (propidl.h) в раскладке x64: 24 байта, vt со смещением 0, значение — со смещением 8.
/// Используются только целочисленные варианты (VT_I8/VT_UI8): позиции и длительности в 100 нс.
/// </summary>
[StructLayout(LayoutKind.Explicit, Size = 24)]
internal struct PropVariant
{
    [FieldOffset(0)]
    internal ushort Vt;

    [FieldOffset(8)]
    internal long Int64Value;
}
