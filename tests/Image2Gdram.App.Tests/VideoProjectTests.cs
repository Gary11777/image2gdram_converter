using System.Globalization;
using Image2Gdram.Core.Imaging;
using Image2Gdram.Core.Processing;
using Image2Gdram.Core.Projects;
using Image2Gdram.Core.Settings;
using Image2Gdram.Core.Video;
using image2gdram_converter;
using image2gdram_converter.Services;
using image2gdram_converter.ViewModels;

namespace Image2Gdram.App.Tests;

/// <summary>
/// Сохранение и восстановление позиции кадра видео в проекте .iiu (этап V3, решения N-87, N-90):
/// цикл «сохранить → загрузить», открытие на сохранённой позиции без диалога выбора кадра,
/// позиция за концом ролика, отсутствующий или не открывающийся файл, время кадра в заголовке
/// и попадание видео в «последние файлы». Media Foundation не используется — только поддельные
/// реализации интерфейсов ядра.
/// </summary>
public class VideoProjectTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "i2g-vproject-" + Guid.NewGuid().ToString("N"));

    public VideoProjectTests() => Directory.CreateDirectory(_directory);

    public void Dispose()
    {
        try
        {
            Directory.Delete(_directory, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    [Fact]
    public async Task Project_roundtrip_restores_the_saved_frame_position_without_the_picker_dialog()
    {
        string videoPath = WriteVideoFile("clip.mp4");
        string projectPath = Path.Combine(_directory, "work.iiu");
        var dialogs = new FakeDialogs
        {
            PickFrameAnswer = new VideoFrame(Frame(TimeSpan.FromSeconds(5)), TimeSpan.FromSeconds(5), TimeSpan.FromMilliseconds(33)),
        };
        MainViewModel first = Create(dialogs, new FakeVideoDecoder { Source = new FakeVideoSource(Frame, duration: TimeSpan.FromSeconds(10)) }, new FakeFiles { NextSaveProject = projectPath });
        await first.Image.OpenPath(videoPath);
        first.Image.Crop = new CropViewport(2, 1, 8);
        Assert.Equal("00:05.000", first.Image.VideoTimeText);

        first.SaveProjectCommand.Execute(null);

        byte[] savedBytes = File.ReadAllBytes(projectPath);
        string saved = File.ReadAllText(projectPath);
        Assert.Contains("\"sourcePositionTicks\": 50000000", saved, StringComparison.Ordinal);

        var secondDialogs = new FakeDialogs();
        var secondSource = new FakeVideoSource(Frame, duration: TimeSpan.FromSeconds(10));
        var secondVideo = new FakeVideoDecoder { Source = secondSource };
        MainViewModel second = Create(secondDialogs, secondVideo, new FakeFiles { NextOpenProject = projectPath });
        second.OpenProjectCommand.Execute(null);

        Assert.Equal(0, secondDialogs.PickFrameCalls);
        Assert.Equal(1, secondVideo.OpenCount);
        Assert.Equal(Path.GetFullPath(videoPath), secondVideo.LastPath);
        Assert.Equal(TimeSpan.FromSeconds(5), secondSource.LastPosition);
        Assert.True(second.Image.IsVideo);
        Assert.Equal("00:05.000", second.Image.VideoTimeText);
        Assert.Equal(TimeSpan.FromSeconds(5).Ticks, second.Image.VideoPositionTicks);
        Assert.Equal(new CropViewport(2, 1, 8), second.Image.Crop);
        Assert.True(second.Image.SourcePreview!.ContentEquals(Frame(TimeSpan.FromSeconds(5))));
        Assert.Contains("Источник: clip.mp4, 00:05.000", second.Image.CodeText, StringComparison.Ordinal);
        Assert.Equal(string.Empty, second.StatusText);

        // Повторное сохранение после открытия даёт побайтно тот же файл.
        second.SaveProjectCommand.Execute(null);
        Assert.Equal(savedBytes, File.ReadAllBytes(projectPath));
    }

    [Fact]
    public async Task Old_v3_project_without_the_position_field_opens_the_video_at_the_first_frame()
    {
        string videoPath = WriteVideoFile("clip.mp4");
        string projectPath = Path.Combine(_directory, "old.iiu");
        var dialogs = new FakeDialogs
        {
            PickFrameAnswer = new VideoFrame(Frame(TimeSpan.FromSeconds(5)), TimeSpan.FromSeconds(5), TimeSpan.FromMilliseconds(33)),
        };
        MainViewModel first = Create(dialogs, new FakeVideoDecoder { Source = new FakeVideoSource(Frame, duration: TimeSpan.FromSeconds(10)) }, new FakeFiles { NextSaveProject = projectPath });
        await first.Image.OpenPath(videoPath);
        first.SaveProjectCommand.Execute(null);

        // Убрать поле позиции — так выглядит файл, сохранённый программой до этапа V3.
        string saved = File.ReadAllText(projectPath);
        int index = saved.IndexOf("\"sourcePositionTicks\"", StringComparison.Ordinal);
        Assert.True(index >= 0);
        int lineStart = saved.LastIndexOf('\n', index) + 1;
        int lineEnd = saved.IndexOf('\n', index);
        File.WriteAllText(projectPath, saved.Remove(lineStart, lineEnd - lineStart + 1));

        var secondDialogs = new FakeDialogs();
        var secondSource = new FakeVideoSource(Frame, duration: TimeSpan.FromSeconds(10));
        MainViewModel second = Create(secondDialogs, new FakeVideoDecoder { Source = secondSource }, new FakeFiles { NextOpenProject = projectPath });
        second.OpenProjectCommand.Execute(null);

        Assert.Equal(0, secondDialogs.PickFrameCalls);
        Assert.Equal(TimeSpan.Zero, secondSource.LastPosition);
        Assert.True(second.Image.IsVideo);
        Assert.Equal("00:00.000", second.Image.VideoTimeText);
        Assert.Equal(0L, second.Image.VideoPositionTicks);
        Assert.Equal(string.Empty, second.StatusText);
    }

    [Fact]
    public async Task Project_with_a_position_beyond_the_end_loads_the_last_frame_with_a_warning()
    {
        string videoPath = WriteVideoFile("clip.mp4");
        string projectPath = Path.Combine(_directory, "beyond.iiu");
        MainViewModel first = Create(new FakeDialogs(), new FakeVideoDecoder { Source = new FakeVideoSource(Frame, duration: TimeSpan.FromSeconds(3)) }, new FakeFiles { NextSaveProject = projectPath });
        await first.Image.OpenPath(videoPath);
        first.SaveProjectCommand.Execute(null);

        // Позиция 10 с при длительности ролика 3 с: ролик укоротили после сохранения проекта.
        string saved = File.ReadAllText(projectPath);
        string beyond = saved.Replace("\"sourcePositionTicks\": 0", "\"sourcePositionTicks\": 100000000", StringComparison.Ordinal);
        Assert.NotEqual(saved, beyond);
        File.WriteAllText(projectPath, beyond);

        var secondDialogs = new FakeDialogs();
        var secondSource = new FakeVideoSource(Frame, duration: TimeSpan.FromSeconds(3));
        MainViewModel second = Create(secondDialogs, new FakeVideoDecoder { Source = secondSource }, new FakeFiles { NextOpenProject = projectPath });
        second.OpenProjectCommand.Execute(null);

        Assert.Equal(0, secondDialogs.PickFrameCalls);
        Assert.Equal(TimeSpan.FromSeconds(10), secondSource.LastPosition);
        Assert.True(second.Image.IsVideo);
        Assert.Equal("00:03.000", second.Image.VideoTimeText);
        Assert.True(second.Image.SourcePreview!.ContentEquals(Frame(TimeSpan.FromSeconds(3))));
        string expected = string.Format(
            CultureInfo.InvariantCulture,
            TestFiles.LoadUiStrings()["Diag.VideoPositionBeyondEnd"],
            "00:10.000",
            "00:03.000",
            "00:03.000");
        Assert.Equal(expected, second.StatusText);
    }

    [Fact]
    public async Task Project_with_a_missing_video_file_keeps_parameters_edits_and_position()
    {
        string videoPath = WriteVideoFile("clip.mp4");
        string projectPath = Path.Combine(_directory, "missing.iiu");
        var dialogs = new FakeDialogs
        {
            PickFrameAnswer = new VideoFrame(Frame(TimeSpan.FromSeconds(5)), TimeSpan.FromSeconds(5), TimeSpan.FromMilliseconds(33)),
        };
        MainViewModel first = Create(dialogs, new FakeVideoDecoder { Source = new FakeVideoSource(Frame, duration: TimeSpan.FromSeconds(10)) }, new FakeFiles { NextSaveProject = projectPath });
        await first.Image.OpenPath(videoPath);
        first.Image.Threshold = 99;
        first.Image.ApplyStroke(new[] { (1, 1) }, StrokePaint.Dot);
        Assert.True(first.Image.HasEdits);
        first.SaveProjectCommand.Execute(null);
        File.Delete(videoPath);

        var secondDialogs = new FakeDialogs();
        MainViewModel second = Create(secondDialogs, new FakeVideoDecoder(), new FakeFiles { NextOpenProject = projectPath });
        second.OpenProjectCommand.Execute(null);

        Assert.Equal(0, secondDialogs.PickFrameCalls);
        Assert.False(second.Image.IsVideo);
        Assert.False(second.Image.HasImage);
        Assert.Equal(99, second.Image.Threshold);
        Assert.True(second.Image.HasEdits);
        Assert.Equal(TimeSpan.FromSeconds(5).Ticks, second.Image.VideoPositionTicks);
        Assert.Equal(Path.GetFullPath(videoPath), second.Image.SourcePath);
        string expected = string.Format(
            CultureInfo.InvariantCulture,
            TestFiles.LoadUiStrings()["Diag.SourceMissing"],
            TestFiles.LoadUiStrings()["Role.Image"],
            Path.GetFullPath(videoPath));
        Assert.Equal(expected, second.StatusText);

        // Повторное сохранение не теряет ни путь к ролику, ни позицию, ни правки.
        second.SaveProjectCommand.Execute(null);
        ProjectLoadResult reloaded = ProjectSerializer.Load(projectPath);
        Assert.Equal(TimeSpan.FromSeconds(5).Ticks, reloaded.Project.Image.SourcePositionTicks);
        Assert.Equal(Path.GetFullPath(videoPath), reloaded.Project.Image.SourcePath);
        Assert.True(reloaded.Project.Image.Edits.HasEdits);
        Assert.Equal(99, reloaded.Project.Image.Parameters.Processing.Threshold);
    }

    [Fact]
    public async Task Project_with_a_video_that_fails_to_open_keeps_the_position_and_shows_the_error()
    {
        string videoPath = WriteVideoFile("clip.mp4");
        string projectPath = Path.Combine(_directory, "broken.iiu");
        var dialogs = new FakeDialogs
        {
            PickFrameAnswer = new VideoFrame(Frame(TimeSpan.FromSeconds(5)), TimeSpan.FromSeconds(5), TimeSpan.FromMilliseconds(33)),
        };
        MainViewModel first = Create(dialogs, new FakeVideoDecoder { Source = new FakeVideoSource(Frame, duration: TimeSpan.FromSeconds(10)) }, new FakeFiles { NextSaveProject = projectPath });
        await first.Image.OpenPath(videoPath);
        first.SaveProjectCommand.Execute(null);

        var secondDialogs = new FakeDialogs();
        var failing = new FakeVideoDecoder { Error = new VideoLoadException(VideoLoadError.CodecMissing, "no decoder", fourCC: "hvc1") };
        MainViewModel second = Create(secondDialogs, failing, new FakeFiles { NextOpenProject = projectPath });
        second.OpenProjectCommand.Execute(null);

        Assert.Equal(0, secondDialogs.PickFrameCalls);
        Assert.False(second.Image.IsVideo);
        Assert.Equal(TimeSpan.FromSeconds(5).Ticks, second.Image.VideoPositionTicks);
        Assert.Equal(Path.GetFullPath(videoPath), second.Image.SourcePath);
        Assert.Contains("hvc1", second.StatusText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Opened_video_lands_in_recent_files_and_reopens_from_there()
    {
        string videoPath = WriteVideoFile("clip.mp4");
        MainViewModel main = Create(new FakeDialogs(), new FakeVideoDecoder { Source = new FakeVideoSource(Frame) }, new FakeFiles());
        await main.Image.OpenPath(videoPath);

        Assert.Contains(Path.GetFullPath(videoPath), main.RecentFiles);

        var secondDialogs = new FakeDialogs();
        var secondVideo = new FakeVideoDecoder { Source = new FakeVideoSource(Frame) };
        MainViewModel second = Create(secondDialogs, secondVideo, new FakeFiles());
        await second.OpenRecentCommand.ExecuteAsync(Path.GetFullPath(videoPath));

        Assert.Equal(1, secondVideo.OpenCount);
        Assert.True(second.Image.IsVideo);
        Assert.Equal(1, secondDialogs.PickFrameCalls);
    }

    private static RgbaImage Frame(TimeSpan position) =>
        new(4, 2, (byte)(((int)position.TotalSeconds * 10) % 256), 20, 30, 255);

    private string WriteVideoFile(string name)
    {
        string path = Path.Combine(_directory, name);
        byte[] header =
        {
            0x00, 0x00, 0x00, 0x14, (byte)'f', (byte)'t', (byte)'y', (byte)'p',
            (byte)'i', (byte)'s', (byte)'o', (byte)'m', 0x00, 0x00, 0x00, 0x00,
            (byte)'i', (byte)'s', (byte)'o', (byte)'m',
        };
        File.WriteAllBytes(path, header);
        return path;
    }

    private MainViewModel Create(FakeDialogs dialogs, IVideoDecoder? videoDecoder, FakeFiles files)
    {
        var service = new SettingsService(_directory, _directory);
        SettingsLoadResult loaded = service.Load();
        return new MainViewModel(
            service,
            loaded,
            new MapText(TestFiles.LoadUiStrings()),
            dialogs,
            files,
            new FakeClipboard(),
            () => new ImmediateRecalcScheduler(),
            new ManualSettingsAutosave(),
            new MapDecoder(),
            new StubOutlines(),
            videoDecoder: videoDecoder);
    }
}
