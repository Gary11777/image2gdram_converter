using Image2Gdram.Core.Imaging;

namespace Image2Gdram.Video.Mf.Tests;

/// <summary>
/// Содержимое тестовых кадров (N-91): номер кадра двоичными блоками вверху
/// и четыре асимметричных цветных угла для проверки stride, порядка строк и BGRA.
/// </summary>
internal static class TestFrames
{
    internal const int BlockSize = 20;
    internal const int BlockGap = 4;
    internal const int BlocksX = 10;
    internal const int BlocksY = 10;
    internal const int CornerSize = 16;

    internal static void Draw(byte[] bgra, int frameNumber)
    {
        for (int i = 0; i < bgra.Length; i += 4)
        {
            bgra[i] = 40;
            bgra[i + 1] = 40;
            bgra[i + 2] = 40;
            bgra[i + 3] = 255;
        }

        for (int bit = 0; bit < 8; bit++)
        {
            byte v = (frameNumber & (1 << bit)) != 0 ? (byte)240 : (byte)60;
            FillRect(bgra, BlocksX + bit * (BlockSize + BlockGap), BlocksY, BlockSize, BlockSize, v, v, v);
        }

        FillRect(bgra, 0, 0, CornerSize, CornerSize, 255, 0, 0); // левый верх — красный
        FillRect(bgra, VideoGenerator.Width - CornerSize, 0, CornerSize, CornerSize, 0, 255, 0); // правый верх — зелёный
        FillRect(bgra, 0, VideoGenerator.Height - CornerSize, CornerSize, CornerSize, 0, 0, 255); // левый низ — синий
        FillRect(bgra, VideoGenerator.Width - CornerSize, VideoGenerator.Height - CornerSize, CornerSize, CornerSize, 255, 255, 255); // правый низ — белый
    }

    internal static int ReadNumber(RgbaImage image)
    {
        int number = 0;
        for (int bit = 0; bit < 8; bit++)
        {
            int x = BlocksX + bit * (BlockSize + BlockGap) + BlockSize / 2;
            int y = BlocksY + BlockSize / 2;
            image.GetPixel(x, y, out byte r, out byte g, out byte b, out _);
            if ((r + g + b) / 3 > 150)
            {
                number |= 1 << bit;
            }
        }

        return number;
    }

    internal static bool CornersOk(RgbaImage image)
    {
        int cx = CornerSize / 2;
        return IsRed(image, cx, cx)
            && IsGreen(image, VideoGenerator.Width - cx, cx)
            && IsBlue(image, cx, VideoGenerator.Height - cx)
            && IsWhite(image, VideoGenerator.Width - cx, VideoGenerator.Height - cx);
    }

    private static void FillRect(byte[] bgra, int x, int y, int w, int h, byte r, byte g, byte b)
    {
        for (int yy = y; yy < y + h; yy++)
        {
            for (int xx = x; xx < x + w; xx++)
            {
                int i = (yy * VideoGenerator.Width + xx) * 4;
                bgra[i] = b; // память RGB32 — порядок BGRA
                bgra[i + 1] = g;
                bgra[i + 2] = r;
                bgra[i + 3] = 255;
            }
        }
    }

    private static bool IsRed(RgbaImage image, int x, int y)
    {
        image.GetPixel(x, y, out byte r, out byte g, out byte b, out _);
        return r > 150 && g < 120 && b < 120;
    }

    private static bool IsGreen(RgbaImage image, int x, int y)
    {
        image.GetPixel(x, y, out byte r, out byte g, out byte b, out _);
        return g > 150 && r < 120 && b < 120;
    }

    private static bool IsBlue(RgbaImage image, int x, int y)
    {
        image.GetPixel(x, y, out byte r, out byte g, out byte b, out _);
        return b > 150 && r < 120 && g < 120;
    }

    private static bool IsWhite(RgbaImage image, int x, int y)
    {
        image.GetPixel(x, y, out byte r, out byte g, out byte b, out _);
        return r > 180 && g > 180 && b > 180;
    }
}
