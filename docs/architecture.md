# Архитектура «Image2GDRAM Converter» 1.0

> **Целевая архитектура плюс отметки о фактическом состоянии.** Документ составлен на этапе 0 по разделам 4 и 5 `agents.md` и п. 4.6 ТЗ. После этапа 10 **фактически существуют** решение, модуль упаковки, загрузка изображений, конвейер обработки, генераторы вывода, ядро шрифтов, хранение данных, обе вкладки окна, тестовые материалы, документация раздела 9 ТЗ, публикация single-file exe и построчный аудит `audit.md`. Описание упаковки помечено «**Фактически (этап 1)**», загрузки и обработки — «**Фактически (этап 2)**», вывода — «**Фактически (этап 3)**», шрифтов — «**Фактически (этап 4)**», пресетов, настроек и проектов — «**Фактически (этап 5)**» в разделе 3.6, оболочки — «**Фактически (этап 6)**», вкладки шрифтов — «**Фактически (этап 7)**», производительность, надёжность, валидация и DPI — «**Фактически (этап 8)**» в разделах 4 и 5, поставка и документы — «**Фактически (этап 9)**» в разделе 9, исправления финальной проверки — «**Фактически (этап 10)**» в разделе 4. Сводка — таблица в разделе 10.

Связанные файлы: [`implementation-plan.md`](implementation-plan.md) (этапы), [`decisions.md`](decisions.md) (решения D/F/N/K), [`requirements_checklist.md`](requirements_checklist.md) (трассировка требований).

---

## 1. Структура решения

```
image2gdram_converter.sln
Directory.Build.props
specification.md, agents.md, README.md
build.ps1, publish.ps1, run.ps1
src/
  image2gdram_converter/        WPF-приложение
  Image2Gdram.Core/             ядро без WPF
  Image2Gdram.Imaging.Wic/      декодер WIC (net8.0-windows)
  Image2Gdram.Fonts.Wpf/        контуры глифов TrueType через WPF (net8.0-windows)
  Image2Gdram.Video.Mf/         декодер видео на Media Foundation (net8.0-windows, этап V1)
tests/
  Image2Gdram.Reference/        независимая наивная упаковка (эталон)
  Image2Gdram.Core.Tests/       xUnit: ядро
  Image2Gdram.Imaging.Wic.Tests/ xUnit: декодер WIC
  Image2Gdram.Fonts.Wpf.Tests/  xUnit: контуры глифов системных шрифтов
  Image2Gdram.Video.Mf.Tests/   xUnit: декодер видео (ролики через Sink Writer, этап V1)
  Image2Gdram.App.Tests/        xUnit: сценарии ViewModel
tools/
  TestAssetsGenerator/          тестовые изображения, листы шрифтов, эталонные массивы
  OutputSamples/                образцы вывода всех форматов (для compile-check.ps1)
  UiProbe/                      замеры п. 5.1 и снимки окна при 100–200 % (этап 8)
  compile-check.ps1             дымовая компиляция сгенерированного C (если есть gcc/clang)
testdata/                       тестовые изображения и testdata/reference/ (эталоны)
docs/                           документация и файлы состояния
```

| Проект | Путь | Платформа | Тип | Ссылки | Пакеты |
|---|---|---|---|---|---|
| `image2gdram_converter` | `src/image2gdram_converter/` | `net8.0-windows` | WinExe (WPF) | `Image2Gdram.Core`, `Image2Gdram.Imaging.Wic`, `Image2Gdram.Fonts.Wpf`, `Image2Gdram.Video.Mf` | `CommunityToolkit.Mvvm` 8.4.2, `AvalonEdit` 6.3.1.120 (MIT) |
| `Image2Gdram.Core` | `src/Image2Gdram.Core/` | `net8.0` | библиотека | — | — |
| `Image2Gdram.Imaging.Wic` | `src/Image2Gdram.Imaging.Wic/` | `net8.0-windows` | библиотека | Core | — (WIC из WPF, N-39, N-41) |
| `Image2Gdram.Fonts.Wpf` | `src/Image2Gdram.Fonts.Wpf/` | `net8.0-windows` | библиотека (`UseWPF`) | Core | — (`FormattedText`, `GlyphTypeface` из WPF, D-15, N-48) |
| `Image2Gdram.Video.Mf` | `src/Image2Gdram.Video.Mf/` | `net8.0-windows` | библиотека (без WPF) | Core | — (Media Foundation через собственный `[ComImport]`-interop, N-82, N-83) |
| `Image2Gdram.Reference` | `tests/Image2Gdram.Reference/` | `net8.0` | библиотека | — (Core не используется, N-28) | — |
| `Image2Gdram.Core.Tests` | `tests/Image2Gdram.Core.Tests/` | `net8.0` | xUnit | Core, Reference, `TestAssetsGenerator` | xUnit, `Microsoft.NET.Test.Sdk` |
| `Image2Gdram.Imaging.Wic.Tests` | `tests/Image2Gdram.Imaging.Wic.Tests/` | `net8.0-windows` | xUnit | Core, Imaging.Wic, `TestAssetsGenerator` | xUnit, `Microsoft.NET.Test.Sdk` |
| `Image2Gdram.Fonts.Wpf.Tests` | `tests/Image2Gdram.Fonts.Wpf.Tests/` | `net8.0-windows` | xUnit | Core, Fonts.Wpf | xUnit, `Microsoft.NET.Test.Sdk` |
| `Image2Gdram.Video.Mf.Tests` | `tests/Image2Gdram.Video.Mf.Tests/` | `net8.0-windows` | xUnit | Core, Video.Mf | xUnit, `Microsoft.NET.Test.Sdk` |
| `Image2Gdram.App.Tests` | `tests/Image2Gdram.App.Tests/` | `net8.0-windows` | xUnit | приложение, Core | xUnit, `Microsoft.NET.Test.Sdk` |
| `TestAssetsGenerator` | `tools/TestAssetsGenerator/` | `net8.0` | консоль | `Image2Gdram.Reference` (эталоны, N-28, N-60) | — (PNG — собственный кодировщик, N-39) |
| `OutputSamples` | `tools/OutputSamples/` | `net8.0` | консоль | Core, `TestAssetsGenerator` | — |
| `UiProbe` | `tools/UiProbe/` | `net8.0-windows` | консоль (WPF) | приложение | — |

Проекты `Image2Gdram.Reference` и `Image2Gdram.App.Tests` дополняют структуру раздела 4 `agents.md` (решение N-32). ImageSharp не используется (N-39). `WicImageDecoder` — отдельная сборка `Image2Gdram.Imaging.Wic` (N-41); интерфейс `IImageDecoder` — в Core. Тесты декодера — `Image2Gdram.Imaging.Wic.Tests`, не `App.Tests`. По тому же образцу `WpfGlyphOutlineProvider` вынесен в сборку `Image2Gdram.Fonts.Wpf`, а интерфейс `IGlyphOutlineProvider`, заливка и источник TrueType остаются в Core (N-48); тесты на реальных системных шрифтах — `Image2Gdram.Fonts.Wpf.Tests`. Версии тестовых пакетов — N-38 (MIT и Apache-2.0). По тому же образцу извлечение кадров видео (0.1.17, этап V1) живёт в сборке `Image2Gdram.Video.Mf`: интерфейсы `IVideoDecoder`/`IVideoFrameSource` и типы — в Core (`Image2Gdram.Core.Video`, N-83), реализация на Media Foundation — в `net8.0-windows` без WPF, interop собственный на `[ComImport]` (N-82); тесты на сгенерированных через Sink Writer роликах — `Image2Gdram.Video.Mf.Tests` (N-91).

```mermaid
flowchart LR
    App["image2gdram_converter (net8.0-windows)"] --> Core["Image2Gdram.Core (net8.0)"]
    App --> Wic["Image2Gdram.Imaging.Wic"]
    Wic --> Core
    App --> FontsWpf["Image2Gdram.Fonts.Wpf"]
    FontsWpf --> Core
    App --> VideoMf["Image2Gdram.Video.Mf"]
    VideoMf --> Core
    VideoMfTests["Image2Gdram.Video.Mf.Tests"] --> VideoMf
    VideoMfTests --> Core
    FontsWpfTests["Image2Gdram.Fonts.Wpf.Tests"] --> FontsWpf
    CoreTests["Image2Gdram.Core.Tests"] --> Core
    CoreTests --> Ref["Image2Gdram.Reference"]
    CoreTests --> Tool["TestAssetsGenerator"]
    Tool --> Ref
    WicTests["Image2Gdram.Imaging.Wic.Tests"] --> Wic
    WicTests --> Tool
    AppTests["Image2Gdram.App.Tests"] --> App
    AppTests --> Core
```

### Правила зависимостей

