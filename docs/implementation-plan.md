# План реализации «Image2GDRAM Converter» 1.0

Файл состояния проекта (раздел 3 `agents.md`). Здесь записаны текущий этап, статусы этапов по таблице раздела 13 `agents.md`, результаты последних сборок и тестов, блокеры и оставшаяся работа. Следующая сессия начинает работу с этого файла, история чата для этого не нужна.

Связанные файлы состояния:

- [`requirements_checklist.md`](requirements_checklist.md) — каждый пункт ТЗ: где реализуется и чем проверяется;
- [`decisions.md`](decisions.md) — решения по неоднозначностям ТЗ и вопросы к заказчику;
- [`architecture.md`](architecture.md) — фактическая структура решения и целевая архитектура.

---

## Текущее состояние

| Параметр | Значение |
|---|---|
| Последний завершённый этап | 10 — «Финальная проверка» (`completed`); все этапы раздела 13 завершены; доработка 0.1.17 (видео, этапы V1–V4) завершена; доработка 0.1.18 (N-102) завершена; доработка 0.1.19 (N-103) завершена; доработка 0.2.0 (N-104) завершена |
| Текущий этап | доработка 0.2.0 (N-104) — `completed`; остаются ручные проверки заказчика по видео (Q-15, Q-16 и `docs/pmi.md`, п. 3.5) |
| Дата обновления | 2026-12-25 |
| Ветка git | `fix_0.2.0` |
| Коммит этапа 1 | `этап 1: структура решения, ядро упаковки, эталонная реализация, тесты` |
| Коммит этапа 2 | `этап 2: загрузка изображений и конвейер обработки` |
| Коммит этапа 3 | `этап 3: генераторы вывода C51, STM32, A51, BIN, валидатор имён, кодировки, золотые тесты` |
| Коммит этапа 4 | `этап 4: шрифты — лист символов, импорт массивов C/A51, диапазоны, интеграция, тесты` |
| Последний `dotnet build` | 2026-12-25 (0.2.0): `dotnet build -c Debug --no-incremental` и `dotnet build -c Release --no-incremental` — 0 предупреждений, 0 ошибок |
| Последний `dotnet test` | 2026-12-25 (0.2.0): `.\build.ps1` (Release) — **2877 тестов, все прошли** (2472 в `Image2Gdram.Core.Tests`, 322 в `Image2Gdram.App.Tests`, 41 в `Image2Gdram.Video.Mf.Tests`, 17 в `Image2Gdram.Fonts.Wpf.Tests`, 25 в `Image2Gdram.Imaging.Wic.Tests`), 0 пропущено; до доработки — 2875 (новые: `FontSizeSectionLayoutTests`, 2 теста разметки N-104) |
| Замеры п. 5.1 | 2026-12-25 (0.1.18): `dotnet run -c Release --project tools/UiProbe -- all` — все сценарии в пределах; 240×128 максимум 119 мс (предел 200), 1024×1024 максимум 279 мс, исходник 2048×2048 — 374 мс (предел 1000), шрифты — максимум 146 мс. Ранее — 2026-12-20 (V4): 240×128 максимум 107 мс, 1024×1024 максимум 119 мс, 2048×2048 — 172 мс, шрифты — 91 мс |
| Замеры видео (N-94) | 2026-12-25 (0.1.18): `UiProbe perf-video` — 1080p ключевой 21 мс / точный 88 мс (макс 94), 4K 67 / 275 мс (макс 289) — в пределах 1 с. Ранее (V4): 1080p 22/91, 4K 68/284 |
| Масштаб 100–200 % | 2026-12-25 (0.2.0): `tools/UiProbe dpi` — обе вкладки, лист и диалог выбора кадра при 100, 125, 150, 175, 200 %: обрезанных элементов 0; снимки `window_tab1.png`/`window_tab2.png` подтверждают разметку N-104. Замеры п. 5.1 не переснимались (правка только убирает контролы); прежние — 2026-12-25 (0.1.18) |
| Дымовая компиляция | 2026-10-07 (этап 10): `tools/compile-check.ps1` формирует образцы вывода в `artifacts/compile-check/`; `gcc`, `clang`, `arm-none-eabi-gcc` не найдены — компиляция пропущена (код возврата 0) |
| Запуск приложения | 2026-12-25 (0.2.0): `.\run.ps1 -Test` опубликовал `publish/image2gdram_converter.exe` — **162 980 243 байта**, Product «Image2GDRAM Converter», FileVersion 1.0.0.0. Exe запущен без прав администратора; старый `settings.json` от 0.1.19 открылся без ошибок (ячейка 6x8, привязка пресета WG240128A восстановлены). Проверка опубликованного exe через UI Automation: на вкладке «Генератор шрифтов» в разделе «Размер» только строка «Ячейка» (нет «Пресета» и кнопок «Сохранить»/«Переименовать»/«Удалить»); смена ячейки 6x8→8x8→12x16 меняет таблицу и автоимя (`font_6x8`/`font_8x8`/`font_12x16`, 1536/2048/6144 байт); направление и схема меняются вручную в «Упаковке», код пересчитывается, схема байты не меняет. На вкладке «Конвертер картинок» пресеты на месте: список из 6 встроенных + «Пользовательский», выбор OLED128X64-0.96 ставит 128x64, WG240128A — 240x128; цикл «Сохранить» (диалог имени) → «Удалить» (подтверждение) пользовательского пресета работает, следов в `settings.json` не осталось. Закрытие чистое, `settings.json` перезаписан с параметрами обеих вкладок (формат 3). Ручное открытие старого `.iiu` в окне не выполнялось: формат не менялся (версия 3), круговые тесты `ProjectSerializerTests`/`MainViewModelTests` зелёные |

---

## Этапы (раздел 13 `agents.md`)

Статусы: `pending` — не начат, `in_progress` — в работе, `blocked` — заблокирован, `completed` — завершён. Этап считается `completed`, только когда его результат достигнут, сборка и тесты зелёные, чек-лист требований обновлён.

| № | Этап | Статус | Результат этапа | Блокеры | Оставшаяся работа |
|---|---|---|---|---|---|
| 0 | Анализ ТЗ | `completed` | `docs/requirements_checklist.md`, `docs/decisions.md`, `docs/implementation-plan.md`, `docs/architecture.md`; `.gitignore` по п. 2.5. Сборки и тестов на этапе нет | нет | нет; 11 вопросов к заказчику (4 — высокого приоритета) открыты в разделе E `decisions.md` и не блокируют этап 1: для каждого действует решение по умолчанию |
| 1 | Структура решения и ядро упаковки | `completed` | `image2gdram_converter.sln` со структурой из раздела 4 `agents.md` (приложение перенесено в `src/`, `Directory.Build.props`); в Core — `MonoBitmap`, `PackingOptions` и перечисления, `IPacker` (`Pack`/`Unpack`/`Locate`/`GetSize`), `Mono1bppPacker`, `PackerRegistry`; независимая эталонная реализация `tests/Image2Gdram.Reference`; 1441 тест упаковки; сверка пресетов с datasheet записана в D-01 | нет | нет. Перенесено на другие этапы по плану: файлы эталонов в `testdata/reference/` — этап 9; пресеты данными — этап 5 |
| 2 | Загрузка и конвейер обработки изображений | `completed` | `IImageDecoder` и `WicImageDecoder` (проект `Image2Gdram.Imaging.Wic`), `RgbaImage`, шаги 1–7 п. 4.1.2 (фон, поворот и отражение, размер, серое, бинаризация, правки, упаковка), `EditHistory`, `tools/TestAssetsGenerator` и три PNG в `testdata/`; 1534 теста | нет | нет. Интерфейс выбора кадра и мышь в сетке — этапы 6–7; листы шрифтов и эталонные массивы — этап 9 |
| 3 | Генераторы вывода | `completed` | `Image2Gdram.Core.Output`: генераторы C для C51, C для STM32, A51 (модуль и фрагмент `$INCLUDE`), BIN за `IOutputGenerator` и `OutputGeneratorRegistry`; заголовок-комментарий, валидатор имён и имя по умолчанию, CP1251 и UTF-8 без BOM, CRLF; карта «байт → позиция в тексте»; запись файлов с подтверждением перезаписи; `Core.Text.Cp1251`, `RussianPlural`, `Core.Diagnostics`; `tools/OutputSamples`, `tools/compile-check.ps1`; золотые тесты по приложению В; 1772 тест | нет | нет. Дымовая компиляция пропущена (компиляторов нет) — компиляция в Keil, IAR, STM32CubeIDE за заказчиком; подключение к интерфейсу — этапы 6–7 |
| 4 | Шрифты (ядро) | `completed` | CP1251, таблица 256 символов, растеризация контуров TTF, лист символов, импорт массивов из C и A51, диапазоны символов; тесты. Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `dotnet test` — 2343 из 2343 | нет | нет. Подключение к интерфейсу — этапы 6–7; файлы листов-эталонов — этап 9 |
| 5 | Пресеты, настройки, проекты `.iiu` | `completed` | встроенный каталог пресетов, пользовательские пресеты, `settings.json` с запасным путём `%APPDATA%\ImageIU`, сериализация проекта `.iiu`; тесты «сохранить → загрузить → идентично». Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `dotnet test` — 2374 из 2374 | нет | нет. Подключение к интерфейсу — этапы 6–7; RT по файлам эталонов — этап 9 |
| 6 | GUI: оболочка и вкладка «Конвертер картинок» | `completed` | главное окно, словари строк, сетка предпросмотра, окно кода, ручная правка, undo/redo, подсветка байта. Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `dotnet test` — 2399 из 2399 | нет | нет. Вкладка шрифтов — этап 7; замеры п. 5.1, проверка DPI 100–200 % и отдельный прогон трёх обработчиков исключений — этап 8 |
| 7 | GUI: вкладка «Генератор шрифтов» | `completed` | таблица 16×16, редактор символа, источники и диапазоны, предпросмотр строки. Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `dotnet test` — 2414 из 2414 | нет | нет. Замеры п. 5.1 и проверка DPI — этап 8 |
| 8 | Производительность, надёжность, валидация, DPI | `completed` | замеры по п. 5.1 ТЗ (`tools/UiProbe perf`, все в пределах), асинхронный пересчёт с отменой и свой планировщик у вкладки, глобальные обработчики исключений (`UnhandledExceptionReporter`), валидация всех полей, PerMonitorV2 и точки в пикселях экрана, окно в рабочей области монитора. Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `dotnet test` — 2501 из 2501 | нет | нет. Смена масштаба Windows на физическом мониторе и запуск на минимальной конфигурации — `docs/pmi.md` |
| 9 | Тестовые материалы, эталоны, документация, публикация | `completed` | `testdata/` (изображения, листы шрифтов, эталоны), `docs/` по разделу 9 ТЗ, `README.md`, `build.ps1`, `publish.ps1`, single-file exe. Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `dotnet test` — 2506 из 2506 | нет | нет. Согласование эталонов (Q-08), пресетов UC1608, NT7108 и SSD1305 (Q-01), компиляция в Keil, IAR и STM32CubeIDE и проверка на дисплеях остаются заказчику по `docs/pmi.md` |
| 10 | Финальная проверка | `completed` | `docs/audit.md` — построчный аудит ТЗ и `agents.md`; 17 пропусков (10 major, 7 minor, critical нет) закрыты; итоговый отчёт — раздел «Итоговый отчёт». Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `dotnet test` — 2534 из 2534 | нет | нет. За заказчиком по `docs/pmi.md`: компиляция в Keil, IAR и STM32CubeIDE, проверка на дисплеях, согласование эталонов, тестовых изображений и пресетов UC1608, NT7108, SSD1305 (Q-01, Q-08, Q-11), запуск на второй ОС, минимальной конфигурации и физическом мониторе при 100–200 % |

### Уточнения привязки работ к этапам

- **Сверка пресетов с datasheet** (приложение А ТЗ, примечание 1: «на этапе 1») выполнена на этапе 1 по общедоступным datasheet контроллеров; результат — в D-01 [`decisions.md`](decisions.md). Окончательное подтверждение пресетов UC1608, NT7108 и SSD1305 остаётся за заказчиком (Q-01).
- **Генератор тестовых изображений** приложения Б (`tools/TestAssetsGenerator`) создаётся на этапе 2, а не на этапе 9: изображения нужны тестам конвейера (повороты и отражения проверяются по маркерам), а приложение Б ТЗ указывает «на этапе 2». На этапе 9 к нему добавляются листы шрифтов и эталонные массивы (решение N-01).
- **Независимая эталонная реализация упаковки** (`tests/Image2Gdram.Reference`) создана на этапе 1 вместе с ядром упаковки; на этапе 9 по ней формируются файлы эталонов.

---

## Итоги этапа 1

Выполнено по разбивке этапа:

1. Заготовка WPF перенесена из корня в `src/image2gdram_converter/` через `git mv`; имя проекта и пространство имён `image2gdram_converter` сохранены, `CommunityToolkit.Mvvm` 8.4.2 сохранён. Ссылка на `SixLabors.ImageSharp` 4.1.2 **удалена** (K-05): пакет ещё не используется, а без лицензионного ключа сборка Debug давала предупреждения, а Release — ошибку.
2. `image2gdram_converter.sln` и `Directory.Build.props`: `Nullable`, `ImplicitUsings`, `TreatWarningsAsErrors`, `Deterministic`, версия 1.0.0, Product «Image2GDRAM Converter».
3. Проекты: `src/Image2Gdram.Core` (`net8.0`, без пакетов), `tests/Image2Gdram.Reference` (`net8.0`, без ссылки на Core), `tests/Image2Gdram.Core.Tests` (xUnit, N-38).
4. Core, `Image2Gdram.Core.Packing`: `MonoBitmap`, `PackingOptions` (значения по умолчанию — N-35), `PixelFormat`, `ByteOrder`, `PackDirection`, `BitOrder`, `PageTraversal`, `BitLocation`, `IPacker`, `Mono1bppPacker` (контракт — N-36), `PackerRegistry`, `PackerNotRegisteredException`; `Image2Gdram.Core.Text.ProductInfo` (D-02).
5. Reference: `ReferencePacker` и `RefOptions.AllCombinations` (16 комбинаций), построение «по определению» через строки бит (N-37).
6. Тесты: контрольные байты F-05 (вместе с инверсией и горизонтальным LSB first), таблица п. 4.2.1, 1536 и 6144 байта, 240 пикселей = 40 байт (6 бит) и 30 байт (8 бит), 3840 и 1024 байта, спрайт 13×11, 1024×1024 = 131072 байта. Все 16 комбинаций на случайных растрах 14 размеров (seed зависит только от размера) плюс 1024×1024 — побайтно против эталона. Проверены: `Locate` против `Pack` (взаимно однозначное соответствие битам); `Unpack(Pack(b)) == b`; игнорирование битов дополнения при `Unpack`; инверсия, в том числе битов дополнения; раскладка таблицы шрифта `c·N`; независимость от `ByteOrder`; реестр и расширение новым форматом без правки остальных модулей; валидация входов; самопроверка эталона.
7. Сверка пресетов UC1608, NT7108 и SSD1305 с datasheet — D-01.

Открытые вопросы после этапа 1: Q-01 (дополнен: порядок бит NT7108, смещение столбцов RET012864DGPP3N). Q-09 и Q-12 закрыты решением N-39.

---

## Окружение и расхождения

Окружение (проверено 2026-10-03):

- Windows, PowerShell; .NET SDK 8.0.425 — единственный установленный SDK.
- `gcc`, `clang`, `arm-none-eabi-gcc` не найдены (повторно проверено 2026-10-05). Скрипт `tools/compile-check.ps1` (этап 3) сообщает об этом и пропускает дымовую компиляцию. Компиляция в Keil C51/A51, MDK-ARM, IAR EWARM и STM32CubeIDE — действие заказчика.
- Кодировка исходников: все `.cs` и `.md` — UTF-8 без BOM; `tools/compile-check.ps1` — UTF-8 с BOM (иначе Windows PowerShell 5.1 читает кириллицу как ANSI). Инструмент записи файлов агента на этой машине может сохранить новый файл в CP1251; после правок проверять, что файлы читаются как строгий UTF-8, а символы вне CP1251 в тестах писать через `\uXXXX`.
- Замеры и снимки интерфейса (этап 8): `dotnet run -c Release --project tools/UiProbe -- [all|perf|dpi] [папка]`; по умолчанию отчёт `report.md` и PNG — в `artifacts/ui-probe/` (папка в `.gitignore`). Инструмент открывает окно на несколько десятков секунд. Вывод программы — UTF-8, поэтому в PowerShell перед просмотром ставить `[Console]::OutputEncoding = [Text.Encoding]::UTF8`.
- Python 3.13 установлен, но в решении не используется: эталоны строит независимая C#-реализация (решение N-28).
- Git: remote `origin` → `https://github.com/Gary11777/image2gdram_converter.git`; этап 0 влит в основную ветку через PR #1, этап 1 — в ветке `1st_stage`; пуш выполняет пользователь.

Расхождения, найденные на этапе 0:

| Что | Расхождение | Как устранено |
|---|---|---|
| п. 2.5 `agents.md` | в репозитории не было `.gitignore`, в первый коммит попала папка `obj/` (5 файлов восстановления NuGet) | добавлен `.gitignore` (`bin/`, `obj/`, `.vs/`, `*.user`, `publish/`, `TestResults/`), `obj/` снята с учёта (`git rm -r --cached obj`) в коммите этапа 0 |
| `docs/` | файлов состояния не было | созданы на этапе 0; сверять с кодом нечего — код продукта не писался |
| Приложения А и Б ТЗ | ссылаются на «этап 1» и «этап 2» договора, а таблица этапов раздела 10 ТЗ пуста | сопоставлено с этапами раздела 13 `agents.md` (см. «Уточнения привязки» выше и решение K-01) |

Расхождения, найденные на этапе 1:

