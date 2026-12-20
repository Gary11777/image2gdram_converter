using System.Windows;
using System.Windows.Controls.Primitives;
using image2gdram_converter.ViewModels;

namespace image2gdram_converter.Views;

/// <summary>
/// Модальный выбор кадра видео (N-84, N-85). В code-behind только перетаскивание ползунка:
/// начало и конец драга — командами, во время драга показываются ключевые кадры.
/// </summary>
public partial class VideoFramePickerWindow : Window
{
    private readonly VideoFramePickerViewModel _vm;

    public VideoFramePickerWindow(VideoFramePickerViewModel vm)
    {
        ArgumentNullException.ThrowIfNull(vm);
        InitializeComponent();
        _vm = vm;
        DataContext = vm;
        vm.CloseRequested += OnCloseRequested;
        Loaded += OnLoaded;
        Closed += OnClosed;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (PositionSlider.Template.FindName("PART_Track", PositionSlider) is Track track && track.Thumb is not null)
        {
            track.Thumb.DragStarted += OnDragStarted;
            track.Thumb.DragCompleted += OnDragCompleted;
        }
    }

    private void OnDragStarted(object sender, DragStartedEventArgs e) => _vm.BeginScrubCommand.Execute(null);

    private void OnDragCompleted(object sender, DragCompletedEventArgs e) => _vm.EndScrubCommand.Execute(null);

    private void OnCloseRequested(object? sender, EventArgs e)
    {
        DialogResult = _vm.Accepted;
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _vm.Shutdown();
        _vm.CloseRequested -= OnCloseRequested;
    }
}