- Core не ссылается на WPF и не содержит строк интерфейса: предупреждения и ошибки Core возвращает кодами с параметрами (`Diagnostic`), текст для пользователя берётся из словаря приложения. Тексты внутри генерируемых файлов (заголовок-комментарий на русском) — часть формата вывода и живут в Core.
- Media Foundation только в `Image2Gdram.Video.Mf` (`net8.0-windows`, без WPF): интерфейсы видео — в Core, ошибки видео — кодами `VideoLoadError` (N-88), текст — из словаря приложения. COM-объекты освобождаются детерминированно в `Dispose`, чтобы файл видео не оставался занятым (N-82).
- ImageSharp нет (N-39, K-05). WIC (`System.Windows.Media.Imaging`) только в `WicImageDecoder` в проекте `net8.0-windows`. Типы шрифтов WPF (`FormattedText`, `GlyphTypeface`) только в `Image2Gdram.Fonts.Wpf`; растеризация контуров — собственный код Core (D-15). Core остаётся `net8.0` без WPF. `TestAssetsGenerator` пишет PNG собственным кодировщиком, без NuGet. Поворот, масштабирование, серое и дизеринг — собственный код над `RgbaImage`.
- `Image2Gdram.Reference` не ссылается на Core и не делит с ним исходники.
- Приложение: MVVM на CommunityToolkit.Mvvm; в code-behind только визуальная логика (мышь в сетке, прокрутка).
- Общие свойства сборки — `Directory.Build.props`: `Nullable=enable`, `ImplicitUsings=enable`, `TreatWarningsAsErrors=true`, `Deterministic=true`; версия 1.0.0, Product «Image2GDRAM Converter».

---

## 2. Конвейер модулей (п. 4.6 ТЗ)

```mermaid
flowchart LR
    File["Файл BMP/PNG/JPEG/GIF"] --> Decoder["IImageDecoder"]
    Decoder --> Frames["DecodedImage: кадры RgbaImage"]
    Frames --> Pipeline["ImagePipeline: шаги 1-5"]
    Pipeline --> Mono["MonoBitmap"]
    Mono --> Overrides["PixelOverrides: шаг 6"]
    Overrides --> Packer["IPacker: шаг 7"]
    Packer --> Bytes["byte array"]
    Bytes --> Generator["IOutputGenerator"]
    Generator --> Doc["OutputDocument: файлы и ByteSpanMap"]
    Sources["IGlyphSource: TTF, лист, импорт"] --> Glyphs["GlyphSet"]
    Glyphs --> FontTable["FontTable: 256 MonoBitmap + ручные правки"]
    FontTable --> Packer
    FontTable --> FontData["FontOutputData"]
    FontData --> Generator
```

Каждый модуль общается с соседями только через типы на стрелках. Новый режим упаковки или формат вывода добавляется новым классом и регистрацией в реестре без правки остальных модулей (раздел 7).

---

## 3. Ядро: пространства имён и ключевые типы

Сигнатуры ориентировочные; окончательные уточняются при реализации и вносятся сюда.

### 3.1. `Image2Gdram.Core.Imaging` — загрузка (этап 2)

**Фактически (этап 2).** Сигнатуры ниже совпадают с кодом. Отличия от черновика этапа 0: код `ImageLoadError.MemoryLimit` (суммарный объём кадров больше 512 МБ, N-41); размер читается своим разбором заголовка, затем WIC копирует пиксели.

- `RgbaImage` — `Width`, `Height`, `Pixels` (прямой RGBA, 8 бит на канал, строки сверху вниз). Пиксели можно задать через `SetPixel`; после передачи в `ImagePipeline` буфер не меняют: конвейер кэширует кадр по ссылке.
- `ImageInfo` — формат, ширина и высота в файле (до EXIF), число кадров.
- `DecodedImage` — `IReadOnlyList<RgbaImage> Frames` одного размера, формат, признак анимации. Размер кадра — уже после EXIF.
- `IImageDecoder` — `ImageInfo Identify(string path)`, `DecodedImage Decode(string path, CancellationToken cancellationToken = default)`.
- `ImageLoadException` — `ImageLoadError` (`TooLarge`, `MemoryLimit`, `Unsupported`, `Corrupted`, `IoError`), путь и необязательные ширина и высота. Пользователь видит фразу словаря по коду (`UserText.ImageLoad`); текст исключения — для разработчика, у `IoError` причина берётся из внутреннего исключения (этап 10).
- `ImageLimits` — сторона 8192 включительно, суммарно не больше 512 МБ RGBA.
- `WicImageDecoder : IImageDecoder` — проект `Image2Gdram.Imaging.Wic` (N-39, N-41). Цветовой профиль не применяется (`IgnoreColorProfile`). Ориентация EXIF — `RotateFlipStep` (N-19, N-41). Кадры GIF собирает собственный код: холст изначально прозрачный, disposal 2 и 3 — N-41; лимит 512 МБ проверяется до выделения холста (N-20). Файл открывается только на чтение и после возврата не занят.

### 3.2. `Image2Gdram.Core.Processing` — обработка, шаги 1–6 п. 4.1.2 (этап 2)

**Фактически (этап 2, шаг 3 заменён N-80).** Классы шагов совпадают с черновиком. Дополнительно: `Binarizer.Create`, `FramePixelOverrides`, `ImagePipeline.Pack` и `RunAndPack` (шаг 7 через `PackerRegistry`). Ошибка «сторона больше 1024» убрана вместе с режимом «по исходному»: ширина и высота всегда 1…1024.

- `ProcessingOptions` (sealed record, `Default`) — фон, поворот, отражения, ширина и высота 1…1024, `Crop` (`CropViewport?`: центр и масштаб; `null` — вписать), алгоритм масштабирования, режим бинаризации, порог. Значения по умолчанию — N-41 и N-80.
- `CropViewport`, `CropGeometry`, `CropWindow` — геометрия фрагмента: вписывание, диапазон k, ограничение центра, окно в ориентированных координатах, перевод старых режимов `FromLegacy` (N-80).
- `OffsetLimits` — `Percent = 80`, `For(side)` возвращает `side * 80 / 100`. На вкладке картинок смещения нет (N-80). Класс остаётся для смещения глифа: абсолютный предел передаёт `TrueTypeOptions.MaxOffset` (±32).
- Шаги, каждый — отдельный класс с явными параметрами:
  - `BackgroundCompositor` — F-06;
  - `RotateFlipStep` — F-07, N-10; им же пользуется декодер для EXIF и `CropGeometry.ToOriented`;
  - `ResizeStep` — окно фрагмента, ближайший сосед или усреднение по площади; доля окна вне кадра входит как фон шага 1 (N-80, D-06);
  - `GrayscaleStep` → `GrayImage` — F-09;
  - `IBinarizer` → `MonoBitmap`: `ThresholdBinarizer`, `FloydSteinbergDitherer`, `AtkinsonDitherer`, `BayerDitherer(4|8)` — F-09, F-10. Выбор — `Binarizer.Create`.
- `ImagePipeline` — `MonoBitmap Run(RgbaImage source, ProcessingOptions options, PixelOverrides? overrides, CancellationToken cancellationToken)`. Кэш промежуточных кадров принадлежит экземпляру и не потокобезопасен: смена порога или режима бинаризации не повторяет масштабирование. `RunAndPack` добавляет шаг 7.
- `PixelOverrides` — разреженный словарь `(x, y) → active`; `Apply` пропускает координаты вне растра; `Entries` идёт по возрастанию y, затем x. `FramePixelOverrides` хранит отдельный набор на кадр GIF (F-11).

### 3.2.1. `Image2Gdram.Core.Editing` — история правок (этап 2, частично)

**Фактически (этап 2).** `IEditAction`, `EditHistory` (глубина 200, N-14), `PixelStrokeAction` (один штрих — одно действие; пустой штрих не записывается). Действие кладётся в историю уже выполненным. **Этап 4:** `GlyphEditAction` — правка символа шрифта через тот же `IEditAction` (раздел 3.5).

### 3.3. `Image2Gdram.Core.Packing` — упаковка, шаг 7 (этап 1)

**Фактически (этап 1).** Сигнатуры ниже совпадают с кодом `src/Image2Gdram.Core/Packing/`.

- `MonoBitmap` (sealed class) — конструктор `(int width, int height)` (обе стороны ≥ 1), `Width`, `Height`, `bool this[int x, int y]` (хранение — `bool[]`, выход за границы — `ArgumentOutOfRangeException`), `ReadOnlySpan<bool> GetRow(int y)`, `Clone()`, `bool ContentEquals(MonoBitmap? other)`.
- Перечисления: `PixelFormat` (`Mono1bpp`; зарезервировано `Rgb565`), `ByteOrder` (`BigEndian`, `LittleEndian`), `PackDirection` (`Horizontal`, `Vertical`), `BitOrder` (`LsbFirst`, `MsbFirst`), `PageTraversal` (`ByPages`, `ByColumns`).
- `PackingOptions` (sealed record, `init`-свойства, `static Default`) — `PixelFormat`, `Direction`, `BitOrder`, `int BitsPerByte` (8 или 6), `PageTraversal`, `bool Invert`, `ByteOrder` (для будущего RGB565). Значения по умолчанию — N-35.
- `BitLocation` — `readonly record struct (int ByteIndex, int Bit)`.
- `IPacker`:
  - `PixelFormat Format { get; }`;
  - `int GetSize(int width, int height, PackingOptions options)`;
  - `byte[] Pack(MonoBitmap bitmap, PackingOptions options)`;
  - `void Pack(MonoBitmap bitmap, PackingOptions options, Span<byte> destination)` — буфер длиной ровно `GetSize` (символ в таблице шрифта);
  - `MonoBitmap Unpack(ReadOnlySpan<byte> data, int width, int height, PackingOptions options)` — длина ровно `GetSize`, с учётом инверсии, биты дополнения игнорируются;
  - `BitLocation Locate(int x, int y, int width, int height, PackingOptions options)`.
