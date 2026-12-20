using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Image2Gdram.Core.Imaging;
using Image2Gdram.Core.Video;
using image2gdram_converter.Services;

namespace image2gdram_converter.ViewModels;

/// <summary>
/// Диалог выбора кадра видео (N-84, N-85): ползунок по длительности, поле времени, кнопки шага
/// и превью. Во время перетаскивания ползунка показываются ключевые кадры, после отпускания
/// и по кнопкам — точный кадр. Декодирование идёт в рабочем потоке с отменой предыдущего запроса;
/// в силе только последний запрос (<see cref="LatestRequestGate"/>). Через общий RecalcScheduler
/// не идёт: у него общий шлюз с конвейером вкладки.
/// </summary>
public sealed partial class VideoFramePickerViewModel : ObservableValidator
{
    private static readonly Regex PositionPattern = new(
        @"^(\d+):(\d{1,2})\.(\d{1,3})$",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private readonly IVideoFrameSource _source;
    private readonly ILocalizationService _loc;
    private readonly VideoFrameCache _cache = new();
    private readonly LatestRequestGate _gate = new();
    private CancellationTokenSource? _pendingCancel;
    private Task _lastRequest = Task.CompletedTask;
    private VideoFrame? _current;
    private TimeSpan _currentPosition = TimeSpan.MinValue;
    private bool _scrubbing;
    private bool _suppress;
    private TimeSpan _position;
    private string _positionText;
    private RgbaImage? _preview;
    private bool _isBusy;
    private string _errorText = string.Empty;

    public VideoFramePickerViewModel(IVideoFrameSource source, TimeSpan start, ILocalizationService loc)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(loc);
        _source = source;
        _loc = loc;
        Duration = source.Info.Duration;
        _position = Clamp(start);
        _positionText = VideoTime.Format(_position);
        _ = Track(RequestExactAsync(_position));
    }

    /// <summary>Запрос закрытия окна; результат — в <see cref="Accepted"/> и <see cref="TakenFrame"/>.</summary>
    public event EventHandler? CloseRequested;

    public TimeSpan Duration { get; }

    /// <summary>Длительность в миллисекундах — максимум ползунка.</summary>
    public double DurationMs => Duration.TotalMilliseconds;

    public TimeSpan Position => _position;

    /// <summary>Позиция для ползунка (миллисекунды). Драг — ключевые кадры, иначе точный кадр.</summary>
    public double PositionMs
    {
        get => _position.TotalMilliseconds;
        set
        {
            if (!_suppress)
            {
                OnSliderValue(value);
            }
        }
    }

