using System.Runtime.InteropServices;
using Image2Gdram.Core.Imaging;
using Image2Gdram.Core.Video;
using Image2Gdram.Video.Mf.Interop;
using Xunit;

namespace Image2Gdram.Video.Mf.Tests;

public class FrameCopyTests
{
    // Память BGRA: пиксель = (B, G, R, X).
    private static readonly byte[] TopDown2X2 =
    {
        0, 0, 255, 255,   0, 255, 0, 255,     // строка 0: красный, зелёный
        255, 0, 0, 255,   255, 255, 255, 255, // строка 1: синий, белый
    };

    private static readonly byte[] BottomUp2X2 =
    {
        255, 0, 0, 255,   255, 255, 255, 255, // в памяти первая — нижняя строка: синий, белый
        0, 0, 255, 255,   0, 255, 0, 255,     // верхняя строка: красный, зелёный
    };

    [Fact]
    public void From2DBuffer_positive_pitch_reads_top_down()
    {
        WithPinned(TopDown2X2, ptr =>
        {
            RgbaImage image = FrameCopy.From2DBuffer(ptr, 8, 2, 2, null, "test");
            Assert2X2(image);
        });
    }

    [Fact]
    public void From2DBuffer_negative_pitch_reads_bottom_up()
    {
        WithPinned(BottomUp2X2, ptr =>
        {
            RgbaImage image = FrameCopy.From2DBuffer(ptr + 8, -8, 2, 2, null, "test");
            Assert2X2(image);
        });
    }

    [Fact]
    public void FromContiguousBuffer_positive_stride_reads_top_down()
    {
        WithPinned(TopDown2X2, ptr =>
        {
            RgbaImage image = FrameCopy.FromContiguousBuffer(ptr, 8, 2, 2, null, "test");
            Assert2X2(image);
        });
    }

    [Fact]
    public void FromContiguousBuffer_negative_stride_reads_bottom_up()
    {
        WithPinned(BottomUp2X2, ptr =>
        {
            RgbaImage image = FrameCopy.FromContiguousBuffer(ptr, -8, 2, 2, null, "test");
            Assert2X2(image);
        });
    }

    [Fact]
    public void Aperture_crops_to_display_area()
    {
        // 4×4, серый пиксель = номер (y*4+x), top-down, pitch 16.
        byte[] memory = new byte[4 * 4 * 4];
        for (int y = 0; y < 4; y++)
        {
            for (int x = 0; x < 4; x++)
            {
                byte v = (byte)(y * 4 + x);
                int i = (y * 4 + x) * 4;
                memory[i] = v;
                memory[i + 1] = v;
                memory[i + 2] = v;
                memory[i + 3] = 255;
            }
        }

        var aperture = new MfVideoArea { OffsetXValue = 1, OffsetYValue = 1, AreaCx = 2, AreaCy = 2 };
        WithPinned(memory, ptr =>
        {
            RgbaImage image = FrameCopy.From2DBuffer(ptr, 16, 4, 4, aperture, "test");
            Assert.Equal(2, image.Width);
            Assert.Equal(2, image.Height);
            AssertGray(image, 0, 0, 5);  // (1,1)
            AssertGray(image, 1, 0, 6);  // (2,1)
            AssertGray(image, 0, 1, 9);  // (1,2)
            AssertGray(image, 1, 1, 10); // (2,2)
        });
    }

    [Fact]
    public void Aperture_outside_frame_is_corrupted()
    {
        byte[] memory = new byte[4 * 4 * 4];
        var aperture = new MfVideoArea { OffsetXValue = 10, OffsetYValue = 10, AreaCx = 2, AreaCy = 2 };
        WithPinned(memory, ptr =>
        {
            VideoLoadException error = Assert.Throws<VideoLoadException>(() => FrameCopy.From2DBuffer(ptr, 16, 4, 4, aperture, "test"));
            Assert.Equal(VideoLoadError.Corrupted, error.Error);
        });
    }

    private static void Assert2X2(RgbaImage image)
    {
        Assert.Equal(2, image.Width);
        Assert.Equal(2, image.Height);
        AssertPixel(image, 0, 0, 255, 0, 0);
        AssertPixel(image, 1, 0, 0, 255, 0);
        AssertPixel(image, 0, 1, 0, 0, 255);
        AssertPixel(image, 1, 1, 255, 255, 255);
    }

    private static void AssertPixel(RgbaImage image, int x, int y, byte r, byte g, byte b)
    {
        image.GetPixel(x, y, out byte ar, out byte ag, out byte ab, out byte aa);
        Assert.Equal(r, ar);
        Assert.Equal(g, ag);
        Assert.Equal(b, ab);
        Assert.Equal(255, aa);
    }

    private static void AssertGray(RgbaImage image, int x, int y, byte expected)
    {
        image.GetPixel(x, y, out byte r, out byte g, out byte b, out byte a);
        Assert.Equal(expected, r);
        Assert.Equal(expected, g);
        Assert.Equal(expected, b);
        Assert.Equal(255, a);
    }

    private static void WithPinned(byte[] memory, Action<IntPtr> action)
    {
        GCHandle handle = GCHandle.Alloc(memory, GCHandleType.Pinned);
        try
        {
            action(handle.AddrOfPinnedObject());
        }
        finally
        {
            handle.Free();
        }
    }
}