- `Mono1bppPacker : IPacker` — F-01…F-04; контракт по неприменимым параметрам и ошибкам — N-36.
- `PackerRegistry` — `static CreateDefault()` (регистрирует `Mono1bppPacker`), `Register(IPacker packer)` (формат берётся из `packer.Format`; повторная регистрация — `InvalidOperationException`), `TryGet(PixelFormat, out IPacker?)`, `Get(PixelFormat)`, `Get(PackingOptions)`, `Formats` (по возрастанию значения перечисления). Незарегистрированный формат — `PackerNotRegisteredException : NotSupportedException` со свойством `Format`.

### 3.4. `Image2Gdram.Core.Output` — генерация вывода (этап 3)

**Фактически (этап 3).** Сигнатуры ниже совпадают с кодом. Отличия от черновика этапа 0: вместо `OutputRequest` — абстрактный `OutputData`; у `OutputFile` нет поля кодировки (текст и уже закодированные байты); `ByteSpanMap` хранит один файл данных и одну длину литерала.

- Перечисления (`OutputEnums.cs`): `OutputFormat` (`CKeilC51`, `CStm32`, `A51Module`, `A51Include`, `Bin`), `OutputEncoding` (`Cp1251`, `Utf8NoBom`), `AsmNumberFormat` (`Hex`, `Binary`), `Stm32ElementType` (`Uint8T`, `UnsignedChar`), `AsmFileExtension` (`A51`, `Asm`), `OutputFileKind` (`CSource`, `CHeader`, `Assembly`, `Binary`), `HeaderField` (поле заголовка в предупреждении о замене символов).
- `OutputOptions` (sealed record) — `Format` (по умолчанию `CKeilC51`), `ArrayName`, `Encoding` (`Cp1251`), `BytesPerLine` (16; допустимо 1…16), `AsmNumberFormat`, `AsmFileExtension`, `Stm32ElementType` (`Uint8T`), `IncludeDate` (`true`), `DateTime? GeneratedAt` (явное время для тестов; иначе текущее).
- `OutputData` (абстрактный: `Packing`, `Preset`, `TotalBytes`, `GetAllBytes()`):
  - `ImageOutputData` — `Width`, `Height`, один кадр или все кадры (`AllFrames`, `FrameCount`, `FrameSize`, `GetFrame(i)`), `ImageSourceInfo` (только имя файла, число кадров исходника, выбранный кадр, с этапа V3 — необязательная `SourcePosition`: метка кадра видео для строки «Источник» по N-90);
  - `FontOutputData` — `CharCount = 256`, `CellWidth`, `CellHeight`, `BytesPerChar`, `GetGlyph(code)`, `FontSourceInfo` (`TrueType`, `Sheet`, `Import`, `Manual`).
- `PresetInfo` — `Named(name, controller)`, `CustomBasedOn(name)`, `Custom` (строка «пресет» заголовка, N-02). Каталог, из которого берутся имя и контроллер, — этап 5 (`PresetCatalog`, `PresetBinding.ToInfo`).
- `IOutputGenerator` — `OutputFormat Format`, `OutputDocument Generate(OutputData data, OutputOptions options)`.
- `OutputGeneratorRegistry` — `CreateDefault()` (пять генераторов), `Register` (повтор — `InvalidOperationException`), `TryGet`, `Get` (нет генератора — `NotSupportedException`), `Formats`, `Generate(data, options)`.
- `OutputDocument` — `Files` (файл данных первым: `.c`, затем `.h`; для A51 и BIN — один файл), `ByteMap`, `Diagnostics`. `OutputFile` — `FileName`, `Kind`, `Text` (для окна кода и буфера обмена; у BIN — hex-дамп), `Content` (байты для записи). `ByteSpanMap` — `FileIndex`, `Length`, `Count`, индексатор `ByteSpan(FileIndex, Start, Length)` — позиция литерала байта в `Text`.
- Генераторы: `GeneratorBase` (проверка имени и `BytesPerLine`, предупреждение D-12 для `CKeilC51`, `A51Module`, `A51Include`) → `CGeneratorBase` → `C51CGenerator`, `Stm32CGenerator`; `A51GeneratorBase` → `A51ModuleGenerator`, `A51IncludeGenerator`; `BinGenerator`.
- Вспомогательные: `HeaderCommentBuilder` (N-02, N-04, N-42), `NumberFormatter` (D-09), `GlyphCommentFormatter` (D-10), `DataLayout` (D-08; строки изображения), `NameValidator` + `ReservedWords` (п. 4.4.2, N-05, N-06), `DefaultNameBuilder` (D-13), `OutputEncoder` (CP1251 своей таблицей, UTF-8 без BOM), внутренний `TextBuilder` (CRLF, финальный CRLF, позиции для карты).
- `OutputWriter` — `GetTargetPaths(document, directory)`, `Save(document, directory, confirmOverwrite, protectedPaths)` → `OutputSaveResult` (`Saved`/`Cancelled`); имена файлов — N-43; запрет записи в исходные файлы — N-18; ошибки — `OutputWriteException` с `OutputWriteError` (`WouldOverwriteSource`, `AccessDenied`, `IoError`).
- Генераторы подключены к обеим вкладкам (этапы 6 и 7).

### 3.5. `Image2Gdram.Core.Fonts` — шрифты (этап 4)

**Фактически (этап 4, часть 1).** Сигнатуры ниже совпадают с кодом `src/Image2Gdram.Core/Fonts/`, `Core/Editing/GlyphEditAction.cs` и `src/Image2Gdram.Fonts.Wpf/`. Они заморожены для второй части этапа (раздел «Этап 4: передача второй части» в [`implementation-plan.md`](implementation-plan.md)). Отличия от черновика этапа 0: вместо класса `Glyph` таблица хранит два слоя `MonoBitmap?` (источник и ручные правки), а `GlyphOrigin` — `None`/`Source`/`Manual` (N-46); `CharRangeSet.Codes` — `IReadOnlyList<int>`; провайдер контуров живёт в отдельной сборке, а не в приложении (N-48).

