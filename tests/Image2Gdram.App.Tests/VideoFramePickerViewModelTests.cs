using Image2Gdram.Core.Imaging;
using Image2Gdram.Core.Video;
using image2gdram_converter.ViewModels;

namespace Image2Gdram.App.Tests;

/// <summary>
/// <see cref="VideoFramePickerViewModel"/> на поддельном источнике (этап V2, N-84, N-85):
/// в силе только последний запрос, отмена, переход по ключевым кадрам и точный кадр,
/// кэш превью, валидация поля времени. Media Foundation не используется.
/// </summary>
public class VideoFramePickerViewModelTests
{
    private const long FrameTicks = 10_000_000L / 30;

    private static VideoFramePickerViewModel CreateVm(FakeSource source, TimeSpan? start = null) =>
        new(source, start ?? TimeSpan.Zero, new MapText(TestFiles.LoadUiStrings()));

    [Fact]
    public async Task Initial_load_requests_the_exact_frame_at_start()
    {
        var source = new FakeSource();
        var vm = CreateVm(source, TimeSpan.FromMilliseconds(500));

        await vm.Idle;

        Assert.Equal(new[] { $"exact:{5_000_000}" }, source.Calls);
        Assert.False(vm.IsBusy);
        Assert.NotNull(vm.Preview);
        Assert.Equal(
            $"{VideoTime.Format(TimeSpan.FromMilliseconds(500))} / {VideoTime.Format(source.Info.Duration)}",
            vm.PositionLabel);
        Assert.Equal(TimeSpan.FromMilliseconds(500), vm.Position);
    }

    [Fact]
    public async Task Take_returns_the_current_exact_frame_and_requests_close()
    {
        var source = new FakeSource();
        var vm = CreateVm(source);
        await vm.Idle;
        int closes = 0;
        vm.CloseRequested += (_, _) => closes++;

        Assert.True(vm.TakeCommand.CanExecute(null));
        vm.TakeCommand.Execute(null);

        Assert.True(vm.Accepted);
        Assert.NotNull(vm.TakenFrame);
        Assert.Equal(TimeSpan.Zero, vm.TakenFrame.Timestamp);
        Assert.Equal(1, closes);
    }

    [Fact]
    public async Task Cancel_takes_nothing_and_requests_close()
    {
        var source = new FakeSource();
        var vm = CreateVm(source);
        await vm.Idle;
        int closes = 0;
        vm.CloseRequested += (_, _) => closes++;

        vm.CancelCommand.Execute(null);

        Assert.False(vm.Accepted);
        Assert.Null(vm.TakenFrame);
        Assert.Equal(1, closes);
    }

    [Fact]
    public async Task Take_is_disabled_while_the_initial_decode_is_running()
    {
        var source = new FakeSource();
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        source.Gate = _ => gate.Task;
        var vm = CreateVm(source);

        Assert.True(vm.IsBusy);
        Assert.False(vm.TakeCommand.CanExecute(null));

        gate.SetResult();
        await vm.Idle;

        Assert.False(vm.IsBusy);
        Assert.True(vm.TakeCommand.CanExecute(null));
    }

    [Fact]
    public async Task Frame_buttons_step_by_the_frame_duration()
    {
        var source = new FakeSource();
        var vm = CreateVm(source);
        await vm.Idle;

        await vm.NextFrameCommand.ExecuteAsync(null);
        Assert.Equal(TimeSpan.FromTicks(FrameTicks), vm.Position);
        Assert.Equal($"exact:{FrameTicks}", source.Calls[^1]);

        await vm.NextFrameCommand.ExecuteAsync(null);
        Assert.Equal(TimeSpan.FromTicks(2 * FrameTicks), vm.Position);

        await vm.PreviousFrameCommand.ExecuteAsync(null);
        Assert.Equal(TimeSpan.FromTicks(FrameTicks), vm.Position);
        Assert.Equal($"exact:{FrameTicks}", source.Calls[^1]);
    }

    [Fact]
    public async Task Second_buttons_jump_by_one_second_and_clamp_to_the_duration()
    {
        var source = new FakeSource();
        var vm = CreateVm(source);
        await vm.Idle;

        await vm.Forward1sCommand.ExecuteAsync(null);
        Assert.Equal(TimeSpan.FromSeconds(1), vm.Position);

        await vm.Forward1sCommand.ExecuteAsync(null);
        await vm.Forward1sCommand.ExecuteAsync(null);
        Assert.Equal(source.Info.Duration, vm.Position); // кламп к длительности

        await vm.Back1sCommand.ExecuteAsync(null);
        Assert.Equal(source.Info.Duration - TimeSpan.FromSeconds(1), vm.Position);

        await vm.Back1sCommand.ExecuteAsync(null);
        await vm.Back1sCommand.ExecuteAsync(null);
        await vm.Back1sCommand.ExecuteAsync(null);
        Assert.Equal(TimeSpan.Zero, vm.Position); // кламп к началу
    }

