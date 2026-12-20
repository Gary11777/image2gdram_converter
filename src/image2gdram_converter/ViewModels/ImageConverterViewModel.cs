using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Runtime.CompilerServices;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Image2Gdram.Core.Editing;
using Image2Gdram.Core.Imaging;
using Image2Gdram.Core.Output;
using Image2Gdram.Core.Packing;
using Image2Gdram.Core.Presets;
using Image2Gdram.Core.Processing;
using Image2Gdram.Core.Settings;
using Image2Gdram.Core.Text;
using Image2Gdram.Core.Video;
using image2gdram_converter.Services;

namespace image2gdram_converter.ViewModels;

/// <summary>Вкладка «Конвертер картинок»: параметры, сетка, правки и окно кода.</summary>
public sealed partial class ImageConverterViewModel : ObservableValidator, ICodeSurface
{
    private readonly ILocalizationService _loc;
    private readonly IDialogService _dialogs;
    private readonly IFileDialogService _files;
    private readonly IClipboardService _clipboard;
    private readonly IRecalcScheduler _scheduler;
    private readonly IImageDecoder _decoder;
    private readonly IVideoDecoder? _videoDecoder;
    private IVideoFrameSource? _videoSource;

    /// <summary>Метка времени текущего кадра видео; старт диалога выбора и подпись под именем файла.</summary>
    private TimeSpan? _videoFrameTimestamp;

    /// <summary>
    /// Позиция кадра видео, восстановленная из проекта, когда сам ролик не открылся (N-87):
    /// файл отсутствует или не декодируется. Сохраняется при повторной записи проекта.
    /// </summary>
    private long? _restoredVideoPositionTicks;
    private readonly PresetCatalog _catalog;
    private readonly UserPresetStore _users;
    private readonly PackerRegistry _packers = PackerRegistry.CreateDefault();
    private readonly OutputGeneratorRegistry _generators = OutputGeneratorRegistry.CreateDefault();
    private readonly ImagePipeline _pipeline = new();
    private readonly EditHistory _history = new();

    private DecodedImage? _image;
    private string? _sourcePath;
    private FramePixelOverrides _edits = new();
    private bool _suppress;
    private bool _nameCustomized;

    /// <summary>Имя сверено до появления пути исходника (N-72). Сбрасывается, когда путь известен или имя правят вручную.</summary>
    private bool _namePendingSource;

    /// <summary>Путь для автоимени, если картинка ещё не открыта (settings.json). На экран не выводится.</summary>
    private string? _nameSourcePath;
    private bool _busy;
    private bool _keepHighlight;
    private string? _openFolder;
    private string? _outputFolder;

    private BackgroundColor _background = BackgroundColor.White;
    private Rotation _rotation = Rotation.Rotate0;
    private bool _flipHorizontal;
    private bool _flipVertical;
    private int _width = 128;
    private int _height = 64;
    private string _widthText = "128";
    private string _heightText = "64";

    /// <summary><c>null</c> — вписать. Явное значение — прямоугольник, который задал пользователь или миграция.</summary>
    private CropViewport? _crop;

    private LegacyPlacement? _pending;
    private bool _stretchDropped;
    private string _scaleText = "1";
    private ResampleMode _resample = ResampleMode.AreaAverage;
    private BinarizeMode _binarize = BinarizeMode.Threshold;
    private const int MinThreshold = 0;
    private const int MaxThreshold = 255;
    private int _threshold = ProcessingOptions.DefaultThreshold;
    private string _thresholdText = "128";

    private PackDirection _direction = PackDirection.Vertical;
    private BitOrder _bitOrder = BitOrder.LsbFirst;
    private int _bits = 8;
    private PageTraversal _traversal = PageTraversal.ByPages;
    private bool _invert;
    private ColorScheme _scheme = ColorScheme.Oled;
    private PresetBinding _binding = PresetBinding.Custom;

    private OutputFormat _format = OutputFormat.CKeilC51;
    private string _arrayName = "image";
    private OutputEncoding _encoding = OutputEncoding.Cp1251;
    private int _bytesPerLine = 16;
    private string _bytesText = "16";
    private AsmNumberFormat _asmNumbers = AsmNumberFormat.Hex;
    private AsmFileExtension _asmExtension = AsmFileExtension.A51;
    private Stm32ElementType _stm32 = Stm32ElementType.Uint8T;
    private bool _includeDate = true;

    private int _selectedFrame = 1;
    private bool _exportAll;
    private bool _showGrid = true;
    private bool _fitWindow = true;
    private int _scale = 8;
    private ZoomChoice? _zoom;

    private byte[]? _frameBytes;
    private int _frameSize;
    private bool _packedExportAll;
    private int _packedFrameNumber = 1;
    private int _codeIndex;
    private string _codeText = string.Empty;
    private string _hoverText = string.Empty;
    private string _warningText = string.Empty;
    private int _highlightStart;
    private int _highlightLength;

    public ImageConverterViewModel(
        ILocalizationService localization,
        IDialogService dialogs,
        IFileDialogService files,
        IClipboardService clipboard,
        IRecalcScheduler scheduler,
        IImageDecoder decoder,
        PresetCatalog catalog,
        UserPresetStore userPresets,
        ImageTabParameters initial,
        IVideoDecoder? videoDecoder = null)
    {
        _loc = localization;
        _dialogs = dialogs;
        _files = files;
        _clipboard = clipboard;
        _scheduler = scheduler;
        _decoder = decoder;
        _videoDecoder = videoDecoder;
        _catalog = catalog;
        _users = userPresets;
        Backgrounds = OptionLists.Backgrounds(localization);
        Rotations = OptionLists.Rotations(localization);
        Resamples = OptionLists.Resamples(localization);
        BinarizeModes = OptionLists.BinarizeModes(localization);
        Directions = OptionLists.Directions(localization);
        BitOrders = OptionLists.BitOrders(localization);
        BitCounts = OptionLists.BitCounts(localization);
        Traversals = OptionLists.Traversals(localization);
        Schemes = OptionLists.Schemes(localization);
        Formats = OptionLists.Formats(localization);
        Encodings = OptionLists.Encodings(localization);
        AsmNumberFormats = OptionLists.AsmNumbers(localization);
        AsmExtensions = OptionLists.AsmExtensions(localization);
        Stm32Types = OptionLists.Stm32Types(localization);
        Zooms = OptionLists.Zooms(localization);
        _zoom = Zooms[0];
        Presets = new PresetSelectorViewModel(localization, catalog, userPresets, ChoosePreset);
        Presets.SelectionChanged += () =>
        {
            RenamePresetCommand.NotifyCanExecuteChanged();
            DeletePresetCommand.NotifyCanExecuteChanged();
        };
        LoadState(initial, schedule: true);
    }

    public PresetSelectorViewModel Presets { get; }

    public Action? ParametersChanged { get; set; }

    public Action? EditsChanged { get; set; }

    public Action<string, SessionFolder>? FileUsed { get; set; }

