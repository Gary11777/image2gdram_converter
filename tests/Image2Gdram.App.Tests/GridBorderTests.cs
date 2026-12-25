using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Image2Gdram.Core.Packing;
using Image2Gdram.Core.Presets;
using image2gdram_converter;
using image2gdram_converter.Controls;

namespace Image2Gdram.App.Tests;

/// <summary>Внешняя рамка растра тем же пером, что тонкие линии сетки, на крайних пикселях (N-105, N-57).</summary>
public class GridBorderTests
{
    private const int Zoom = 8;
    private const int Side = 3;
    private const int Pixels = Side * Zoom;

    [Theory]
    [InlineData(1.0)]
    [InlineData(2.0)]
    public void The_border_uses_the_thin_pen_on_the_outermost_pixels(double dpi)
    {
        using var ui = new StaDispatcher();
        ui.Dispatcher.Invoke(() =>
        {
            byte[] image = Render(dpi, showGrid: true, zoom: Zoom, ColorScheme.Oled);

            // Углы и середины сторон — первый/последний физический пиксель крайних клеток.
            foreach ((int x, int y) in new[] { (0, 0), (Pixels - 1, 0), (0, Pixels - 1), (Pixels - 1, Pixels - 1), (12, 0), (0, 12), (Pixels - 1, 12), (12, Pixels - 1) })
            {
                Assert.Equal((0x40, 0x40, 0x40), Px(image, Pixels, x, y));
            }

            // Внутри клетки рамки нет; первая внутренняя линия сетки — на своём месте.
            Assert.Equal((0x00, 0x00, 0x00), Px(image, Pixels, 1, 1));
            Assert.Equal((0x00, 0x00, 0x00), Px(image, Pixels, Zoom - 1, 1));
            Assert.Equal((0x40, 0x40, 0x40), Px(image, Pixels, Zoom, 1));
        });
    }

    [Fact]
    public void The_border_uses_the_lcd_pen_in_the_lcd_scheme()
    {
        using var ui = new StaDispatcher();
        ui.Dispatcher.Invoke(() =>
        {
            byte[] image = Render(1.0, showGrid: true, zoom: Zoom, ColorScheme.Lcd);

            Assert.Equal((0x90, 0xA0, 0x90), Px(image, Pixels, 0, 0));
            Assert.Equal((0x90, 0xA0, 0x90), Px(image, Pixels, Pixels - 1, Pixels - 1));
            Assert.Equal((0xD0, 0xE4, 0xD8), Px(image, Pixels, 1, 1));
        });
    }

    [Fact]
    public void No_border_without_the_grid_or_below_the_thin_scale()
    {
        using var ui = new StaDispatcher();
        ui.Dispatcher.Invoke(() =>
        {
            byte[] hidden = Render(1.0, showGrid: false, zoom: Zoom, ColorScheme.Oled);
            Assert.Equal((0x00, 0x00, 0x00), Px(hidden, Pixels, 0, 0));
            Assert.Equal((0x00, 0x00, 0x00), Px(hidden, Pixels, Pixels - 1, Pixels - 1));

            int zoom = GridScale.ThinFrom - 1;
            int side = Side * zoom;
            byte[] small = Render(1.0, showGrid: true, zoom: zoom, ColorScheme.Oled);
            Assert.Equal((0x00, 0x00, 0x00), Px(small, side, 0, 0));
            Assert.Equal((0x00, 0x00, 0x00), Px(small, side, side - 1, side - 1));
        });
    }

    private static byte[] Render(double dpi, bool showGrid, int zoom, ColorScheme scheme)
    {
        var grid = new PixelGridControl
        {
            Pixels = new MonoBitmap(Side, Side),
            FitToWindow = false,
            Scale = zoom,
            ShowGrid = showGrid,
            Scheme = scheme,
        };
        VisualTreeHelper.SetRootDpi(grid, new DpiScale(dpi, dpi));
        int sidePixels = Side * zoom;
        double side = sidePixels / dpi;
        grid.Measure(new Size(side, side));
        grid.Arrange(new Rect(0, 0, side, side));
        grid.UpdateLayout();

        var bitmap = new RenderTargetBitmap(sidePixels, sidePixels, 96 * dpi, 96 * dpi, PixelFormats.Pbgra32);
        bitmap.Render(grid);
        byte[] buffer = new byte[sidePixels * sidePixels * 4];
        bitmap.CopyPixels(buffer, sidePixels * 4, 0);
        return buffer;
    }

    private static (byte B, byte G, byte R) Px(byte[] image, int stridePixels, int x, int y)
    {
        int offset = ((y * stridePixels) + x) * 4;
        return (image[offset], image[offset + 1], image[offset + 2]);
    }
}