    [Fact]
    public async Task Valid_position_text_moves_the_position_and_requests_the_exact_frame()
    {
        var source = new FakeSource();
        var vm = CreateVm(source);
        await vm.Idle;

        vm.PositionText = "00:01.500";
        await vm.Idle;

        Assert.Equal(TimeSpan.FromMilliseconds(1500), vm.Position);
        Assert.Equal($"exact:{15_000_000}", source.Calls[^1]);
        Assert.False(vm.HasErrors);
        Assert.Equal("00:01.500", vm.PositionText);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("00:60.000")]
    [InlineData("00:04.000")] // больше длительности ролика (3 с)
    [InlineData("1:02")]
    [InlineData("")]
    [InlineData("00:01,500")]
    public async Task Invalid_position_text_blocks_take_and_a_valid_value_unblocks_it(string text)
    {
        var source = new FakeSource();
        var vm = CreateVm(source);
        await vm.Idle;

        vm.PositionText = text;

        Assert.True(vm.HasErrors);
        Assert.False(vm.TakeCommand.CanExecute(null));

        vm.PositionText = "00:00.000";
        await vm.Idle;

        Assert.False(vm.HasErrors);
        Assert.True(vm.TakeCommand.CanExecute(null));
    }

    [Fact]
    public async Task Fraction_digits_are_read_as_fractional_seconds()
    {
        var source = new FakeSource();
        var vm = CreateVm(source);
        await vm.Idle;

        vm.PositionText = "00:01.5";
        await vm.Idle;
        Assert.Equal(TimeSpan.FromMilliseconds(1500), vm.Position);

        vm.PositionText = "00:01.05";
        await vm.Idle;
        Assert.Equal(TimeSpan.FromMilliseconds(1050), vm.Position);
    }

    [Fact]
    public async Task Scrub_shows_keyframes_and_release_requests_the_exact_frame()
    {
        var source = new FakeSource();
        var vm = CreateVm(source);
        await vm.Idle;

        vm.BeginScrubCommand.Execute(null);
        await vm.ScrubToAsync(1500);

        Assert.Equal($"key:{15_000_000}", source.Calls[^1]);
        Assert.False(vm.TakeCommand.CanExecute(null)); // во время драга кадр не берётся

        await vm.EndScrubCommand.ExecuteAsync(null);

        Assert.Equal($"exact:{15_000_000}", source.Calls[^1]);
        Assert.True(vm.TakeCommand.CanExecute(null));
        vm.TakeCommand.Execute(null);
        Assert.Equal(TimeSpan.FromTicks(45 * FrameTicks), vm.TakenFrame!.Timestamp); // кадр с меткой ≤ 1.5 с
    }

    [Fact]
    public async Task Scrub_to_the_same_position_uses_the_preview_cache_without_decoding()
    {
        var source = new FakeSource();
        var vm = CreateVm(source);
        await vm.Idle;
        vm.BeginScrubCommand.Execute(null);

        await vm.ScrubToAsync(1500);
        await vm.ScrubToAsync(1500);
        await vm.ScrubToAsync(1500);

        Assert.Equal(1, source.KeyCalls);
    }

    [Fact]
    public async Task Slider_moves_without_drag_request_the_exact_frame()
    {
        var source = new FakeSource();
        var vm = CreateVm(source);
        await vm.Idle;

        vm.PositionMs = 1000;
        await vm.Idle;

        Assert.Equal($"exact:{10_000_000}", source.Calls[^1]);
        Assert.Equal(TimeSpan.FromSeconds(1), vm.Position);
    }