    public Action? CommandsChanged { get; set; }

    public Action? PresetsChanged { get; set; }

    public void RefreshPresets()
    {
        if (!_binding.IsCustom && _binding.Name is string name && FindPreset(name) is null)
        {
            _binding = PresetBinding.Custom;
        }

        Presets.Show(_binding);
        OnPropertyChanged(nameof(PresetCaption));
    }

    public ObservableCollection<CodeFileItem> CodeFiles { get; } = new();

    public ObservableCollection<int> Frames { get; } = new();

    public IReadOnlyList<Labeled<BackgroundColor>> Backgrounds { get; }

    public IReadOnlyList<Labeled<Rotation>> Rotations { get; }

    public IReadOnlyList<Labeled<ResampleMode>> Resamples { get; }

    public IReadOnlyList<Labeled<BinarizeMode>> BinarizeModes { get; }

    public IReadOnlyList<Labeled<PackDirection>> Directions { get; }

    public IReadOnlyList<Labeled<BitOrder>> BitOrders { get; }

    public IReadOnlyList<Labeled<int>> BitCounts { get; }

    public IReadOnlyList<Labeled<PageTraversal>> Traversals { get; }

    public IReadOnlyList<Labeled<ColorScheme>> Schemes { get; }

    public IReadOnlyList<Labeled<OutputFormat>> Formats { get; }

    public IReadOnlyList<Labeled<OutputEncoding>> Encodings { get; }

    public IReadOnlyList<Labeled<AsmNumberFormat>> AsmNumberFormats { get; }

    public IReadOnlyList<Labeled<AsmFileExtension>> AsmExtensions { get; }

    public IReadOnlyList<Labeled<Stm32ElementType>> Stm32Types { get; }

    public IReadOnlyList<ZoomChoice> Zooms { get; }

    public MonoBitmap? Preview { get; private set; }

    public RgbaImage? SourcePreview { get; private set; }

    public OutputDocument? Document { get; private set; }

    public string? SourcePath => _sourcePath;

    /// <summary>Исходные файлы вкладки: в них сохранять вывод нельзя (п. 6 ТЗ).</summary>
    public IReadOnlyList<string> SourceFiles => string.IsNullOrWhiteSpace(_sourcePath) ? Array.Empty<string>() : new[] { _sourcePath };

    /// <summary>Исходные файлы другой вкладки, которые тоже нельзя перезаписать.</summary>
    public Func<IReadOnlyList<string>>? OtherSourceFiles { get; set; }

    public FramePixelOverrides Edits => _edits;

    public bool HasEdits => _edits.HasEdits;

    public bool HasImage => _image is not null;

    public bool IsAnimated => _image?.IsAnimated == true;

    /// <summary>Источник вкладки — видео; видны кнопка «Кадр видео...» и время кадра (N-84).</summary>
    public bool IsVideo => _videoSource is not null;

    public string VideoTimeText => _videoFrameTimestamp is { } timestamp ? VideoTime.Format(timestamp) : string.Empty;

    /// <summary>
    /// Позиция кадра видео в квантах 100 нс для записи в проект (N-87): метка текущего кадра,
    /// а если ролик не открыт — позиция, восстановленная из файла проекта; null — источник не видео.
    /// </summary>
    public long? VideoPositionTicks => _videoFrameTimestamp?.Ticks ?? _restoredVideoPositionTicks;

    public string SourceName => string.IsNullOrWhiteSpace(_sourcePath) ? string.Empty : Path.GetFileName(_sourcePath);

    public string PresetCaption => Presets.Caption;

    public int TargetWidth => _width;

    public int TargetHeight => _height;

    public bool BitsEnabled => _direction == PackDirection.Horizontal;

    public bool TraversalEnabled => _direction == PackDirection.Vertical && EffectiveHeight() > 8;

    public bool AsmEnabled => _format is OutputFormat.A51Module or OutputFormat.A51Include;

    public bool Stm32Enabled => _format == OutputFormat.CStm32;

    public bool ShowCodeFiles => CodeFiles.Count > 0;

    public bool CanUndo => _history.CanUndo;

    public bool CanRedo => _history.CanRedo;

    public bool CanCopy => Document is not null && FirstError() is null;

    public bool CanSaveOutput => CanCopy;

    public string ResultSizeText
    {
        get
        {
            if (Preview is null || _frameBytes is null)
            {
                return string.Empty;
            }

            int frames = _packedExportAll && _image is not null ? _image.Frames.Count : 1;
            return _loc.Format("Status.Result", Preview.Width, Preview.Height, RussianPlural.Bytes(_frameSize * frames));
        }
    }

    public string CodeText
    {
        get => _codeText;
        private set => SetProperty(ref _codeText, value);
    }

    public string HoverText
    {
        get => _hoverText;
        private set => SetProperty(ref _hoverText, value);
    }

    public string WarningText
    {
        get => _warningText;
        private set => SetProperty(ref _warningText, value);
    }

    public int HighlightStart
    {
        get => _highlightStart;
        private set => SetProperty(ref _highlightStart, value);
    }

    public int HighlightLength
    {
        get => _highlightLength;
        private set => SetProperty(ref _highlightLength, value);
    }

    public int CodeIndex
    {
        get => _codeIndex;
        set
        {
            if (_codeIndex == value)
            {
                return;
            }

            _codeIndex = value;
            OnPropertyChanged();
            if ((uint)value < (uint)CodeFiles.Count)
            {
                CodeText = CodeFiles[value].Text;
            }

            if (!_keepHighlight)
            {
                HighlightStart = 0;
                HighlightLength = 0;
            }
        }
    }

    public void SetFolders(string? openImage, string? saveOutput)
    {
        _openFolder = openImage;
        _outputFolder = saveOutput;
    }

    public void LoadState(ImageTabParameters parameters, bool schedule)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        _suppress = true;
        ProcessingOptions processing = parameters.Processing;
        _background = processing.Background;
        _rotation = processing.Rotation;
        _flipHorizontal = processing.FlipHorizontal;
        _flipVertical = processing.FlipVertical;
        _width = processing.TargetWidth;
        _height = processing.TargetHeight;
        _widthText = IntText.Format(_width);
        _heightText = IntText.Format(_height);
        // Картинка может быть от предыдущего проекта: OpenProjectFile вызывает LoadState до LoadDecoded.
        _crop = processing.Crop;
        _pending = parameters.PendingLegacy;
        _stretchDropped = parameters.LegacyStretchDropped;
        _scaleText = ScaleFormat.Format(DisplayedCrop().Scale);
        _resample = processing.Resample;
        _binarize = processing.Binarize;
        _threshold = processing.Threshold;
        _thresholdText = IntText.Format(_threshold);

        PackingOptions packing = parameters.Packing;
        _direction = packing.Direction;
        _bitOrder = packing.BitOrder;
        _bits = packing.BitsPerByte is 6 or 8 ? packing.BitsPerByte : 8;
        _traversal = packing.PageTraversal;
        _invert = packing.Invert;
        _scheme = parameters.ColorScheme;
        _binding = parameters.Preset;

