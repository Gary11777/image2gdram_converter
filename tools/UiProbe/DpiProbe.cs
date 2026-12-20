using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Image2Gdram.Core.Fonts;
using Image2Gdram.Core.Imaging;
using Image2Gdram.Core.Output;
using Image2Gdram.Core.Video;
using image2gdram_converter.ViewModels;
using image2gdram_converter.Views;

namespace Image2Gdram.UiProbe;

/// <summary>
/// Масштаб Windows 100–200 % (п. 5.1 ТЗ, решение N-57): содержимое окна минимального размера 1024×680
/// размечается и рисуется с DPI 96, 120, 144, 168 и 192. Для каждой вкладки сохраняется PNG и ищутся
/// элементы, которым разметка дала меньше места, чем им нужно (обрезанные подписи, поля, кнопки).
/// </summary>
internal static class DpiProbe
{
    private static readonly double[] Scales = { 1.0, 1.25, 1.5, 1.75, 2.0 };

    public static async Task<bool> RunAsync(StringBuilder report, string root, string output)
    {
        Size client = await MinimumClientSize();
        using var session = new Session();
        string pattern = Path.Combine(root, "testdata", "test_pattern_240x128.png");
        session.Model.Image.LoadDecoded(session.Decoder.Decode(pattern), pattern, resetFrame: true, userAction: false);
        session.Model.Image.Presets.Selected = session.Model.Image.Presets.Items.First(item => item.Preset?.Name == "WG240128A");
        session.Model.Font.SourceKind = FontSourceKind.TrueType;
        session.Model.Font.RenderMode = GlyphRenderMode.Antialiased;
        session.Model.Font.Family = "Consolas";
        session.Model.Font.Cell = FontCellSize.Cell8x8;
        await Task.Delay(1500);
        await Program.Idle(DispatcherPriority.ApplicationIdle);

        var content = (FrameworkElement)session.Window.Content;
        session.Window.Content = null;
        content.DataContext = session.Model;

        bool ok = true;
        report.AppendLine("# Масштаб Windows 100–200 %");
        report.AppendLine();
        report.AppendLine(CultureInfo.InvariantCulture, $"Клиентская область окна минимального размера 1024x680: {client.Width:F0}x{client.Height:F0} единиц WPF. Для каждого масштаба содержимое размечено и нарисовано с соответствующим DPI; PNG лежат рядом с отчётом.");
        report.AppendLine();
        report.AppendLine("| Вкладка | Масштаб | Пикселей | Обрезанных элементов | Файл |");
        report.AppendLine("|---|---:|---|---:|---|");
        var details = new StringBuilder();
        foreach (int tab in new[] { 0, 1 })
        {
            session.Model.SelectedTab = tab;
            foreach (double scale in Scales)
            {
                VisualTreeHelper.SetRootDpi(content, new DpiScale(scale, scale));
                content.Measure(client);
                content.Arrange(new Rect(client));
                content.UpdateLayout();
                await Program.Idle(DispatcherPriority.ApplicationIdle);
                content.UpdateLayout();

                int width = (int)Math.Ceiling(client.Width * scale);
                int height = (int)Math.Ceiling(client.Height * scale);
                var bitmap = new RenderTargetBitmap(width, height, 96 * scale, 96 * scale, PixelFormats.Pbgra32);
                bitmap.Render(new Background(client));
                bitmap.Render(content);
                string file = FormattableString.Invariant($"tab{tab + 1}_{scale * 100:F0}.png");
                Save(bitmap, Path.Combine(output, file));

                List<string> clipped = Clipped(content);
                ok &= clipped.Count == 0;
                report.AppendLine(CultureInfo.InvariantCulture, $"| {tab + 1} | {scale * 100:F0} % | {width}x{height} | {clipped.Count} | {file} |");
                foreach (string item in clipped)
                {
                    details.AppendLine(CultureInfo.InvariantCulture, $"- вкладка {tab + 1}, {scale * 100:F0} %: {item}");
                }
            }
        }

        session.Model.SelectedTab = 1;
        session.Model.Font.SourceKind = FontSourceKind.Sheet;
        VisualTreeHelper.SetRootDpi(content, new DpiScale(2, 2));
        content.Measure(client);
        content.Arrange(new Rect(client));
        content.UpdateLayout();
        await Program.Idle(DispatcherPriority.ApplicationIdle);
        content.UpdateLayout();
        List<string> sheetClipped = Clipped(content);
        ok &= sheetClipped.Count == 0;
        report.AppendLine(CultureInfo.InvariantCulture, $"| 2, лист | 200 % | {(int)Math.Ceiling(client.Width * 2)}x{(int)Math.Ceiling(client.Height * 2)} | {sheetClipped.Count} | tab2_sheet_200.png |");
        foreach (string item in sheetClipped)
        {
            details.AppendLine(CultureInfo.InvariantCulture, $"- вкладка 2, лист, 200 %: {item}");
        }

        int sheetWidth = (int)Math.Ceiling(client.Width * 2);
        int sheetHeight = (int)Math.Ceiling(client.Height * 2);
        var sheetBitmap = new RenderTargetBitmap(sheetWidth, sheetHeight, 96 * 2, 96 * 2, PixelFormats.Pbgra32);
        sheetBitmap.Render(new Background(client));
        sheetBitmap.Render(content);
        Save(sheetBitmap, Path.Combine(output, "tab2_sheet_200.png"));
        session.Model.Font.SourceKind = FontSourceKind.TrueType;
        session.Model.Font.RenderMode = GlyphRenderMode.Antialiased;

        ok &= await DialogScales(report, output, session, details);

        content.ClearValue(FrameworkElement.DataContextProperty);
        session.Window.Content = content;
        session.Window.Width = 1024;
        session.Window.Height = 680;
        session.Window.Show();
        foreach (int tab in new[] { 0, 1 })
        {
            session.Model.SelectedTab = tab;
            await Task.Delay(500);
            await Program.Idle(DispatcherPriority.ApplicationIdle);
            double system = VisualTreeHelper.GetDpi(content).DpiScaleX;
            var shot = new RenderTargetBitmap(
                (int)Math.Ceiling(content.ActualWidth * system),
                (int)Math.Ceiling(content.ActualHeight * system),
                96 * system,
                96 * system,
                PixelFormats.Pbgra32);
            shot.Render(new Background(new Size(content.ActualWidth, content.ActualHeight)));
            shot.Render(content);
            Save(shot, Path.Combine(output, FormattableString.Invariant($"window_tab{tab + 1}.png")));
        }

        session.Model.SelectedTab = 1;
        session.Model.Font.SourceKind = FontSourceKind.Sheet;
        await Task.Delay(500);
        await Program.Idle(DispatcherPriority.ApplicationIdle);
        double sheetSystem = VisualTreeHelper.GetDpi(content).DpiScaleX;
        var sheetShot = new RenderTargetBitmap(
            (int)Math.Ceiling(content.ActualWidth * sheetSystem),
            (int)Math.Ceiling(content.ActualHeight * sheetSystem),
            96 * sheetSystem,
            96 * sheetSystem,
            PixelFormats.Pbgra32);
        sheetShot.Render(new Background(new Size(content.ActualWidth, content.ActualHeight)));
        sheetShot.Render(content);
        Save(sheetShot, Path.Combine(output, "window_tab2_sheet.png"));
        session.Model.Font.SourceKind = FontSourceKind.TrueType;
        session.Model.Font.RenderMode = GlyphRenderMode.Antialiased;

        session.Window.Hide();
        report.AppendLine();
        report.AppendLine(CultureInfo.InvariantCulture, $"Снимки настоящего окна 1024x680 при масштабе системы {VisualTreeHelper.GetDpi(content).DpiScaleX * 100:F0} %: window_tab1.png, window_tab2.png.");
        report.AppendLine();
        report.Append(details.Length == 0 ? "Обрезанных элементов нет.\n" : details.ToString());
        report.AppendLine();
        return ok;
    }