- `Cp1251` (в `Image2Gdram.Core.Text`, N-45): `char? ToUnicode(byte)` (0x98 → `null`, D-16), `bool TryFromUnicode(char, out byte)`, `bool IsPrintable(byte)` (D-10), `byte[] GetBytes(string)`, `RegisterEncodingProvider()`; **добавлено на этапе 4:** `string GetString(ReadOnlySpan<byte>)` (байт 0x98 → U+0098) и `bool TryFromDecoded(char, out byte)` (обратно, включая U+0098 → 0x98) — для текстового файла импорта и строковых литералов `DB` (N-49).
- `FontCellSize` (sealed record, закрытый конструктор) — только `Cell6x8`, `Cell8x8`, `Cell12x16`; `All`, `TryGet(w, h, out)`, `Get(w, h)` (иначе `ArgumentOutOfRangeException`), `ToString()` → `6x8`.
- `GlyphSet` — результат источника: `Cell`, `Count`, `Codes` (по возрастанию), `Contains`, `MonoBitmap? Get(code)` (копия), `Set(code, bitmap)` (хранит копию; размер равен ячейке, иначе `ArgumentException`).
- `FontTable` — `CharCount = 256`, `Cell`; слой источника и слой ручных правок (D-14, N-27, N-46): `GetGlyph` (действующий растр — правка, иначе источник, иначе пустой), `GetSourceGlyph`, `GetManualGlyph`, `GetOrigin`, `IsManual`, `IsEmpty` (нет активных пикселей), `HasManualEdits`, `ManualCodes`; `ReplaceSource(GlyphSet)` (правки сохраняются), `SetManual`, `RevertToSource`, `ResetAllManual`, `Clone`. Упаковка: `static GetBytesPerChar(cell, packer, options)`, `byte[] Pack(IPacker, PackingOptions)` (символ c — байты `c·N … c·N + N − 1`, F-04), `FontOutputData ToOutputData(packer, options, FontSourceInfo, PresetInfo)` — вход генераторов этапа 3. Все методы возвращают и принимают копии растров.
- `CharRangeSet` — `[Flags] CharRangePreset` (`Latin`, `Cyrillic`, `OtherCp1251`), `CharRangeSet(presets, customCodes)`, `Default` (латиница + кириллица, 161 код), `Codes`, `CustomCodes`, `Contains`, `GetPresetCodes`, `TryParseCustom(text, out codes, out CharRangeParseError?)` (N-13, N-50). 0x98 в предустановленные диапазоны не входит никогда.
- `IGlyphSource` — `FontSourceInfo Info`, `GlyphSourceResult Render(FontCellSize, CharRangeSet, CancellationToken)`; `GlyphSourceResult` — `Glyphs`, `MissingCodes`, `Diagnostics`. Общий контракт трёх источников: TTF, лист, импорт (N-27).
- `GlyphOutline` (контуры из `OutlinePoint`, координаты в пикселях от начала глифа, y вниз, базовая линия y = 0), `FontFaceSpec` (гарнитура, размер 1…64 px, жирный, курсив), `FontMetrics` (подъём и спуск, px), `IGlyphOutlineProvider` (`GetInstalledFamilies`, `TryGetMetrics`, `GetOutline` — `null`, если глифа нет).
- `GlyphOutlineCache` — потокобезопасный кэш контуров и метрик поверх провайдера, LRU на 8 начертаний (N-48): смена смещения, режима, порога, диапазонов и упаковки не обращается к WPF повторно.
- `PolygonRasterizer` — собственная заливка строками развёртки, `FillRule` (`NonZero` для глифов, `EvenOdd` для тестов), `GlyphRenderMode` (`Aliased` — центр пикселя, `Antialiased` — 4×4), `ComputeCoverage`, `Rasterize`, `CoverageToLuma` (D-15, N-47).
- `TrueTypeOptions` (гарнитура, смещение X/Y −32…32 — абсолютная граница API и файла; интерфейс ограничивает смещение 80 % стороны ячейки, N-67, `OffsetLimits`) и `TrueTypeGlyphSource : IGlyphSource` — код → Unicode по CP1251, базовая линия `ComputeBaseline`, растеризация в ячейку, отсутствующие глифы в `MissingCodes` и `GlyphsMissingInFont`, нет гарнитуры — `FontNotFound` (N-23, N-47).
- `GlyphOps` (`Clear`, `Invert`, `Toggle`, `Shift` с `ShiftDirection`, `Fit` — вставка другого размера в левый верхний угол, N-22) и `Core.Editing.GlyphEditAction : IEditAction` (замена ручного слоя одного символа или возврат к источнику; пустое изменение не записывается) — для редактора этапа 7.
- `Image2Gdram.Fonts.Wpf.WpfGlyphOutlineProvider : IGlyphOutlineProvider` — `FormattedText` (`pixelsPerDip = 1.0`, `TextFormattingMode.Ideal`) → `BuildGeometry` → `GetFlattenedPathGeometry(0.01)` → полигоны; глиф проверяется по `GlyphTypeface.CharacterToGlyphMap`; вызовы под блокировкой, работает из любого потока (N-47, N-48).

**Фактически (этап 4, часть 2).** Сигнатуры совпадают с контрактом передачи. Пространство имён листа — `Image2Gdram.Core.Fonts`, импорта — `Image2Gdram.Core.Fonts.Import`. Отдельного класса `FontImporter` нет: раскладку делает `ImportGlyphSource`.

- `SheetOptions` — ячейка листа 1…64, отступы 0…1024, интервалы 0…256, символов в строке 1…256, первый код 0x00…0xFF, порог 0…255.
- `SheetGlyphSource : IGlyphSource` — `RgbaImage` и `SheetOptions`; `FontSourceInfo.Sheet`. Пиксель: белый фон (F-06) и яркость (F-09), активен при `Y < Threshold`. Растр ячейки переносится в левый верхний угол ячейки шрифта (`GlyphOps.Fit`). Коды вне `CharRangeSet` и с началом ячейки за листом не заполняются. Предупреждение `SheetTooSmall` (N-51).
- `TextFileReader` — `GetSyntax`, `Read`, `Decode`; лимит 16 МБ до чтения содержимого; строгий UTF-8 (BOM отбрасывается), иначе `Cp1251.GetString`; файл только на чтение, `FileShare.ReadWrite`.
- `ArrayImportParser.Parse` — массивы C (`{ … }` после `=`) и серии `DB` в порядке файла. Ошибка значения — `ImportedArray.Error` и пустые `Values`; незакрытый комментарий, строка или скобки — `ArrayImportException` (N-52).
- `ImportGlyphSource : IGlyphSource` — `IPacker.Unpack`, символ `c` занимает `c·N … c·N+N−1`. Меньше значений — неполный символ дополняется фоном, коды без байтов не заполняются; больше — лишние отбрасываются. Предупреждение `ImportValueCountMismatch`. Диапазоны не применяются. Массив с ошибкой в конструктор не принимается.

### 3.6. Прочие модули Core (этапы 1–5)

- `Image2Gdram.Core.Editing` — **сделано для штриха пикселей (этап 2) и символа шрифта (этап 4),** см. п. 3.2.1 и 3.5.
- `Image2Gdram.Core.Presets` — **сделано (этап 5, N-53).** `ColorScheme` (`Lcd` / `Oled`), `Preset` (имя, контроллер, размер 1…1024, упаковка, схема, `IsBuiltIn`), `PresetCatalog.Shared` (ресурс `presets.json`, шесть пресетов D-01; «Пользовательский» в каталог не входит), `PresetBinding` и `PresetApplication` (картинка: размер, упаковка и схема; шрифт: упаковка и схема; пустой выбор значения не меняет), `UserPresetStore` (добавить, переименовать, удалить; встроенные неизменяемы), `PresetException`. Поле `ColorScheme` задаётся пресетом и полем «Схема» в конце раздела «Упаковка» (N-81, отмена N-75) и влияет только на цвета предпросмотра.
- `Image2Gdram.Core.Settings` — **сделано (этап 5, N-25, N-53).** `ImageTabParameters`, `FontTabParameters`, `AppSettings` (язык, обе вкладки, пресеты, недавние файлы, папки), `SettingsPathResolver` (`AppContext.BaseDirectory`, иначе `%APPDATA%\ImageIU`), `SettingsService` (атомарная запись; повреждённый файл — умолчания и `SettingsFileReset`), `SettingsException`.
- `Image2Gdram.Core.Projects` — **сделано (этап 5, N-16, N-53; дополнен этапом V3, N-87…N-99).** `ProjectDocument` (`formatVersion` 3, `ImageProjectTab`, `FontProjectTab`), `ProjectSerializer`. JSON через DTO, не через ViewModel: перечисления строками, UTF-8 без BOM. Путь исходника — абсолютный и относительный; при открытии сначала относительный. Нет файла — `ProjectSourceNotFound`, параметры и 256 символов всё равно читаются. Файлы версии 1 принимаются со сменой знака смещения Y (`LegacyMigration`, N-69). С этапа V3 у `ImageProjectTab` есть необязательная `SourcePositionTicks` (кванты 100 нс, только для видео; в DTO — `sourcePositionTicks` с `JsonIgnore(WhenWritingNull)`, между `source` и `edits`; отрицательная — ошибка `Corrupt`); файлы без видео побайтно не меняются.
- `Image2Gdram.Core.Text` — **сделано (этапы 1, 3):** `ProductInfo` (константа «Image2GDRAM Converter 1.0», D-02), `RussianPlural` (`Select`, `Format`, `Bytes`, `Symbols`, `Frames`; D-04), `Cp1251` (N-45).
- `Image2Gdram.Core.Diagnostics` — **сделано (этап 3):** `record Diagnostic(DiagnosticCode Code, DiagnosticSeverity Severity, IReadOnlyList<string> Arguments)`; коды `ArrayExceeds64KForC51`, `NonCp1251CharactersReplaced` (этап 3), `FontNotFound`, `GlyphsMissingInFont` (этап 4, часть 1), `SheetTooSmall`, `ImportValueCountMismatch` (этап 4, часть 2), `SettingsFileReset`, `ProjectSourceNotFound` (этап 5), `VideoPositionBeyondEnd` (этап V3, N-98). Следующие этапы добавляют свои коды в конец того же перечисления.

### 3.7. `Image2Gdram.Core.Video` — видео (этапы V1–V3, функция вне ТЗ 1.0)

**Фактически (этапы V1–V3).** Интерфейсы и типы видео живут в Core, реализация на Media Foundation — в сборке `Image2Gdram.Video.Mf` (`net8.0-windows`, без WPF; N-82, N-83).

