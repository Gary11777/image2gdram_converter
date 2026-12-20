using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Image2Gdram.Core.Diagnostics;
using Image2Gdram.Core.Fonts;
using Image2Gdram.Core.Imaging;
using Image2Gdram.Core.Presets;
using Image2Gdram.Core.Projects;
using Image2Gdram.Core.Settings;
using Image2Gdram.Core.Video;
using image2gdram_converter.Services;

namespace image2gdram_converter.ViewModels;

/// <summary>Окно: проект, настройки и две вкладки. Команды меню относятся к открытой вкладке.</summary>
public sealed partial class MainViewModel : ObservableObject
{
    private readonly SettingsService _settingsService;
    private readonly AppSettings _settings;
    private readonly ILocalizationService _loc;
    private readonly IDialogService _dialogs;
    private readonly IFileDialogService _files;
    private readonly ISettingsAutosave _autosave;
    private readonly IImageDecoder _decoder;
    private readonly IVideoDecoder? _videoDecoder;
    private LastFolders _folders;
    private string? _projectPath;
    private bool _dirty;
    private bool _loading = true;
    private string _windowTitle = string.Empty;
    private string _statusText = string.Empty;
    private int _selectedTab;

    public MainViewModel(
        SettingsService settingsService,
        SettingsLoadResult loaded,
        ILocalizationService localization,
        IDialogService dialogs,
        IFileDialogService files,
        IClipboardService clipboard,
        Func<IRecalcScheduler> schedulers,
        ISettingsAutosave autosave,
        IImageDecoder decoder,
        IGlyphOutlineProvider outlines,
        string? startupNote = null,
        IVideoDecoder? videoDecoder = null)
    {
        ArgumentNullException.ThrowIfNull(settingsService);
        ArgumentNullException.ThrowIfNull(loaded);
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(clipboard);
        ArgumentNullException.ThrowIfNull(schedulers);
        ArgumentNullException.ThrowIfNull(autosave);
        ArgumentNullException.ThrowIfNull(decoder);
        ArgumentNullException.ThrowIfNull(outlines);
        _settingsService = settingsService;
        _settings = loaded.Settings;
        _loc = localization;
        _dialogs = dialogs;
        _files = files;
        _autosave = autosave;
        _decoder = decoder;
        _videoDecoder = videoDecoder;
        _folders = _settings.Folders;
        Image = new ImageConverterViewModel(
            localization,
            dialogs,
            files,
            clipboard,
            schedulers(),
            decoder,
            PresetCatalog.Shared,
            _settings.UserPresets,
            _settings.Image.Parameters,
            videoDecoder);
        Image.RememberNameSource(_settings.Image.SourcePath);
        Image.SetFolders(_folders.OpenImage, _folders.SaveOutput);
        Image.ParametersChanged = OnParametersChanged;
        Image.EditsChanged = OnEditsChanged;
        Image.FileUsed = Remember;
        Image.CommandsChanged += RefreshShell;
        Font = new FontGeneratorViewModel(
            localization,
            dialogs,
            files,
            clipboard,
            schedulers(),
            decoder,
            outlines,
            PresetCatalog.Shared,
            _settings.UserPresets,
            _settings.Font);
        Image.PresetsChanged = () => Font.RefreshPresets();
        Image.OtherSourceFiles = () => Font.SourceFiles;
        Font.OtherSourceFiles = () => Image.SourceFiles;
        Font.SetFolders(_folders.OpenFont, _folders.SaveOutput);
        Font.ParametersChanged = OnParametersChanged;
        Font.EditsChanged = OnEditsChanged;
        Font.FileUsed = Remember;
        Font.PresetsChanged = () => Image.RefreshPresets();
        Font.Activated = () => SelectedTab = 1;
        Font.CommandsChanged += RefreshShell;
        RefreshShell();
        RecentFiles = new ObservableCollection<string>(_settings.RecentFiles);
        string?[] notes =
        {
            loaded.Diagnostic is null ? null : UserText.Diagnostic(localization, loaded.Diagnostic),
            startupNote,
        };
        StatusText = string.Join(Environment.NewLine, notes.Where(note => !string.IsNullOrEmpty(note)));

        _loading = false;
        UpdateTitle();
    }

    public ImageConverterViewModel Image { get; }

    public FontGeneratorViewModel Font { get; }

    public ObservableCollection<string> RecentFiles { get; }

    public string WindowTitle
    {
        get => _windowTitle;
        private set => SetProperty(ref _windowTitle, value);
    }

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public int SelectedTab
    {
        get => _selectedTab;
        set
        {
            if (SetProperty(ref _selectedTab, value))
            {
                RefreshShell();
            }
        }
    }

    public bool CanUndoActive => SelectedTab == 1 ? Font.CanUndo : Image.CanUndo;

    public bool CanRedoActive => SelectedTab == 1 ? Font.CanRedo : Image.CanRedo;

    public bool CanCopyActive => SelectedTab == 1 ? Font.CanCopy : Image.CanCopy;

    public bool CanSaveActive => SelectedTab == 1 ? Font.CanSaveOutput : Image.CanSaveOutput;