    [CustomValidation(typeof(VideoFramePickerViewModel), nameof(ValidatePositionText))]
    public string PositionText
    {
        get => _positionText;
        set
        {
            if (!SetProperty(ref _positionText, value, true) || _suppress)
            {
                return;
            }

            if (TryParsePosition(value, out TimeSpan parsed))
            {
                ApplyPosition(parsed);
                _ = Track(RequestExactAsync(_position));
            }
            else
            {
                TakeCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public string PositionLabel => _loc.Format(
        "Video.PositionLabel",
        VideoTime.Format(_position),
        VideoTime.Format(Duration));

    public RgbaImage? Preview
    {
        get => _preview;
        private set => SetProperty(ref _preview, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                TakeCommand.NotifyCanExecuteChanged();
            }
        }
    }

    public string ErrorText
    {
        get => _errorText;
        private set => SetProperty(ref _errorText, value);
    }

    public bool Accepted { get; private set; }

    public VideoFrame? TakenFrame { get; private set; }

    /// <summary>Последний запущенный запрос — шов для тестов (свойства-триггеры работают без await).</summary>
    public Task Idle => _lastRequest;

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task PreviousFrameAsync() => await StepAsync(-1);

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task NextFrameAsync() => await StepAsync(1);

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task Back1sAsync() => await JumpAsync(TimeSpan.FromSeconds(-1));

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task Forward1sAsync() => await JumpAsync(TimeSpan.FromSeconds(1));

    [RelayCommand(CanExecute = nameof(CanTake))]
    private void Take()
    {
        if (!CanTake())
        {
            return;
        }

        TakenFrame = _current;
        Accepted = true;
        Shutdown();
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    private bool CanTake() =>
        !_scrubbing && !IsBusy && _current is not null && _currentPosition == _position && !HasErrors;

    [RelayCommand]
    private void Cancel()
    {
        Accepted = false;
        TakenFrame = null;
        Shutdown();
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void BeginScrub() => _scrubbing = true;

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task EndScrubAsync()
    {
        _scrubbing = false;
        await Track(RequestExactAsync(_position));
    }

    /// <summary>Перетаскивание ползунка: позиция меняется, показывается ключевой кадр (N-85).</summary>
    public Task ScrubToAsync(double milliseconds)
    {
        OnSliderValue(milliseconds);
        return _lastRequest;
    }

    /// <summary>Отменяет текущий запрос; вызывается при любом закрытии окна.</summary>
    public void Shutdown()
    {
        _gate.Invalidate();
        _pendingCancel?.Cancel();
        IsBusy = false;
    }

    public static ValidationResult? ValidatePositionText(string? text, ValidationContext context)
    {
        var vm = (VideoFramePickerViewModel)context.ObjectInstance!;
        return vm.TryParsePosition(text, out _)
            ? null
            : new ValidationResult(vm._loc.Get("Video.PositionInvalid"));
    }

    private void OnSliderValue(double milliseconds)
    {
        ApplyPosition(TimeSpan.FromMilliseconds(milliseconds));
        _ = Track(_scrubbing ? RequestKeyFrameAsync(_position) : RequestExactAsync(_position));
    }

    private void ApplyPosition(TimeSpan value)
    {
        _position = Clamp(value);
        SyncPositionText();
        OnPropertyChanged(nameof(Position));
        OnPropertyChanged(nameof(PositionMs));
        OnPropertyChanged(nameof(PositionLabel));
        TakeCommand.NotifyCanExecuteChanged();
    }

    private void SyncPositionText()
    {
        string text = VideoTime.Format(_position);
        if (_positionText == text)
        {
            return;
        }

        _suppress = true;
        PositionText = text;
        _suppress = false;
    }

    private async Task StepAsync(int direction)
    {
        TimeSpan step = FrameStep();
        ApplyPosition(_position + TimeSpan.FromTicks(direction * step.Ticks));
        await Track(RequestExactAsync(_position));
    }

    private async Task JumpAsync(TimeSpan delta)
    {
        ApplyPosition(_position + delta);
        await Track(RequestExactAsync(_position));
    }

    private TimeSpan FrameStep()
    {
        if (_current is { } frame && frame.Duration > TimeSpan.Zero)
        {
            return frame.Duration;
        }

        double? rate = _source.Info.FrameRate;
        return rate is > 0
            ? TimeSpan.FromSeconds(1.0 / rate.Value)
            : TimeSpan.FromMilliseconds(1000.0 / 30);
    }

    private TimeSpan Clamp(TimeSpan value)
    {
        if (value < TimeSpan.Zero)
        {
            return TimeSpan.Zero;
        }

        return value > Duration ? Duration : value;
    }

    private bool TryParsePosition(string? text, out TimeSpan position)
    {
        position = TimeSpan.Zero;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        Match match = PositionPattern.Match(text.Trim());
        if (!match.Success
            || !long.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out long minutes)
            || !int.TryParse(match.Groups[2].Value, NumberStyles.None, CultureInfo.InvariantCulture, out int seconds)
            || seconds > 59)
        {
            return false;
        }

        // Доли после точки — дробная часть секунды: «5» — это 500 мс, «05» — 50 мс.
        int millis = int.Parse(match.Groups[3].Value.PadRight(3, '0'), CultureInfo.InvariantCulture);
        long ticks = ((minutes * 60) + seconds) * 10_000_000L + (long)millis * 10_000L;
        position = TimeSpan.FromTicks(ticks);
        return position <= Duration;
    }

    private Task RequestExactAsync(TimeSpan target)
    {
        if (_current is not null && _currentPosition == target)
        {
            Preview = _cache.TryGetPreview(target.Ticks, out RgbaImage? cached) && cached is not null
                ? cached
                : _cache.PutPreview(target.Ticks, _current);
            ErrorText = string.Empty;
            return Task.CompletedTask;
        }

        return DecodeAsync(target, exact: true);
    }

    private Task RequestKeyFrameAsync(TimeSpan target)
    {
        if (_cache.TryGetPreview(target.Ticks, out RgbaImage? cached) && cached is not null)
        {
            Preview = cached;
            ErrorText = string.Empty;
            return Task.CompletedTask;
        }

        return DecodeAsync(target, exact: false);
    }

    private async Task DecodeAsync(TimeSpan target, bool exact)
    {
        _pendingCancel?.Cancel();
        _pendingCancel?.Dispose();
        var cts = new CancellationTokenSource();
        _pendingCancel = cts;
        long id = _gate.BeginRequest();
        IsBusy = true;
        try
        {
            VideoFrame frame = await Task.Run(
                () => exact ? _source.ReadFrameAt(target, cts.Token) : _source.ReadKeyFrameNear(target, cts.Token),
                cts.Token).ConfigureAwait(true);
            if (!_gate.IsLatest(id))
            {
                return; // результат устаревшего запроса отбрасывается
            }

            if (exact)
            {
                _current = frame;
                _currentPosition = target;
                _cache.PutFull(frame);
            }

            Preview = _cache.PutPreview(target.Ticks, frame);
            ErrorText = string.Empty;
        }
        catch (OperationCanceledException)
        {
            // Отменён более новым запросом или закрытием окна.
        }
        catch (VideoLoadException ex)
        {
            if (_gate.IsLatest(id))
            {
                ErrorText = UserText.VideoLoad(_loc, ex);
            }
        }
        catch (Exception ex)
        {
            if (_gate.IsLatest(id))
            {
                ErrorText = _loc.Format("Error.Unexpected", ex.Message);
            }
        }
        finally
        {
            if (_gate.IsLatest(id))
            {
                IsBusy = false;
            }
        }
    }

    private Task Track(Task task)
    {
        _lastRequest = task;
        return task;
    }
}