- `VideoInfo` (FourCC, ширина/высота после апертуры до поворота, поворот из `MF_MT_VIDEO_ROTATION`, длительность, номинальная частота), `VideoFrame` (`RgbaImage` A = 255, метка, длительность), `VideoOrientation`, `VideoTime.Format` (`mm:ss.fff`, `InvariantCulture`, N-92), `VideoFileSniffer` (бокс `ftyp`, N-93; `IsVideo(span)` и, с этапа V3, `IsVideoFile(path)` — чтение первых 4096 байт, ошибки чтения дают false), `VideoLoadError`/`VideoLoadException` (N-88), `ImageFileFormat.Video`.
- `IVideoDecoder.Open(path)` → `IVideoFrameSource`: `Info`, `ReadFrameAt(position)` (кадр с наибольшей меткой ≤ позиции, N-92), `ReadNextFrame` (следующий после последнего возвращённого, `null` — конец потока), `ReadKeyFrameNear` (переход + один декод). Политика «цель впереди < 2 с — дочитывание без перехода» живёт в реализации `ReadFrameAt` (`MfVideoFrameSource`: `_lastReturned` + отложенный `_pending`-кадр, N-85, N-96).
- `VideoPreviewScaler.Reduce` — уменьшенное превью кадра: длинная сторона ≤ 640, пропорции сохраняются, усреднение по площади с частичным покрытием — собственная детерминированная функция над `RgbaImage` (N-85).
- `VideoFrameCache` — LRU превью по байтам (бюджет 64 МБ, ключ — запрошенная позиция в тиках) плюс последний полноразмерный кадр (N-85, N-96).
- `LatestRequestGate` — «в силе только последний запрос»: `BeginRequest`/`IsLatest`/`Invalidate`, потокобезопасен, тестируется без UI (N-85).

**Аудит V4 (N-100, N-101).** Все пути ошибок видео пройдены кодом: «Открыть...» (`LoadPathAsync` → алерт `UserText.VideoLoad`), «последние файлы» (`OpenRecent`: отсутствующий файл — `Error.RecentMissing`), открытие проекта (`OpenProjectVideo`: ошибка — `LoadUnavailableSource` + строка состояния), диалог выбора кадра (ошибка декодирования — `ErrorText`, «Взять кадр» блокируется). Маппинг HRESULT в `MfErrors` покрыт тестами `MfErrorsTests`, полнота `UserText.VideoLoad` — тестами `VideoErrorTextTests`; `CodecMissing` без известного FourCC показывает отдельную фразу `Error.Video.CodecMissingUnknown` (N-100).

---

## 4. Приложение WPF (этапы 6–8)

**Фактически (этап 6).** Оболочка и вкладка «Конвертер картинок» собраны. Отличия от черновика ниже: отдельные `PackingOptionsViewModel` и `OutputOptionsViewModel` не заводились — их поля живут в `ImageConverterViewModel` и, с этапа 7, в `FontGeneratorViewModel`.

**Фактически (этап 7).** Вкладка «Генератор шрифтов» собрана. `FontSession` удалён: его место занял `FontGeneratorViewModel`. Окно кода общее через `ICodeSurface`.

**Фактически (этап 8).** Производительность, надёжность, валидация и DPI:

- `Services/UnhandledExceptionReporter` — три глобальных обработчика (N-56); `App` создаёт его до окна и подписывает на `DispatcherUnhandledException`, `TaskScheduler.UnobservedTaskException`, `AppDomain.UnhandledException`. Сообщение — в потоке интерфейса; запасной путь — `MessageBox`.
- `MainViewModel` получает фабрику `Func<IRecalcScheduler>`: у каждой вкладки свой `RecalcScheduler` (N-58).
- `GridScale.cs`: `DevicePixels` — перевод единиц WPF в пиксели экрана; `PixelGridControl`, `GlyphTableControl`, `StringPreviewControl` считают точки в пикселях экрана и пересчитываются в `OnDpiChanged` (N-57). В `PixelGridControl` растр и сетка выровнены в одном центрированном контейнере.
- `WindowFit` и `MainWindow.FitToMonitor`: минимум 1024×680 и размер окна ограничиваются рабочей областью монитора (Win32 `MonitorFromWindow`/`GetMonitorInfo`), окно центрируется.
- `Resources/Shared.xaml` — общий словарь приложения: строки, конвертер, стиль `TextBox` с подсказкой ошибки (N-59). `App.xaml` и `tools/UiProbe` подключают его; `LocalizationService` читает вложенные словари рекурсивно.
- `CodeView` сравнивает новый текст со строкой, показанной последней, а не с `TextEditor.Text` (тот собирает 800 КБ при каждом наведении).
- Валидация: поля скрытого источника не блокируют вывод; возврат поля к прежнему значению снимает блокировку (N-59).
- `tools/UiProbe` (`net8.0-windows`, консоль): `perf` — замеры п. 5.1 на настоящем окне, `dpi` — разметка и отрисовка окна 1024×680 при 100–200 % с поиском обрезанных элементов; отчёт и PNG в `artifacts/ui-probe/`.

**Фактически (этап 10).** Исправления финальной проверки (`docs/audit.md`):

- `MainViewModel.CloseRequested`: команда «Выход» просит окно закрыться, `MainWindow` вызывает `Close()`, поэтому закрытие всегда идёт через `TryClose` и «Отмена» в запросе сохранения работает (N-63). Конструктор `MainViewModel` получил необязательный параметр `startupNote` — сообщение для строки состояния при запуске.
- `ImageConverterViewModel.SourceFiles` и `FontGeneratorViewModel.SourceFiles` — исходники вкладки; `OtherSourceFiles` связывает вкладки в `MainViewModel`, и `OutputWriter` получает исходники обеих вкладок (N-62).
- `LocalizationService.LoadExternal` вместо `TryLoadExternal`: возвращает `LanguageLoadResult` (`BuiltIn`, `Loaded`, `NotFound`, `InvalidName`, `Broken`), не бросает исключений при испорченном файле; `App` передаёт текст `UserText.Language` в `MainViewModel` (N-61).
- Выбор пресета на вкладке картинок сохраняет признак автоматического имени и пересчитывает имя по новому размеру (N-63).

**Фактически (этапы V1–V3, видео вне ТЗ 1.0).** Открытие видео через общий «Открыть...» (распознавание по `ftyp`, N-93): `ImageConverterViewModel.LoadPathAsync` маршрутизирует файл в `IVideoDecoder`, кадр проходит конвейер как однокадровый `DecodedImage(ImageFileFormat.Video, …)`. Диалог выбора кадра (N-84, N-85, N-96): `VideoFramePickerViewModel` (ползунок по длительности, поле времени `mm:ss.fff` с валидацией, кнопки «кадр назад/вперёд» и «±1 с», превью из `VideoFrameCache`, «Взять кадр»/«Отмена»; декодирование в рабочем потоке с отменой предыдущего запроса и шлюзом `LatestRequestGate`, через `RecalcScheduler` не идёт), `Views/VideoFramePickerWindow` (в code-behind только драг ползунка: начало/конец — командами `BeginScrub`/`EndScrub`, во время драга ключевые кадры, после отпускания точный кадр), `IDialogService.PickVideoFrame(source, start)` (источник остаётся у вкладки и ею освобождается). На вкладке картинок кнопка «Кадр видео...» и время кадра (`IsVideo`, `VideoTimeText`) видны только для видео; диалог открывается и сразу после открытия видео (отмена оставляет кадр 0, N-84); `ReplaceVideoFrame` сохраняет прямоугольник фрагмента (N-80) и параметры, правки сбрасываются через `ConfirmStep` (N-54). Строки — только в `Strings.ru-RU.xaml`. `MainViewModel` получает `IVideoDecoder` последним необязательным параметром и хранит его в поле `_videoDecoder` (с этапа V3).

**Фактически (этап V3, N-87…N-99).** Позиция кадра видео сохраняется в проекте `.iiu` (`sourcePositionTicks`, только для видео) и восстанавливается при открытии: `MainViewModel.OpenProjectFile` ветвится по `VideoFileSniffer.IsVideoFile`, открывает ролик через `_videoDecoder` и подключает кадр на сохранённой позиции методом `ImageConverterViewModel.AttachVideoFrame` — без диалога выбора кадра и без сброса прямоугольника; чтение синхронное, как WIC в соседней ветке. Позиция наружу — `VideoPositionTicks` (метка текущего кадра `_videoFrameTimestamp`, иначе восстановленная `_restoredVideoPositionTicks`); в файл пишется метка текущего кадра (N-96). Позиция за концом (`запрошено > Info.Duration`) — последний кадр и предупреждение `DiagnosticCode.VideoPositionBeyondEnd` в строке состояния (ключ `Diag.VideoPositionBeyondEnd`). Когда исходник проекта не открылся (нет файла, ошибка декодера, нет видеодекодера), вкладка переходит в состояние `LoadUnavailableSource(path, position)`: пикселей нет, но путь, прямоугольник, отложенное наследие, правки и позиция сохраняются для повторного сохранения проекта; ветка изображения при открытии проекта освобождает прежний источник видео (`DisposeVideoSource` публичный). Время кадра попадает в заголовок-комментарий (N-90): `PreviewRequest.SourcePosition` ← `_videoFrameTimestamp` в `Capture`, `Compute` передаёт его в `ImageSourceInfo.SourcePosition`, `HeaderCommentBuilder` пишет «Источник: clip.mp4, mm:ss.fff»; для остальных источников вывод не меняется.

Сделано на этапе 7:

