namespace Image2Gdram.Video.Mf.Tests;

/// <summary>Общий для тестов ролик: генерируется один раз в temp-папке (N-91).</summary>
internal static class SharedVideo
{
    internal static readonly Lazy<string?> Path = new(() =>
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "Image2GdramVideoMfTests");
        Directory.CreateDirectory(dir);
        return VideoGenerator.TryCreateH264(System.IO.Path.Combine(dir, "test_h264.mp4"));
    });
}