        OutputOptions output = parameters.Output;
        _format = output.Format;
        _arrayName = output.ArrayName;
        _encoding = output.Encoding;
        _bytesPerLine = output.BytesPerLine;
        _bytesText = IntText.Format(_bytesPerLine);
        _asmNumbers = output.AsmNumberFormat;
        _asmExtension = output.AsmFileExtension;
        _stm32 = output.Stm32ElementType;
        _includeDate = output.IncludeDate;
        _selectedFrame = Math.Max(1, parameters.SelectedFrame);
        _exportAll = parameters.ExportAllFrames;
        _nameCustomized = !IsAutomaticName(_arrayName);
        _namePendingSource = true;
        _suppress = false;

        Presets.Show(_binding);
        OnPropertyChanged(string.Empty);
        ValidateAllProperties();
        NotifyDerived();
        RefreshCommands();
        if (schedule)
        {
            Schedule();
        }
    }

    public void LoadDecoded(DecodedImage image, string path, bool resetFrame, bool userAction)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        _image = image;
        _sourcePath = path;
        _nameSourcePath = path;
        _restoredVideoPositionTicks = null;
        if (resetFrame || _selectedFrame < 1 || _selectedFrame > image.Frames.Count)
        {
            _selectedFrame = 1;
        }

        RebuildFrames();
        OnPropertyChanged(nameof(SelectedFrame));
        if (_pending is not null)
        {
            ApplyPending(_pending);
            _pending = null;
        }
        else if (userAction)
        {
            _crop = null;
        }

        UpdateAutomaticName();
        NotifyCrop();
        if (userAction)
        {
            ParametersChanged?.Invoke();
            CommandsChanged?.Invoke();
        }

        Schedule();
    }

    public void UnloadPixels()
    {
        DisposeVideoSource();
        _image = null;
        _pending = null;
        _crop = null;
        _restoredVideoPositionTicks = null;
        RebuildFrames();
        NotifyCrop();
        Schedule();
    }

    public void ResetSession()
    {
        DisposeVideoSource();
        _image = null;
        _sourcePath = null;
        _edits.Clear();
        _history.Clear();
        _selectedFrame = 1;
        _exportAll = false;
        _restoredVideoPositionTicks = null;
        RebuildFrames();
        NotifyUndo();
        OnPropertyChanged(nameof(SelectedFrame));
        OnPropertyChanged(nameof(ExportAllFrames));
        Schedule();
    }

    public void ReplaceEdits(FramePixelOverrides edits)
    {
        _edits = edits ?? new FramePixelOverrides();
        _history.Clear();
        NotifyUndo();
    }

    /// <summary>
    /// Состояние вкладки, когда исходник проекта не открылся (файл отсутствует, не декодируется
    /// или видео недоступно, N-87): пикселей нет, но путь исходника, прямоугольник фрагмента
    /// и позиция кадра видео остаются в состоянии, чтобы повторное сохранение проекта ничего
    /// не теряло. Прямоугольник и отложенное наследие не трогаются: их загружает LoadState.
    /// </summary>
    public void LoadUnavailableSource(string? path, long? videoPositionTicks)
    {
        if (videoPositionTicks is < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(videoPositionTicks), videoPositionTicks, "Video position must not be negative.");
        }

        DisposeVideoSource();
        _image = null;
        _sourcePath = path;
        _nameSourcePath = path;
        _restoredVideoPositionTicks = videoPositionTicks;
        RebuildFrames();
        NotifyCrop();
        OnPropertyChanged(nameof(SourcePath));
        OnPropertyChanged(nameof(SourceFiles));
        UpdateAutomaticName();
        Schedule();
    }

    /// <summary>
    /// Подключает открытый источник видео и кадр на сохранённой позиции проекта (N-87):
    /// без диалога выбора кадра и без сброса прямоугольника фрагмента — параметры уже
    /// загружены через <see cref="LoadState"/>. Источник остаётся у вкладки и ею освобождается.
    /// </summary>
    public void AttachVideoFrame(IVideoFrameSource source, VideoFrame frame, string path) =>
        SetVideoSource(source, frame, path, resetFrame: false, userAction: false);

    public ImageTabParameters ToParameters() => new()
    {
        Processing = ToProcessing(),
        Packing = ToPacking(),
        Output = ToOutput(),
        ColorScheme = _scheme,
        Preset = _binding,
        SelectedFrame = _selectedFrame,
        ExportAllFrames = _exportAll,
    };

    public void ApplyStroke(IReadOnlyList<(int X, int Y)> points, StrokePaint paint)
    {
        ArgumentNullException.ThrowIfNull(points);
        if (Preview is null || points.Count == 0 || FirstError() is not null)
        {
            return;
        }

        PixelOverrides frame = _edits.ForFrame(FrameIndex);
        PixelStrokeAction? action;
        if (paint == StrokePaint.Toggle)
        {
            (int x, int y) = points[0];
            if ((uint)x >= (uint)Preview.Width || (uint)y >= (uint)Preview.Height)
            {
                return;
            }

            bool current = frame.TryGet(x, y, out bool stored) ? stored : Preview[x, y];
            action = PixelStrokeAction.Apply(frame, new[] { (x, y) }, !current);
        }
        else
        {
            bool active = PixelPaint.Logical(_invert, paint);
            var inside = points.Where(point => (uint)point.X < (uint)Preview.Width && (uint)point.Y < (uint)Preview.Height);
            action = PixelStrokeAction.Apply(frame, inside, active);
        }

        if (action is null)
        {
            return;
        }

        _history.Push(action);
        NotifyUndo();
        EditsChanged?.Invoke();
        Schedule();
    }

    public void SetHover(int? x, int? y)
    {
        if (x is null || y is null || Preview is null || _frameBytes is null
            || (uint)x.Value >= (uint)Preview.Width || (uint)y.Value >= (uint)Preview.Height)
        {
            HoverText = string.Empty;
            HighlightLength = 0;
            return;
        }

        PackingOptions packing = ToPacking();
        BitLocation location = _packers.Get(packing).Locate(x.Value, y.Value, Preview.Width, Preview.Height, packing);
        int local = location.ByteIndex;
        if ((uint)local >= (uint)_frameBytes.Length)
        {
            return;
        }

        int full = _packedExportAll ? ((_packedFrameNumber - 1) * _frameSize) + local : local;
        HoverText = UserText.Hover(
            _loc,
            x.Value,
            y.Value,
            full,
            location.Bit,
            _frameBytes[local],
            _packedExportAll,
            _packedFrameNumber,
            local);

        if (Document is null || (uint)full >= (uint)Document.ByteMap.Count)
        {
            return;
        }

        ByteSpan span = Document.ByteMap[full];
        _keepHighlight = true;
        CodeIndex = span.FileIndex;
        _keepHighlight = false;
        HighlightStart = span.Start;
        HighlightLength = span.Length;
    }

    [RelayCommand(CanExecute = nameof(CanOpenImage))]
    private async Task OpenImageAsync()
    {
        string? path = _files.PickOpenImage(_openFolder);
        if (path is null)
        {
            return;
        }

        await LoadPathAsync(path).ConfigureAwait(true);
    }

    public Task OpenPath(string path) => LoadPathAsync(path);

    [RelayCommand(CanExecute = nameof(CanDecreaseThreshold))]
    private void DecreaseThreshold()
    {
        if (CanDecreaseThreshold())
        {
            Threshold = _threshold - 1;
        }
    }

    private bool CanDecreaseThreshold() => _threshold > MinThreshold;

    [RelayCommand(CanExecute = nameof(CanIncreaseThreshold))]
    private void IncreaseThreshold()
    {
        if (CanIncreaseThreshold())
        {
            Threshold = _threshold + 1;
        }
    }

    private bool CanIncreaseThreshold() => _threshold < MaxThreshold;

    [RelayCommand(CanExecute = nameof(CanUndo))]
    private void Undo()
    {
        _history.Undo();
        NotifyUndo();
        EditsChanged?.Invoke();
        Schedule();
    }

    [RelayCommand(CanExecute = nameof(CanRedo))]
    private void Redo()
    {
        _history.Redo();
        NotifyUndo();
        EditsChanged?.Invoke();
        Schedule();
    }

    [RelayCommand(CanExecute = nameof(CanCopy))]
    private void Copy()
    {
        if (!CanCopy)
        {
            return;
        }

        _clipboard.SetText(CodeText);
    }

    [RelayCommand(CanExecute = nameof(CanSaveOutput))]
    private void SaveOutput()
    {
        OutputSaveFlow.Run(
            _loc,
            _dialogs,
            _files,
            () => Document,
            () => CanSaveOutput,
            _format,
            InitialOutputFolder(),
            () => ArrayName,
            name => ArrayName = name,
            RegenerateNow,
            () => CodeText,
            SourceFiles.Concat(OtherSourceFiles?.Invoke() ?? Array.Empty<string>()).ToArray(),
            directory =>
            {
                _outputFolder = directory;
                FileUsed?.Invoke(directory, SessionFolder.SaveOutput);
            });
    }

    private OutputDocument? RegenerateNow()
    {
        PreviewResult result = Compute(Capture(), CancellationToken.None);
        Apply(result);
        return result.Document;
    }

    private string? InitialOutputFolder() =>
        OutputSaveFlow.NullIfEmpty(_outputFolder)
        ?? OutputSaveFlow.FolderOf(_sourcePath)
        ?? OutputSaveFlow.NullIfEmpty(_openFolder);

    [RelayCommand(CanExecute = nameof(CanDecreaseScale))]
    private void DecreaseScale()
    {
        if (CanDecreaseScale())
        {
            MultiplyScale(1.0 / ScaleFormat.StepFactor);
        }
    }

    private bool CanDecreaseScale() => CanAdjustScale() && DisplayedCrop().Scale > ScaleBounds().Min + 1e-12;

    [RelayCommand(CanExecute = nameof(CanIncreaseScale))]
    private void IncreaseScale()
    {
        if (CanIncreaseScale())
        {
            MultiplyScale(ScaleFormat.StepFactor);
        }
    }

    private bool CanIncreaseScale() => CanAdjustScale() && DisplayedCrop().Scale < ScaleBounds().Max - 1e-12;

    private bool CanAdjustScale() => _image is not null && FirstError() is null;

    private bool CanFitCrop() => _image is not null;

    [RelayCommand(CanExecute = nameof(CanFitCrop))]
    private void FitCrop()
    {
        if (_image is null)
        {
            return;
        }

        if (_crop is null)
        {
            return;
        }

        if (!ConfirmStep())
        {
            return;
        }

        _crop = null;
        PublishCrop();
    }

    [RelayCommand]
    private void SavePreset()
    {
        string? name = _dialogs.AskText(_loc.Get("Dialog.PresetName"), string.Empty);
        if (string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        try
        {
            var preset = new Preset(name, controller: null, _width, _height, ToPacking(), _scheme, isBuiltIn: false);
            _users.Add(preset);
            _binding = PresetBinding.ForPreset(preset);
            Presets.Show(_binding);
            OnPropertyChanged(nameof(PresetCaption));
            ParametersChanged?.Invoke();
            PresetsChanged?.Invoke();
        }
        catch (PresetException ex)
        {
            _dialogs.Alert(UserText.Preset(_loc, ex));
        }
    }

    [RelayCommand(CanExecute = nameof(CanRenamePreset))]
    private void RenamePreset()
    {
        if (Presets.Selected?.Preset is not { } preset || !Presets.CanRename)
        {
            return;
        }

        string? name = _dialogs.AskText(_loc.Get("Dialog.RenamePreset"), preset.Name);
        if (string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        try
        {
            _users.Rename(preset.Name, name);
            if (string.Equals(_binding.Name, preset.Name, StringComparison.OrdinalIgnoreCase))
            {
                _binding = PresetBinding.ForPreset(_users.Find(name)!);
            }

            Presets.Show(_binding);
            OnPropertyChanged(nameof(PresetCaption));
            ParametersChanged?.Invoke();
            PresetsChanged?.Invoke();
        }
        catch (PresetException ex)
        {
            _dialogs.Alert(UserText.Preset(_loc, ex));
        }
    }

    [RelayCommand(CanExecute = nameof(CanRenamePreset))]
    private void DeletePreset()
    {
        Preset? preset = Presets.Selected?.Preset;
        if (preset is null || !Presets.CanRename)
        {
            return;
        }

        if (!_dialogs.Confirm(_loc.Format("Dialog.DeletePreset", preset.Name)))
        {
            return;
        }

        try
        {
            _users.Remove(preset.Name);
            if (string.Equals(_binding.Name, preset.Name, StringComparison.OrdinalIgnoreCase))
            {
                _binding = PresetBinding.Custom;
            }

            Presets.Show(_binding);
            OnPropertyChanged(nameof(PresetCaption));
            ParametersChanged?.Invoke();
            PresetsChanged?.Invoke();
        }
        catch (PresetException ex)
        {
            _dialogs.Alert(UserText.Preset(_loc, ex));
        }
    }

    public void Schedule()
    {
        PreviewRequest request = Capture();
        _scheduler.Schedule(
            token => Compute(request, token),
            result => Apply((PreviewResult)result!),
            OnPreviewError);
    }

    private bool CanOpenImage() => !_busy;

    private bool CanRenamePreset() => Presets.CanRename;

    private async Task LoadPathAsync(string path)
    {
        _busy = true;
        OpenImageCommand.NotifyCanExecuteChanged();
        try
        {
            if (VideoFileSniffer.IsVideoFile(path))
            {
                await LoadVideoAsync(path).ConfigureAwait(true);
                return;
            }

            DecodedImage decoded = await Task.Run(() => _decoder.Decode(path)).ConfigureAwait(true);
            if (HasEdits && !ConfirmStep())
            {
                return;
            }

            DisposeVideoSource();
            LoadDecoded(decoded, path, resetFrame: true, userAction: true);
            _openFolder = Path.GetDirectoryName(path);
            FileUsed?.Invoke(path, SessionFolder.OpenImage);
        }
        catch (VideoLoadException ex)
        {
            _dialogs.Alert(UserText.VideoLoad(_loc, ex));
        }
        catch (ImageLoadException ex)
        {
            _dialogs.Alert(UserText.ImageLoad(_loc, ex));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _dialogs.Alert(_loc.Format("Error.Unexpected", ex.Message));
        }
        finally
        {
            _busy = false;
            OpenImageCommand.NotifyCanExecuteChanged();
        }
    }

    private async Task LoadVideoAsync(string path)
    {
        if (_videoDecoder is null)
        {
            _dialogs.Alert(_loc.Get("Error.Video.NotAvailable"));
            return;
        }

        IVideoFrameSource source;
        VideoFrame frame;
        try
        {
            source = await Task.Run(() => _videoDecoder.Open(path)).ConfigureAwait(true);
            try
            {
                frame = await Task.Run(() => source.ReadFrameAt(TimeSpan.Zero)).ConfigureAwait(true);
            }
            catch
            {
                source.Dispose();
                throw;
            }
        }
        catch (VideoLoadException ex)
        {
            _dialogs.Alert(UserText.VideoLoad(_loc, ex));
            return;
        }

        if (HasEdits && !ConfirmStep())
        {
            source.Dispose();
            return;
        }

        SetVideoSource(source, frame, path, resetFrame: true, userAction: true);
        _openFolder = Path.GetDirectoryName(path);
        FileUsed?.Invoke(path, SessionFolder.OpenImage);

        // N-84: сразу после открытия — модальный выбор кадра; кадр 0 уже загружен и служит
        // значением по умолчанию, отмена диалога оставляет его на вкладке.
        VideoFrame? picked = _dialogs.PickVideoFrame(source, frame.Timestamp);
        if (picked is not null)
        {
            ReplaceVideoFrame(picked);
        }
    }

    private bool CanPickVideoFrame() => _videoSource is not null && !_busy;

    [RelayCommand(CanExecute = nameof(CanPickVideoFrame))]
    private void PickVideoFrame()
    {
        if (_videoSource is null)
        {
            return;
        }

        VideoFrame? picked = _dialogs.PickVideoFrame(_videoSource, _videoFrameTimestamp ?? TimeSpan.Zero);
        if (picked is not null)
        {
            ReplaceVideoFrame(picked);
        }
    }

    /// <summary>
    /// Замена кадра видео выбранным в диалоге (N-84): прямоугольник фрагмента (N-80) и параметры
    /// сохраняются, ручные правки сбрасываются через существующий запрос (N-54); при отказе
    /// ничего не меняется. В отличие от LoadDecoded(userAction: true) прямоугольник не сбрасывается.
    /// </summary>
    public void ReplaceVideoFrame(VideoFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        if (_videoSource is null)
        {
            return;
        }

        if (HasEdits && !ConfirmStep())
        {
            return;
        }

        _image = new DecodedImage(ImageFileFormat.Video, new[] { frame.Image });
        _videoFrameTimestamp = frame.Timestamp;
        _restoredVideoPositionTicks = null;
        _selectedFrame = 1;
        RebuildFrames();
        NotifyVideoState();
        NotifyCrop();
        UpdateAutomaticName();
        ParametersChanged?.Invoke();
        CommandsChanged?.Invoke();
        Schedule();
    }

    private void NotifyVideoState()
    {
        OnPropertyChanged(nameof(IsVideo));
        OnPropertyChanged(nameof(VideoTimeText));
        PickVideoFrameCommand.NotifyCanExecuteChanged();
    }

    /// <summary>Заменяет источник видео и кадр; прямоугольник сбрасывается только при userAction (N-80, N-84).</summary>
    private void SetVideoSource(IVideoFrameSource source, VideoFrame frame, string path, bool resetFrame, bool userAction)
    {
        DisposeVideoSource();
        _videoSource = source;
        _videoFrameTimestamp = frame.Timestamp;
        LoadDecoded(new DecodedImage(ImageFileFormat.Video, new[] { frame.Image }), path, resetFrame, userAction);
        NotifyVideoState();
    }

    /// <summary>
    /// Освобождает источник видео и сбрасывает признак видео. Вызывается при смене исходника
    /// любым путём, в том числе при открытии проекта (N-87).
    /// </summary>
    public void DisposeVideoSource()
    {
        _videoSource?.Dispose();
        _videoSource = null;
        if (_videoFrameTimestamp is not null)
        {
            _videoFrameTimestamp = null;
            NotifyVideoState();
        }
    }

    private void ChoosePreset(Preset? preset)
    {
        ImageTabParameters next = PresetApplication.Apply(ToParameters(), preset);
        bool placementChanged = next.Processing.TargetWidth != _width
            || next.Processing.TargetHeight != _height
            || _crop is not null;
        if (placementChanged && !ConfirmStep())
        {
            Presets.Show(_binding);
            return;
        }

        bool nameCustomized = _nameCustomized;
        LoadState(next, schedule: false);
        _nameCustomized = nameCustomized;
        _namePendingSource = false;
        UpdateAutomaticName();
        NotifyCrop();
        Schedule();
        ParametersChanged?.Invoke();
        CommandsChanged?.Invoke();
    }

    private PreviewRequest Capture()
    {
        string? error = FirstError();
        if (error is not null)
        {
            return new PreviewRequest { Kind = PreviewKind.KeepAndBlock, Message = error };
        }

        if (_image is null)
        {
            return new PreviewRequest { Kind = PreviewKind.Clear, Message = _loc.Get("Code.NoImage") };
        }

        return new PreviewRequest
        {
            Kind = PreviewKind.Run,
            Processing = ToProcessing(),
            Packing = ToPacking(),
            Output = ToOutput(),
            Preset = _binding.ToInfo(FindPreset),
            Image = _image,
            SourcePath = _sourcePath,
            SourcePosition = _videoFrameTimestamp,
            FrameIndex = FrameIndex,
            ExportAll = _exportAll && _image.IsAnimated,
            Edits = CloneEdits(_edits),
        };
    }

    private PreviewResult Compute(PreviewRequest request, CancellationToken token)
    {
        if (request.Kind != PreviewKind.Run || request.Image is null)
        {
            return new PreviewResult { Kind = request.Kind, Message = request.Message };
        }

        int selected = Math.Clamp(request.FrameIndex, 0, request.Image.Frames.Count - 1);
            int count = request.ExportAll ? request.Image.Frames.Count : 1;
            var packed = new byte[count][];
            MonoBitmap? bitmap = null;
            RgbaImage? source = null;
            for (int i = 0; i < count; i++)
            {
                token.ThrowIfCancellationRequested();
                int index = request.ExportAll ? i : selected;
                RgbaImage frame = request.Image.Frames[index];
                MonoBitmap mono = _pipeline.Run(frame, request.Processing, request.Edits.ForFrame(index), token);
                packed[i] = _packers.Get(request.Packing).Pack(mono, request.Packing);
                if (index == selected)
                {
                    bitmap = mono;
                    source = BackgroundCompositor.Apply(frame, request.Processing.Background);
                }
            }

            if (bitmap is null)
            {
                return new PreviewResult { Kind = PreviewKind.Clear, Message = _loc.Get("Code.NoImage") };
            }

            var info = new ImageSourceInfo(
                string.IsNullOrWhiteSpace(request.SourcePath) ? "image" : request.SourcePath,
                request.Image.Frames.Count,
                selected + 1,
                request.SourcePosition);
            OutputData data = request.ExportAll
                ? new ImageOutputData(bitmap.Width, bitmap.Height, packed, true, request.Packing, info, request.Preset)
                : new ImageOutputData(bitmap.Width, bitmap.Height, packed[0], request.Packing, info, request.Preset);
            OutputDocument document = _generators.Generate(data, request.Output);
            int shown = request.ExportAll ? selected : 0;
            return new PreviewResult
            {
                Kind = PreviewKind.Run,
                Bitmap = bitmap,
                Source = source,
                FrameBytes = packed[shown],
                FrameSize = packed[shown].Length,
                ExportAll = request.ExportAll,
                FrameNumber = selected + 1,
                Document = document,
                Diagnostics = document.Diagnostics,
                Width = bitmap.Width,
                Height = bitmap.Height,
            };
    }

    private void Apply(PreviewResult result)
    {
        if (result.Kind != PreviewKind.KeepAndBlock)
        {
            Preview = result.Bitmap;
            SourcePreview = result.Source;
            _frameBytes = result.FrameBytes;
            _frameSize = result.FrameSize;
            _packedExportAll = result.ExportAll;
            _packedFrameNumber = result.FrameNumber;
            OnPropertyChanged(nameof(Preview));
            OnPropertyChanged(nameof(SourcePreview));
        }

        Document = result.Document;
        if (result.Document is null)
        {
            CodeFiles.Clear();
            _codeIndex = -1;
            CodeIndex = 0;
            CodeText = result.Message ?? string.Empty;
            HighlightStart = 0;
            HighlightLength = 0;
        }
        else
        {
            FillCode(result.Document);
        }

        WarningText = ComposeWarnings(result.Diagnostics);
        OnPropertyChanged(nameof(Document));
        NotifyDerived();
        RefreshCommands();
        CommandsChanged?.Invoke();
    }

    private void OnPreviewError(Exception exception) =>
        _dialogs.Alert(_loc.Format("Error.Unexpected", exception.Message));

    private void FillCode(OutputDocument document)
    {
        CodeFiles.Clear();
        foreach (OutputFile file in document.Files)
        {
            CodeFiles.Add(new CodeFileItem(file.FileName, file.Text));
        }

        _keepHighlight = true;
        _codeIndex = -1;
        CodeIndex = document.ByteMap.FileIndex;
        _keepHighlight = false;
        HighlightStart = 0;
        HighlightLength = 0;
    }

    private bool ConfirmStep()
    {
        if (!_edits.HasEdits)
        {
            return true;
        }

        if (!_dialogs.Confirm(_loc.Get("Dialog.ResetEdits")))
        {
            return false;
        }

        _edits.Clear();
        _history.Clear();
        NotifyUndo();
        EditsChanged?.Invoke();
        return true;
    }

    private void CommitUi(bool preset)
    {
        if (_suppress)
        {
            return;
        }

        if (preset)
        {
            MarkPresetEdited();
        }

        UpdateAutomaticName();
        NotifyDerived();
        RefreshCommands();
        ParametersChanged?.Invoke();
        CommandsChanged?.Invoke();
        Schedule();
    }

    private void MarkPresetEdited()
    {
        if (_suppress)
        {
            return;
        }

        PresetBinding next = _binding.Edited();
        if (next == _binding)
        {
            return;
        }

        _binding = next;
        Presets.Show(next);
        OnPropertyChanged(nameof(PresetCaption));
    }

    /// <summary>
    /// Запоминает путь исходника для автоимени, не открывая картинку.
    /// Нужен после старта из <c>settings.json</c>, где путь уже есть, а кадры ещё не читались (N-72).
    /// </summary>
    public void RememberNameSource(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        _nameSourcePath = path;
        string previous = _arrayName;
        UpdateAutomaticName();
        if (!string.Equals(previous, _arrayName, StringComparison.Ordinal))
        {
            Schedule();
        }
    }

    private void UpdateAutomaticName()
    {
        if (_namePendingSource && !string.IsNullOrWhiteSpace(NamePath))
        {
            // Снять «ручное» только если имя совпало с автоименем. Заготовку image_WxH не помечать ручной:
            // её ещё предстоит заменить именем файла.
            if (IsAutomaticName(_arrayName))
            {
                _nameCustomized = false;
            }

            _namePendingSource = false;
        }

        if (_nameCustomized || !TryEffectiveSize(out int width, out int height))
        {
            return;
        }

        string name = BuildAutoName(width, height);
        if (name == _arrayName)
        {
            return;
        }

        _suppress = true;
        ArrayName = name;
        _suppress = false;
    }

    private bool IsAutomaticName(string name)
    {
        if (name == "image")
        {
            return true;
        }

        if (_width < 1 || _height < 1)
        {
            return false;
        }

        return name == BuildAutoName(_width, _height, NameValidator.MaxLength)
            || name == BuildAutoName(_width, _height, NameValidator.MaxLengthA51Module);
    }

    private string? NamePath => string.IsNullOrWhiteSpace(_sourcePath) ? _nameSourcePath : _sourcePath;

    private string BuildAutoName(int width, int height) =>
        BuildAutoName(width, height, NameValidator.GetMaxLength(_format));

    private string BuildAutoName(int width, int height, int maxLength)
    {
        string? path = NamePath;
        return string.IsNullOrWhiteSpace(path)
            ? DefaultNameBuilder.Build(null, width, height, ArrayNameKind.Image, maxLength)
            : DefaultNameBuilder.FromFile(path, width, height, ArrayNameKind.Image, maxLength);
    }

    private bool TryEffectiveSize(out int width, out int height)
    {
        width = _width;
        height = _height;
        return true;
    }

    private int EffectiveHeight() => TryEffectiveSize(out _, out int height) ? height : _height;

    private int FrameIndex => _image is null ? 0 : Math.Clamp(_selectedFrame, 1, _image.Frames.Count) - 1;

    private Preset? FindPreset(string name) => _catalog.Find(name) ?? _users.Find(name);

    private ProcessingOptions ToProcessing() => new()
    {
        Background = _background,
        Rotation = _rotation,
        FlipHorizontal = _flipHorizontal,
        FlipVertical = _flipVertical,
        TargetWidth = _width,
        TargetHeight = _height,
        Crop = _crop,
        Resample = _resample,
        Binarize = _binarize,
        Threshold = _threshold,
    };

    private PackingOptions ToPacking() => new()
    {
        Direction = _direction,
        BitOrder = _bitOrder,
        BitsPerByte = _bits,
        PageTraversal = _traversal,
        Invert = _invert,
    };

    private OutputOptions ToOutput() => new()
    {
        Format = _format,
        ArrayName = _arrayName,
        Encoding = _encoding,
        BytesPerLine = _bytesPerLine,
        AsmNumberFormat = _asmNumbers,
        AsmFileExtension = _asmExtension,
        Stm32ElementType = _stm32,
        IncludeDate = _includeDate,
    };

    private void RebuildFrames()
    {
        Frames.Clear();
        int count = _image?.Frames.Count ?? 0;
        for (int frame = 1; frame <= count; frame++)
        {
            Frames.Add(frame);
        }

        OnPropertyChanged(nameof(HasImage));
        OnPropertyChanged(nameof(IsAnimated));
        OnPropertyChanged(nameof(SourceName));
    }

    private void NotifyDerived()
    {
        OnPropertyChanged(nameof(BitsEnabled));
        OnPropertyChanged(nameof(TraversalEnabled));
        OnPropertyChanged(nameof(AsmEnabled));
        OnPropertyChanged(nameof(Stm32Enabled));
        OnPropertyChanged(nameof(HasImage));
        OnPropertyChanged(nameof(IsAnimated));
        OnPropertyChanged(nameof(SourceName));
        OnPropertyChanged(nameof(ResultSizeText));
        OnPropertyChanged(nameof(PresetCaption));
        OnPropertyChanged(nameof(ShowCodeFiles));
    }

    private void NotifyUndo()
    {
        OnPropertyChanged(nameof(CanUndo));
        OnPropertyChanged(nameof(CanRedo));
        UndoCommand.NotifyCanExecuteChanged();
        RedoCommand.NotifyCanExecuteChanged();
        CommandsChanged?.Invoke();
    }

    private void RefreshCommands()
    {
        OnPropertyChanged(nameof(CanCopy));
        OnPropertyChanged(nameof(CanSaveOutput));
        CopyCommand.NotifyCanExecuteChanged();
        SaveOutputCommand.NotifyCanExecuteChanged();
        OpenImageCommand.NotifyCanExecuteChanged();
        PickVideoFrameCommand.NotifyCanExecuteChanged();
        DecreaseThresholdCommand.NotifyCanExecuteChanged();
        IncreaseThresholdCommand.NotifyCanExecuteChanged();
        DecreaseScaleCommand.NotifyCanExecuteChanged();
        IncreaseScaleCommand.NotifyCanExecuteChanged();
        FitCropCommand.NotifyCanExecuteChanged();
    }

    private string? FirstError()
    {
        foreach (object? error in GetErrors(null))
        {
            if (error is ValidationResult result && !string.IsNullOrEmpty(result.ErrorMessage))
            {
                return result.ErrorMessage;
            }

            if (error is string text && text.Length > 0)
            {
                return text;
            }
        }

        return null;
    }

    /// <summary>
    /// Начало жеста прямоугольника. При ручных правках спрашивает сброс один раз;
    /// <c>false</c> — жест отменить и вернуть прямоугольник на место (N-80).
    /// </summary>
    public bool BeginCropGesture()
    {
        bool hadEdits = _edits.HasEdits;
        if (!ConfirmStep())
        {
            return false;
        }

        if (hadEdits)
        {
            Schedule();
        }

        return true;
    }

    public Func<bool> ConfirmCropGesture => BeginCropGesture;

    private CropViewport DisplayedCrop()
    {
        if (_crop is CropViewport set)
        {
            return set;
        }

        if (_image is null || _width < 1 || _height < 1)
        {
            return new CropViewport(0, 0, 1);
        }

        return CropGeometry.Fit(_image.Width, _image.Height, _width, _height, _rotation);
    }

    private (double Min, double Max) ScaleBounds()
    {
        if (_image is null || _width < 1 || _height < 1)
        {
            return (1, 1);
        }

        return CropGeometry.ScaleRange(_image.Width, _image.Height, _width, _height, _rotation);
    }

    private void ApplyPending(LegacyPlacement pending)
    {
        if (_image is null)
        {
            return;
        }

        if (pending.SizeMode == TargetSizeMode.MatchSource)
        {
            (int orientedWidth, int orientedHeight) = CropGeometry.OrientedSize(_image.Width, _image.Height, _rotation);
            _width = Math.Clamp(orientedWidth, ProcessingOptions.MinTargetSide, ProcessingOptions.MaxTargetSide);
            _height = Math.Clamp(orientedHeight, ProcessingOptions.MinTargetSide, ProcessingOptions.MaxTargetSide);
            _widthText = IntText.Format(_width);
            _heightText = IntText.Format(_height);
            _crop = null;
            OnPropertyChanged(nameof(WidthText));
            OnPropertyChanged(nameof(HeightText));
            return;
        }

        _crop = CropGeometry.FromLegacy(
            _image.Width,
            _image.Height,
            _width,
            _height,
            _rotation,
            _flipHorizontal,
            _flipVertical,
            pending.Fit,
            pending.Alignment,
            pending.OffsetX,
            pending.OffsetY);
    }

    private void PublishCrop()
    {
        NotifyCrop();
        CommitUi(preset: false);
    }

    private void SyncScaleText()
    {
        string text = ScaleFormat.Format(DisplayedCrop().Scale);
        if (_scaleText == text)
        {
            return;
        }

        bool outer = _suppress;
        _suppress = true;
        ScaleText = text;
        _suppress = outer;
    }

    private void NotifyCrop()
    {
        SyncScaleText();
        OnPropertyChanged(nameof(Crop));
        OnPropertyChanged(nameof(CropRect));
        OnPropertyChanged(nameof(ScaleLog));
        OnPropertyChanged(nameof(ScaleLogMin));
        OnPropertyChanged(nameof(ScaleLogMax));
        OnPropertyChanged(nameof(ScaleLogStep));
        OnPropertyChanged(nameof(ScaleMin));
        OnPropertyChanged(nameof(ScaleMax));
        OnPropertyChanged(nameof(TargetWidth));
        OnPropertyChanged(nameof(TargetHeight));
        OnPropertyChanged(nameof(CropSizeText));
        ValidateProperty(_scaleText, nameof(ScaleText));
        DecreaseScaleCommand.NotifyCanExecuteChanged();
        IncreaseScaleCommand.NotifyCanExecuteChanged();
        FitCropCommand.NotifyCanExecuteChanged();
    }

    private void MultiplyScale(double factor)
    {
        if (_image is null)
        {
            return;
        }

        CropViewport current = DisplayedCrop();
        (double min, double max) = ScaleBounds();
        double scale = Math.Min(Math.Max(current.Scale * factor, min), max);
        if (!TryApplyCrop(current with { Scale = scale }))
        {
            OnPropertyChanged(nameof(ScaleLog));
        }
    }

    private bool TryApplyCrop(CropViewport next)
    {
        if (_image is null)
        {
            return false;
        }

        CropViewport clamped = CropGeometry.Clamp(next, _image.Width, _image.Height, _width, _height, _rotation);
        CropViewport shown = DisplayedCrop();
        if (clamped.Equals(shown))
        {
            Unblock();
            return true;
        }

        if (!_suppress && !ConfirmStep())
        {
            return false;
        }

        CropViewport fit = CropGeometry.Fit(_image.Width, _image.Height, _width, _height, _rotation);
        _crop = clamped.Equals(fit) ? null : clamped;
        if (!_suppress)
        {
            PublishCrop();
        }

        return true;
    }

    private string ComposeWarnings(IEnumerable<Image2Gdram.Core.Diagnostics.Diagnostic> diagnostics)
    {
        var lines = new List<string>();
        foreach (Image2Gdram.Core.Diagnostics.Diagnostic item in diagnostics)
        {
            string text = UserText.Diagnostic(_loc, item);
            if (text.Length > 0)
            {
                lines.Add(text);
            }
        }

        if (_stretchDropped)
        {
            lines.Add(_loc.Get("Diag.LegacyStretch"));
        }

        return string.Join(Environment.NewLine, lines);
    }

    private bool BeginChange<T>(ref T field, T value, bool step, bool preset, Action? beforeCommit = null, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        T previous = field;
        field = value;
        OnPropertyChanged(propertyName);
        beforeCommit?.Invoke();
        if (_suppress)
        {
            return false;
        }

        if (step && !ConfirmStep())
        {
            _suppress = true;
            field = previous;
            OnPropertyChanged(propertyName);
            beforeCommit?.Invoke();
            _suppress = false;
            return false;
        }

        CommitUi(preset);
        return true;
    }

    private void ApplySide(ref int stored, string text, bool width)
    {
        if (_suppress)
        {
            return;
        }

        if (!IntText.TryParse(text, ProcessingOptions.MinTargetSide, ProcessingOptions.MaxTargetSide, out int value))
        {
            RefreshCommands();
            Schedule();
            return;
        }

        if (value == stored)
        {
            Unblock();
            return;
        }

        if (!ConfirmStep())
        {
            _suppress = true;
            if (width)
            {
                WidthText = IntText.Format(stored);
            }
            else
            {
                HeightText = IntText.Format(stored);
            }

            _suppress = false;
            return;
        }

        stored = value;
        _pending = null;
        _crop = null;
        CommitUi(preset: true);
        NotifyCrop();
    }

    private void ApplyScale(string text)
    {
        if (_suppress)
        {
            return;
        }

        if (_image is null || !ScaleFormat.TryParse(text, out double scale))
        {
            RefreshCommands();
            Schedule();
            return;
        }

        (double min, double max) = ScaleBounds();
        if (scale < min || scale > max)
        {
            RefreshCommands();
            Schedule();
            return;
        }

        CropViewport current = DisplayedCrop();
        if (Math.Abs(scale - current.Scale) <= 5e-7)
        {
            Unblock();
            return;
        }

        string previous = ScaleFormat.Format(current.Scale);
        if (!TryApplyCrop(current with { Scale = scale }))
        {
            _suppress = true;
            ScaleText = previous;
            _suppress = false;
        }
    }

    /// <summary>Поле вернулось к прежнему допустимому значению: снять блокировку, если других ошибок нет.</summary>
    private void Unblock()
    {
        RefreshCommands();
        Schedule();
    }

    private static FramePixelOverrides CloneEdits(FramePixelOverrides source)
    {
        var copy = new FramePixelOverrides();
        foreach (int frame in source.EditedFrames())
        {
            PixelOverrides target = copy.ForFrame(frame);
            if (!source.TryGetFrame(frame, out PixelOverrides? pixels) || pixels is null)
            {
                continue;
            }

            foreach ((int x, int y, bool active) in pixels.Entries())
            {
                target.Set(x, y, active);
            }
        }

        return copy;
    }

    public static ValidationResult? ValidateWidthText(string? text, ValidationContext context)
    {
        var vm = (ImageConverterViewModel)context.ObjectInstance!;
        return IntText.TryParse(text, ProcessingOptions.MinTargetSide, ProcessingOptions.MaxTargetSide, out _)
            ? null
            : new ValidationResult(vm._loc.Get("Error.Width"));
    }

    public static ValidationResult? ValidateHeightText(string? text, ValidationContext context)
    {
        var vm = (ImageConverterViewModel)context.ObjectInstance!;
        return IntText.TryParse(text, ProcessingOptions.MinTargetSide, ProcessingOptions.MaxTargetSide, out _)
            ? null
            : new ValidationResult(vm._loc.Get("Error.Height"));
    }

    public static ValidationResult? ValidateScaleText(string? text, ValidationContext context)
    {
        var vm = (ImageConverterViewModel)context.ObjectInstance!;
        if (vm._image is null)
        {
            return ScaleFormat.TryParse(text, out _) || string.IsNullOrWhiteSpace(text)
                ? null
                : new ValidationResult(vm._loc.Format("Error.Scale.Range", "0", "1"));
        }

        (double min, double max) = vm.ScaleBounds();
        string minText = ScaleFormat.FormatBound(min);
        string maxText = ScaleFormat.FormatBound(max);
        return ScaleFormat.TryParse(text, out double scale) && scale >= min && scale <= max
            ? null
            : new ValidationResult(vm._loc.Format("Error.Scale.Range", minText, maxText));
    }

    public static ValidationResult? ValidateThreshold(string? text, ValidationContext context)
    {
        var vm = (ImageConverterViewModel)context.ObjectInstance!;
        return IntText.TryParse(text, 0, 255, out _)
            ? null
            : new ValidationResult(vm._loc.Get("Error.Threshold"));
    }

    public static ValidationResult? ValidateBytes(string? text, ValidationContext context)
    {
        var vm = (ImageConverterViewModel)context.ObjectInstance!;
        return IntText.TryParse(text, OutputOptions.MinBytesPerLine, OutputOptions.MaxBytesPerLine, out _)
            ? null
            : new ValidationResult(vm._loc.Get("Error.BytesPerLine"));
    }

    public static ValidationResult? ValidateArrayName(string? name, ValidationContext context)
    {
        var vm = (ImageConverterViewModel)context.ObjectInstance!;
        NameValidationResult result = NameValidator.Validate(name, vm._format);
        return result.IsValid ? null : new ValidationResult(UserText.Name(vm._loc, result));
    }
}