- `FontGeneratorViewModel`: источник (TrueType, лист, импорт, ручное рисование), диапазоны, упаковка, вывод, пересчёт через `RecalcScheduler`. С 0.2.0 в интерфейсе вкладки шрифтов пресета нет (N-104): ячейка выбирается списком «Ячейка» в разделе «Размер», упаковка и схема задаются вручную в разделе «Упаковка»; ViewModel по-прежнему читает и пишет привязку пресета из `settings.json` и `.iiu`. Ручные правки не затираются при перерисовке TrueType и листа (D-14). Смена ячейки и импорт спрашивают подтверждение, если правки есть (N-55).
- `GlyphEditorViewModel`: штрих, очистка, инверсия, сдвиг, копирование и вставка, возврат к источнику. История — `EditHistory` и `GlyphEditAction`.
- `GlyphTableControl`: таблица 16×16 одним растром, подписи полубайтов, пустая ячейка обведена, ручная отмечена уголком.
- `StringPreviewControl` и `StringPreviewMap`: строка в масштабе 1…8; знак вне CP1251 — пустая ячейка с рамкой (N-30). Масштаб хранится в `FontTabParameters.PreviewScale`.
- `ImportDialog`: при нескольких массивах выбор, ячейка и упаковка раскладки (N-21). Один массив берётся сразу.
- `GlyphClipboard`: свой формат логических пикселей и текст `#`/`.` (N-22).

Сделано на этапе 6:

- `App` регистрирует CP1251, три обработчика необработанных исключений и показывает причину. `app.manifest` — `PerMonitorV2`. Просмотр при 100–200 % и замеры времени — сделаны на этапе 8.
- Словарь `Resources/Strings.ru-RU.xaml`. Код берёт фразы через `ILocalizationService`. Дополнительный словарь — `Languages\<язык>.xaml` рядом с программой (с этапа 10 — `LoadExternal`, N-61).
- `MainViewModel`: проект `.iiu`, запрос «Сохранить / Не сохранять / Отмена» (N-15), запись `settings.json` через секунду и при выходе.
- `ImageConverterViewModel`: шаги 1–5, упаковка, вывод, пресеты, кадр GIF, правки и undo/redo, прямоугольник фрагмента (N-80). Пересчёт — `RecalcScheduler` (пауза 40 мс, отмена предыдущего). В тестах — `ImmediateRecalcScheduler`. С 0.1.18 список кадров GIF без подписи «Кадр»; пока исходник не открыт, окно кода пустое (N-102). С 0.1.19 `ClipboardService` повторяет запись в буфер и не считает ошибкой `CLIPBRD_E_CANT_OPEN`, если данные уже скопированы (N-103).
- `SourceCropControl`: исходник и прямоугольник фрагмента в `OnRender`. Вид вписывает объединение картинки и прямоугольника; на время перетаскивания масштаб вида заморожен.
- `PixelGridControl`: один `WriteableBitmap`, масштаб 1…32 и «по размеру окна», линии сетки (N-54), мышь. `CodeView` на AvalonEdit подсвечивает байт по `ByteSpanMap`.
- Диалоги, файлы и буфер — за интерфейсами, в тестах подменяются.

Черновик этапа 0 (ниже) — целевое описание; фактическое состояние — абзацы выше. Отдельных `PackingOptionsViewModel` и `OutputOptionsViewModel` по-прежнему нет.

```
src/image2gdram_converter/
  App.xaml(.cs)            регистрация CP1251, глобальные обработчики исключений, загрузка словаря
  app.manifest             PerMonitorV2
  Views/                   MainWindow, ImageConverterView, FontGeneratorView, диалоги
  ViewModels/              MVVM (CommunityToolkit.Mvvm)
  Controls/                PixelGridControl, SourceCropControl, GlyphTableControl, CodeView, TextBoxCommit
  Services/                диалоги, файлы, буфер обмена, локализация, пересчёт
  Resources/Strings.ru-RU.xaml   встроенный словарь строк
Languages/ (рядом с exe)   дополнительные словари, выбираются в settings.json
```

- ViewModels: `MainViewModel` (вкладки, проект, закрытие с запросом N-15), `ImageConverterViewModel`, `FontGeneratorViewModel`, `GlyphEditorViewModel`, `PackingOptionsViewModel`, `OutputOptionsViewModel`, `PresetSelectorViewModel` («Пользовательский (на основе …)», N-26). Валидация — `ObservableValidator` (`INotifyDataErrorInfo`).
- Сервисы (интерфейсы — для тестов `App.Tests`): `IDialogService` (подтверждения), `IFileDialogService` (открытие исходников и проектов, сохранение проекта и `PickSaveOutput` через `SaveFileDialog`; `ShellFolderDialog` удалён), `OutputSaveFlow` (цикл выбора пути сохранения, проверка имени массива и синхронная перегенерация, N-71), `IClipboardService`, `ILocalizationService` (строки по ключу из словаря), `RecalcScheduler` (debounce 30–50 мс, отмена предыдущего пересчёта через `CancellationToken`, выполнение в фоне, результат — в UI-поток).
- `PixelGridControl` — рисование в `WriteableBitmap` (не элемент на пиксель), `BitmapScalingMode=NearestNeighbor`, масштаб 1–32 и «по размеру окна» (N-24), линии сетки и толстые линии через 8 или 6 пикселей по направлению упаковки, подсказка через `IPacker.Locate`, рисование ЛКМ/ПКМ (N-08), события штриха для `EditHistory`.
- `GlyphTableControl` — 16×16 с подписями кодов; пустые и изменённые вручную символы различимы.
- `CodeView` — AvalonEdit только для чтения, моноширинный шрифт, подсветка диапазона по `ByteSpanMap`; строка имён файлов (`ShowCodeFiles`, видна и при одном файле) с кнопками копирования и сохранения; подвкладки `.c`/`.h`, одно имя для A51 и BIN, hex-дамп для BIN (N-17, N-66, N-72).
- `TextBoxCommit` — attached-свойства `Command`, `CommandParameter` и `Flush` на `TextBox`. По Enter и при потере фокуса сразу передаёт текст привязки, не дожидаясь задержки 400 мс. Если задана команда, она выполняется: поля смещения X/Y так возвращают последнее допустимое значение (N-65). `Flush` делает только передачу текста, без команды: так кнопки порога и команда «Сохранить Код» видят значение, набранное раньше задержки (N-68, N-71).
- Команды порога `DecreaseThreshold` / `IncreaseThreshold`, `DecreaseGlyphThreshold` / `IncreaseGlyphThreshold`, `DecreaseSheetThreshold` / `IncreaseSheetThreshold` пишут в публичный сеттер с шагом 1 в диапазоне 0…255 (N-68). Кнопки порога — `RepeatButton` со стилями `ThresholdStepButton`, `ThresholdDecreaseButton` и `ThresholdIncreaseButton` и векторными геометриями стрелок в `Resources/Shared.xaml`; `Delay` и `Interval` привязаны к соответствующему `Slider` (`LargeChange="1"`, N-73).
- `WpfGlyphOutlineProvider` — **не в приложении, а в сборке `Image2Gdram.Fonts.Wpf`** (раздел 3.5, N-48); приложение создаёт его и `GlyphOutlineCache` и передаёт в `TrueTypeGlyphSource`. `App.OnStartup` регистрирует провайдер кодовых страниц (D-16, N-49).

---

## 5. Поток пересчёта

```mermaid
sequenceDiagram
    participant UI as ViewModel
    participant Sch as RecalcScheduler
    participant Core as Core
    UI->>Sch: параметр изменён
    Sch->>Sch: debounce, отмена предыдущего токена
    Sch->>Core: ImagePipeline.Run в фоне
    Core-->>Sch: MonoBitmap
    Sch->>Core: IPacker.Pack и IOutputGenerator.Generate
    Core-->>Sch: OutputDocument
    Sch-->>UI: обновить сетку, код, предупреждения
```

Смена только параметров упаковки или вывода начинает пересчёт с шага упаковки (кэш `MonoBitmap` и кэш контуров глифов).

**Фактически (этап 8).** Схема совпадает с кодом. Уточнения: у каждой вкладки свой планировщик; пауза 40 мс; новый запуск отменяет токен предыдущего, расчёты идут по одному (семафор), результат с устаревшим номером отбрасывается; ошибка расчёта приходит в поток интерфейса (`RecalcSchedulerTests`). Замеры п. 5.1 (`tools/UiProbe perf`, Release): 240×128 — медиана 48–56 мс; 1024×1024 — 77–94 мс; таблицы шрифтов — 46–62 мс; максимум по всем сценариям — 160 мс (журнал этапа 8 в `implementation-plan.md`).

---

## 6. Хранение данных

Сделано на этапе 5 (N-16, N-25, N-53). ViewModel напрямую не сериализуются.