| Что | Расхождение | Как устранено |
|---|---|---|
| `decisions.md`, статусы решений | в рабочей копии (до начала этапа 1, без коммита) пользователь сменил статус «ждёт заказчика» на «принято (Q-xx)» у D-01 (пресеты UC1608, NT7108, SSD1305), D-02, D-03 и пяти решений N-…, а вопросы Q-01…Q-10 в разделе E остались в таблице | правка пользователя сохранена и вошла в коммит этапа 1; решения действуют как принятые, вопросы раздела E оставлены для ответа заказчика (подтверждение, а не блокер) |
| Разделы 1 и 4 `agents.md` против п. 2.4 и раздела 14 | заготовка подключала `SixLabors.ImageSharp` 4.1.2, который без лицензионного ключа даёт предупреждения в Debug и ошибку в Release | ссылка удалена из проекта приложения (K-05); выбор декодера — Q-12, закрыт решением N-39 (WIC) |
| План этапа 1, шаг 1 | план требовал сохранить ImageSharp в проекте приложения до этапа 2 | не выполнено сознательно из-за K-05; `architecture.md` обновлён |

---

## Итоги этапа 2

Выполнено по результату этапа:

1. `Image2Gdram.Core.Imaging`: `RgbaImage`, `IImageDecoder`, `ImageInfo`, `DecodedImage`, `ImageLoadException` (`TooLarge`, `MemoryLimit`, `Unsupported`, `Corrupted`, `IoError`), `ImageLimits`.
2. `Image2Gdram.Imaging.Wic` (`net8.0-windows`, без NuGet): `WicImageDecoder`. Размер читается из заголовка до копирования пикселей. EXIF поворачивается своим кодом (N-41). Цветовой профиль не применяется. Кадры GIF собираются в полный холст с disposal 2 и 3. Файл открывается только на чтение. Приложение ссылается на эту сборку.
3. `Image2Gdram.Core.Processing`: шаги 1–5 (`BackgroundCompositor`, `RotateFlipStep`, `ResizeStep`, `GrayscaleStep`, пороговый режим, Флойд — Стейнберг, Аткинсон, Байер 4×4 и 8×8), `ImagePipeline` с кэшем промежуточных кадров, шаг 6 (`PixelOverrides`, `FramePixelOverrides`), шаг 7 (`RunAndPack`). Сторона больше 1024 в режиме «по исходному» — `PipelineException` (D-07). Значения по умолчанию — N-41.
4. `Image2Gdram.Core.Editing`: `EditHistory` (глубина 200) и `PixelStrokeAction` (один штрих — одно действие).
5. `tools/TestAssetsGenerator`: изображения приложения Б по раскладке N-40, PNG своим кодировщиком. Файлы: `testdata/test_pattern_240x128.png`, `testdata/test_pattern_128x64.png`, `testdata/test_sprite_13x11.png`.
6. Тесты: конвейер, маркеры тестового изображения, история правок — в `Image2Gdram.Core.Tests`; декодер (форматы, альфа, EXIF, GIF, пределы, повреждённые файлы) — в `Image2Gdram.Imaging.Wic.Tests`. Прежние 1441 тест упаковки остаются зелёными. Итого 1534.

Новые решения: N-40 (координаты тестовых изображений), N-41 (значения конвейера по умолчанию, таблица EXIF, цвет disposal 2, отдельная сборка декодера).

## Итоги этапа 3

Выполнено по результату этапа:

1. `Image2Gdram.Core.Output` — данные и контракт: `OutputData` (`ImageOutputData` — один кадр или все кадры GIF; `FontOutputData` — 256 символов), `ImageSourceInfo`, `FontSourceInfo`, `PresetInfo`, `OutputOptions` (формат, имя, кодировка, байт в строке 1…16, формат чисел A51, тип элемента STM32, расширение `.a51`/`.asm`, дата), `IOutputGenerator`, `OutputGeneratorRegistry` (новый формат — новый класс и `Register`), `OutputDocument` (файлы, карта байтов `ByteSpanMap`, предупреждения).
2. Генераторы: `C51CGenerator` (`unsigned char code`), `Stm32CGenerator` (`const uint8_t` с `<stdint.h>` или `const unsigned char`, без `static`), `A51ModuleGenerator` (`PUBLIC`, `?CO?ИМЯ SEGMENT CODE`, `RSEG`, `END`), `A51IncludeGenerator` (заголовок, метка и `DB`), `BinGenerator` (только байты; предпросмотр — hex-дамп). Общие части: `HeaderCommentBuilder` (N-02, N-04, N-42), `NumberFormatter` (D-09), `GlyphCommentFormatter` (D-10), `DataLayout` (D-08), `TextBuilder` (CRLF), `OutputEncoder` (CP1251 своей таблицей, UTF-8 без BOM). Шрифты — двумерный массив `[256][<ИМЯ>_BYTES_PER_CHAR]`; все кадры GIF — `[<ИМЯ>_FRAMES][<ИМЯ>_FRAME_SIZE]` (D-11, N-20). Предупреждение о массиве больше 65535 байт для C51 и A51 (D-12).
3. Имена: `ReservedWords` и `NameValidator` (N-05, N-06; 27 символов для модуля A51), `DefaultNameBuilder` (D-13).
4. `OutputWriter`: имена файлов из имени массива (N-43), одно подтверждение перезаписи на все файлы, запрет записи в исходные файлы (N-18), запись через временный файл, ошибки `OutputWriteException` с кодом.
5. `Image2Gdram.Core.Text`: `Cp1251` (D-16: 0x98 не занят; печатаемость D-10), `RussianPlural` (D-04). `Image2Gdram.Core.Diagnostics`: `Diagnostic` с кодом и аргументами (N-45).
6. `tools/OutputSamples` — образцы вывода всех форматов для тестовых изображений и шрифтов 6×8, 8×8, 12×16; `tools/compile-check.ps1` — дымовая компиляция образцов (`-std=c99 -Wall -Wextra -pedantic -Werror`, для C51 `-Dcode=`), при отсутствии компиляторов сообщает и пропускает.
7. Тесты (+238): золотые тесты В.1–В.4 с поправками D-02, D-03, N-02, K-06; карта байтов для всех форматов; CRLF и отсутствие BOM; одинаковый текст в CP1251 и UTF-8 и побайтная проверка кодировок; детерминизм без даты; формат даты; `0FFh`, `11111111b`, `0C0h`; перенос строк шрифта; склонение; валидатор и имя по умолчанию; предупреждения 64 КБ и замены символов; запись файлов; расширение реестра.

Новые решения: N-42 (очистка строк пользователя в заголовке), N-43 (имена файлов), N-44 (выравнивание макросов, дамп BIN, длина строк A51, ошибки генератора), N-45 (`Core.Text` и `Core.Diagnostics`), конфликт K-06 и вопрос Q-13 (заголовок в `.h`).

## Этап 4: критерий завершения (для всего этапа)

Этап 4 разбит на две части: часть 1 — архитектура, CP1251, растеризация TTF, таблица, диапазоны (сделана); часть 2 — лист символов, импорт массивов, закрытие этапа (сделана, см. «Итоги этапа 4, часть 2»). Статус `completed` ставит часть 2, и только когда выполнено всё перечисленное:

1. **Результат таблицы раздела 13 `agents.md`:** в Core есть и покрыты тестами CP1251, растеризация TTF, лист символов, импорт массивов из C и A51, диапазоны символов; все источники отдают результат через `IGlyphSource` в `FontTable`, а таблица — генераторам через `FontOutputData`.
2. **Чек-лист `requirements_checklist.md`:**
   - 4.2.1.1, 4.2.1.2, 4.2.1.4, 4.2.1.5, 4.2.2.3, 4.2.2.5, 4.2.2.6, 4.2.2.8, 4.2.3.2–4.2.3.4, 4.3.7.2 — «реализовано, проверено» с именами тестов;
   - 4.2.2.1, 4.2.2.2, 4.2.2.4, 4.2.2.7, 4.2.3.1, 4.2.3.5, 4.2.3.6, 5.4.2 — «частично», и в строке осталась только работа интерфейса этапа 7 (ядро проверено тестами);
   - в 4.6.1, 6.1, 6.3, 6.5, 8.3 закрыты части, относящиеся к шрифтам (лист и импорт: ошибки файлов без аварии, исходник не меняется, детерминизм, форматы входа).
3. **П. 2.4 `agents.md`:** `dotnet build` (Debug и Release, `--no-incremental`) — 0 ошибок, 0 предупреждений; `dotnet test` — все тесты зелёные, включая 2102 теста после части 1.
4. `decisions.md`, `architecture.md` (раздел 3.5 «Целевое» переведён в «Фактически», раздел 10), этот файл (статус, итоги, журнал) обновлены; коммит части 2.

## Итоги этапа 4, часть 1

Выполнено (ветка `4th_stage`):

1. **Модель таблицы** (`src/Image2Gdram.Core/Fonts/`): `FontCellSize`, `GlyphSet`, `FontTable` и `GlyphOrigin` (слой источника и слой ручных правок по D-14 и N-46; `Pack` по F-04; `ToOutputData` → `FontOutputData` этапа 3), `GlyphOps` и `ShiftDirection`, `Core/Editing/GlyphEditAction.cs`.
2. **Источники:** контракт `IGlyphSource` и `GlyphSourceResult` (`IGlyphSource.cs`); TrueType — `GlyphOutline`, `OutlinePoint`, `FontFaceSpec`, `FontMetrics`, `IGlyphOutlineProvider` (`GlyphOutline.cs`), `GlyphOutlineCache`, `PolygonRasterizer` с `FillRule` и `GlyphRenderMode`, `TrueTypeOptions` и `TrueTypeGlyphSource`.
3. **Диапазоны:** `CharRangeSet`, `CharRangePreset`, `CharRangeParseError`/`CharRangeParseErrorKind` (N-13, N-50); 0x98 не входит в предустановленные диапазоны.
4. **CP1251** (`src/Image2Gdram.Core/Text/Cp1251.cs`): добавлены `GetString` и `TryFromDecoded` (N-49); `App.OnStartup` регистрирует провайдер кодовых страниц (D-16). Новые коды `DiagnosticCode.FontNotFound`, `GlyphsMissingInFont`.
5. **WPF-часть:** проект `src/Image2Gdram.Fonts.Wpf` (`WpfGlyphOutlineProvider`, N-48), подключён к решению и к приложению.
6. **Тесты (+330):** `tests/Image2Gdram.Core.Tests/Fonts/` — `PolygonRasterizerTests` (nonzero против evenodd: «О», «8», пентаграмма, «бабочка»; отсчёт на ребре; горизонтальные рёбра; вырожденные и пустые контуры; контур вне ячейки и частичная обрезка; отрицательные смещения; суперсэмплинг, таблица яркости и граница порога; 200 случайных многоугольников против независимого числа обхода; детерминизм), `TrueTypeGlyphSourceTests` (на поддельном провайдере `FakeOutlineProvider`: базовая линия, смещения и обрезка, диапазоны, кириллица, отсутствующие глифы, 0x98 и управляющие коды, кэш и LRU, отмена), `FontTableTests` (таблица п. 4.2.1, 1536 и 6144 байта, пустые символы с инверсией и без для 16 комбинаций × 3 ячейки, сравнение с Reference, `Unpack`, 6×8 в 6-битном режиме, правки), `GlyphEditingTests`, `CharRangeSetTests`; `Text/Cp1251Tests` дополнен (все 256 кодов, 0x98, 0xA0, 0xAD, 0x7F, 0x00–0x1F). Новый проект `tests/Image2Gdram.Fonts.Wpf.Tests` — 17 тестов свойств на Arial, Consolas, Courier New.

Новые решения: N-46 (модель таблицы и правки), N-47 (размещение глифа и детали растеризации), N-48 (отдельная сборка WPF и кэш), N-49 (CP1251: провайдер, `GetString`, 0x98), N-50 (синтаксис произвольного диапазона).

---

## Итоги этапа 4, часть 2

Выполнено (ветка `4th_stage_2`, контракты части 1 не менялись):

1. **Лист** (`SheetOptions`, `SheetGlyphSource`): ячейки слева направо и сверху вниз, свои отступы и интервалы, порог на белом фоне, перенос в ячейку шрифта с обрезкой и дополнением фоном, только выбранные диапазоны, предупреждение `SheetTooSmall`.
2. **Импорт** (`Image2Gdram.Core.Fonts.Import`): `TextFileReader` (UTF-8, иначе CP1251, 16 МБ, файл только на чтение), `ArrayImportParser` (числа, комментарии, массивы C и серии `DB`), `ImportGlyphSource` (раскладка через `IPacker.Unpack`, предупреждение `ImportValueCountMismatch`). Ошибка значения остаётся на массиве, ошибка структуры файла — исключение.
3. **Интеграция:** лист и импорт заполняют `FontTable` части 1. `ReplaceSource` по-прежнему сохраняет ручные правки (D-14); замена таблицы импортом — `ResetAllManual` и `ReplaceSource`. `ToOutputData` уходит в генераторы этапа 3; текст C51/A51 шрифта 6×8 совпадает с оформлением приложения В с поправками D-02 и D-03; разбор этого текста возвращает байты `FontTable.Pack`.
4. **Тесты (+241):** лист, числа, комментарии, структура C и A51, кодировки, 16 комбинаций упаковки × 3 ячейки, сквозной путь через генераторы, PNG-лист через `WicImageDecoder`. Решения N-51 и N-52.

Отступлений от замороженных контрактов части 1 нет. У `PngWriter` (утилита тестовых изображений) добавлена перегрузка записи монохромного PNG — тем же кодировщиком, чтобы тест мог прочитать лист через WIC. Отдельного класса `FontImporter` нет: его роль выполняет `ImportGlyphSource`, как в контракте передачи.

## Этап 4: передача второй части

**Статус: выполнено** (2026-10-06). Контракты ниже не менялись. К этапу 5 не переходить из этой сессии — этап 5 в таблице остаётся `pending`.

Вторая часть этапа 4 реализует лист символов и импорт массивов строго по контрактам ниже и закрывает этап по критерию из раздела «Этап 4: критерий завершения».

### 1. Что уже сделано

Файлы и типы перечислены в «Итогах этапа 4, часть 1»; сигнатуры — `architecture.md`, раздел 3.5 «Фактически». Тестовые помощники для повторного использования: `tests/Image2Gdram.Core.Tests/Packing/TestBitmaps.cs` (`Random`, `SinglePixel`, `Filled`, `ToCore`, `ToArray`, `CombinationIndexes`), `Fonts/Polygons.cs`, `Fonts/FakeOutlineProvider.cs`; эталон упаковки — `Image2Gdram.Reference.ReferencePacker` и `RefOptions.AllCombinations`.

### 2. Замороженные контракты

Публичные сигнатуры ниже не меняются (только добавление новых членов, если без них нельзя, с записью в `decisions.md`):

- `IGlyphSource` — `FontSourceInfo Info { get; }`, `GlyphSourceResult Render(FontCellSize cell, CharRangeSet ranges, CancellationToken cancellationToken = default)`; `Render` не меняет состояния (кроме внутренних кэшей) и детерминирован. Ошибки входа, обнаруженные при `Render`, — диагностикой; неверные аргументы конструктора — `ArgumentException`/`ArgumentOutOfRangeException`.
- `GlyphSourceResult(GlyphSet glyphs, IReadOnlyList<int>? missingCodes = null, IReadOnlyList<Diagnostic>? diagnostics = null)` — `Glyphs`, `MissingCodes` (только TTF, N-23), `Diagnostics`.
- `GlyphSet(FontCellSize)` — `Set(code, bitmap)` (копия; размер растра равен ячейке), `Get`, `Contains`, `Codes`, `Count`, `Cell`.
- `FontTable` — `ReplaceSource(GlyphSet)`, `SetManual`, `RevertToSource`, `ResetAllManual`, `HasManualEdits`, `ManualCodes`, `GetGlyph`, `GetSourceGlyph`, `GetManualGlyph`, `GetOrigin`, `IsManual`, `IsEmpty`, `Clone`, `static GetBytesPerChar`, `Pack`, `ToOutputData`; `CharCount = 256`.
- `FontCellSize` (`Cell6x8`, `Cell8x8`, `Cell12x16`, `All`, `Get`, `TryGet`), `CharRangeSet` (`Default`, `Codes`, `Contains`, `TryParseCustom`), `CharRangePreset`.
- `IGlyphOutlineProvider`, `GlyphOutline`, `OutlinePoint`, `FontFaceSpec`, `FontMetrics`, `GlyphOutlineCache`, `TrueTypeOptions`, `TrueTypeGlyphSource`, `PolygonRasterizer`, `FillRule`, `GlyphRenderMode`, `GlyphOps`, `ShiftDirection`, `GlyphEditAction`, `WpfGlyphOutlineProvider`.
- `Cp1251.GetString(ReadOnlySpan<byte>)` (байт 0x98 → U+0098), `Cp1251.TryFromDecoded(char, out byte)` (U+0098 → 0x98), `ToUnicode`, `TryFromUnicode`, `GetBytes`.
- Этапы 1–3 (не менять): `IPacker.GetSize`/`Unpack` (длина данных ровно `GetSize`, инверсия учитывается, биты дополнения игнорируются), `PackerRegistry`, `FontSourceInfo.Sheet(fileName)`/`Import(fileName, arrayName)` (путь отбрасывается), `FontOutputData`, `RgbaImage`, `IImageDecoder`, `BackgroundCompositor`, `GrayscaleStep`.
- `DiagnosticCode` — новые коды добавляются **в конец** перечисления; аргументы — строки `InvariantCulture`; текст для пользователя — в словаре интерфейса (этапы 6–7), не в Core.

### 3. Спецификация оставшегося

#### 3.1. Растровый лист символов (п. 4.2.2, источник 2; N-12, N-27, N-33)

Контракт (пространство имён `Image2Gdram.Core.Fonts`):

```csharp
public sealed record SheetOptions
{
    public int CellWidth { get; init; } = 6;   // 1…64 — ячейка листа; по умолчанию интерфейс ставит ячейку шрифта
    public int CellHeight { get; init; } = 8;  // 1…64
    public int MarginX { get; init; }          // 0…1024 — отступ от левого края листа
    public int MarginY { get; init; }          // 0…1024 — отступ от верхнего края
    public int SpacingX { get; init; }         // 0…256 — интервал между ячейками по X
    public int SpacingY { get; init; }         // 0…256 — интервал по Y
    public int CharsPerRow { get; init; } = 16; // 1…256
    public int FirstCode { get; init; }        // 0x00…0xFF, по умолчанию 0x00
    public int Threshold { get; init; } = 128; // 0…255, свой порог (N-33)
}

public sealed class SheetGlyphSource : IGlyphSource
{
    public SheetGlyphSource(RgbaImage sheet, string fileName, SheetOptions options); // проверка диапазонов — ArgumentOutOfRangeException
    public FontSourceInfo Info { get; }  // FontSourceInfo.Sheet(fileName)
    public GlyphSourceResult Render(FontCellSize cell, CharRangeSet ranges, CancellationToken cancellationToken = default);
}
```

