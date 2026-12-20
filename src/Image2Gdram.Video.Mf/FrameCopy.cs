using System.Runtime.InteropServices;
using Image2Gdram.Core.Imaging;
using Image2Gdram.Core.Video;
using Image2Gdram.Video.Mf.Interop;

namespace Image2Gdram.Video.Mf;

/// <summary>
/// Копирование кадра RGB32 (в памяти порядок BGRA) в <see cref="RgbaImage"/>:
/// знак stride, обрезка по апертуре отображения, A = 255 (N-89).
/// </summary>
internal static class FrameCopy
{
    /// <summary>Lock2D: scanline0 — верхняя строка изображения при любом знаке pitch; строка r — scanline0 + r * pitch.</summary>
    internal static RgbaImage From2DBuffer(IntPtr scanline0, int pitch, int width, int height, MfVideoArea? aperture, string path) =>
        CopyCore(width, height, aperture, path, r => scanline0 + r * pitch);

    /// <summary>Lock: buffer — начало памяти; при отрицательном stride первая строка в памяти — нижняя строка изображения.</summary>
    internal static RgbaImage FromContiguousBuffer(IntPtr buffer, int stride, int width, int height, MfVideoArea? aperture, string path) =>
        CopyCore(width, height, aperture, path, r => stride >= 0
            ? buffer + r * stride
            : buffer + (height - 1 - r) * (-stride));

    /// <summary>Прямоугольник копирования: пересечение апертуры отображения с кадром; без апертуры — весь кадр.</summary>
    internal static void GetCopyRect(int width, int height, MfVideoArea? aperture, string path, out int x0, out int y0, out int copyWidth, out int copyHeight)
    {
        x0 = 0;
        y0 = 0;
        copyWidth = width;
        copyHeight = height;
        if (aperture is null)
        {
            return;
        }

        MfVideoArea a = aperture.Value;
        int offsetX = a.OffsetXValue;
        int offsetY = a.OffsetYValue;
        int right = Math.Min(width, offsetX + a.AreaCx);
        int bottom = Math.Min(height, offsetY + a.AreaCy);
        x0 = Math.Max(0, offsetX);
        y0 = Math.Max(0, offsetY);
        copyWidth = right - x0;
        copyHeight = bottom - y0;
        if (copyWidth <= 0 || copyHeight <= 0)
        {
            throw new VideoLoadException(
                VideoLoadError.Corrupted,
                $"Display aperture {offsetX},{offsetY} {a.AreaCx}x{a.AreaCy} does not intersect frame {width}x{height}.",
                path);
        }
    }

    private static RgbaImage CopyCore(int width, int height, MfVideoArea? aperture, string path, Func<int, IntPtr> rowAddress)
    {
        GetCopyRect(width, height, aperture, path, out int x0, out int y0, out int copyWidth, out int copyHeight);
        byte[] dst = new byte[copyWidth * copyHeight * RgbaImage.BytesPerPixel];
        byte[] row = new byte[copyWidth * RgbaImage.BytesPerPixel];
        for (int y = 0; y < copyHeight; y++)
        {
            IntPtr src = rowAddress(y0 + y) + x0 * RgbaImage.BytesPerPixel;
            Marshal.Copy(src, row, 0, row.Length);
            int o = y * row.Length;
            for (int s = 0; s < row.Length; s += RgbaImage.BytesPerPixel)
            {
                dst[o] = row[s + 2];     // R
                dst[o + 1] = row[s + 1]; // G
                dst[o + 2] = row[s];     // B
                dst[o + 3] = 255;        // A: в RGB32 старший байт — X8, значение не определено (N-89)
                o += RgbaImage.BytesPerPixel;
            }
        }

        return new RgbaImage(copyWidth, copyHeight, dst);
    }
}