    [RelayCommand(CanExecute = nameof(CanUndoActive))]
    private void UndoActive() => Run(Font.UndoCommand, Image.UndoCommand);

    [RelayCommand(CanExecute = nameof(CanRedoActive))]
    private void RedoActive() => Run(Font.RedoCommand, Image.RedoCommand);

    [RelayCommand(CanExecute = nameof(CanCopyActive))]
    private void CopyActive() => Run(Font.CopyCommand, Image.CopyCommand);

    [RelayCommand(CanExecute = nameof(CanSaveActive))]
    private void SaveActive() => Run(Font.SaveOutputCommand, Image.SaveOutputCommand);

    public bool TryClose()
    {
        if (!DiscardOrSave())
        {
            return false;
        }

        _autosave.Cancel();
        SaveSettings();
        return true;
    }

    [RelayCommand]
    private void NewProject()
    {
        if (!DiscardOrSave())
        {
            return;
        }

        _loading = true;
        Image.ResetSession();
        Font.ResetSession();
        _projectPath = null;
        _dirty = false;
        _loading = false;
        UpdateTitle();
        OnParametersChanged();
    }

    [RelayCommand]
    private void OpenProject()
    {
        if (!DiscardOrSave())
        {
            return;
        }

        string? path = _files.PickOpenProject(_folders.OpenProject);
        if (path is not null)
        {
            OpenProjectFile(path);
        }
    }

    [RelayCommand]
    private void SaveProject() => SaveProjectCore(askPath: false);

    [RelayCommand]
    private void SaveProjectAs() => SaveProjectCore(askPath: true);

    [RelayCommand]
    private async Task OpenRecent(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        if (!File.Exists(path))
        {
            _dialogs.Alert(_loc.Format("Error.RecentMissing", path));
            return;
        }

        if (path.EndsWith(".iiu", StringComparison.OrdinalIgnoreCase))
        {
            if (!DiscardOrSave())
            {
                return;
            }

            OpenProjectFile(path);
            return;
        }

        await Image.OpenPath(path).ConfigureAwait(true);
    }

    /// <summary>
    /// Окно должно закрыться через <c>Close</c>: при <c>Application.Shutdown</c> WPF игнорирует отмену в <c>Closing</c>,
    /// и «Отмена» в запросе сохранения не удержала бы программу.
    /// </summary>
    public event EventHandler? CloseRequested;

    [RelayCommand]
    private void Exit() => CloseRequested?.Invoke(this, EventArgs.Empty);

    private void OpenProjectFile(string path)
    {
        ProjectLoadResult loaded;
        try
        {
            loaded = ProjectSerializer.Load(path);
        }
        catch (ProjectException ex)
        {
            _dialogs.Alert(UserText.Project(_loc, ex));
            return;
        }

        _loading = true;
        Image.LoadState(loaded.Project.Image.Parameters, schedule: false);
        Image.ReplaceEdits(loaded.Project.Image.Edits);
        Font.Load(loaded.Project.Font);
        Image.DisposeVideoSource();
        long? savedPosition = loaded.Project.Image.SourcePositionTicks;
        string? imagePath = loaded.Project.Image.SourcePath;
        var extraNotes = new List<string>();
        if (!string.IsNullOrEmpty(imagePath) && File.Exists(imagePath))
        {
            if (VideoFileSniffer.IsVideoFile(imagePath))
            {
                OpenProjectVideo(imagePath, savedPosition, extraNotes);
            }
            else
            {
                try
                {
                    DecodedImage decoded = _decoder.Decode(imagePath);
                    Image.LoadDecoded(decoded, imagePath, resetFrame: false, userAction: false);
                }
                catch (ImageLoadException ex)
                {
                    Image.LoadUnavailableSource(imagePath, null);
                    StatusText = UserText.ImageLoad(_loc, ex);
                }
            }
        }
        else
        {
            Image.LoadUnavailableSource(imagePath, savedPosition);
        }

        _projectPath = Path.GetFullPath(path);
        _dirty = false;
        _loading = false;
        Remember(path, SessionFolder.OpenProject);
        UpdateTitle();
        string notes = string.Join(
            Environment.NewLine,
            loaded.Diagnostics.Select(item => UserText.Diagnostic(_loc, item)).Concat(extraNotes));
        if (notes.Length > 0)
        {
            StatusText = notes;
        }
    }

