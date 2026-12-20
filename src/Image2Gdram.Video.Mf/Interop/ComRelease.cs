using System.Runtime.InteropServices;

namespace Image2Gdram.Video.Mf.Interop;

/// <summary>Детерминированное освобождение COM-объектов (N-82): файл не остаётся занятым после Dispose.</summary>
internal static class ComRelease
{
    internal static void Release<T>(ref T? com) where T : class
    {
        if (com is not null)
        {
            Marshal.FinalReleaseComObject(com);
            com = null;
        }
    }
}