Семантика:

- Ячейка листа с номером k (k = 0, 1, …) стоит в столбце `k mod CharsPerRow` и строке `k div CharsPerRow`; её левый верхний угол — `(MarginX + col·(CellWidth + SpacingX), MarginY + row·(CellHeight + SpacingY))`. Ячейке k соответствует код `FirstCode + k`; коды больше 0xFF не существуют (лист дальше не читается), коды меньше `FirstCode` источник не заполняет. Символы читаются слева направо и сверху вниз.
- Заполняются только коды из `ranges` (N-27), включая явно выбранные 0x98 и управляющие коды (N-50).
- Пиксель листа: наложение на **белый** фон по F-06 (`c' = (c·a + 255·(255 − a) + 127) / 255`), яркость по F-09 (`Y = (299·R + 587·G + 114·B + 500) / 1000`), активен при `Y < Threshold`. Можно использовать `BackgroundCompositor` и `GrayscaleStep`, если результат совпадает с формулами.
- Растр ячейки листа переносится в левый верхний угол ячейки шрифта: лишнее обрезается, недостающее — фон (N-12). Пиксели ячейки листа за пределами изображения — фон.
- Ячейка, левый верхний угол которой лежит за пределами листа, отсутствует: код не заполняется. Если таких кодов среди выбранных (≥ `FirstCode` и ≤ 0xFF) хотя бы один — одно предупреждение `DiagnosticCode.SheetTooSmall` (добавить), аргументы: число ячеек, которые поместились на листе, и первый незаполненный код в виде `0xC0`.
- Загрузка файла BMP/PNG — вызывающий код через `IImageDecoder` (берётся первый кадр); Core-класс получает `RgbaImage` и не открывает файлы. Источник не меняет переданный `RgbaImage`.

#### 3.2. Импорт массивов из C и A51 (п. 4.2.2, источник 4; D-17, N-21, N-27)

Контракт (пространство имён `Image2Gdram.Core.Fonts.Import`):

```csharp
public enum ImportSyntax { C, Asm }                        // по расширению: .c/.h — C; .asm/.a51/.inc — Asm
public enum TextFileEncoding { Utf8, Cp1251 }
public sealed record DecodedText(string Text, TextFileEncoding Encoding);

public static class TextFileReader
{
    public const long MaxFileSize = 16L * 1024 * 1024;     // N-21
    public static ImportSyntax GetSyntax(string path);      // другое расширение — ArgumentException
    public static DecodedText Read(string path);            // ошибки — ArrayImportException
    public static DecodedText Decode(ReadOnlySpan<byte> bytes);
}

public enum ImportedArrayKind { CInitializer, AsmDb }
public sealed record ArrayImportIssue(ArrayImportErrorKind Kind, int Line, string Token);
public sealed record ImportedArray(string? Name, ImportedArrayKind Kind, int Line, IReadOnlyList<byte> Values, ArrayImportIssue? Error);

public enum ArrayImportErrorKind
{
    ValueOutOfRange, InvalidNumber, CharacterNotInCp1251,                  // ошибки массива
    UnterminatedComment, UnterminatedString, UnbalancedBraces,              // ошибки файла
    FileTooLarge, IoError,
}

public sealed class ArrayImportException : Exception                       // Kind, Line (с 1; 0 — нет строки), Token
{
    public ArrayImportErrorKind Kind { get; }
    public int Line { get; }
    public string? Token { get; }
}

public static class ArrayImportParser
{
    public static IReadOnlyList<ImportedArray> Parse(string text, ImportSyntax syntax); // в порядке файла; пусто — массивов нет
}

public sealed class ImportGlyphSource : IGlyphSource
{
    public ImportGlyphSource(ImportedArray array, string fileName, IPacker packer, PackingOptions packing); // array.Error != null — ArgumentException
    public FontSourceInfo Info { get; }  // FontSourceInfo.Import(fileName, array.Name)
    public GlyphSourceResult Render(FontCellSize cell, CharRangeSet ranges, CancellationToken cancellationToken = default);
}
```

Ошибка значения (вне 0…255, неверное число, символ вне CP1251) относится к массиву: массив попадает в список с `Error` и пустыми `Values`, остальные массивы файла доступны, а при выборе ошибочного массива интерфейс показывает причину и номер строки. Ошибка структуры файла (незакрытый комментарий, строка или скобки) и ошибки файла — `ArrayImportException`. Номера строк — с 1; перевод строки — CRLF, LF или CR; номер считается сквозь многострочные комментарии.

Все случаи, которые должны быть реализованы и покрыты тестами:

1. **Шестнадцатеричные с префиксом:** `0x1F`, `0X1F`, `0x1f`, `0x0`, `0x00FF` (ведущие нули допустимы) → значение; `0x` без цифр, `0xG1` → `InvalidNumber`; `0x100` → `ValueOutOfRange`.
2. **Шестнадцатеричные с суффиксом:** `1Fh`, `1fH`, `0C0h`, `0FFh`, `00h`; запись обязана начинаться с цифры: `C0h`, `FFh` — не число (идентификатор) → `InvalidNumber`; `100h` → `ValueOutOfRange`. Суффикс `h` проверяется первым: `0Bh` = 0x0B, `1Bh` = 0x1B.
3. **Двоичные:** `01010101b`, `0101B` (суффикс; только 0 и 1), `0b01010101`, `0B1` (префикс); `0b` = 0 (суффиксная запись числа `0`); `0102b`, `0b102`, `0b` с другими цифрами → `InvalidNumber`; больше 8 значащих разрядов со значением > 255 (`111111111b`) → `ValueOutOfRange`; ведущие нули (`000000001b`) допустимы.
4. **Десятичные:** `0`, `255`, `7`; `256`, `-1` → `ValueOutOfRange`; знак `+5`, выражения `1+2`, `LOW(X)`, `$`, символьные литералы C `'A'`, приведения `(unsigned char)0x1F` → `InvalidNumber`. В синтаксисе C число с ведущим нулём — восьмеричное по правилам C (`010` = 8, `0377` = 255, `08` → `InvalidNumber`); в синтаксисе Asm — десятичное (`010` = 10).
5. **Суффиксы целых в C:** `0x1Fu`, `0x1FU`, `255UL`, `1l` — суффиксы `u`/`U`/`l`/`L` (в любом сочетании, не больше одного `u` и двух `l`) отбрасываются; в Asm суффиксы не допускаются.
6. **Комментарии:** `/* … */` (в том числе многострочные, с `{`, `}`, `=`, `DB`, `;` и числами внутри), `//` до конца строки — в обоих синтаксисах; `;` до конца строки — только в синтаксисе Asm (в C `;` — конец объявления, иначе `… = {1}; … b[] = {2};` в одной строке потерял бы второй массив). Комментарии не вкладываются: первый `*/` закрывает. `//` и `;` внутри `/* */` и внутри строковых литералов — не комментарии; `/*` внутри `//`-комментария игнорируется. Незакрытый `/*` → `ArrayImportException(UnterminatedComment)` с номером строки открытия.
7. **Массив C:** инициализатор `{ … }` сразу после `=` (между ними допустимы пробелы и комментарии). Имя — последний идентификатор перед первой `[` объявления, а если `[` нет — перед `=`; ключевые слова и атрибуты (`const`, `static`, `code`, `xdata`, `PROGMEM`, `__attribute__((…))`, `uint8_t`, `unsigned char`) на имя не влияют. Многомерные `[256][6]` допустимы. `{` без предшествующего `=` (тела функций, `struct`, `enum`) массивом не считается, но массивы внутри них (`= {`) находятся. `= 5;`, `= "строка"`, `= &x` — не массив, пропускаются. Объявления без инициализатора (`extern unsigned char font[];`) и строки препроцессора (`#define`, `#include`, `#if`) пропускаются; условная компиляция не вычисляется.
8. **Вложенные скобки:** любая глубина, значения разворачиваются в порядке текста (`{{1,2},{3,{4}}}` → 1, 2, 3, 4); пустой инициализатор `{}` — массив из 0 значений; завершающая запятая (`{1,2,}`, `{{1},}`) допустима; пустой элемент в середине (`{1,,2}`) → `InvalidNumber`; лишняя `}` или незакрытая `{` → `ArrayImportException(UnbalancedBraces)` с номером строки.
9. **Строки `DB` (Asm):** директива без учёта регистра (`DB`, `db`, `Db`); метка с двоеточием (`FONT_6X8:`) на своей строке или перед `DB` в той же строке; метка без двоеточия перед `DB` (`FONT DB 1`). Непрерывная последовательность строк `DB` — один массив; пустые строки и строки только с комментарием последовательность **не** прерывают (вывод самой программы содержит такие строки между кадрами); прерывают любая метка (начинает новый массив с этим именем) и любая другая директива или команда (`DW`, `DD`, `RSEG`, `END`, `MOV`, `$INCLUDE`, `PUBLIC`…). `DB` без метки — массив без имени (`Name = null`). Завершающая запятая в строке `DB` допустима, пустой элемент в середине → `InvalidNumber`.
10. **Строковые литералы в `DB`:** `'AB'` и `"AB"` → 0x41, 0x42; удвоенная кавычка внутри (`'It''s'`) — одна кавычка; `''` — ноль значений; кириллица → коды CP1251 через `Cp1251.TryFromDecoded` (`'А'` → 0xC0; U+0098 из CP1251-файла → 0x98); символ вне CP1251 (возможен в UTF-8-файле) → `CharacterNotInCp1251` с номером строки; `;`, `//`, `,` внутри строки — символы строки; незакрытая строка → `ArrayImportException(UnterminatedString)`. Строки смешиваются с числами: `DB 'A', 0, "B"`. В синтаксисе C строковые литералы внутри `{ … }` → `InvalidNumber`.
11. **Несколько массивов:** все массивы файла возвращаются в порядке появления, с именем, видом, номером строки начала (C — строка имени; Asm — строка метки или первой `DB`) и значениями; одинаковые имена допустимы. Выбор массива — интерфейс (N-21: список «имя или „без имени“, строка, число значений»).
12. **Значение вне 0…255** → ошибка массива с номером строки этого значения и текстом числа (D-17).
13. **Кодировка файла** (`TextFileReader`): размер больше 16 МБ → `FileTooLarge` до чтения содержимого; файл открывается только на чтение (`FileShare.ReadWrite`) и не меняется (N-18); сначала строгий UTF-8 (`throwOnInvalidBytes`; BOM `EF BB BF` отбрасывается), при ошибке — CP1251 через `Cp1251.GetString` (0x98 → U+0098); чистый ASCII — `Utf8`; пустой файл — пустой текст; ошибки ввода-вывода → `IoError`.
14. **Раскладка по символам** (`ImportGlyphSource`): `N = packer.GetSize(cell.Width, cell.Height, packing)`, ожидается `256·N` значений. Символ c получает значения `c·N … c·N + N − 1` через `packer.Unpack` с текущими параметрами упаковки — инверсия учитывается, биты дополнения игнорируются. Диапазоны не применяются (N-27): заполняются все коды, для которых есть хотя бы одно значение.
15. **Меньше значений:** символы без значений не заполняются (пустые); неполный последний символ дополняется байтами фона (0x00, с инверсией 0xFF), то есть недостающие пиксели — фон. **Больше значений:** лишние отбрасываются. В обоих случаях — одно предупреждение `DiagnosticCode.ImportValueCountMismatch` (добавить), аргументы: ожидаемое и фактическое число значений (десятичные).
16. **Замена таблицы:** импорт заменяет всю таблицу (D-14): интерфейс после подтверждения (если `HasManualEdits`) вызывает `ResetAllManual()` и `ReplaceSource(result.Glyphs)`; `FontTable` для этого не меняется.

Неоднозначности, решённые здесь (синтаксис по расширению и `;` в C, восьмеричные числа в C, ошибка на уровне массива, завершающая запятая, дополнение неполного символа, пустые и комментарные строки внутри `DB`, параметры листа за краем изображения), часть 2 записывает в `decisions.md` как N-51 (лист) и N-52 (импорт) в формате п. 2.1.

#### 3.3. Диапазоны символов

Реализованы в части 1 (`CharRangeSet`, N-13, N-50). Части 2 остаётся только применить их в `SheetGlyphSource` (п. 3.1) и не применять в импорте.

### 4. Обязательные тесты части 2

Тесты ядра — `tests/Image2Gdram.Core.Tests/Fonts/` (без WPF), с файлами — во временной папке.

1. **Лист:** лист, построенный в тесте как `RgbaImage`, для ячеек 6×8, 8×8 и 12×16 с отступами и интервалами, разными по X и Y, и 16 символами в строке — каждый символ совпадает с ожидаемым растром; `CharsPerRow` 1, 10 и 256; `FirstCode` 0x20 и 0xF0 (коды больше 0xFF не появляются); ячейка листа больше и меньше ячейки шрифта (обрезка и фон); порог на границе (`Y = threshold − 1` — активен, `Y = threshold` — нет); прозрачный и полупрозрачный пиксель (формула F-06 на белом фоне); заполняются только выбранные диапазоны, 0x98 — только явно; лист меньше нужного — частичное заполнение и `SheetTooSmall` с аргументами; ячейка частично за краем — фон; неверные параметры — исключение; `Info` без пути; детерминизм; исходный `RgbaImage` не изменён.
2. **Лист через декодер:** PNG-лист, записанный тестовым кодировщиком `TestAssetsGenerator`, читается `WicImageDecoder` и даёт те же символы, что `RgbaImage` (`tests/Image2Gdram.Imaging.Wic.Tests` или новый тест `net8.0-windows`).
3. **Числа:** теория на каждый формат и каждую ошибку из случаев 1–5 (значение или вид ошибки, номер строки, текст).
4. **Комментарии:** случай 6 полностью, включая `;` в C и в Asm, комментарии внутри строк, незакрытый `/*` с номером строки, номера строк после многострочного комментария при CRLF, LF и CR.
5. **Структура C:** случаи 7 и 8 — имена при `const`, `code`, `PROGMEM`, `__attribute__`, многомерных размерах; пропуск `extern`, `#define`, `= 5;`, тел функций; вложенность 3 уровня; `{}`; завершающая запятая; несбалансированные скобки.
6. **Структура A51:** случаи 9 и 10 — метки с двоеточием и без, метка на отдельной строке, пустые и комментарные строки не прерывают, другая директива прерывает, `db` в нижнем регистре, строки в одинарных и двойных кавычках, удвоенная кавычка, кириллица и 0x98, символ вне CP1251, незакрытая строка.
7. **Несколько массивов:** C и A51 — порядок, имена, строки начала, число значений; ошибочный массив не мешает остальным.
8. **Кодировки** (`TextFileReader`): UTF-8 с BOM и без, CP1251 с кириллицей, неверный UTF-8 → CP1251, байт 0x98, пустой файл, файл больше 16 МБ (`FileTooLarge` без чтения содержимого — например, разреженный файл через `SetLength`), отсутствующий файл → `IoError`, хеш файла до и после совпадает, файл не заблокирован после чтения, `GetSyntax` для пяти расширений и ошибка для других.
9. **Круговой тест с генераторами этапа 3:** таблица `FontTable` (случайная, фиксированный seed) для 3 ячеек → `ToOutputData` → `C51CGenerator`, `Stm32CGenerator`, `A51ModuleGenerator`, `A51IncludeGenerator` (числа `0FFh` и `11111111b`; CP1251 и UTF-8; дата включена и выключена) → `TextFileReader.Decode(Content)` → `Parse` → ровно один массив данных с ожидаемым именем и значениями, побайтно равными `FontTable.Pack`; примеры приложения В (В.1–В.3) разбираются.
10. **Раскладка:** для 16 комбинаций упаковки × 3 ячеек `Pack` → импорт → таблица равна исходной; ровно `256·N` значений — без предупреждения; меньше (в том числе некратно N, с инверсией и без) — дополнение фоном и `ImportValueCountMismatch` с числами; больше — лишние отброшены и предупреждение; диапазоны не влияют; `Info` содержит имя массива; массив с ошибкой — `ArgumentException`.
11. **Сценарий замены таблицы:** таблица с ручными правками → `ResetAllManual` + `ReplaceSource` из импорта → правок нет, все символы из импорта.

### 5. Что обновить после части 2

- `requirements_checklist.md`: 4.2.2.3, 4.2.2.5, 4.2.2.6, 4.2.2.7 (ядро; диалог — этап 7), 4.2.2.8, 4.2.3.1 (лист), 6.1, 6.3, 6.5, 8.3, 4.6.1 — с именами тестов; шапка «Состояние на …».
- `architecture.md`: раздел 3.5 — «Целевое (этап 4, часть 2)» перенести в «Фактически» с итоговыми сигнатурами; раздел 3.6 — новые коды `DiagnosticCode`; раздел 8 — тесты листа и импорта; раздел 10 — Core: Fonts «сделано», число тестов.
- `decisions.md`: N-51, N-52.
- Этот файл: строка этапа 4 → `completed`, «Текущее состояние», «Итоги этапа 4, часть 2», журнал.
- Перед коммитом проверить, что все новые `.cs` и `.md` читаются как строгий UTF-8 без символов U+0098 и U+FFFD (см. «Окружение и расхождения»: инструмент записи может сохранить файл в CP1251).

---

## Итоги этапа 5

Выполнено (ветка `5th_stage`):

