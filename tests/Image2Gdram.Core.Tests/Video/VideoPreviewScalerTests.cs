using Image2Gdram.Core.Imaging;
using Image2Gdram.Core.Video;

namespace Image2Gdram.Core.Tests.Video;

public class VideoPreviewScalerTests
{
    [Fact]
    public void Small_image_is_returned_as_an_independent_copy()
    {
        var source = new RgbaImage(320, 240, 10, 20, 30, 255);

        RgbaImage preview = VideoPreviewScaler.Reduce(source);

        Assert.Equal(320, preview.Width);
        Assert.Equal(240, preview.Height);
        Assert.NotSame(source, preview);
        Assert.True(preview.ContentEquals(source));
    }

    [Theory]
    [InlineData(1920, 1080, 640, 360)]
    [InlineData(1080, 1920, 360, 640)]
    [InlineData(3840, 2160, 640, 360)]
    [InlineData(1000, 333, 640, 213)]
    [InlineData(1000, 1, 640, 1)]
    [InlineData(1, 1000, 1, 640)]
    [InlineData(641, 641, 640, 640)]
    public void Long_side_is_capped_and_aspect_is_kept(int width, int height, int expectedWidth, int expectedHeight)
    {
        var source = new RgbaImage(width, height, 1, 2, 3, 255);

        RgbaImage preview = VideoPreviewScaler.Reduce(source);

        Assert.Equal(expectedWidth, preview.Width);
        Assert.Equal(expectedHeight, preview.Height);
    }

    [Fact]
    public void Exact_two_by_two_blocks_are_averaged()
    {
        // 4x4 -> 2x2: каждый пиксель превью — среднее блока 2x2.
        var source = new RgbaImage(4, 4);
        for (int y = 0; y < 4; y++)
        {
            for (int x = 0; x < 4; x++)
            {
                source.SetPixel(x, y, (byte)(x + (y * 10)), 0, 0, 255);
            }
        }

        RgbaImage preview = VideoPreviewScaler.Reduce(source, maxSide: 2);

        Assert.Equal(2, preview.Width);
        Assert.Equal(2, preview.Height);
        // Блок (0,0): значения 0,1,10,11 -> 22/4 = 5.5 -> 6.
        preview.GetPixel(0, 0, out byte r00, out _, out _, out _);
        Assert.Equal(6, r00);
        // Блок (1,0): 2,3,12,13 -> 30/4 = 7.5 -> 8.
        preview.GetPixel(1, 0, out byte r10, out _, out _, out _);
        Assert.Equal(8, r10);
        // Блок (0,1): 20,21,30,31 -> 102/4 = 25.5 -> 26.
        preview.GetPixel(0, 1, out byte r01, out _, out _, out _);
        Assert.Equal(26, r01);
        // Блок (1,1): 22,23,32,33 -> 110/4 = 27.5 -> 28.
        preview.GetPixel(1, 1, out byte r11, out _, out _, out _);
        Assert.Equal(28, r11);
    }

    [Fact]
    public void Partial_coverage_weights_are_applied()
    {
        // 3x3 -> 2x2. Окно пикселя (1,1) — [1.5;3) x [1.5;3): вклады 0.25, 0.5, 0.5, 1.0 (площадь 2.25).
        // Все пиксели 100, кроме (2,2) = 200: (100*2.25 + 100*1.0) / 2.25 = 144.44 -> 144.
        var source = new RgbaImage(3, 3, 100, 100, 100, 255);
        source.SetPixel(2, 2, 200, 200, 200, 255);

        RgbaImage preview = VideoPreviewScaler.Reduce(source, maxSide: 2);

        preview.GetPixel(0, 0, out byte r00, out _, out _, out _);
        preview.GetPixel(1, 0, out byte r10, out _, out _, out _);
        preview.GetPixel(0, 1, out byte r01, out _, out _, out _);
        preview.GetPixel(1, 1, out byte r11, out _, out _, out _);
        Assert.Equal(100, r00);
        Assert.Equal(100, r10);
        Assert.Equal(100, r01);
        Assert.Equal(144, r11);
    }

    [Fact]
    public void Alpha_channel_is_averaged_and_rounding_is_half_up()
    {
        var source = new RgbaImage(2, 1);
        source.SetPixel(0, 0, 0, 0, 0, 0);
        source.SetPixel(1, 0, 1, 1, 1, 255);

        RgbaImage preview = VideoPreviewScaler.Reduce(source, maxSide: 1);

        Assert.Equal(1, preview.Width);
        Assert.Equal(1, preview.Height);
        // Среднее 0.5 -> (int)(0.5 + 0.5) = 1; альфа 127.5 -> 128.
        preview.GetPixel(0, 0, out byte r, out byte g, out byte b, out byte a);
        Assert.Equal(1, r);
        Assert.Equal(1, g);
        Assert.Equal(1, b);
        Assert.Equal(128, a);
    }

    [Fact]
    public void Uniform_image_keeps_its_value_at_any_scale()
    {
        var source = new RgbaImage(637, 479, 77, 88, 99, 255);

        RgbaImage preview = VideoPreviewScaler.Reduce(source, maxSide: 100);

        for (int y = 0; y < preview.Height; y += 7)
        {
            for (int x = 0; x < preview.Width; x += 7)
            {
                preview.GetPixel(x, y, out byte r, out byte g, out byte b, out byte a);
                Assert.Equal(77, r);
                Assert.Equal(88, g);
                Assert.Equal(99, b);
                Assert.Equal(255, a);
            }
        }
    }

    [Fact]
    public void Source_is_not_modified_and_result_is_deterministic()
    {
        var random = new Random(20261220);
        byte[] buffer = new byte[700 * 500 * 4];
        random.NextBytes(buffer);
        var source = new RgbaImage(700, 500, buffer);
        var before = source.Clone();

        RgbaImage first = VideoPreviewScaler.Reduce(source);
        RgbaImage second = VideoPreviewScaler.Reduce(source);

        Assert.True(source.ContentEquals(before));
        Assert.True(first.ContentEquals(second));
    }

    [Fact]
    public void Invalid_arguments_are_rejected()
    {
        var source = new RgbaImage(2, 2, 0, 0, 0, 255);
        Assert.Throws<ArgumentNullException>(() => VideoPreviewScaler.Reduce(null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => VideoPreviewScaler.Reduce(source, maxSide: 0));
    }

    [Fact]
    public void Cancellation_is_observed()
    {
        var source = new RgbaImage(4000, 3000, 1, 2, 3, 255);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        Assert.ThrowsAny<OperationCanceledException>(() => VideoPreviewScaler.Reduce(source, cancellationToken: cts.Token));
    }
}
