namespace Image2Gdram.Video.Mf.Tests;

/// <summary>Общие для тестов ролики: генерируются один раз в temp-папке (N-91).</summary>
internal static class SharedVideo
{
    private static readonly string TempDirectory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "Image2GdramVideoMfTests");

    /// <summary>Обычный ролик 320×240, 30 fps, 90 кадров (3 с).</summary>
    internal static readonly Lazy<string?> Path = new(() =>
    {
        System.IO.Directory.CreateDirectory(TempDirectory);
        return VideoGenerator.TryCreateH264(System.IO.Path.Combine(TempDirectory, "test_h264.mp4"));
    });

    /// <summary>
    /// Длинный ролик 320×240, 30 fps, 300 кадров (10 с). У кодировщика H.264 Microsoft дефолтный GOP
    /// — 3 с (проверено 2026-12-20), поэтому ключевые кадры заведомо стоят на 0, 3, 6 и 9 с
    /// (кадры 0, 90, 180, 270). CleanPoint на входных сэмплах кодировщик игнорирует (N-97).
    /// </summary>
    internal static readonly Lazy<string?> LongPath = new(() =>
    {
        System.IO.Directory.CreateDirectory(TempDirectory);
        return VideoGenerator.TryCreateH264(
            System.IO.Path.Combine(TempDirectory, "test_h264_long.mp4"),
            VideoGenerator.Width,
            VideoGenerator.Height,
            VideoGenerator.Fps,
            frameCount: 300);
    });
}