1. **Пресеты** (`Image2Gdram.Core.Presets`): шесть встроенных пресетов D-01 в ресурсе `presets.json`, `PresetCatalog`, `UserPresetStore` (добавить, переименовать, удалить; встроенные и имя «Пользовательский» недоступны для правки), `PresetBinding` и `PresetApplication`. На картинке пресет задаёт размер, упаковку и схему; на шрифте — упаковку и схему. Выбор без пресета значения не меняет.
2. **Настройки** (`Image2Gdram.Core.Settings`): `settings.json` рядом с программой, а если записать туда нельзя — в `%APPDATA%\ImageIU`. Атомарная запись. Повреждённый файл не мешает чтению: умолчания и `SettingsFileReset`. Исходные файлы не открываются. Задержка в 1 с и сохранение при выходе остаются приложению (этап 6).
3. **Проект** (`Image2Gdram.Core.Projects`): `.iiu`, JSON UTF-8 без BOM, `formatVersion` 2, обе вкладки, параметры, правки по кадрам и все 256 символов. Относительный путь проверяется раньше абсолютного. Нет исходника — параметры и правки всё равно загружаются.
4. **Тесты (+31):** каталог против D-01 (в том числе 3840 и 1024 байта), пользовательские пресеты, «сохранить → загрузить → идентично» для настроек и проекта, запасной путь, повреждённые файлы. Прежние тесты остаются зелёными. Итого 2374.

Решение N-53. Контракты этапов 1–4 не менялись; в конец `DiagnosticCode` добавлены `SettingsFileReset` и `ProjectSourceNotFound`.

## Итоги этапа 6

Выполнено (ветка `6th_stage`):

1. **Оболочка.** Окно от 1024×680, две вкладки, меню, строка состояния. Строки — `Resources/Strings.ru-RU.xaml`; код берёт их через `ILocalizationService`. Дополнительный язык — файл `Languages\<язык>.xaml` рядом с программой. Манифест `PerMonitorV2`. Необработанные исключения показывают причину.
2. **Вкладка «Конвертер картинок».** Исходник после наложения на фон и сетка результата. Параметры шагов 1–5, упаковка, вывод, пресет, кадр GIF и «все кадры». Порог — ползунок и поле.
3. **Сетка и код.** `PixelGridControl` рисует один растр, масштаб 1…32 и «по размеру окна», линии сетки (N-54). Щелчок переключает точку, протягивание рисует, один штрих — одно действие Ctrl+Z/Ctrl+Y. `CodeView` (AvalonEdit) показывает текст и подсвечивает байт. Подсказка: X, Y, байт, бит, значение.
4. **Правки и проект.** Смена шагов 1–5 спрашивает сброс правок; отказ возвращает параметр. Настройки пишутся через секунду и при выходе. Закрытие с правками или открытым `.iiu` спрашивает «Сохранить / Не сохранять / Отмена».
5. **Тесты (+25)** в `Image2Gdram.App.Tests`. Прежние 2374 остаются зелёными. Итого 2399. Окно стартует.

Решение N-54. Контракты ядра этапов 1–5 не менялись. Вкладка «Генератор шрифтов» пустая: её содержимое — этап 7.

## Итоги этапа 7

Выполнено:

1. **Вкладка «Генератор шрифтов».** `FontGeneratorViewModel` вместо `FontSession`. Источник: TrueType, лист BMP/PNG, импорт массива, ручное рисование. Диапазоны — флажки и своё поле; ошибка диапазона подсвечивается и блокирует код. Упаковка, пресет (только упаковка и схема), вывод и окно кода — свои, как на вкладке картинок.
2. **Таблица и редактор.** `GlyphTableControl` рисует 16×16 одним растром: пустая ячейка обведена, ручная отмечена уголком. `GlyphEditorViewModel`: штрих, очистка, инверсия, сдвиг, копирование и вставка, возврат к источнику, сброс всех правок. Ctrl+Z / Ctrl+Y в меню относятся к открытой вкладке.
3. **Строка.** По умолчанию «Привет! Hello 123», масштаб 1…8 (по умолчанию 2, хранится в параметрах). Знак вне CP1251 — пустая ячейка с рамкой.
4. **Импорт.** Один массив берётся сразу. Несколько — диалог с ячейкой и упаковкой. Смена ячейки и импорт спрашивают подтверждение, только если есть ручные правки.
5. **Тесты (+15).** `FontGeneratorViewModelTests` (14) и закрытие окна с нарисованным символом. Прежние 2399 остаются зелёными. Итого 2414. Окно стартует.

Решение N-55. В `FontTabParameters` добавлен масштаб строки. Контракты упаковки, конвейера и генераторов не менялись.

## Итоги этапа 8

Выполнено (ветка `8th_stage`):

1. **Надёжность.** `UnhandledExceptionReporter` объединяет три глобальных обработчика: сообщение с причиной всегда в потоке интерфейса, из рабочего потока при завершении процесса — синхронно; повтор ошибки при открытом сообщении не открывает новое окно; падение окна сообщения — запасной `MessageBox` (N-56). Тесты — `UnhandledExceptionReporterTests` на отдельном STA-потоке с диспетчером.
2. **Пересчёт.** `RecalcSchedulerTests`: пауза объединяет быстрые изменения, новый запуск отменяет текущий, поздний результат отбрасывается, ошибка приходит в поток интерфейса. Найдена и исправлена ошибка: обе вкладки делили один планировщик, и изменение одной вкладки в ту же паузу отбрасывало расчёт другой (сетка картинки оставалась пустой). Теперь `MainViewModel` получает фабрику, у вкладки свой планировщик (N-58). `CodeView` больше не собирает 800 КБ текста при каждом наведении.
3. **Валидация.** Поле с ошибкой — рамка, фон и подсказка с причиной (`Resources/Shared.xaml`). Поля скрытого источника и произвольный диапазон при импорте не блокируют вывод. Исправлено: возврат поля к прежнему допустимому значению не снимал блокировку (N-59). `ValidationTests` — каждое поле обеих вкладок.
4. **DPI.** Точки сетки, таблицы и строки — целое число пикселей экрана, линии по границам пикселей, пересчёт в `OnDpiChanged`. Исправлено: растр сетки не появлялся после очистки (ширина контейнера оставалась 0) и сетка рисовалась со сдвигом относительно центрированного растра. Окно ограничивается рабочей областью монитора и центрируется (N-57). `DpiTests` и `tools/UiProbe dpi`.
5. **Замеры п. 5.1.** `tools/UiProbe perf` на настоящем окне (Release; 16 логических процессоров; от изменения параметра до показанного кода и завершённой отрисовки, пауза 40 мс входит; прогрев 2, замеров 9). Регрессию сторожит `PerformanceTests`.
6. **Прочее.** Восстановлены испорченные кириллические комментарии (U+0098 и `?`) в `ProjectDocument.cs`, `ProjectSerializer.cs`, `PixelGridControl.cs`, `DialogService.cs`, `ImageConverterViewModel.cs`, `MainViewModel.cs`, `ImportDialog.cs`, `GlyphTableControl.cs`, `StringPreviewControl.cs`.

Замеры (мс; «код» — новый документ во ViewModel, «отрисовка» — окно отрисовано):

| Объект | Изменения | Код, медиана | Отрисовка, медиана | Отрисовка, максимум | Предел |
|---|---|---:|---:|---:|---:|
| 240×128 (тестовое изображение, WG240128A) | порог, дизеринг ×4, инверсия, направление, формат ×4, ширина, масштабирование, поворот, штрих | 46–52 | 48–56 | 85 | 200 |
| 1024×1024 (исходник 1024×1024) | те же 11 изменений | 75–91 | 77–94 | 130 | 1000 |
| 1024×1024 (исходник 2048×2048) | масштабирование, порог | 94–128 | 96–131 | 160 | 1000 |
| шрифт 6×8 (Consolas, сглаживание) | размер шрифта, жирный, порог, инверсия, направление, формат, правка точки | 44–48 | 46–50 | 83 | 200 |
| шрифт 8×8 | то же | 45–58 | 48–61 | 66 | 200 |
| шрифт 12×16 | то же | 44–55 | 49–62 | 71 | 200 |

Решения N-56…N-59. Контракты ядра не менялись. Сигнатура `MainViewModel` изменилась: вместо `IRecalcScheduler` — `Func<IRecalcScheduler>`.

## Итоги этапа 9

Выполнено (ветка `9th_stage`):

1. **Листы шрифтов.** `tools/TestAssetsGenerator` пишет `testdata/font_sheet_6x8.png`, `font_sheet_8x8.png` и `font_sheet_12x16.png`: 16 на 16 ячеек, встроенный растр 5x7, не системный шрифт (N-60).
2. **Эталоны.** `testdata/reference/` — шесть входов и 16 комбинаций, `.bin` и `.c`, описание `index.md`. Байты считает `ReferencePacker`, не ядро. Тест `ReferenceFileTests` читает PNG через WIC и сравнивает упаковку ядра с файлами.
3. **Документация.** `docs/user_guide.md`, `docs/output_formats.md`, `docs/pmi.md`, `README.md`.
4. **Сборка и публикация.** `build.ps1`, `publish.ps1`. Exe `publish/image2gdram_converter.exe` — single-file, self-contained, win-x64, около 155 МБ. Product «Image2GDRAM Converter», FileVersion 1.0.0.0. Манифест `asInvoker`. После закрытия рядом с exe появился `settings.json`. Папка `publish/` в git не входит.
5. **Тесты.** К прежним 2501 добавлены `FontSheetTests` (4) и `ReferenceFileTests` (1). Итого 2506.

Решение N-60. Контракты ядра не менялись. Эталоны и пресеты UC1608, NT7108, SSD1305 по-прежнему ждут заказчика.

## Этап 10: критерий завершения

Этап 10 получает статус `completed`, только когда выполнено всё перечисленное:

1. `docs/audit.md` охватывает каждый пункт ТЗ (разделы 1–11, приложения А–В) и проверяемые требования разделов 1, 2, 4–12 и 14 `agents.md`. У каждой строки — реализация (файл:строка), тесты и способ подтверждения, статус и серьёзность.
2. Нет открытых пропусков серьёзности critical и major, кроме пунктов «за заказчиком» со ссылкой на пункт `docs/pmi.md`.
3. Выполнены критерии раздела 14 `agents.md`.
4. Подготовлен итоговый отчёт по разделу 15 `agents.md`.
5. `dotnet build --no-incremental` и `dotnet build -c Release --no-incremental` — 0 ошибок и 0 предупреждений; `dotnet test` в Debug и Release зелёный; число тестов не меньше, чем до этапа (2506).

Порядок: фаза А — аудит (меняются только файлы `docs/`, коммит «этап 10: аудит»); фаза Б — исправления по серьёзности, сначала падающий тест, затем исправление (коммит «этап 10: финальная проверка и исправления»).

Критерий выполнен: пункты 1–5 подтверждены в `docs/audit.md` (разделы 3, 4 и 8).

## Итоги этапа 10

Фаза А (коммит «этап 10: аудит»): `docs/audit.md` — каждый пункт ТЗ и проверяемые требования разделов 1, 2, 4–12 и 14 `agents.md` с реализацией (файл:строка), тестами и подтверждением запуском. Найдено 17 пропусков: critical — 0, major — 10, minor — 7.

Фаза Б — исправления (подробно — `docs/audit.md`, раздел 8):