    /// <summary>
    /// Видеоисточник проекта (N-87): кадр читается на сохранённой позиции без диалога выбора кадра
    /// и без сброса прямоугольника. Позиция за концом ролика даёт последний кадр с предупреждением;
    /// при ошибке открытия путь и позиция остаются в состоянии вкладки для повторного сохранения.
    /// Чтение синхронное, как декодирование WIC в ветке изображений выше.
    /// </summary>
    private void OpenProjectVideo(string path, long? savedPositionTicks, List<string> extraNotes)
    {
        if (_videoDecoder is null)
        {
            Image.LoadUnavailableSource(path, savedPositionTicks);
            StatusText = _loc.Get("Error.Video.NotAvailable");
            return;
        }

        TimeSpan requested = savedPositionTicks is long ticks ? TimeSpan.FromTicks(ticks) : TimeSpan.Zero;
        IVideoFrameSource source;
        VideoFrame frame;
        try
        {
            source = _videoDecoder.Open(path);
            try
            {
                frame = source.ReadFrameAt(requested);
            }
            catch
            {
                source.Dispose();
                throw;
            }
        }
        catch (VideoLoadException ex)
        {
            Image.LoadUnavailableSource(path, savedPositionTicks);
            StatusText = UserText.VideoLoad(_loc, ex);
            return;
        }

        Image.AttachVideoFrame(source, frame, path);
        if (requested > source.Info.Duration)
        {
            extraNotes.Add(UserText.Diagnostic(_loc, new Diagnostic(
                DiagnosticCode.VideoPositionBeyondEnd,
                DiagnosticSeverity.Warning,
                new[]
                {
                    VideoTime.Format(requested),
                    VideoTime.Format(source.Info.Duration),
                    VideoTime.Format(frame.Timestamp),
                })));
        }
    }

    private bool SaveProjectCore(bool askPath)
    {
        string? path = _projectPath;
        if (askPath || string.IsNullOrWhiteSpace(path))
        {
            path = _files.PickSaveProject(_folders.SaveProject);
            if (path is null)
            {
                return false;
            }
        }

        try
        {
            var document = new ProjectDocument(
                new ImageProjectTab(Image.ToParameters(), Image.SourcePath, Image.Edits, Image.VideoPositionTicks),
                Font.ToProject());
            ProjectSerializer.Save(document, path);
            _projectPath = Path.GetFullPath(path);
            _dirty = false;
            Remember(path, SessionFolder.SaveProject);
            UpdateTitle();
            return true;
        }
        catch (ProjectException ex)
        {
            _dialogs.Alert(UserText.Project(_loc, ex));
            return false;
        }
    }

    private bool DiscardOrSave()
    {
        if (!NeedsPrompt())
        {
            return true;
        }

        SaveChoice choice = _dialogs.AskSave(_loc.Get("Dialog.Unsaved"));
        return choice switch
        {
            SaveChoice.Cancel => false,
            SaveChoice.Discard => true,
            _ => SaveProjectCore(askPath: false),
        };
    }

    private bool NeedsPrompt() =>
        _dirty && (_projectPath is not null || Image.HasEdits || Font.HasUnsavedWork());

    private void OnParametersChanged()
    {
        if (_loading)
        {
            return;
        }

        _dirty = true;
        _autosave.Schedule(SaveSettings);
    }

    private void OnEditsChanged()
    {
        if (!_loading)
        {
            _dirty = true;
        }
    }

    private void Remember(string path, SessionFolder folder)
    {
        if (folder != SessionFolder.SaveOutput)
        {
            _settings.RememberRecent(path);
            RecentFiles.Clear();
            foreach (string item in _settings.RecentFiles)
            {
                RecentFiles.Add(item);
            }
        }

        string? directory = folder == SessionFolder.SaveOutput ? path : Path.GetDirectoryName(path);
        _folders = folder switch
        {
            SessionFolder.OpenImage => _folders with { OpenImage = directory },
            SessionFolder.SaveOutput => _folders with { SaveOutput = directory },
            SessionFolder.OpenProject => _folders with { OpenProject = directory },
            SessionFolder.OpenFont => _folders with { OpenFont = directory },
            _ => _folders with { SaveProject = directory },
        };
        Image.SetFolders(_folders.OpenImage, _folders.SaveOutput);
        Font.SetFolders(_folders.OpenFont, _folders.SaveOutput);
        if (!_loading)
        {
            _autosave.Schedule(SaveSettings);
        }
    }

    private void SaveSettings()
    {
        _settings.Image = new ImageSettingsTab
        {
            Parameters = Image.ToParameters(),
            SourcePath = Image.SourcePath,
        };
        _settings.Font = Font.ToSettings();
        _settings.Folders = _folders;
        try
        {
            _settingsService.Save(_settings);
        }
        catch (SettingsException ex)
        {
            _dialogs.Alert(UserText.Settings(_loc, ex));
        }
    }

    private void RefreshShell()
    {
        OnPropertyChanged(nameof(CanUndoActive));
        OnPropertyChanged(nameof(CanRedoActive));
        OnPropertyChanged(nameof(CanCopyActive));
        OnPropertyChanged(nameof(CanSaveActive));
        UndoActiveCommand.NotifyCanExecuteChanged();
        RedoActiveCommand.NotifyCanExecuteChanged();
        CopyActiveCommand.NotifyCanExecuteChanged();
        SaveActiveCommand.NotifyCanExecuteChanged();
    }

    private void Run(IRelayCommand fontCommand, IRelayCommand imageCommand)
    {
        IRelayCommand command = SelectedTab == 1 ? fontCommand : imageCommand;
        if (command.CanExecute(null))
        {
            command.Execute(null);
        }
    }

    private void UpdateTitle()
    {
        string product = _loc.Get("Window.Title");
        WindowTitle = _projectPath is null
            ? product
            : _loc.Format("Window.TitleWithProject", product, Path.GetFileName(_projectPath));
    }
}