    [Fact]
    public async Task Only_the_latest_request_is_applied()
    {
        var source = new FakeSource { IgnoreCancellation = true };
        var vm = CreateVm(source);
        await vm.Idle;

        var gate2 = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var gate3 = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        source.Gate = read => read switch
        {
            2 => gate2.Task,
            3 => gate3.Task,
            _ => Task.CompletedTask,
        };

        Task second = vm.NextFrameCommand.ExecuteAsync(null); // запрос 2: exact:FrameTicks
        Assert.True(SpinWait.SpinUntil(() => source.ReadsStarted >= 2, TimeSpan.FromSeconds(10)));
        Task third = vm.NextFrameCommand.ExecuteAsync(null);  // запрос 3: exact:2*FrameTicks
        Assert.True(SpinWait.SpinUntil(() => source.ReadsStarted >= 3, TimeSpan.FromSeconds(10)));

        gate3.SetResult();
        await third;                                          // новый применяется первым

        Assert.Equal(TimeSpan.FromTicks(2 * FrameTicks), vm.Position);
        RgbaImage? preview = vm.Preview;
        Assert.NotNull(preview);
        preview!.GetPixel(0, 0, out byte r, out _, out _, out _);
        Assert.Equal(2, r);                                   // превью кадра 2

        gate2.SetResult();
        await second;                                         // устаревший завершается позже

        Assert.Same(preview, vm.Preview);                     // его результат отброшен шлюзом
        Assert.Equal(TimeSpan.FromTicks(2 * FrameTicks), vm.Position);
        Assert.True(vm.TakeCommand.CanExecute(null));
    }

    [Fact]
    public async Task Decode_error_is_shown_and_blocks_take()
    {
        var source = new FakeSource
        {
            Error = new VideoLoadException(VideoLoadError.Corrupted, "broken", "clip.mp4"),
        };
        var vm = CreateVm(source);
        await vm.Idle;

        Assert.Equal(TestFiles.LoadUiStrings()["Error.Video.Corrupted"], vm.ErrorText);
        Assert.False(vm.TakeCommand.CanExecute(null));
    }

    [Fact]
    public async Task Shutdown_cancels_the_pending_request()
    {
        var source = new FakeSource();
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        source.Gate = _ => gate.Task;
        var vm = CreateVm(source);
        Assert.True(vm.IsBusy);

        vm.Shutdown();
        gate.SetResult();
        await vm.Idle;

        Assert.False(vm.IsBusy);
        Assert.Null(vm.Preview); // результат отменённого запроса не применён
    }

    /// <summary>
    /// Поддельный источник: кадры 0..89 с метками k/30 с, изображение — заливка, где R = номер кадра.
    /// Журнал вызовов — в <see cref="Calls"/>; <see cref="Gate"/> позволяет держать отдельные
    /// чтения, <see cref="IgnoreCancellation"/> — проверять шлюз «последнего запроса» без отмены.
    /// </summary>
    private sealed class FakeSource : IVideoFrameSource
    {
        private readonly VideoFrame[] _frames;
        private int _reads;

        public FakeSource(int frameCount = 90)
        {
            _frames = new VideoFrame[frameCount];
            for (int k = 0; k < frameCount; k++)
            {
                _frames[k] = new VideoFrame(
                    new RgbaImage(4, 2, (byte)k, 20, 30, 255),
                    TimeSpan.FromTicks(k * FrameTicks),
                    TimeSpan.FromTicks(FrameTicks));
            }

            Info = new VideoInfo("avc1", 4, 2, 0, _frames[^1].Timestamp + _frames[^1].Duration, 30.0);
        }

        public VideoInfo Info { get; }

        public List<string> Calls { get; } = new();

        public int KeyCalls { get; private set; }

        public int ReadsStarted => Volatile.Read(ref _reads);

        public Func<int, Task>? Gate { get; set; }

        public bool IgnoreCancellation { get; set; }

        public VideoLoadException? Error { get; set; }

        public VideoFrame ReadFrameAt(TimeSpan position, CancellationToken cancellationToken = default)
        {
            Calls.Add($"exact:{position.Ticks}");
            return Read(position, cancellationToken);
        }

        public VideoFrame ReadKeyFrameNear(TimeSpan position, CancellationToken cancellationToken = default)
        {
            KeyCalls++;
            Calls.Add($"key:{position.Ticks}");
            return Read(position, cancellationToken);
        }

        public VideoFrame? ReadNextFrame(CancellationToken cancellationToken = default)
        {
            Calls.Add("next");
            return _frames[0];
        }

        public void Dispose()
        {
        }

        private VideoFrame Read(TimeSpan position, CancellationToken cancellationToken)
        {
            int read = Interlocked.Increment(ref _reads);
            if (Error is not null)
            {
                throw Error;
            }

            Gate?.Invoke(read)?.GetAwaiter().GetResult();
            if (!IgnoreCancellation)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            VideoFrame best = _frames[0];
            foreach (VideoFrame frame in _frames)
            {
                if (frame.Timestamp > position)
                {
                    break;
                }

                best = frame;
            }

            return best;
        }
    }
}