1. **Поведение.** Имя массива по умолчанию после выбора пресета (AU-02), «Выход» с отменой в запросе сохранения (AU-03), защита исходников обеих вкладок (AU-04), испорченный или отсутствующий словарь `Languages\` не мешает запуску (AU-05), текст ошибки чтения изображения без повтора (AU-11). Решения N-61…N-63.
2. **Проверка.** Сквозные тесты эталонов от PNG до BIN для шести пресетов, спрайта и трёх шрифтов (AU-01); тесты вкладок: GIF, копирование, сохранение кода, пользовательские пресеты, предупреждение 64 КБ, восстановление настроек, повреждённый `settings.json`, проект `.iiu` (AU-06…AU-10, AU-16); вывод при культурах ru-RU, th-TH, ar-SA, de-DE (AU-12). Тестов стало 2534 (было 2506).
3. **Документы.** Раздел «Язык интерфейса» в руководстве, дополнения ПМИ, чек-лист, `architecture.md` (AU-13, AU-14, AU-17). Exe пересобран (AU-15).

Изменилась структура приложения: `MainViewModel.CloseRequested` и параметр `startupNote`, `SourceFiles`/`OtherSourceFiles` у вкладок, `LocalizationService.LoadExternal` и `LanguageLoadResult` — `architecture.md`, раздел 4. Контракты ядра и решения раздела 7 не менялись.

## Исправления после этапа 10

2026-10-11, ветка `fix_shifting_2`.

Замечание заказчика: если стереть значение в поле «Смещение X» или «Смещение Y», в поле должно вернуться последнее допустимое значение. Пока фокус в поле, пустой и недопустимый текст по-прежнему подсвечивается и блокирует генерацию (N-59). При потере фокуса и по Enter значение возвращается, ошибка снимается. Допустимое значение применяется сразу, без ожидания 400 мс. Решение N-65 (номер N-64 уже занят подписями окна «Сохранить код»). Затронуты смещения картинки и глифа TrueType. Задержка привязки `Delay="400"` и остальные числовые поля не менялись.

Загрузка параметров картинки и шрифта записывала смещение без местной проверки диапазона: её делал только `ModelValidation` при чтении файла. `LoadState` и `ApplyParameters` принимают параметры и из памяти, поэтому значение ограничивается тем же диапазоном при записи в `_offsetX` и `_offsetY`.

`dotnet build --no-incremental` и `dotnet build -c Release --no-incremental` — 0 предупреждений, 0 ошибок. `dotnet test` Debug и Release — **2565 тестов, все прошли** (2351 в `Image2Gdram.Core.Tests`, 172 в `Image2Gdram.App.Tests`, 17 в `Image2Gdram.Fonts.Wpf.Tests`, 25 в `Image2Gdram.Imaging.Wic.Tests`), 0 пропущено; до исправления — 2534.

2026-10-13, ветка `fix_shifting_y`.

Замечание заказчика: «Смещение Y» сдвигает не в ту сторону — нужно как на координатных осях: при «-10» изображение уходит вниз. Решение N-69: X без изменений (плюс — вправо), Y — плюс вверх, минус вниз; правило одно для обеих вкладок (смещение картинки и смещение глифа TrueType в ячейке). Изменено ядро в двух точках: `ResizeStep.Apply` (`originY - offsetY`) и `TrueTypeGlyphSource.Render` (`baseline - Options.OffsetY`), плюс XML-комментарий `TrueTypeOptions.OffsetY`. Не менялись: ViewModel, валидация, пределы N-67 (`OffsetLimits` симметричны) — в них знак не участвует. Миграция файлов прежних версий — абзац ниже. Новые тесты: `ResizeStepTests.Positive_offset_y_moves_up_and_negative_moves_down`, `ImagePipelineTests.Negative_offset_y_moves_the_picture_down`, `TrueTypeGlyphSourceTests.Negative_offset_y_moves_the_glyph_down`, `OffsetSignTests` (2 теста); `Offset_shifts_and_clips` и `Offsets_move_the_glyph_and_overflow_is_clipped` переписаны под новый знак.

`dotnet build --no-incremental` и `dotnet build -c Release --no-incremental` — 0 предупреждений, 0 ошибок. `dotnet test` Debug и Release — **2640 тестов, все прошли** (2378 в `Image2Gdram.Core.Tests`, 220 в `Image2Gdram.App.Tests`, 17 в `Image2Gdram.Fonts.Wpf.Tests`, 25 в `Image2Gdram.Imaging.Wic.Tests`), 0 пропущено; до исправления — 2634. Этап 10 остаётся `completed`.

2026-10-13, ветка `fix_shifting_y` (продолжение).

Миграция файлов прежних версий (дополнение к N-69): версия формата `.iiu` и `settings.json` повышена до 2 (`ProjectDocument.FormatVersion`, `AppSettings.FormatVersion`), запись всегда идёт в версии 2. Версия 1 принимается: `LegacyMigration.FlipOffsetY` (`src/Image2Gdram.Core/Persistence/LegacyMigration.cs`) меняет знак `Processing.OffsetY` и `GlyphOffsetY` в DTO перед проверкой `ModelValidation` в `ProjectSerializer.Load` и `SettingsMapping.Read`. Пресеты (`PresetCatalog.FormatVersion` 1) не менялись: смещений в них нет. Старая программа не откроет проект версии 2 (сообщение о версии), а настройки версии 2 сбросит с предупреждением. Новые тесты: в `ProjectSerializerTests` и `SettingsServiceTests` — `Legacy_version_1_flips_offset_y_and_keeps_offset_x`, `Legacy_version_1_flips_zero_and_boundary_offsets`, `Version_2_roundtrip_keeps_the_sign_and_writes_version_2` (по 4 теста в каждом классе); открытие проекта версии 1 через окно — `MainViewModelTests.Project_saved_by_an_old_version_opens_with_the_flipped_offset_y_and_the_same_picture`; в тестах «corrupt/unknown version» неподдерживаемые версии 3 и 9 вместо 2; в цикле «сохранить → загрузить» ожидается `"formatVersion": 2`.

`dotnet build --no-incremental` и `dotnet build -c Release --no-incremental` — 0 предупреждений, 0 ошибок. `dotnet test` Debug и Release — **2649 тестов, все прошли** (2386 в `Image2Gdram.Core.Tests`, 221 в `Image2Gdram.App.Tests`, 17 в `Image2Gdram.Fonts.Wpf.Tests`, 25 в `Image2Gdram.Imaging.Wic.Tests`), 0 пропущено; до миграции — 2640. Этап 10 остаётся `completed`.

## Доработки после этапа 10

2026-10-11, ветка `fix_moving_buttons_2`.

Замечание заказчика: кнопки «Копировать» и «Сохранить код...» перенести из нижней части левой панели вправо, в конец строки с именами выходных файлов над окном кода. Решение N-66 (номера N-64 и N-65 уже заняты). `CodeView` общий для обеих вкладок, поэтому кнопки стоят и на вкладке шрифтов, где блока «Результат» нет. При одном файле список подвкладок скрыт, строка с кнопками остаётся. Команды, меню и `ICodeSurface` не менялись.

`dotnet build --no-incremental` и `dotnet build -c Release --no-incremental` — 0 предупреждений, 0 ошибок. `dotnet test` Debug и Release — **2568 тестов, все прошли** (2351 в `Image2Gdram.Core.Tests`, 175 в `Image2Gdram.App.Tests`, 17 в `Image2Gdram.Fonts.Wpf.Tests`, 25 в `Image2Gdram.Imaging.Wic.Tests`), 0 пропущено; до доработки — 2565. `dotnet run -c Release --project tools/UiProbe -- dpi`: обе вкладки при 100, 125, 150, 175 и 200 %, обрезанных элементов 0. Снимки окна 1024×680 (`window_tab1.png`, `window_tab2.png`, масштаб системы 125 %) просмотрены: кнопки справа в строке имён файлов, левая панель их больше не содержит.

2026-10-11, ветка `fix_shifting_restrictions`.

Замечание заказчика: смещение X и Y не больше 80 % ширины и высоты (N-67). Округление вниз, `side * 80 / 100`. На картинке предел берётся от принятого размера: в режиме «Вручную» — поля, в режиме «По исходному» — кадр после поворота. На шрифте — от ячейки (6×8: 4 и 6, 8×8: 6 и 6, 12×16: 9 и 12). Если сторона уменьшилась, смещение ужимается с тем же знаком в том же изменении, без второго запроса «Сбросить правки?». Отказ от смены размера смещение не трогает. Абсолютные границы ±1024 и ±32, `ModelValidation` и формат `.iiu` не менялись: проект со смещением 500 при ширине 128 открывается, ViewModel записывает 102. N-65 сохраняется: пустой и недопустимый текст при выходе из поля возвращается к последнему допустимому значению, теперь уже внутри 80 %.

`dotnet build` (Debug) и `dotnet build -c Release --no-incremental` — 0 предупреждений, 0 ошибок. `dotnet test` Debug и Release — **2610 тестов, все прошли** (2374 в `Image2Gdram.Core.Tests`, 194 в `Image2Gdram.App.Tests`, 17 в `Image2Gdram.Fonts.Wpf.Tests`, 25 в `Image2Gdram.Imaging.Wic.Tests`), 0 пропущено; до доработки — 2568. Этап 10 остаётся `completed`.

2026-10-12, ветка `threshold_buttons`.

Замечание заказчика: у ползунка «Порог» слева кнопка «-», справа «+». Решение N-68. Кнопки стоят у порога картинки, у порога TrueType со сглаживанием и у порога растрового листа. Шаг 1, диапазон 0…255, на границе кнопка недоступна. Значение идёт через публичный сеттер, как у ползунка: пересчёт сетки и кода, запрос «Сбросить правки?» на вкладке картинок. Недопустимый текст в поле не мешает шагу: он считается от последнего принятого значения. `TextBoxCommit.Flush` сразу отдаёт текст при потере фокуса и по Enter, чтобы набор «200» и «+» раньше 400 мс дали 201. N-65 на порог не распространяется. Ядро, формат `.iiu`, `settings.json`, `ModelValidation` и `Delay="400"` не менялись. Порог не входит в пресет (N-26), подпись пресета не меняется.

`dotnet build --no-incremental` и `dotnet build -c Release --no-incremental` — 0 предупреждений, 0 ошибок. `dotnet test` Debug и Release — **2634 теста, все прошли** (2374 в `Image2Gdram.Core.Tests`, 218 в `Image2Gdram.App.Tests`, 17 в `Image2Gdram.Fonts.Wpf.Tests`, 25 в `Image2Gdram.Imaging.Wic.Tests`), 0 пропущено; до доработки — 2610. `dotnet run -c Release --project tools/UiProbe -- dpi`: обе вкладки при 100, 125, 150, 175 и 200 %, лист при 200 %, обрезанных элементов 0. Снимки `window_tab1.png`, `window_tab2.png` и `window_tab2_sheet.png` просмотрены (масштаб системы 100 %): кнопки по краям ползунка, поле справа, ширина левой панели прежняя. Этап 10 остаётся `completed`.

2026-10-17, ветка `fix_edge`.

Замечание заказчика: поле выбора алгоритма масштабирования перенести из раздела «Размер» в конец раздела «Бинаризация», сразу после «Порога», и назвать «Грань» (N-74). Меняется только интерфейс вкладки «Конвертер картинок»: значение `Label.Resample` и место `Grid` в `ImageConverterView.xaml`. Шаг конвейера остаётся третьим (`ResizeStep`, до перевода в серое). Ключи, `ResampleMode`, форматы `.iiu`, `settings.json` и пресетов не менялись. Новые тесты: `ResampleFieldLayoutTests`.

`dotnet build -c Debug --no-incremental` и `dotnet build -c Release --no-incremental` — 0 предупреждений, 0 ошибок. `.\build.ps1` — **2701 тест, все прошли** (2386 в `Image2Gdram.Core.Tests`, 273 в `Image2Gdram.App.Tests`, 17 в `Image2Gdram.Fonts.Wpf.Tests`, 25 в `Image2Gdram.Imaging.Wic.Tests`), 0 пропущено; до исправления — 2699. `UiProbe dpi` — 0 обрезанных элементов; на `window_tab1.png` поле «Грань» стоит под «Порогом». Этап 10 остаётся `completed`.

2026-10-17, ветка `fix_scheme`.

Замечание заказчика: из раздела «Упаковка» на обеих вкладках удалить поле «Схема», отображение всегда в цветах схемы «ЖКИ» (N-75). Из `ImageConverterView.xaml` и `FontGeneratorView.xaml` удалён `Grid` с `Label.Scheme`; удалены `OptionLists.Schemes` и ключи `Label.Scheme`, `Opt.Scheme.Lcd`, `Opt.Scheme.Oled`; во ViewModel обеих вкладок `Scheme` — свойство только для чтения со значением `ColorScheme.Lcd`, при сохранении параметров и пользовательских пресетов пишется `ColorScheme.Lcd`; значение по умолчанию `SchemeProperty` у `PixelGridControl`, `GlyphTableControl` и `StringPreviewControl` — `ColorScheme.Lcd`. Ядро, байты, сгенерированный код и форматы `.iiu`, `settings.json` и пресетов не менялись. Новые тесты: `SchemeFieldRemovalTests` (6 тестов).

`dotnet build -c Debug --no-incremental` и `dotnet build -c Release --no-incremental` — 0 предупреждений, 0 ошибок. `.\build.ps1` — **2707 тестов, все прошли** (2386 в `Image2Gdram.Core.Tests`, 279 в `Image2Gdram.App.Tests`, 17 в `Image2Gdram.Fonts.Wpf.Tests`, 25 в `Image2Gdram.Imaging.Wic.Tests`), 0 пропущено; до исправления — 2701. `UiProbe dpi` — 0 обрезанных элементов; на `window_tab1.png` и `window_tab2.png` в разделе «Упаковка» нет поля «Схема», сетка и таблица символов светлые с тёмными точками. `publish\image2gdram_converter.exe` пересобран и проверен запуском. Этап 10 остаётся `completed`.

2026-10-24, ветка `fix_hover_text`.

Замечание заказчика: новый формат строки подсказки под сеткой «Результат» (N-76, версия 0.1.12). Номер байта пишется сначала в hex, затем в скобках в dec; «Значение» переименовано в «Значение байта» и стоит перед «Бит»; после «Бит» добавлено «Значение бита: (0|1)» — бит итогового байта после инверсии; поле «Активный» удалено. Номер байта в кадре приведён к тому же порядку «hex (dec)» (уточняет N-34). Ядро, байты, сгенерированный код и форматы `.iiu`, `settings.json` и пресетов не менялись. Новые тесты: точная строка для точки 4×4, инверсия, бит в середине байта для MSB-first и 6-битного горизонтального режима T6963C, суффикс всех кадров GIF, строка на вкладке шрифтов, отсутствие ключей `Hover.Yes` и `Hover.No`.

`dotnet build -c Debug --no-incremental` и `dotnet build -c Release --no-incremental` — 0 предупреждений, 0 ошибок. `.\build.ps1` — **2713 тестов, все прошли** (2386 в `Image2Gdram.Core.Tests`, 285 в `Image2Gdram.App.Tests`, 17 в `Image2Gdram.Fonts.Wpf.Tests`, 25 в `Image2Gdram.Imaging.Wic.Tests`), 0 пропущено; до доработки — 2707. `UiProbe dpi` — 0 обрезанных элементов. На опубликованном exe строка нового формата видна на обеих вкладках и не перекрывает имя файла и окно кода. Этап 10 остаётся `completed`.

2026-10-24, ветка `fix_info_line2`.

Замечание заказчика: значение бита в строке подсказки без скобок (N-77, версия 0.1.13), уточняет N-76. Шаблон `Hover.Cell` заканчивается на `Значение бита: {7}`; перед «Бит:» и между остальными полями — 4 пробела, между hex и двоичным значением байта — 2. `UserText.Hover` не менялся. Загрузка словаря через WPF XAML без `xml:space="preserve"` сжимала эти пробелы в один: тест `UiStringTests.Hover_templates_keep_spaces_when_loaded_as_wpf_xaml` был красным. Атрибут стоит только на `Hover.Cell` и `Hover.Frame`. Ядро, байты, сгенерированный код и форматы `.iiu`, `settings.json` и пресетов не менялись.

`dotnet build -c Debug --no-incremental` и `dotnet build -c Release --no-incremental` — 0 предупреждений, 0 ошибок. `.\build.ps1` — **2714 тестов, все прошли** (2386 в `Image2Gdram.Core.Tests`, 286 в `Image2Gdram.App.Tests`, 17 в `Image2Gdram.Fonts.Wpf.Tests`, 25 в `Image2Gdram.Imaging.Wic.Tests`), 0 пропущено; до доработки — 2713. `UiProbe dpi` — 0 обрезанных элементов. Этап 10 остаётся `completed`.

2026-10-26, ветка `fix_move_scale`.

Замечание заказчика: поля «Масштаб» и «Сетка» перенести в заголовок блока «Результат» (N-78, версия 0.1.14), уточняет N-24. На вкладке «Конвертер картинок» подпись, список и флажок убраны из верхней строки. В ней остаются «Отменить», «Повторить» и размер результата. Заголовки «Исходник» и «Результат» стоят в одной строке, поэтому верх исходника и верх сетки совпадают. Группа центрируется колонками `* / Auto / *`, ширина списка 140, как на вкладке шрифтов. Первая строка README показывает версию выпуска (N-79); имя продукта «Image2GDRAM Converter 1.0» в exe и в заголовках файлов остаётся по п. 1.1 ТЗ и D-02. Вкладка шрифтов, ядро, байты, код и форматы `.iiu`, `settings.json` и пресетов не менялись. Новые тесты: `ZoomFieldLayoutTests` (3), `ReadmeVersionTests` (1).

`dotnet build -c Debug --no-incremental` и `dotnet build -c Release --no-incremental` — 0 предупреждений, 0 ошибок. `.\build.ps1` — **2718 тестов, все прошли** (2386 в `Image2Gdram.Core.Tests`, 290 в `Image2Gdram.App.Tests`, 17 в `Image2Gdram.Fonts.Wpf.Tests`, 25 в `Image2Gdram.Imaging.Wic.Tests`), 0 пропущено; до доработки — 2714. `UiProbe dpi` — 0 обрезанных элементов. На `window_tab1.png` группа стоит в заголовке «Результата» по центру, верх исходника и сетки на одном уровне. `publish\image2gdram_converter.exe` пересобран (162 886 552 байт) и запущен. Этап 10 остаётся `completed`.

2026-10-27, ветка `fix_scale3`.

Замечание заказчика: в разделе «Размер» убрать режимы размера, вписывание, выравнивание и смещения X/Y. Фрагмент выбирается прямоугольником на исходнике (N-80, K-07, Q-14, версия 0.1.15). Пропорции прямоугольника равны ширине и высоте с учётом поворота. Масштаб k — число выходных пикселей на один пиксель исходника; k > 1 увеличивает, k < 1 уменьшает. Прямоугольник хранится центром и k в координатах кадра без поворота. «Вписать» — начальное положение, смена ширины, высоты и поворота, и кнопка. Отражение прямоугольник не двигает. «Растянуть» не переносится: при открытии старого файла показывается предупреждение, прямоугольник вписывается. Форматы `.iiu` и `settings.json` — версия 3; версии 1 и 2 читаются (сначала смена знака Y, затем перевод в прямоугольник). Смещения глифа на вкладке шрифтов не менялись. Байты при вписанном прямоугольнике и точных пропорциях совпадают с прежним «Вписать» по центру; на дробных краях расхождение ожидаемо (N-80).

`dotnet build -c Debug --no-incremental` и `dotnet build -c Release --no-incremental` — 0 предупреждений, 0 ошибок. `.\build.ps1` — **2715 тестов, все прошли** (2406 в `Image2Gdram.Core.Tests`, 267 в `Image2Gdram.App.Tests`, 17 в `Image2Gdram.Fonts.Wpf.Tests`, 25 в `Image2Gdram.Imaging.Wic.Tests`), 0 пропущено; до доработки — 2718. `UiProbe all`: все сценарии в пределах (240×128 максимум 100 мс, перемещение прямоугольника 65 мс; 1024×1024 максимум 124 мс, перемещение 113 мс; исходник 2048×2048 — 163 мс; шрифты — 73 мс); `dpi` — 0 обрезанных элементов. `.\run.ps1 -Test` опубликовал `publish\image2gdram_converter.exe` (162 911 128 байт, Product «Image2GDRAM Converter», FileVersion 1.0.0.0). На `test_pattern_240x128.png` пресет 128×64 дал масштаб 0.5 и фрагмент 256 x 128; поворот 90° — масштаб 0.267 и фрагмент 240 x 480; пресет WG240128A — скопированный A51 совпал с эталоном `h_msb_8.bin`. Этап 10 остаётся `completed`.

2026-10-31, ветка `fix_oled`.

Замечание заказчика: вернуть поле «Схема» (ЖКИ / OLED) в конец раздела «Упаковка» на обеих вкладках (N-81, отмена N-75, версия 0.1.16). Поведение то же, что до N-75: OLED-пресеты ставят светлые точки на тёмном фоне, пресеты ЖКИ — тёмные точки на светлом, без пресета схема OLED, ручная смена даёт «Пользовательский (на основе …)». Схема снова пишется в настройки, проект и пользовательский пресет. Ядро, байты, код и форматы `.iiu`, `settings.json` и пресетов не менялись. Тесты `SchemeFieldRemovalTests` заменены на `SchemeFieldTests`.

`dotnet build -c Debug --no-incremental` и `dotnet build -c Release --no-incremental` — 0 предупреждений, 0 ошибок. `.\build.ps1` — **2716 тестов, все прошли** (2406 в `Image2Gdram.Core.Tests`, 268 в `Image2Gdram.App.Tests`, 17 в `Image2Gdram.Fonts.Wpf.Tests`, 25 в `Image2Gdram.Imaging.Wic.Tests`), 0 пропущено; до доработки — 2715. `UiProbe dpi` — 0 обрезанных элементов. На опубликованном exe «Схема» — последний пункт «Упаковки» на обеих вкладках; смена схемы с пресета WG240128A на OLED даёт подпись «Пользовательский (на основе WG240128A)». `publish\image2gdram_converter.exe` — 162 911 128 байт, Product «Image2GDRAM Converter», FileVersion 1.0.0.0. Этап 10 остаётся `completed`.

2026-12-20, ветка `fix_0.1.17_video`.

Новая функция вне ТЗ 1.0: извлечение кадров из видео (версия 0.1.17). План согласован с заказчиком в сессии гриля 2026-12-20 (три раунда вопросов; фактическая база проверена независимо: версии Vortice, требования `ComWrappers` в .NET 8, `ImageLimits` в коде). Решения — N-82…N-95 в `decisions.md`, вопросы заказчику — Q-15, Q-16. Согласованные решения, меняющие черновик плана: привязка к Media Foundation — классический `[ComImport]`, а не `[GeneratedComInterface]` (N-82; запасной путь — при первой блокирующей проблеме маршалинга, с уведомлением заказчика); отмена диалога выбора кадра оставляет кадр 0 (N-84); политика медленного 4K — оптимизация горячих путей в 0.1.17, релиз не блокируется (N-94); проверка поворота на реальных роликах и сценарий HEVC убраны из нашей приёмки и отданы заказчику в `pmi.md`, риск принят (N-95). Остальное — по черновику: общий «Открыть...» с распознаванием по `ftyp` и модальным выбором кадра (N-84, N-93), «видео как анимация» исключено (N-86), `.iiu` остаётся версии 3 с необязательным `sourcePositionTicks` (N-87), время кадра в заголовке-комментарии (N-90), тестовые ролики генерируются в рантайме через Sink Writer (N-91), лимиты кадров как у изображений (N-94).

Контрольная точка каждого этапа: `dotnet build -c Debug --no-incremental` и `-c Release --no-incremental` — 0 предупреждений и 0 ошибок, `.\build.ps1` — все тесты зелёные; после этапа обновляются этот файл, `decisions.md` и коммит (не пушить).

| № | Этап | Статус | Результат этапа |
|---|---|---|---|
| V1 | Вертикальный срез | `completed` | Через общий «Открыть...» открывается MP4/MOV с H.264; кадр на позиции 0 проходит весь конвейер: сетка, код, сохранение. Core (`Image2Gdram.Core.Video`): `VideoInfo`, `VideoFrame`, `IVideoFrameSource`, `IVideoDecoder`, `VideoLoadError`/`VideoLoadException`, `VideoFileSniffer`, `VideoOrientation`, `VideoTime`, `ImageFileFormat.Video`. Новая сборка `src/Image2Gdram.Video.Mf` (`net8.0-windows`, без WPF): interop на `[ComImport]` (N-82), `MfVideoDecoder` — переход к ключевому кадру, чтение вперёд до метки ≤ t, строки по знаку stride, BGRA→RGBA, A = 255, обрезка по апертуре, поворот из `MF_MT_VIDEO_ROTATION` (N-89). Интеграция: фильтр диалога, `LoadPathAsync`, регистрация в `App`, ключи `Error.Video.*`. Тесты: Core (сниффер, ориентация, время), `Video.Mf.Tests` (ролики через Sink Writer: точный кадр, маркер, A = 255, высота 1080, файл свободен после `Dispose`, коды ошибок), `App.Tests` на поддельном декодере |
| V2 | Диалог выбора кадра | `completed` | Модальное окно: ползунок по длительности, поле времени, кнопки «кадр назад/вперёд» и «±1 с», превью, «Взять кадр»; кнопка «Кадр видео...» и время кадра на вкладке (только для видео); диалог открывается и при первом открытии видео, отмена оставляет кадр 0 (N-84); перевыбор сохраняет прямоугольник (N-80) и параметры, правки сбрасываются через существующий запрос (N-54). Core: `VideoPreviewScaler` (превью ≤ 640 px, усреднение по площади), `VideoFrameCache` (LRU 64 МБ превью + последний полноразмерный), `LatestRequestGate`; `IVideoFrameSource.ReadNextFrame`/`ReadKeyFrameNear` и быстрый путь < 2 с без перехода в `ReadFrameAt` (N-85, N-96). Приложение: `VideoFramePickerViewModel`, `VideoFramePickerWindow`, `IDialogService.PickVideoFrame`, `ReplaceVideoFrame`. Тесты: Core (+27), MF (+10: последовательность меток, ключевые кадры дефолтного GOP 3 с, быстрый путь, overshoot — N-97), App (+26: ViewModel на поддельном источнике, сценарии вкладки). UiProbe: новый режим `perf-video` (1080p: ключевой 21 мс, точный 88 мс; 4K: 64 мс и 283 мс — в пределах 1 с, N-94) и секция диалога в `dpi` (0 обрезанных элементов при 100–200 %) |
| V3 | Сохранение и интеграция | `completed` | В `.iiu` — необязательное `sourcePositionTicks` (`long?`, кванты 100 нс, `JsonIgnore WhenWritingNull`) при версии формата 3 (N-87): в DTO проекта, не в параметрах вкладки; файлы без видео побайтно не изменились (проверено сравнением до/после), старая программа неизвестное поле игнорирует. `MainViewModel` завёл поле `_videoDecoder`; `OpenProjectFile` распознаёт видео-исходник (ftyp), читает кадр на сохранённой позиции через `AttachVideoFrame` — без диалога и без сброса прямоугольника; позиция за концом — последний кадр с предупреждением `DiagnosticCode.VideoPositionBeyondEnd` (новый код в конце перечисления, ключ `Diag.VideoPositionBeyondEnd`, строка состояния, N-98); нет файла или ошибка открытия — `LoadUnavailableSource` сохраняет путь, прямоугольник, правки и позицию (N-99, заодно исправлены прежние потери прямоугольника и «чужой» путь). «Последние файлы» с видео работали уже, добавлен регрессионный тест. Время кадра в заголовке-комментарии (N-90): `ImageSourceInfo.SourcePosition` → «Источник: clip.mp4, 00:12.345», для остальных источников вывод не изменился. Решения N-98, N-99. Тесты: Core (+8: цикл позиции, отсутствие поля, старый v3, отрицательная позиция, золотой заголовок видео, `IsVideoFile`), App (+6 `VideoProjectTests`: цикл «сохранить → загрузить» с побайтным повторным сохранением, старый файл без поля, за концом, отсутствующий файл, ошибка открытия, последние файлы) |
| V4 | Надёжность, поставка, документация | `completed` | Аудит надёжности по N-88 (N-100, N-101): все пути ошибок видео пройдены кодом; добавлены `MfErrorsTests` (12 случаев — маппинг HRESULT) и `VideoErrorTextTests` (5 — полнота `UserText.VideoLoad`); `CodecMissing` без FourCC получил отдельную фразу `Error.Video.CodecMissingUnknown` (N-100). Публикация: exe 162 980 243 байта (+69 115 к 0.1.16), запуск без прав администратора, открытие сгенерированного ролика через UI Automation подтверждено снимками. Документация: `changelog.md` `[0.1.17]`, README 0.1.17, `user_guide.md` (раздел про видео), `output_formats.md` (видеоисточник), `pmi.md` (п. 3.5 и протокол 4.5 — ручные проверки Q-15, Q-16, N/KN, HDR, GOP/VFR), `requirements_checklist.md` (раздел «Функции вне ТЗ 1.0», ВТ.1–ВТ.11), `architecture.md`. Полный регресс: `.\build.ps1` — 2866 зелёных; `UiProbe all` — perf в пределах, perf-video 1080p 22/91 мс и 4K 68/284 мс, dpi — 0 обрезанных при 100–200 % |

Выполнено в V1 на 2026-12-20. Часть 1: типы Core `Image2Gdram.Core.Video` (`VideoInfo`, `VideoFrame`, `IVideoFrameSource`, `IVideoDecoder`, `VideoLoadError`/`VideoLoadException`, `VideoFileSniffer`, `VideoOrientation`, `VideoTime`), `ImageFileFormat.Video` и 31 тест в `tests/Image2Gdram.Core.Tests/Video/`. Часть 2 (завершающая): сборка `src/Image2Gdram.Video.Mf` — interop `[ComImport]` (`IMFAttributes`, `IMFMediaType`, `IMFSample`, `IMFMediaBuffer`, `IMF2DBuffer`, `IMFSourceReader`; порядок методов и GUID сверены со заголовками SDK скриптом), `MediaFoundationRuntime` (ленивый `MFStartup`), `MfVideoDecoder`/`MfVideoFrameSource` по N-89 (переход к ключевому кадру, чтение вперёд до метки ≤ t, строки по знаку stride, BGRA→RGBA, A = 255, обрезка по апертуре, поворот через `RotateFlipStep`, сериализация доступа через `SemaphoreSlim`, детерминированное освобождение COM в `Dispose`); проект `tests/Image2Gdram.Video.Mf.Tests` — 19 тестов на роликах H.264 320×240@30, генерируемых в рантайме через Sink Writer (N-91): точные номера кадров 0/1/45/89, цветной маркер по углам (stride, порядок строк, BGRA), A = 255, позиция за концом → последний кадр, файл свободен после `Dispose`, переименованный текст → `Unsupported`, обрезанный MP4 → `Corrupted`, отсутствующий файл → `IoError`, плюс 6 тестов `FrameCopyTests` (±pitch/±stride, апертура). Интеграция в приложение: фильтр диалога с группой «Видео», `ImageConverterViewModel.LoadPathAsync` маршрутизирует файл с боксом `ftyp` в `IVideoDecoder` (кадр на позиции 0, `DecodedImage(ImageFileFormat.Video, …)`), источник видео освобождается при загрузке изображения, в `UnloadPixels`/`ResetSession` и при отказе от сброса правок; `MainViewModel` и `App` пробрасывают `MfVideoDecoder`; ключи `Error.Video.*` и `UserText.VideoLoad`. Тесты `App.Tests` — 6 сценариев `VideoOpenTests` на поддельном декодере (маршрутизация, алерт `CodecMissing` с FourCC, `NotAvailable` без декодера, disposal источника, отказ от сброса правок). Примечание: в xUnit 2.9.3 `SkipException` не имеет публичных конструкторов, поэтому при отсутствии H.264-кодировщика тесты `Video.Mf.Tests` завершаются early-return с сообщением `SKIP:` в лог, а не через динамический skip. Фактические находки по маршалингу и кодам ошибок записаны в уточнении к N-89 в `decisions.md`. Контрольная точка: Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `.\build.ps1` — **2772 из 2772** (было 2747 после части 1, до доработки — 2716). Диалог выбора кадра (N-84) и остальное — в этапах V2–V4.

Выполнено в V2 на 2026-12-20. Core (`Image2Gdram.Core.Video`): `VideoPreviewScaler.Reduce` (длинная сторона ≤ 640, короткая — делением вниз с минимумом 1, усреднение по площади с частичным покрытием, округление half-up, все 4 канала; при размере ≤ предела — независимая копия), `VideoFrameCache` (LRU по байтам, бюджет 64 МБ параметром конструктора, ключ — запрошенная позиция в тиках, при превышении вытесняются самые старые, но свежая запись остаётся всегда; отдельный слот последнего полноразмерного кадра вне бюджета), `LatestRequestGate` (`BeginRequest`/`IsLatest`/`Invalidate` на Interlocked); +27 тестов. `IVideoFrameSource` получил `ReadNextFrame` (следующий кадр после последнего возвращённого любым методом, `null` — конец потока, до первого чтения — первый кадр) и `ReadKeyFrameNear` (переход с клампом `duration − 1` и запасным в 0 + ровно один декод); `MfVideoFrameSource.ReadFrameAt` получил быстрый путь N-85: цель впереди последнего кадра < 2 с — дочитывание без `SetCurrentPosition`, совпадение с его меткой — возврат без декодирования, overshoot-кадр откладывается в `_pending` и первым отдаётся `ReadNextFrame` (N-96); внутренние `SeekCount`/`DecodedCount` для тестов. Приложение: `VideoFramePickerViewModel` (ObservableValidator; `PositionMs` для ползунка, `PositionText` с валидацией `mm:ss.fff` и дробными долями («.5» = 500 мс), подпись «{0} / {1}», шаги кнопок на длительность текущего кадра, `BeginScrub`/`EndScrub`/`ScrubToAsync`, `Take`/`Cancel`/`Shutdown`; декодирование — `Task.Run` + отмена предыдущего + `LatestRequestGate`, через `RecalcScheduler` не идёт; команды шага с `AllowConcurrentExecutions = true`), `Views/VideoFramePickerWindow` (в code-behind только драг ползунка через `PART_Track.Thumb`), `IDialogService.PickVideoFrame(source, start)` со всеми реализациями и заглушками, интеграция в `ImageConverterViewModel` (`IsVideo`, `VideoTimeText`, `PickVideoFrameCommand`, `ReplaceVideoFrame` — сохраняет прямоугольник N-80, в отличие от `LoadDecoded(userAction: true)`; диалог и при первом открытии видео, N-84), кнопка «Кадр видео...» и время кадра в `ImageConverterView.xaml`, 11 новых ключей в `Strings.ru-RU.xaml`. Тесты App: `VideoFramePickerViewModelTests` (поддельный источник с шлюзом чтений: в силе только последний запрос, отмена, драг → ключевые кадры → точный кадр после отпускания, кэш превью без повторного декодирования, валидация поля и разблокировка, ошибка декодирования, `Shutdown`) и +6 сценариев `VideoOpenTests`. UiProbe: режим `perf-video` (исходники генератора роликов общие с `Video.Mf.Tests` через Compile Include + `InternalsVisibleTo`; 1080p 210 кадров и 4K 120 кадров, дефолтный GOP 3 с — N-97; замеры со свежего источника: 1080p ключевой 21 мс / точный 88 мс (макс 93), 4K 64 мс / 283 мс (макс 317) — в пределах 1 с, оптимизация горячих путей по N-94 не требуется) и секция диалога в `dpi` (0 обрезанных элементов при 100–200 %, снимок `dialog_200.png` проверен визуально). Находки о генерации роликов (CleanPoint игнорируется кодировщиком, дефолтный GOP 3 с, VFR-вход регуляризуется с дублированием кадров, ICodecAPI без заголовков SDK сверить не с чем) записаны в N-97; решения механики диалога — N-96. Контрольная точка: Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `.\build.ps1` — **2835 из 2835** (было 2772). В V3 остаются: `sourcePositionTicks` в `.iiu`, открытие проекта на позиции, «последние файлы», время кадра в заголовке-комментарии (N-90); в V4 — надёжность, публикация и документация.

Выполнено в V3 на 2026-12-20. `.iiu`: необязательное поле `sourcePositionTicks` (`long?`, кванты 100 нс, `JsonIgnore(WhenWritingNull)`) в `ProjectImageDto` между `source` и `edits`; в модели — `ImageProjectTab.SourcePositionTicks` с проверкой неотрицательности (отрицательное в файле → `ProjectError.Corrupt`); поле живёт в DTO проекта, а не в `ImageTabParameters`, поэтому `settings.json` и пресеты не меняются (N-87). Побайтная идентичность файлов без видео проверена сравнением до/после: дампы `ProjectDocument.CreateDefault()` и богатого проекта, снятые до правок и после, совпали (`cmp`, 20150 и 21302 байта). Приложение: `MainViewModel` завёл поле `_videoDecoder`; `OpenProjectFile` ветвится по `VideoFileSniffer.IsVideoFile` (чтение заголовка вынесено в Core из приватного метода вкладки): видео открывается через `_videoDecoder` и подключается методом `ImageConverterViewModel.AttachVideoFrame` на сохранённой позиции — без диалога выбора кадра и без сброса прямоугольника; чтение синхронное, как WIC в соседней ветке. Позиция за концом (запрошено > `Info.Duration`) — последний кадр плюс предупреждение `DiagnosticCode.VideoPositionBeyondEnd` (новый код в конце перечисления; аргументы — запрошено/длительность/метка кадра в `mm:ss.fff`; ключ `Diag.VideoPositionBeyondEnd`; показ в строке состояния вместе с диагностиками проекта). Состояние вкладки при неоткрывшемся исходнике — новый `LoadUnavailableSource(path, position)` вместо `UnloadPixels`: сохраняются путь, прямоугольник, `_pending`, правки и позиция (N-99); попутно исправлены прежние потери прямоугольника и «чужой» путь предыдущего проекта, а ветка изображения теперь освобождает прежний источник видео (`DisposeVideoSource` стал публичным). Позиция наружу — `VideoPositionTicks` (метка кадра, иначе восстановленная); в `.iiu` пишется метка текущего кадра (N-96), цикл «сохранить → загрузить → сохранить» побайтно стабильлен. Заголовок-комментарий (N-90): `ImageSourceInfo.SourcePosition` → `HeaderCommentBuilder` пишет «Источник: clip.mp4, 00:12.345»; `PreviewRequest.SourcePosition` пробрасывает `_videoFrameTimestamp` из `Capture` в `Compute`; для не-видео вывод не изменился ни байтом (золотые тесты этапа 3 не трогались). «Последние файлы»: пробелов не найдено (видео идёт через `FileUsed` → `Remember`, `OpenRecent` маршрутизирует не-`.iiu` в `OpenPath`), добавлен регрессионный тест. Тесты: `FakeVideoSource`/`FakeVideoDecoder` вынесены из `VideoOpenTests` в `TestDoubles.cs` (у источника настраиваемая длительность и кламп за конец, как у реального); Core +8 (`ProjectSerializerTests`: цикл позиции с побайтным повторным сохранением, отсутствие поля, старый v3 без поля, отрицательная позиция — corrupt и в модели; `HeaderCommentTests`: золотой заголовок видео и отклонение отрицательной позиции; `VideoFileSnifferTests.IsVideoFile_reads_the_header_from_disk`), App +6 (`VideoProjectTests`: цикл с восстановлением позиции, прямоугольника и побайтным повторным сохранением; старый файл без поля открывается на кадре 0 без диалога; за концом — последний кадр и точный текст предупреждения; отсутствующий файл — параметры/правки/позиция/путь сохранены и переживают повторное сохранение; ошибка открытия видео — текст ошибки и сохранённая позиция; видео в «последних файлах» и переоткрытие оттуда). Решения N-98, N-99. Контрольная точка: Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `.\build.ps1` — **2849 из 2849** (было 2835). В V4 остаются: надёжность, публикация и документация.

Выполнено в V4 на 2026-12-20. **Аудит надёжности (N-88 → N-100, N-101).** Пройдены кодом все пути ошибок видео: «Открыть...» (`LoadPathAsync` → `LoadVideoAsync`, алерт `UserText.VideoLoad`; нет декодера — `Error.Video.NotAvailable`), «последние файлы» (`OpenRecent`: отсутствующий файл — `Error.RecentMissing`, иначе тот же `OpenPath`), открытие проекта (`OpenProjectVideo`: ошибка — `LoadUnavailableSource` + строка состояния), диалог выбора кадра и перевыбор (`VideoFramePickerViewModel`: ошибка декодирования — `ErrorText`, «Взять кадр» блокируется). Найден и закрыт пробел: `CodecMissing` без известного FourCC (отказ `MFCreateSourceReaderFromURL`) показывал «кодек ?» — добавлен ключ `Error.Video.CodecMissingUnknown` и ветка в `UserText.VideoLoad` (N-100). Добавлены тесты: `MfErrorsTests` (12 случаев — каждая ветка маппинга HRESULT→`VideoLoadError`, сохранение FourCC, неизвестный HRESULT → `Unsupported`) в `Image2Gdram.Video.Mf.Tests` и `VideoErrorTextTests` (5 — каждый код `VideoLoadError` даёт свою фразу словаря; `CodecMissing` с FourCC и без; `TooLarge` с размерами; `IoError` с причиной) в `Image2Gdram.App.Tests`. То, что здесь не воспроизвести (HEVC-ролик, N/KN-редакция без Media Foundation, HDR/10-бит, реальные ролики с телефона, аудио-only MP4 и кадр > 8192 на реальных файлах), перечислено как ручные проверки заказчика в `pmi.md` п. 3.5 и протоколе 4.5 (Q-15, Q-16, N-95, N-97, N-101). **Публикация.** `publish.ps1`: `publish/image2gdram_converter.exe` — 162 980 243 байта (+69 115 к 162 911 128 байт версии 0.1.16), Product «Image2GDRAM Converter», FileVersion 1.0.0.0. Ролик 320×240 (90 кадров) сгенерирован во временную папку генератором `VideoGenerator` из tests (scratch-проект вне репозитория); опубликованный exe запущен без прав администратора и через UI Automation открыт ролик: системный диалог «Открытие» → элемент `clip.mp4` → модальное окно «Выбор кадра видео» с превью кадра → «Отмена» → на вкладке время «00:00.000», кнопка «Кадр видео...», в сгенерированном коде заголовок «Источник: clip.mp4, 00:00.000; пресет: …»; закрытие штатное, код 0, `settings.json` на месте (снимки shot3_picker.png, shot4_tab_with_video.png). Техническая находка для следующих сессий: в этой среде системный диалог и модальные WPF-окна вложены в UIA-дерево главного окна — искать их надо от `$main.FindAll(Descendants)`, а не от `RootElement.Children`; взаимодействовать через `InvokePattern` после паузы ~10 с на инициализацию. **Документация.** `changelog.md` — раздел `[0.1.17]` (добавления и ограничения); `README.md` — версия 0.1.17 в первой строке и строке «Текущая версия» (сверяет `ReadmeVersionTests`), упоминание видео и Media Foundation; `user_guide.md` — подраздел «Видео как исходник» в разделе 3 (сценарий, диалог, позиция в проекте, ограничения) и дополнения в разделах 2 и 8; `output_formats.md` — раздел «Видеоисточник» со строкой «Источник: clip.mp4, 00:12.345» (формат сверен с золотым тестом `HeaderCommentTests`); `pmi.md` — п. 3.5 «Видео (0.1.17) — ручные проверки заказчика» (Q-15, Q-16, N/KN, HDR, GOP/VFR N-97, повреждённые файлы) и таблица протокола 4.5; `requirements_checklist.md` — новый раздел «Функции вне ТЗ 1.0» (ВТ.1–ВТ.11: пункт → где реализовано → чем проверено) и запись состояния в шапке; `architecture.md` — аудит V4 в разделе 3.7, тесты V4 в разделе 8, состояния и счётчики в разделе 10; `decisions.md` — N-100, N-101. **Полный регресс.** `dotnet build -c Debug --no-incremental` и `-c Release --no-incremental` — 0/0; `.\build.ps1` — **2866 из 2866** (было 2849 после V3; +12 случаев `MfErrorsTests` и +5 тестов `VideoErrorTextTests`); `dotnet run -c Release --project tools/UiProbe -- all` — perf все в пределах (240×128 максимум 107 мс, 1024×1024 максимум 119 мс, исходник 2048×2048 — 172 мс, шрифты — максимум 91 мс), perf-video 1080p ключевой 22 мс / точный 91 мс (макс 122), 4K 68/284 мс (макс 290) — в пределах 1 с (N-94), dpi — 0 обрезанных элементов при 100–200 % на обеих вкладках, листе и диалоге выбора кадра. Доработка 0.1.17 завершена; остаются только ручные проверки заказчика (Q-15, Q-16 и `pmi.md` п. 3.5).

2026-12-25, ветка `fix_0.1.18`.

Замечания заказчика к интерфейсу (N-102, версия 0.1.18): убрать подпись «Кадр» на левой панели вкладки «Конвертер картинок» и фразу пустого окна кода «Откройте изображение BMP, PNG, JPEG, GIF или видео MP4, MOV, M4V, 3GP.». Список номеров кадров GIF и флажок «Все кадры в один массив» оставлены (п. 4.1.1 ТЗ); вся строка списка скрывается по `IsAnimated`. Пока исходник не открыт, окно кода пустое; причина ошибки поля по-прежнему в этом окне. Ключи `Label.Frame` и `Code.NoImage` удалены. Кнопка «Кадр видео...», диалог выбора кадра и суффикс `Hover.Frame` не менялись. Имя продукта «Image2GDRAM Converter 1.0» и `FileVersion` 1.0.0.0 не менялись (D-02, N-79). Ядро, байты, код и форматы `.iiu` и `settings.json` не менялись.

`dotnet build -c Debug --no-incremental` и `dotnet build -c Release --no-incremental` — 0 предупреждений, 0 ошибок. `.\build.ps1` — **2870 тестов, все прошли** (2472 в `Image2Gdram.Core.Tests`, 315 в `Image2Gdram.App.Tests`, 41 в `Image2Gdram.Video.Mf.Tests`, 17 в `Image2Gdram.Fonts.Wpf.Tests`, 25 в `Image2Gdram.Imaging.Wic.Tests`), 0 пропущено; до доработки — 2866. `UiProbe all`: все сценарии в пределах (240×128 максимум 119 мс, 1024×1024 максимум 279 мс, исходник 2048×2048 — 374 мс, шрифты — 146 мс); perf-video 1080p 21/88 мс, 4K 67/275 мс; `dpi` — 0 обрезанных элементов. `.\run.ps1 -Test` опубликовал `publish\image2gdram_converter.exe` (162 980 243 байта, Product «Image2GDRAM Converter», FileVersion 1.0.0.0). На опубликованном exe: пустой старт без «Кадр» и без фразы пустого окна кода; PNG 240×128 без списка кадров; BIN совпал с эталоном; ошибка ширины в окне кода; GIF со списком кадров и сменой превью; видео с «Кадр видео...» и временем; вкладка шрифтов без изменений. Этап 10 остаётся `completed`.

2026-12-25, ветка `main`.

Ошибка копирования (N-103, версия 0.1.19): при «Копировать» текст попадал в буфер обмена, но программа показывала `CLIPBRD_E_CANT_OPEN`. `ClipboardService` пишет через `ClipboardRetry`: если после исключения WPF нужные данные уже в буфере, копирование считается успешным; иначе запись повторяется. То же для копирования символа. Имя продукта «Image2GDRAM Converter 1.0» и `FileVersion` 1.0.0.0 не менялись (D-02, N-79). Ядро, байты, код и форматы `.iiu` и `settings.json` не менялись.

`dotnet build -c Debug --no-incremental` и `dotnet build -c Release --no-incremental` — 0 предупреждений, 0 ошибок. `.\build.ps1` — **2875 тестов, все прошли** (2472 в `Image2Gdram.Core.Tests`, 320 в `Image2Gdram.App.Tests`, 41 в `Image2Gdram.Video.Mf.Tests`, 17 в `Image2Gdram.Fonts.Wpf.Tests`, 25 в `Image2Gdram.Imaging.Wic.Tests`), 0 пропущено; до доработки — 2870. Этап 10 остаётся `completed`.

## Итоговый отчёт (раздел 15 `agents.md`)

**Что сделано.** Программа «Image2GDRAM Converter» 1.0 по ТЗ: WPF-приложение на .NET 8 с вкладками «Конвертер картинок» и «Генератор шрифтов», ядро без WPF (загрузка, конвейер п. 4.1.2, упаковка, генераторы C51, STM32, A51 в двух вариантах и BIN, шрифты, пресеты, настройки, проекты `.iiu`), независимая эталонная упаковка, тестовые изображения, листы шрифтов и эталонные массивы, документация раздела 9 ТЗ, single-file exe.

**Структура.** `src/image2gdram_converter` (приложение), `src/Image2Gdram.Core` (`net8.0`), `src/Image2Gdram.Imaging.Wic` (декодер WIC), `src/Image2Gdram.Fonts.Wpf` (контуры глифов); `tests/` — `Image2Gdram.Reference` и четыре тестовых проекта xUnit; `tools/` — `TestAssetsGenerator`, `OutputSamples`, `UiProbe`, `compile-check.ps1`; `testdata/`, `docs/`. Подробно — `architecture.md`.

**Сборка, тесты, публикация.** `.\build.ps1` (или `dotnet build -c Release` и `dotnet test -c Release`), `.\publish.ps1` → `publish\image2gdram_converter.exe`. Запуск из исходников — `dotnet run --project src/image2gdram_converter -c Release`. Замеры — `dotnet run -c Release --project tools/UiProbe -- perf`. Подробно — `README.md`.

**Производительность (п. 5.1).** Замер 2026-10-27 (N-80), `tools/UiProbe`, Release, 16 логических процессоров, медиана и максимум из 9 замеров от изменения параметра до отрисованного кода: 240×128 — максимум 100 мс (перемещение прямоугольника 65 мс, предел 200), 1024×1024 — максимум 124 мс (перемещение 113 мс), исходник 2048×2048 в 1024×1024 — 163 мс (предел 1000), таблицы шрифтов 6×8, 8×8, 12×16 — максимум 73 мс (предел 200).

**Решения по неоднозначностям.** `decisions.md`: D-01…D-17 (раздел 7 `agents.md`), F-01…F-11 (формулы), N-01…N-80, конфликты K-01…K-07, вопросы Q-01…Q-14.

**Требует действий заказчика** (`docs/pmi.md`): согласование эталонов `testdata/reference/` (Q-08), тестовых изображений (Q-11) и пресетов UC1608, RG12864F (NT7108), RET012864DGPP3N (SSD1305) (Q-01); компиляция в Keil C51/A51, Keil MDK-ARM (AC5, AC6), IAR EWARM и STM32CubeIDE — на машине разработки компиляторов нет, `compile-check.ps1` пропускает дымовую проверку; проверка на физических дисплеях (SSD1306 и WG240128A обязательно); запуск на второй ОС, на минимальной конфигурации и при смене масштаба физического монитора; ответы на Q-02…Q-07, Q-10, Q-13 и Q-14 (отказ от «Растянуть»; решения по умолчанию действуют).

**Известные ограничения.** Цветные режимы (RGB565) только заложены в архитектуру, в интерфейсе их нет; пропорциональные шрифты не поддерживаются; драйверы дисплеев и тестовая прошивка не входят в поставку; смещение столбцов SH1106 и SSD1305 и деление NT7108 на половины выполняет драйвер; массивы больше 65535 байт для C51 и A51 только сопровождаются предупреждением; результат TrueType зависит от установленных в Windows шрифтов (эталоны шрифтов поэтому построены по растровым листам).

## Журнал

| Дата | Этап | Запись |
|---|---|---|
| 2026-10-03 | 0 | Начат анализ ТЗ. Прочитаны `agents.md` и `specification.md` целиком (включая приложения А–В). `docs/` не было. Добавлен `.gitignore`, `obj/` снята с учёта git. |
| 2026-10-03 | 0 | Созданы четыре файла состояния. `decisions.md`: 17 решений раздела 7 `agents.md` (D-01…D-17), 11 записей формул раздела 6 (F-01…F-11), 34 новых решения (N-01…N-34), 4 конфликта (K-01…K-04), 11 вопросов к заказчику (Q-01…Q-11). Чек-лист покрывает разделы 1–11 и приложения А–В ТЗ; все пункты «не реализовано». Перекрёстные ссылки проверены: все упомянутые ID определены. Сборка и тесты не выполнялись — код не создавался. Этап 0 → `completed`. |
| 2026-10-03 | 1 | Этап 1 → `in_progress`. Файлы состояния сверены с кодом и коммитами (ветка `1st_stage` от `219de94`, слияние PR #1 файлов не меняло); найдена незакоммиченная правка статусов в `decisions.md` (см. выше). |
| 2026-10-03 | 1 | Структура решения: приложение перенесено в `src/`, созданы `.sln`, `Directory.Build.props`, Core, Reference, Core.Tests. Первая сборка показала проверку лицензии ImageSharp 4.1.2 (предупреждения Debug, ошибка Release) — ссылка удалена, K-05 и Q-12. |
| 2026-10-03 | 1 | Ядро упаковки, эталон и тесты. `dotnet build` Debug и Release — 0 предупреждений, 0 ошибок; `dotnet test` — 1441 из 1441. Приложение запускается. Сверка с datasheet записана в D-01; решения N-35…N-38. Чек-лист и `architecture.md` обновлены. Этап 1 → `completed`. |
| 2026-10-04 | — | Q-09 и Q-12 закрыты решением N-39: декодер WIC, ImageSharp не используется. План этапа 2, `architecture.md`, чек-лист и `agents.md` приведены к этому решению. |
| 2026-10-04 | 1 | Сверка файлов состояния с кодом перед коммитом этапа 1. `architecture.md`: таблица раздела 10 приведена к факту этапа 1; в разделах 3.3 и 7 исправлены сигнатуры `IPacker` (`Format`, `Pack` в `Span`) и `PackerRegistry.Register(IPacker)`. Чек-лист и `decisions.md` совпадают с кодом — без изменений. Повторный прогон: Debug и Release — 0 предупреждений, 0 ошибок; `dotnet test` — 1441 из 1441. Этап 1 остаётся `completed`. |
| 2026-10-05 | 2 | Этап 2 → `in_progress`. Этап 1 в плане был `completed`, код и коммит этапа 1 на месте. |
| 2026-10-05 | 2 | Загрузка WIC, конвейер п. 4.1.2, история правок, генератор изображений приложения Б. Debug и Release — 0 предупреждений, 0 ошибок; `dotnet test` — 1534 из 1534. Приложение запускается. Решения N-40 и N-41. Этап 2 → `completed`. |
| 2026-10-05 | 3 | Этап 3 → `in_progress`. Этап 2 в плане `completed`, код и коммит этапа 2 на месте (ветка `3rd_stage` от `b6bd705`, рабочая копия чистая). |
| 2026-10-05 | 3 | Генераторы C51, STM32, A51 (модуль и фрагмент), BIN, заголовок, валидатор имён, кодировки, карта байтов, запись файлов, образцы и `compile-check.ps1`. Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `dotnet test` — 1772 из 1772. Дымовая компиляция пропущена: компиляторов нет. Приложение запускается. Решения N-42…N-45, K-06, Q-13. Этап 3 → `completed`. |
| 2026-10-06 | 4 | Этап 4 → `in_progress` (часть 1). Этап 3 в плане `completed`, код и коммит этапа 3 на месте (ветка `4th_stage` от `56972c0`). Записан критерий завершения всего этапа 4. |
| 2026-10-06 | 4 | Часть 1: модель таблицы, диапазоны, CP1251 (`GetString`, `TryFromDecoded`), заливка и суперсэмплинг, источник TTF, кэш контуров, проект `Image2Gdram.Fonts.Wpf` и его тесты. Решения N-46…N-50. Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `dotnet test` — 2102 из 2102. Приложение запускается. Инструмент записи сохранял новые файлы в CP1251 и портил символы вне CP1251 — файлы перекодированы в UTF-8 и проверены. Лист символов и импорт массивов переданы во вторую часть (раздел «Этап 4: передача второй части»). Этап 4 остаётся `in_progress`. |
| 2026-10-06 | 4 | Часть 2: лист символов, импорт массивов C и A51, раскладка в таблицу, сквозной путь в генераторы этапа 3. Решения N-51 и N-52. Контракты части 1 не менялись. Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `dotnet test` — 2343 из 2343. Новые файлы снова пришлось перекодировать в UTF-8. Этап 4 → `completed`. Этап 5 не начат. |
| 2026-10-06 | 5 | Этап 5 → `in_progress`. Этап 4 в плане `completed`, код и коммит этапа 4 на месте (`7c99dd0`, ветка `5th_stage`). Критерий: каталог пресетов, пользовательские пресеты, `settings.json` с запасным путём, проект `.iiu`, тесты «сохранить → загрузить → идентично»; `dotnet build` без ошибок и предупреждений, `dotnet test` зелёный; чек-лист 4.5 и приложения А обновлён. |
| 2026-10-06 | 5 | Каталог пресетов D-01, пользовательские пресеты, `settings.json` с запасным путём, проект `.iiu`. Решение N-53. Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `dotnet test` — 2374 из 2374. Новые файлы с кириллицей снова сохранялись в CP1251 и перекодированы в UTF-8. Этап 5 → `completed`. Этап 6 не начат. |
| 2026-10-06 | 6 | Этап 6 → `in_progress`. Этап 5 в плане `completed`. Критерий: оболочка, словарь строк, сетка, окно кода, правка, undo/redo, подсветка байта; чек-лист интерфейса; `dotnet build` без ошибок и предупреждений, `dotnet test` зелёный. |
| 2026-10-06 | 6 | Оболочка и вкладка «Конвертер картинок»: сетка, код, правки, пресеты, настройки и проект. Решение N-54. Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `dotnet test` — 2399 из 2399. Окно стартует. Новые файлы с кириллицей снова сохранены в CP1251 и перекодированы в UTF-8. Этап 6 → `completed`. Этап 7 не начат. |
| 2026-10-07 | 7 | Этап 7 → `in_progress`. Этап 6 в плане `completed`. Критерий: таблица 16×16, редактор символа, источники и диапазоны, предпросмотр строки; чек-лист вкладки шрифтов; `dotnet build` без ошибок и предупреждений, `dotnet test` зелёный. |
| 2026-10-07 | 7 | Вкладка «Генератор шрифтов»: таблица 16×16, редактор, источники, диапазоны, предпросмотр строки, импорт нескольких массивов. Решение N-55. Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `dotnet test` Debug — 2414 из 2414. Окно стартует. Этап 7 → `completed`. Этап 8 не начат. |
| 2026-10-07 | 8 | Этап 8 → `in_progress` (ветка `8th_stage` от `9fdca02`). Этап 7 в плане `completed`, код и коммит этапа 7 на месте. Критерий: замеры п. 5.1 (≤ 200 мс до 240×128 и для таблиц шрифтов, ≤ 1 с для 1024×1024) с записью результатов; асинхронный пересчёт с отменой проверен тестами; три глобальных обработчика исключений проверены отдельно; недопустимые поля обеих вкладок подсвечиваются и блокируют генерацию; PerMonitorV2 и отображение при 100–200 %; чек-лист 4.4.1.1, 5.1.4, 5.1.6, 6.1, 6.2, 7.2 (часть окна) обновлён; `dotnet build` без ошибок и предупреждений, `dotnet test` зелёный. |
| 2026-10-07 | 8 | Обработчики исключений, планировщик у каждой вкладки, валидация, пиксели экрана, окно в рабочей области, `tools/UiProbe`. Найдены и исправлены: общий планировщик терял расчёт второй вкладки; пустая сетка после очистки и сдвиг линий сетки; возврат поля к прежнему значению не снимал блокировку. Замеры п. 5.1 — все 45 сценариев в пределах (максимум 160 мс). Снимки окна 1024×680 при 100–200 % без обрезанных элементов. Восстановлены испорченные комментарии в 9 файлах. Решения N-56…N-59. Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `dotnet test` Debug — 2501 из 2501. Окно стартует. Этап 8 → `completed`. Этап 9 не начат. |
| 2026-10-07 | 9 | Этап 9 → `in_progress` (ветка `9th_stage` от `1f6e4ac`). Этап 8 в плане `completed`, код и коммит этапа 8 на месте. Критерий: `testdata/` с листами шрифтов и эталонами `testdata/reference/` (`index.md`, `.bin` и `.c` независимой реализацией), тест побайтного сравнения; `docs/user_guide.md`, `docs/output_formats.md`, `docs/pmi.md`, `README.md`, `build.ps1`, `publish.ps1`, single-file exe, который стартует и создаёт `settings.json` рядом с собой; чек-лист раздела 9 и RT обновлён; `dotnet build` без ошибок и предупреждений, `dotnet test` зелёный. |
| 2026-10-07 | 9 | Листы шрифтов 6x8, 8x8 и 12x16, эталоны `testdata/reference` независимым `ReferencePacker`, тест `ReferenceFileTests`. Документация раздела 9 ТЗ, `README.md`, `build.ps1`, `publish.ps1`. Exe около 155 МБ стартует без прав администратора и пишет `settings.json` рядом с собой. Решение N-60. Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `dotnet test` — 2506 из 2506. Этап 9 → `completed`. Этап 10 не начат. |
| 2026-10-07 | 10 | Этап 10 → `in_progress` (ветка `10th_stage` от `251886c`). Этап 9 в плане `completed`, коммит этапа 9 на месте, рабочая копия чистая. Записан критерий завершения этапа 10. Исходная точка: Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `dotnet test` — 2506 из 2506. |
| 2026-10-07 | 10 | Фаза А — аудит `docs/audit.md`: все пункты ТЗ и проверяемые требования `agents.md`. Подтверждено запуском: тройная генерация всех форматов совпала побайтно (ru-RU и инвариантная культура), `compile-check.ps1` пропускает компиляцию, `UiProbe` — все 45 замеров в пределах (максимум 195 мс для 1024×1024), 0 обрезанных элементов при 100–200 %, exe стартует и создаёт `settings.json`. Critical нет. Major: AU-01 (эталоны не проверяют путь программы), AU-02 (имя массива после пресета), AU-03 («Выход» игнорирует «Отмена»), AU-04 (защита исходников другой вкладки), AU-05 (испорченный словарь `Languages`), AU-06…AU-10 (сценарии вкладок без тестов). Minor: AU-11…AU-17. Код, тесты и `testdata/` не менялись. Инструмент записи сохранил `audit.md` в UTF-16 — файл перекодирован в UTF-8. |
| 2026-10-07 | 10 | Фаза Б: тесты AU-01…AU-17, затем исправления. Тест имени массива после пресета падал до исправления; тесты защиты исходников и текста ошибки проверены откатом исправления. Исправлены AU-02…AU-05, AU-11; решения N-61…N-63; руководство, ПМИ, чек-лист, `architecture.md`. Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `dotnet test` Debug и Release — 2534 из 2534 (было 2506). `UiProbe`: 45 замеров в пределах, 0 обрезанных элементов. `publish.ps1` пересобран, exe стартует и создаёт `settings.json`. `audit.md` правился через файл замен: инструмент правки пишет его в UTF-16; все изменённые файлы проверены как строгий UTF-8. Этап 10 → `completed`. |
| 2026-10-11 | — | Ветка `fix_shifting_2`: возврат последнего допустимого смещения X/Y при выходе из поля и по Enter (N-65). Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `dotnet test` — 2565 из 2565 (было 2534). Этап 10 остаётся `completed`. |
| 2026-10-11 | — | Ветка `fix_moving_buttons_2`: кнопки «Копировать» и «Сохранить код...» перенесены в строку файлов над окном кода (N-66). Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `dotnet test` — 2568 из 2568 (было 2565). `UiProbe dpi` — 0 обрезанных элементов. Этап 10 остаётся `completed`. |
| 2026-10-11 | — | Ветка `build1`: `run.ps1` — закрытие копии из `publish/` (`CloseMainWindow`, 15 с, `Kill` только с `-Force`), необязательные `-Clean` и `-Test`, затем `publish.ps1` и запуск exe; UTF-8 с BOM для Windows PowerShell 5.1. `README.md`, `architecture.md`. `.\run.ps1 -Test`: Release — 0 предупреждений, 0 ошибок; `dotnet test` — 2568 из 2568; exe опубликован и запущен. Повторный `.\run.ps1` закрыл запущенную копию без `-Force` и запустил новую; `publish\settings.json` сохранился. Этап 10 остаётся `completed`. |
| 2026-10-11 | — | Ветка `fix_shifting_restrictions`: смещение X/Y не больше 80 % стороны, ужатие при уменьшении размера (N-67). Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `dotnet test` — 2610 из 2610 (было 2568). Этап 10 остаётся `completed`. |
| 2026-10-12 | — | Ветка `threshold_buttons`: кнопки «-» и «+» у трёх полей порога (N-68). Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `dotnet test` — 2634 из 2634 (было 2610). `UiProbe dpi` — 0 обрезанных элементов. Этап 10 остаётся `completed`. |
| 2026-10-13 | — | Ветка `fix_shifting_y`: знак смещения Y — плюс вверх, минус вниз, на обеих вкладках (N-69). Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `dotnet test` — 2640 из 2640 (было 2634). Этап 10 остаётся `completed`. |
| 2026-10-13 | — | Ветка `fix_shifting_y`: миграция файлов прежних версий (дополнение к N-69) — версия формата `.iiu` и `settings.json` 2, версия 1 читается со сменой знака Y (`LegacyMigration.FlipOffsetY`). Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `dotnet test` — 2649 из 2649 (было 2640). Этап 10 остаётся `completed`. |
| 2026-10-14 | — | Ветка `fix_savecode_name`: подпись «Сохранить Код» у кнопки над окном кода, пункта меню «Файл» и заголовка окна выбора папки на обеих вкладках (N-70). Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `dotnet test` — 2650 из 2650 (было 2649). Этап 10 остаётся `completed`. |
| 2026-10-14 | — | Ветка `fix_saving_filenames`: окно «Сохранить Код» переведено на `SaveFileDialog` (`PickSaveOutput`, `OutputSaveFlow`, удалён `ShellFolderDialog`); имя файла в окне равно `ArrayName`, при изменении в окне проверяется валидатором, обновляет `ArrayName` и синхронно перегенерирует документ (N-71, заменяет N-64). Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `dotnet test` — 2682 из 2682 (было 2650). Этап 10 остаётся `completed`. |
| 2026-10-16 | — | Ветка `fix_a51_filename`: строка имён файлов над окном кода видна и при одном файле (A51, BIN); автоимя учитывает предел формата на обеих вкладках; признак ручного имени не зависит от порядка загрузки (N-72). `.\build.ps1`: Release — 0 предупреждений, 0 ошибок; `dotnet test` — 2694 из 2694 (было 2682). Этап 10 остаётся `completed`. |
| 2026-10-17 | — | Ветка `fix_threshold_buttons`: кнопки порога переведены на `RepeatButton` со стрелками ◀ и ▶ и привязкой `Delay`/`Interval` к ползунку (`LargeChange="1"`, стили `ThresholdStepButton`/`ThresholdDecreaseButton`/`ThresholdIncreaseButton` в `Shared.xaml`, удалены ключи `Button.Threshold*`, обновлены подсказки `Tip.Threshold*`, N-73). Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `dotnet test` — 2699 из 2699 (было 2694). `UiProbe dpi` — 0 обрезанных элементов. Этап 10 остаётся `completed`. |
| 2026-10-17 | — | Ветка `fix_edge`: поле выбора алгоритма масштабирования перенесено из раздела «Размер» в конец раздела «Бинаризация» после «Порога» и называется «Грань» (N-74). Порядок конвейера, ключи и форматы `.iiu`, `settings.json` и пресетов не менялись. Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `dotnet test` — 2701 из 2701 (было 2699). `UiProbe dpi` — 0 обрезанных элементов. Этап 10 остаётся `completed`. |
| 2026-10-17 | — | Ветка `fix_scheme`: из раздела «Упаковка» на обеих вкладках удалено поле «Схема», отображение всегда в цветах «ЖКИ» (N-75). Ядро, байты, код и форматы `.iiu`, `settings.json` и пресетов не менялись. Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `dotnet test` — 2707 из 2707 (было 2701). `UiProbe dpi` — 0 обрезанных элементов. Этап 10 остаётся `completed`. |
| 2026-10-24 | — | Ветка `fix_hover_text`: строка подсказки сетки — номер байта «hex (dec)», «Значение байта» перед «Бит», «Значение бита» в скобках, поле «Активный» удалено (N-76, версия 0.1.12). Ядро, байты, код и форматы `.iiu`, `settings.json` и пресетов не менялись. Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `dotnet test` — 2713 из 2713 (было 2707). `UiProbe dpi` — 0 обрезанных элементов. Этап 10 остаётся `completed`. |
| 2026-10-24 | — | Ветка `fix_info_line2`: значение бита в строке подсказки без скобок, промежутки полей в окне — 4 пробела (N-77, версия 0.1.13). Ядро, байты, код и форматы `.iiu`, `settings.json` и пресетов не менялись. Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `dotnet test` — 2714 из 2714 (было 2713). `UiProbe dpi` — 0 обрезанных элементов. Этап 10 остаётся `completed`. |
| 2026-10-26 | — | Ветка `fix_move_scale`: поля «Масштаб» и «Сетка» перенесены в заголовок блока «Результат», первая строка README показывает версию выпуска (N-78, N-79, версия 0.1.14). Ядро, байты, код и форматы `.iiu`, `settings.json` и пресетов не менялись. Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `dotnet test` — 2718 из 2718 (было 2714). `UiProbe dpi` — 0 обрезанных элементов. Этап 10 остаётся `completed`. |
| 2026-10-27 | — | Ветка `fix_scale3`: фрагмент на исходнике выбирается прямоугольником, в разделе «Размер» — ширина, высота и масштаб преобразования (N-80, K-07, Q-14, версия 0.1.15). Форматы `.iiu` и `settings.json` — версия 3. Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `dotnet test` — 2715 из 2715 (было 2718). `UiProbe all` — в пределах, `dpi` — 0 обрезанных элементов. Этап 10 остаётся `completed`. |
| 2026-10-31 | — | Ветка `fix_oled`: поле «Схема» возвращено в конец раздела «Упаковка» на обеих вкладках (N-81, отмена N-75, версия 0.1.16). Ядро, байты, код и форматы файлов не менялись. Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `dotnet test` — 2716 из 2716 (было 2715). `UiProbe dpi` — 0 обрезанных элементов. Этап 10 остаётся `completed`. |
| 2026-12-20 | — | Ветка `fix_0.1.17_video`: гриль плана извлечения кадров из видео с заказчиком (три раунда интерактивных вопросов; факты проверены независимо: Vortice 3.9.0 от 16.12.2026, требование своего `ComWrappers` для `[GeneratedComInterface]` в .NET 8, `ImageLimits` в коде). Решения N-82…N-95 и вопросы Q-15, Q-16 записаны в `decisions.md`; план этапов V1–V4 — в разделе «Доработки после этапа 10». V1 → `in_progress`. |
| 2026-12-20 | V1 | V1, часть 1: типы Core для видео (`Image2Gdram.Core.Video`) и `ImageFileFormat.Video`; 31 новый тест (сниффер ftyp, таблица поворота N-89, формат времени N-92, исключение N-88). Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `dotnet test` Release — **2747 из 2747** (было 2716). Осталось в V1: сборка `Image2Gdram.Video.Mf`, интеграция в приложение, тесты MF. |
| 2026-12-20 | V1 | V1 завершён (часть 2): сборка `Image2Gdram.Video.Mf` (interop `[ComImport]` по N-82, `MfVideoDecoder`/`MfVideoFrameSource` по N-89), 19 тестов `Video.Mf.Tests` на роликах через Sink Writer (N-91) плюс 6 тестов `FrameCopyTests`, интеграция в приложение (маршрутизация `LoadPathAsync` по `ftyp`, disposal источника, `Error.Video.*`, регистрация в `App`) и 6 тестов `VideoOpenTests` в `App.Tests` на поддельном декодере. Уточнение к N-89: флаги ENABLE/ADVANCED взаимоисключающи (вместе — `E_INVALIDARG`), `MF_E_INVALID_POSITION` → `Corrupted`, seek клампится к duration − 1. Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `.\build.ps1` — **2772 из 2772** (было 2747). V1 → `completed`, следующий этап — V2. |
| 2026-12-20 | V2 | V2 «Диалог выбора кадра» завершён. Core: `VideoPreviewScaler`, `VideoFrameCache`, `LatestRequestGate` (+27 тестов); `IVideoFrameSource.ReadNextFrame`/`ReadKeyFrameNear` и быстрый путь < 2 с без перехода в `MfVideoFrameSource.ReadFrameAt` с отложенным overshoot-кадром (N-96), +10 тестов MF. Приложение: `VideoFramePickerViewModel`/`VideoFramePickerWindow`, `IDialogService.PickVideoFrame`, `ReplaceVideoFrame` (сохраняет прямоугольник N-80), кнопка «Кадр видео...» и время кадра на вкладке, диалог при первом открытии видео (N-84), +26 тестов App. UiProbe: режим `perf-video` (1080p: ключевой 21 мс, точный 88 мс; 4K: 64 мс и 283 мс — в пределах 1 с, N-94) и секция диалога в `dpi` (0 обрезанных при 100–200 %). Находки о генерации роликов (CleanPoint игнорируется, дефолтный GOP 3 с, VFR регуляризуется, ICodecAPI без заголовков SDK не сверить) — N-97. Debug и Release (`--no-incremental`) — 0 предупреждений, 0 ошибок; `.\build.ps1` — **2835 из 2835** (было 2772). V2 → `completed`, следующий этап — V3. Коммит (не пушить). |
| 2026-12-20 | V3 | V3 «Сохранение и интеграция» завершён. `.iiu`: `sourcePositionTicks` (N-87) в DTO проекта; файлы без видео побайтно идентичны до/после (проверено `cmp` на дампах до и после правок). Открытие проекта на сохранённой позиции без диалога и без сброса прямоугольника; за концом — последний кадр + `DiagnosticCode.VideoPositionBeyondEnd` в строке состояния; неоткрывшийся исходник — `LoadUnavailableSource` (путь, прямоугольник, правки, позиция сохраняются, N-99). Заголовок-комментарий: «Источник: clip.mp4, mm:ss.fff» (N-90), вывод для не-видео не изменился. «Последние файлы» — пробелов нет, регрессионный тест. Решения N-98, N-99. Debug и Release (`--no-incremental`) — 0/0; `.\build.ps1` — **2849 из 2849** (было 2835; Core +8, App +6). V3 → `completed`, следующий этап — V4. Коммит (не пушить). |
| 2026-12-20 | V4 | V4 «Надёжность, поставка, документация» завершён — доработка 0.1.17 закрыта. Аудит N-88: все пути ошибок видео пройдены кодом; закрыт пробел `CodecMissing` без FourCC (ключ `Error.Video.CodecMissingUnknown`, N-100); добавлены `MfErrorsTests` (12 случаев) и `VideoErrorTextTests` (5), решения N-100, N-101. Публикация: exe 162 980 243 байта (+69 115 к 0.1.16); опубликованный exe через UI Automation открыл сгенерированный ролик (диалог выбора кадра, отмена оставила кадр 0, время «00:00.000» на вкладке, заголовок «Источник: clip.mp4, 00:00.000» в коде), закрытие с кодом 0. Документация: `changelog.md` `[0.1.17]`, README 0.1.17, `user_guide.md`, `output_formats.md`, `pmi.md` (п. 3.5, протокол 4.5), `requirements_checklist.md` (раздел «Функции вне ТЗ 1.0», ВТ.1–ВТ.11), `architecture.md`, `decisions.md`. Регресс: Debug/Release `--no-incremental` — 0/0; `.\build.ps1` — **2866 из 2866** (было 2849); `UiProbe all` — perf в пределах (240×128 макс 107 мс, 1024×1024 макс 119 мс, 2048×2048 — 172 мс, шрифты макс 91 мс), perf-video 1080p 22/91 мс, 4K 68/284 мс, dpi — 0 обрезанных при 100–200 % (включая диалог кадра). V4 → `completed`; остаются ручные проверки заказчика (Q-15, Q-16, `pmi.md` п. 3.5). Коммит (не пушить). |
| 2026-12-25 | — | Ветка `fix_0.1.18`: замечания заказчика к интерфейсу (N-102). Убраны подпись «Кадр» и фраза пустого окна кода; список кадров GIF и «Все кадры в один массив» оставлены; ошибка поля по-прежнему в окне кода. Debug и Release (`--no-incremental`) — 0/0; `.\build.ps1` — **2870 из 2870** (было 2866). `UiProbe all` — в пределах (240×128 макс 119 мс, 1024×1024 макс 279 мс, 2048×2048 — 374 мс, шрифты макс 146 мс), perf-video 1080p 21/88, 4K 67/275, dpi — 0 обрезанных. `.\run.ps1 -Test` опубликовал exe 162 980 243 байта; ручная проверка пустого старта, PNG, ошибки ширины, GIF, видео и вкладки шрифтов. Этап 10 остаётся `completed`. Коммит (не пушить). |
| 2026-12-25 | — | Доработка 0.1.19 (N-103): «Копировать» не показывает `CLIPBRD_E_CANT_OPEN`, если текст уже в буфере; занятый буфер повторяется. Debug и Release (`--no-incremental`) — 0/0; `.\build.ps1` — **2875 из 2875** (было 2870). Этап 10 остаётся `completed`. |
| 2026-12-25 | — | Ветка `fix_0.2.0`: замечание заказчика N-104 — на вкладке «Генератор шрифтов» из раздела «Размер» убраны строка «Пресет» и ряд кнопок «Сохранить», «Переименовать», «Удалить»; осталась только строка «Ячейка» со списком 6x8/8x8/12x16. ViewModel, `PresetApplication`, форматы `settings.json`/`.iiu` (версия 3), заголовок-комментарий с полем «пресет» и вкладка картинок не менялись. Новый тест разметки `FontSizeSectionLayoutTests` (2 теста: раздел шрифтов — только ячейка; раздел картинок — пресет и кнопки на месте), комментарии N-104 в `FontGeneratorViewModelTests`. Debug и Release (`--no-incremental`) — 0/0; `.\build.ps1` — **2877 из 2877** (было 2875). `UiProbe dpi` — 0 обрезанных при 100–200 %, снимки `window_tab1.png`/`window_tab2.png` подтверждают разметку. `.\run.ps1 -Test` опубликовал exe 162 980 243 байта; проверка опубликованного exe через UI Automation: вкладка шрифтов — в «Размере» только «Ячейка», смена 6x8→8x8→12x16 меняет таблицу и автоимя (1536/2048/6144 байт), упаковка и схема задаются вручную (схема байты не меняет); вкладка картинок — пресеты на месте (OLED128X64-0.96 → 128x64, WG240128A → 240x128), цикл сохранения/удаления пользовательского пресета работает без следов в `settings.json`; старый `settings.json` от 0.1.19 открылся без ошибок; закрытие чистое, `settings.json` перезаписан (обе вкладки, формат 3). Ручное открытие старого `.iiu` в окне не выполнялось — формат не менялся, круговые тесты зелёные. Документация: `decisions.md` (N-104), `requirements_checklist.md` (шапка 0.2.0, пункты 4.2.1.2, 4.3.0.2, 4.3.0.3, 4.5.2), `user_guide.md` (разделы 2, 4, 5, 7), `architecture.md`, `changelog.md` ([0.2.0]), README (0.2.0). Этап 10 остаётся `completed`. Коммит (не пушить). |
