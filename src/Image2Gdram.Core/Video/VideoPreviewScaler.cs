using Image2Gdram.Core.Imaging;

namespace Image2Gdram.Core.Video;

/// <summary>
/// Уменьшенное превью кадра видео (N-85): длинная сторона не больше <see cref="MaxSide"/>,
/// пропорции сохраняются, усреднение по площади с учётом частичного покрытия пикселей —
/// собственная детерминированная функция над <see cref="RgbaImage"/>.
/// </summary>
public static class VideoPreviewScaler
{
    /// <summary>Предел длинной стороны превью в пикселях (N-85).</summary>
    public const int MaxSide = 640;

    /// <summary>
    /// Новый растр превью. Исходник не меняется; при размере не больше предела возвращается копия.
    /// Короткая сторона вычисляется целочисленным делением (вниз, минимум 1).
    /// </summary>
    public static RgbaImage Reduce(RgbaImage source, int maxSide = MaxSide, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxSide, 1);

        int width = source.Width;
        int height = source.Height;
        if (Math.Max(width, height) <= maxSide)
        {
            return source.Clone();
        }

        int targetWidth;
        int targetHeight;
        if (width >= height)
        {
            targetWidth = maxSide;
            targetHeight = Math.Max(1, height * maxSide / width);
        }
        else
        {
            targetHeight = maxSide;
            targetWidth = Math.Max(1, width * maxSide / height);
        }

        var destination = new RgbaImage(targetWidth, targetHeight);
        byte[] dst = destination.PixelBuffer;
        ReadOnlySpan<byte> src = source.Pixels;
        for (int y = 0; y < targetHeight; y++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            double y0 = (double)y * height / targetHeight;
            double y1 = (double)(y + 1) * height / targetHeight;
            int sy0 = (int)Math.Floor(y0);
            int sy1 = Math.Min(height - 1, (int)Math.Ceiling(y1) - 1);
            for (int x = 0; x < targetWidth; x++)
            {
                double x0 = (double)x * width / targetWidth;
                double x1 = (double)(x + 1) * width / targetWidth;
                int sx0 = (int)Math.Floor(x0);
                int sx1 = Math.Min(width - 1, (int)Math.Ceiling(x1) - 1);
                double area = (x1 - x0) * (y1 - y0);
                double r = 0;
                double g = 0;
                double b = 0;
                double a = 0;
                for (int sy = sy0; sy <= sy1; sy++)
                {
                    double wy = Math.Min(y1, sy + 1.0) - Math.Max(y0, sy);
                    for (int sx = sx0; sx <= sx1; sx++)
                    {
                        double wx = Math.Min(x1, sx + 1.0) - Math.Max(x0, sx);
                        double weight = wx * wy;
                        int i = ((sy * width) + sx) * RgbaImage.BytesPerPixel;
                        r += src[i] * weight;
                        g += src[i + 1] * weight;
                        b += src[i + 2] * weight;
                        a += src[i + 3] * weight;
                    }
                }

                int o = ((y * targetWidth) + x) * RgbaImage.BytesPerPixel;
                dst[o] = ToByte(r / area);
                dst[o + 1] = ToByte(g / area);
                dst[o + 2] = ToByte(b / area);
                dst[o + 3] = ToByte(a / area);
            }
        }

        return destination;
    }

    private static byte ToByte(double value) => (byte)Math.Clamp((int)(value + 0.5), 0, 255);
}