- Встроенные пресеты — ресурс `Presets/presets.json` в Core (D-01). Пользовательские — массив в `settings.json`.
- `settings.json` — рядом с программой (`AppContext.BaseDirectory`) или, если туда нельзя записать файл, в `%APPDATA%\ImageIU\settings.json`. Версия формата 3. Версия 1 сначала меняет знак смещения Y (N-69), затем версии 1 и 2 переводятся в прямоугольник (N-80).
- Проект `.iiu` — JSON UTF-8 без BOM, `formatVersion` 3. Версия 1 принимается со сменой знака смещения Y, затем так же, как версия 2, получает прямоугольник фрагмента (N-80). В файле обе вкладки, параметры, правки пикселей и все 256 символов. Поля `cropCenterX`, `cropCenterY`, `cropScale` пустые — вписать. Старые `sizeMode`, `fit`, `alignment`, `offsetX`, `offsetY` только читаются и в новую запись не попадают. С этапа V3 у вкладки картинок есть необязательное `sourcePositionTicks` (позиция кадра видео, кванты 100 нс, `JsonIgnore(WhenWritingNull)`, N-87): пишется только для видеоисточника, файлы без видео побайтно не меняются, отрицательное значение — ошибка `Corrupt`.
- Порядок полей в JSON — порядок свойств DTO. Списки, у которых есть естественный порядок (коды, кадры, точки), пишутся в этом порядке. `Dictionary` для файла не используется.

---

## 7. Расширяемость

