using System.Diagnostics;
using System.Globalization;
using System.Text;
using Image2Gdram.Core.Video;
using Image2Gdram.Video.Mf;
using Image2Gdram.Video.Mf.Tests;

namespace Image2Gdram.UiProbe;

/// <summary>
/// Замеры декодирования кадров видео (этап V2, N-85, N-94): время ключевого кадра
/// (<see cref="IVideoFrameSource.ReadKeyFrameNear"/>) и точного кадра в середине GOP
/// (<see cref="IVideoFrameSource.ReadFrameAt"/>) на сгенерированных роликах 1080p и 4K.
/// GOP кодировщика H.264 Microsoft — 3 с по умолчанию и не настраивается без ICodecAPI (N-97),
/// поэтому точный кадр в середине GOP дочитывает до 45 кадров — оценка консервативная.
/// Каждый замер — со свежего источника, чтобы быстрый путь N-85 и кэш последнего кадра не влияли.
/// </summary>
internal static class VideoPerfProbe
{
    private const int Warmup = 1;
    private const int Runs = 3;

    public static async Task<bool> RunAsync(StringBuilder report, string root)
    {
        report.AppendLine("# Декодирование кадров видео (perf-video)");
        report.AppendLine();
        report.AppendLine("Ролики H.264 генерируются через Sink Writer во временной папке (N-91); GOP кодировщика — 3 с (N-97).");
        report.AppendLine("Каждый замер — со свежего источника: открывание файла в замер не входит. Медиана и максимум по " + Runs + " замерам после прогрева.");
        report.AppendLine();
        report.AppendLine("| Ролик | Кадров | Позиция | Ключевой кадр, мс | Точный кадр, мс | Точный, максимум, мс |");
        report.AppendLine("|---|---:|---:|---:|---:|---:|");

        string dir = Path.Combine(Path.GetTempPath(), "i2g-probe-video-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            bool ok = true;
            ok &= await MeasureAsync(report, dir, "1080p", 1920, 1080, frameCount: 210, positionMs: 4500, bitrate: 8_000_000u);
            ok &= await MeasureAsync(report, dir, "4K", 3840, 2160, frameCount: 120, positionMs: 3500, bitrate: 20_000_000u);
            return ok;
        }
        finally
        {
            try
            {
                Directory.Delete(dir, recursive: true);
            }
            catch (IOException)
            {
            }
        }
    }

    private static async Task<bool> MeasureAsync(StringBuilder report, string dir, string name, int width, int height, int frameCount, int positionMs, uint bitrate)
    {
        string path = Path.Combine(dir, $"perf_{name}.mp4");
        Console.WriteLine($"perf-video: генерация {name} ({width}x{height}, {frameCount} кадров)...");
        string? generated = await Task.Run(() => VideoGenerator.TryCreateH264(path, width, height, 30, frameCount, bitrate));
        if (generated is null)
        {
            report.AppendLine(CultureInfo.InvariantCulture, $"| {name} | {frameCount} | {positionMs} мс | SKIP: ролик не сгенерирован (нет кодировщика H.264, N-91) | | |");
            return true; // отсутствие кодировщика — не падение (N-91)
        }

        TimeSpan position = TimeSpan.FromMilliseconds(positionMs);
        var keyTimes = new List<double>();
        var exactTimes = new List<double>();
        for (int i = 0; i < Warmup + Runs; i++)
        {
            double key = TimeRead(path, source => source.ReadKeyFrameNear(position));
            double exact = TimeRead(path, source => source.ReadFrameAt(position));
            if (i >= Warmup)
            {
                keyTimes.Add(key);
                exactTimes.Add(exact);
            }
        }

        report.AppendLine(CultureInfo.InvariantCulture,
            $"| {name} | {frameCount} | {positionMs} мс | {Median(keyTimes):F0} | {Median(exactTimes):F0} | {exactTimes.Max():F0} |");
        Console.WriteLine(FormattableString.Invariant(
            $"perf-video {name}: ключевой {Median(keyTimes):F0} мс, точный {Median(exactTimes):F0} мс (макс {exactTimes.Max():F0})"));
        return true;
    }

    private static double TimeRead(string path, Func<IVideoFrameSource, VideoFrame> read)
    {
        using IVideoFrameSource source = new MfVideoDecoder().Open(path);
        var watch = Stopwatch.StartNew();
        read(source);
        watch.Stop();
        return watch.Elapsed.TotalMilliseconds;
    }

    private static double Median(List<double> values)
    {
        double[] sorted = values.Order().ToArray();
        return sorted.Length % 2 == 1
            ? sorted[sorted.Length / 2]
            : (sorted[(sorted.Length / 2) - 1] + sorted[sorted.Length / 2]) / 2;
    }
}