    private static void Save(BitmapSource bitmap, string path)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using FileStream stream = File.Create(path);
        encoder.Save(stream);
    }

    /// <summary>Диалог выбора кадра при 100–200 % (этап V2): разметка, отрисовка и поиск обрезанных элементов.</summary>
    private static async Task<bool> DialogScales(StringBuilder report, string output, Session session, StringBuilder details)
    {
        var vm = new VideoFramePickerViewModel(new ProbeVideoSource(), TimeSpan.Zero, session.Text);
        var window = new VideoFramePickerWindow(vm);
        await vm.Idle; // начальный кадр поддельного источника
        var content = (FrameworkElement)window.Content;
        window.Content = null;
        content.DataContext = vm;

        bool ok = true;
        report.AppendLine();
        report.AppendLine("Диалог выбора кадра видео (этап V2):");
        report.AppendLine();
        report.AppendLine("| Элемент | Масштаб | Пикселей | Обрезанных элементов | Файл |");
        report.AppendLine("|---|---:|---|---:|---|");
        foreach (double scale in Scales)
        {
            VisualTreeHelper.SetRootDpi(content, new DpiScale(scale, scale));
            content.Measure(new Size(1200, 900));
            Size desired = content.DesiredSize;
            content.Arrange(new Rect(desired));
            content.UpdateLayout();
            await Program.Idle(DispatcherPriority.ApplicationIdle);
            content.UpdateLayout();

            int width = (int)Math.Ceiling(desired.Width * scale);
            int height = (int)Math.Ceiling(desired.Height * scale);
            var bitmap = new RenderTargetBitmap(width, height, 96 * scale, 96 * scale, PixelFormats.Pbgra32);
            bitmap.Render(new Background(desired));
            bitmap.Render(content);
            string file = FormattableString.Invariant($"dialog_{scale * 100:F0}.png");
            Save(bitmap, Path.Combine(output, file));

            List<string> clipped = Clipped(content);
            ok &= clipped.Count == 0;
            report.AppendLine(CultureInfo.InvariantCulture, $"| диалог кадра | {scale * 100:F0} % | {width}x{height} | {clipped.Count} | {file} |");
            foreach (string item in clipped)
            {
                details.AppendLine(CultureInfo.InvariantCulture, $"- диалог кадра, {scale * 100:F0} %: {item}");
            }
        }

        vm.Shutdown();
        return ok;
    }

    /// <summary>Поддельный источник кадров для диалога: градиент 320×240, номер кадра — в синем канале.</summary>
    private sealed class ProbeVideoSource : IVideoFrameSource
    {
        public VideoInfo Info { get; } = new("avc1", 320, 240, 0, TimeSpan.FromSeconds(30), 30.0);

        public VideoFrame ReadFrameAt(TimeSpan position, CancellationToken cancellationToken = default)
        {
            int k = (int)(position.TotalSeconds * 30);
            return new VideoFrame(Frame(k), position, TimeSpan.FromMilliseconds(33));
        }

        public VideoFrame ReadKeyFrameNear(TimeSpan position, CancellationToken cancellationToken = default) =>
            ReadFrameAt(position, cancellationToken);

        public VideoFrame? ReadNextFrame(CancellationToken cancellationToken = default) =>
            ReadFrameAt(TimeSpan.Zero, cancellationToken);

        public void Dispose()
        {
        }

        private static RgbaImage Frame(int k)
        {
            var image = new RgbaImage(320, 240);
            for (int y = 0; y < image.Height; y++)
            {
                for (int x = 0; x < image.Width; x++)
                {
                    image.SetPixel(x, y, (byte)(x * 255 / image.Width), (byte)(y * 255 / image.Height), (byte)(k * 8 % 256), 255);
                }
            }

            return image;
        }
    }

    /// <summary>Клиентская область настоящего окна размером 1024×680 при текущем масштабе системы.</summary>
    private static async Task<Size> MinimumClientSize()
    {
        var probe = new Border();
        var window = new Window
        {
            Width = 1024,
            Height = 680,
            Content = probe,
            ShowActivated = false,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
        };
        window.Show();
        await Program.Idle(DispatcherPriority.ApplicationIdle);
        var size = new Size(probe.ActualWidth, probe.ActualHeight);
        window.Close();
        return size;
    }

    /// <summary>Видимые элементы управления и подписи, которым досталось меньше места, чем требуется.</summary>
    private static List<string> Clipped(DependencyObject root)
    {
        var found = new List<string>();
        Walk(root, found);
        return found;
    }

    private static void Walk(DependencyObject node, List<string> found)
    {
        if (node is UIElement { Visibility: not Visibility.Visible })
        {
            return;
        }

        if (node is FrameworkElement element && element is Control or TextBlock
            && element.TemplatedParent is null
            && LayoutInformation.GetLayoutClip(element) is not null
            && (element.DesiredSize.Width > element.RenderSize.Width + 0.5 || element.DesiredSize.Height > element.RenderSize.Height + 0.5)
            && !InsideScrolledContent(element))
        {
            found.Add(FormattableString.Invariant(
                $"{element.GetType().Name} «{Describe(element)}»: нужно {element.DesiredSize.Width:F1}x{element.DesiredSize.Height:F1}, выделено {element.RenderSize.Width:F1}x{element.RenderSize.Height:F1}"));
        }

        int count = VisualTreeHelper.GetChildrenCount(node);
        for (int i = 0; i < count; i++)
        {
            Walk(VisualTreeHelper.GetChild(node, i), found);
        }
    }

    /// <summary>Содержимое прокручиваемой области может быть больше окна: до него можно докрутить.</summary>
    private static bool InsideScrolledContent(DependencyObject element)
    {
        for (DependencyObject? parent = VisualTreeHelper.GetParent(element); parent is not null; parent = VisualTreeHelper.GetParent(parent))
        {
            if (parent is ScrollContentPresenter presenter && presenter.TemplatedParent is ScrollViewer viewer
                && (viewer.HorizontalScrollBarVisibility != ScrollBarVisibility.Disabled))
            {
                return true;
            }
        }

        return false;
    }

    private static string Describe(FrameworkElement element) => element switch
    {
        TextBlock text => text.Text,
        ContentControl { Content: string text } => text,
        TextBox box => box.Text,
        _ => element.Name,
    };

    /// <summary>Белый фон окна под содержимым, как у настоящего окна.</summary>
    private sealed class Background : DrawingVisual
    {
        public Background(Size size)
        {
            using DrawingContext context = RenderOpen();
            context.DrawRectangle(SystemColors.WindowBrush, null, new Rect(size));
        }
    }
}