- **Новый режим упаковки:** класс `IPacker` со своим `Format` + `PackerRegistry.Register(packer)` (проверено тестом `ValidationAndRegistryTests.New_packer_is_added_by_registration_only`). Для RGB565 в `PackingOptions` уже есть `PixelFormat` и `ByteOrder`; монохромный упаковщик их игнорирует (п. 4.6). В интерфейсе 1.0 цветные режимы не показываются.
- **Новый формат вывода:** класс `IOutputGenerator` + регистрация в `OutputGeneratorRegistry`; конвейер и упаковщик не меняются (проверено тестом `OutputBehaviourTests.New_format_is_added_by_registration_only`).
- **Новый язык интерфейса:** файл словаря в папке `Languages\` рядом с exe и параметр языка в `settings.json`, без пересборки.
- **Декодер изображений:** выбранная реализация — `WicImageDecoder` на WIC (N-39), не запасной вариант. Другой декодер добавляется новой реализацией `IImageDecoder` без правки конвейера.

---

## 8. Тесты и инструменты

- `Image2Gdram.Core.Tests`: упаковщик (16 комбинаций, контрольные примеры F-05, `Locate`, `Unpack(Pack(b))`, сравнение с Reference), конвейер и тестовые изображения приложения Б, генераторы вывода (папки `Output/` и `Text/`: золотые тесты В.1–В.4, карта байтов, кодировки, CRLF, детерминизм, имена, запись файлов), ядро шрифтов (папка `Fonts/`: заливка против независимого числа обхода, суперсэмплинг, источник TTF на поддельном провайдере `FakeOutlineProvider`, таблица против Reference, диапазоны, правка символа, лист `SheetGlyphSourceTests`, импорт `ArrayImportParserTests`, `TextFileReaderTests`, `ImportGlyphSourceTests`, сквозной путь `FontSourceIntegrationTests`), пресеты, настройки и проекты (этап 5: `PresetCatalogTests`, `UserPresetStoreTests`, `SettingsServiceTests`, `ProjectSerializerTests`).
- `Image2Gdram.Fonts.Wpf.Tests` (**этап 4**): свойства растеризации реальными системными шрифтами (Arial, Consolas, Courier New) — метрики, базовая линия, отсутствующие глифы, повторяемость между потоками, начертания, порог; без побайтных сравнений.
- `tools/OutputSamples` (**сделано, этап 3**; `net8.0`, ссылки на Core и `TestAssetsGenerator`): `OutputSamples <папка>` пишет вывод всех форматов (`stm32`, `stm32_uchar`, `stm32_utf8`, `c51`, `a51_module`, `a51_include`, `bin`) для тестовых изображений, спрайта, анимации и шрифтов 6×8, 8×8, 12×16, дата отключена. Нужен `compile-check.ps1` и для ручного просмотра. Тесты `WicImageDecoder` — в `Image2Gdram.Imaging.Wic.Tests` (N-39).
- `Image2Gdram.App.Tests` (**этапы 6–7**): смена пресета → «Пользовательский (на основе …)», сброс правок с подтверждением и откатом, undo/redo, подсказка байта, валидация ширины, запрос при закрытии, автосохранение настроек, ключи словаря, вкладка шрифтов; сервисы подменяются заглушками. **Этап 8:** глобальные обработчики и планировщик на отдельном STA-потоке с диспетчером (`StaDispatcher`), валидация всех полей, пиксели экрана и размер окна (`DpiTests`), время расчёта (`PerformanceTests`, без параллельного запуска). **Этап 10:** кадры GIF, копирование и сохранение кода, пользовательские пресеты, предупреждение 64 КБ, «Выход», защита исходников обеих вкладок, восстановление настроек и проекта, внешний словарь. **Этапы V1–V2 (видео):** `VideoOpenTests` (маршрутизация `ftyp` в видеодекодер, алерт `CodecMissing` с FourCC, `NotAvailable` без декодера, освобождение источника, диалог при открытии — отмена оставляет кадр 0, перевыбор сохраняет прямоугольник и параметры, отказ/согласие на сброс правок, доступность команды только для видео) и `VideoFramePickerViewModelTests` на поддельном источнике (в силе только последний запрос, отмена, ключевые кадры при драге и точный кадр после отпускания, кэш превью без повторного декодирования, валидация поля времени и разблокировка, ошибка декодирования, `Shutdown`). **Этап V3:** `VideoProjectTests` на поддельном декодере (цикл «сохранить → загрузить» с восстановлением позиции, прямоугольника и побайтным повторным сохранением; старый файл v3 без поля открывается на кадре 0 без диалога; позиция за концом — последний кадр и предупреждение; отсутствующий файл и ошибка открытия — параметры, правки, путь и позиция сохраняются; видео в «последних файлах» и переоткрытие оттуда); поддельные `FakeVideoSource`/`FakeVideoDecoder` общие в `TestDoubles.cs`. **Этап V4:** `VideoErrorTextTests` — каждый код `VideoLoadError` даёт свою фразу словаря через `UserText.VideoLoad`, `CodecMissing` с FourCC и без (N-100), `TooLarge` с размерами, `IoError` с причиной (N-101).
- `tools/UiProbe` (**этап 8**, дополнен этапом V2; `net8.0-windows`, ссылки на приложение и `Image2Gdram.Video.Mf`): `UiProbe [all|perf|dpi|perf-video] [папка]` — замеры п. 5.1 на настоящем окне, снимки окна 1024×680 при 100–200 % с поиском обрезанных элементов (включая диалог выбора кадра, этап V2) и замеры декодирования кадров видео на сгенерированных роликах 1080p/4K (`perf-video`: ключевой и точный кадр в середине GOP, N-85, N-94, N-97). Исходники генератора роликов общие с `Image2Gdram.Video.Mf.Tests` (подключаются в csproj). По умолчанию пишет в `artifacts/ui-probe/`.
- `Image2Gdram.Video.Mf.Tests` (**этапы V1–V2**, дополнен V4; `net8.0-windows`, ссылки на Core и Video.Mf): ролики H.264 генерируются в рантайме через Sink Writer (N-91; `VideoGenerator`, `TestFrames`, `SharedVideo`). V1: точные кадры 0/1/45/89, цветной маркер углов (stride, порядок строк, BGRA), A = 255, позиция за концом, ошибки (`Unsupported`/`Corrupted`/`IoError`), файл свободен после `Dispose`, `FrameCopyTests` (±pitch/±stride, апертура). V2 (`MfVideoFrameSourceTests`): последовательность `ReadNextFrame` и `null` в конце потока, `ReadKeyFrameNear` на ролике с заведомыми ключевыми кадрами дефолтного GOP 3 с (N-97) — один декод и один переход (`DecodedCount`/`SeekCount`), быстрый путь < 2 с без перехода, overshoot-кадр, связка «ключевой кадр при драге → точный без нового перехода», правило «метка ≤ позиции» между кадрами. V4 (`MfErrorsTests`): каждая ветка маппинга HRESULT→`VideoLoadError` в `MfErrors`, включая сохранение FourCC и неизвестный HRESULT → `Unsupported` (N-101). Оба класса в коллекции «Video» — тесты не идут параллельно (тест исключительного доступа к файлу).
- `Image2Gdram.Reference`: наивная упаковка «по определению» (F-01…F-04) — источник эталонов.
- `TestAssetsGenerator`: **сделано (этапы 2 и 9)**. Этап 2 — `testdata/test_pattern_240x128.png`, `testdata/test_pattern_128x64.png`, `testdata/test_sprite_13x11.png` (раскладка N-40), встроенный шрифт 5x7, PNG своим кодировщиком. На этапе 4 у `PngWriter` добавлена перегрузка записи монохромного PNG. Этап 9 — листы `font_sheet_6x8.png`, `font_sheet_8x8.png`, `font_sheet_12x16.png` (растр 5x7, N-60) и `testdata/reference/` (`.bin`, `.c`, `index.md`) через `ReferencePacker`. Проект ссылается на `Image2Gdram.Reference` и по-прежнему не ссылается на Core.
- `tools/compile-check.ps1` (**сделано, этап 3**): запускает `OutputSamples` в `artifacts/compile-check/` (папка в `.gitignore`); при наличии `gcc`/`clang`/`arm-none-eabi-gcc` компилирует вывод STM32 с `-std=c99 -Wall -Wextra -pedantic -Werror -c` и вывод C51 с `-Dcode=`; иначе сообщает и пропускает с кодом 0 (на этой машине компиляторов нет).

---

## 9. Сборка и поставка

**Фактически (этап 9).**

- `README.md` — назначение, сборка, тесты, публикация, лицензии. ImageSharp не используется.
- `build.ps1` — `dotnet build -c Release` и `dotnet test -c Release --no-build`.
- `publish.ps1` — `dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true` в `publish/` (папка в `.gitignore`).
- `run.ps1` — для разработки: закрывает копию из `publish/` (`CloseMainWindow`, ожидание 15 с, `Kill` только с `-Force`), при `-Clean` выполняет `dotnet clean`, при `-Test` — `build.ps1`, затем `publish.ps1` и запуск exe.
- `app.manifest` запрашивает `asInvoker`: опубликованный exe не требует прав администратора.
- Документы раздела 9 ТЗ: `docs/user_guide.md`, `docs/output_formats.md`, `docs/pmi.md`.
- Тестовые материалы: изображения приложения Б, три листа шрифтов, `testdata/reference/` (N-60). Сравнение с ядром — `ReferenceFileTests`.

---

## 10. Состояние реализации

Состояние после этапа 10 (проверено 2026-10-07: `dotnet build --no-incremental` Debug и `dotnet build -c Release --no-incremental` — 0 ошибок, 0 предупреждений; `dotnet test` Debug и Release — 2534 из 2534, из них 2351 в `Image2Gdram.Core.Tests`, 141 в `Image2Gdram.App.Tests`, 17 в `Image2Gdram.Fonts.Wpf.Tests` и 25 в `Image2Gdram.Imaging.Wic.Tests`). Построчная проверка требований — `audit.md`.

Состояние после доработки 0.1.17 (этапы V1–V4, проверено 2026-12-20: Debug и Release `--no-incremental` — 0/0; `.\build.ps1` — 2866 тестов, все зелёные: 2472 в `Image2Gdram.Core.Tests`, 311 в `Image2Gdram.App.Tests`, 41 в `Image2Gdram.Video.Mf.Tests`, 17 в `Image2Gdram.Fonts.Wpf.Tests`, 25 в `Image2Gdram.Imaging.Wic.Tests`). Добавлена функция вне ТЗ 1.0 — извлечение кадров из видео; формат `.iiu` остаётся версии 3, `settings.json` не менялся, вывод для не-видео источников не изменился.

Состояние после доработки 0.1.19 (N-103): копирование в буфер обмена повторяет запись при занятости и не показывает ошибку, если данные уже скопированы.

| Модуль | Состояние |
|---|---|
| Структура решения | **сделано (этапы 1–9):** `image2gdram_converter.sln` (папки `src`, `tests`, `tools`; 12 проектов), `Directory.Build.props`; приложение в `src/image2gdram_converter/`; `tools/compile-check.ps1`; `README.md`, `build.ps1`, `publish.ps1`, `run.ps1` |
| Core: Packing | **сделано (этап 1):** раздел 3.3 |
| Core: Text | **сделано (этапы 1, 3):** `ProductInfo` (D-02), `RussianPlural` (D-04), `Cp1251` (D-16, N-45) |
| Core: Imaging, Processing, Editing | **сделано (этап 2):** разделы 3.1, 3.2 и 3.2.1. Декодер WIC — отдельный проект, не часть Core |
| Core: Output | **сделано (этап 3):** раздел 3.4; подключено к обеим вкладкам (этапы 6–7) |
| Core: Diagnostics | **сделано (этап 3):** `Diagnostic` (раздел 3.6). Ошибка конвейера по-прежнему свой код у `PipelineException`. Коды этапа 5: `SettingsFileReset`, `ProjectSourceNotFound`; этапа V3: `VideoPositionBeyondEnd` |
| Core: Fonts | **сделано (этап 4):** раздел 3.5 — таблица 256 символов, диапазоны, источник TTF, заливка, кэш контуров, операции и правка символа, лист символов, импорт массивов C и A51 |
| `src/Image2Gdram.Fonts.Wpf` | **сделано (этап 4):** `WpfGlyphOutlineProvider` (D-15, N-48) |
| Core: Presets, Settings, Projects | **сделано (этап 5):** раздел 3.6. Автосохранение и проект — на обеих вкладках; список пресетов с 0.2.0 только на вкладке картинок (N-104), ViewModel шрифта по-прежнему читает и пишет привязку пресета в `settings.json` и `.iiu`. У шрифта в параметрах ещё масштаб строки `previewScale` (N-55). Этап V3: `sourcePositionTicks` в проекте (N-87), `settings.json` не менялся |
| Core: Video | **сделано (этапы V1–V4, вне ТЗ 1.0):** раздел 3.7 — типы видео, `IVideoDecoder`/`IVideoFrameSource` (`ReadFrameAt`/`ReadNextFrame`/`ReadKeyFrameNear`), `VideoPreviewScaler`, `VideoFrameCache`, `LatestRequestGate`, `VideoFileSniffer.IsVideoFile` (V3); аудит надёжности V4 (N-100, N-101) |
| `src/Image2Gdram.Video.Mf` | **сделано (этапы V1–V4):** `MfVideoDecoder`/`MfVideoFrameSource` на собственном `[ComImport]`-interop (N-82); переход к ключевому кадру, дочитывание вперёд, быстрый путь < 2 с без перехода и отложенный overshoot-кадр (N-85, N-96), строки по знаку stride, BGRA→RGBA, апертура, поворот (N-89); маппинг HRESULT в `MfErrors` покрыт тестами (V4) |
| Приложение WPF | **обе вкладки (этапы 6–7):** раздел 4. Окно 1024×680, словарь строк, сетка, окно кода, правки, undo/redo, подсветка байта, генератор шрифтов. Запускается. **Этап 8:** обработчики исключений, свой планировщик у вкладки, точки в пикселях экрана, окно в рабочей области монитора, подсказка ошибок полей; замеры п. 5.1 выполнены. **Этап 10:** «Выход» через `CloseRequested`, исходники обеих вкладок защищены, `LoadExternal` для словаря языка |
| `src/Image2Gdram.Imaging.Wic` | **сделано (этап 2):** `WicImageDecoder`, разбор заголовка до копирования пикселей, сборка кадров GIF |
| `tests/Image2Gdram.Reference` | **сделано (этап 1):** `ReferencePacker`, `RefOptions.AllCombinations` (16 комбинаций), без ссылки на Core (N-28, N-37) |
| `tests/Image2Gdram.Core.Tests` | **упаковка, конвейер, генераторы, шрифты, пресеты, настройки и проекты; листы шрифтов (этап 9); вывод при разных культурах (этап 10); видео Core (V1–V2):** 2472 теста |
| `tests/Image2Gdram.Imaging.Wic.Tests` | **сделано (этапы 2, 4, 9 и 10):** 25 тестов — декодер, PNG-лист, побайтное сравнение с `testdata/reference`, в том числе путь программы от PNG до BIN |
| `tests/Image2Gdram.Fonts.Wpf.Tests` | **сделано (этап 4):** 17 тестов на системных шрифтах |
| `tests/Image2Gdram.Video.Mf.Tests` | **сделано (этапы V1–V2, аудит V4):** 41 тест — декодер на сгенерированных роликах, источник кадров, копирование кадров, маппинг HRESULT (`MfErrorsTests`) |
| `tests/Image2Gdram.App.Tests` | **сделано (этапы 6–8, 10 и V1–V4, 0.1.18–0.1.19):** 320 тестов: сценарии ViewModel, словари, обработчики исключений, планировщик, валидация, DPI, время; видео — `VideoOpenTests`, `VideoFramePickerViewModelTests`, `VideoProjectTests`, `VideoErrorTextTests` (V4); повтор записи в буфер — `ClipboardRetryTests` (N-103) |
| `tools/UiProbe` | **сделано (этап 8, дополнен V2):** замеры п. 5.1 (`perf`), снимки при 100–200 % (`dpi`, включая диалог выбора кадра) и замеры декодирования кадров видео (`perf-video`) |
| `tools/TestAssetsGenerator` | **сделано (этапы 2 и 9):** три PNG приложения Б, три листа шрифтов, `testdata/reference/` через `ReferencePacker` |
| `tools/OutputSamples`, `tools/compile-check.ps1` | **сделано (этап 3):** образцы вывода и дымовая компиляция; на этой машине компиляция пропускается — компиляторов нет |
