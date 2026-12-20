using Image2Gdram.Core.Video;
using Image2Gdram.Video.Mf.Interop;

namespace Image2Gdram.Video.Mf;

/// <summary>Ленивая инициализация Media Foundation один раз на процесс; отсутствие MF — ошибка при открытии видео, а не при запуске (N-88).</summary>
internal static class MediaFoundationRuntime
{
    private static readonly object Sync = new();
    private static bool _started;

    internal static void EnsureStarted()
    {
        lock (Sync)
        {
            if (_started)
            {
                return;
            }

            int hr;
            try
            {
                hr = MfNativeMethods.MFStartup(MfConstants.MfVersion, MfConstants.MfStartupFull);
            }
            catch (DllNotFoundException ex)
            {
                throw new VideoLoadException(VideoLoadError.MediaFoundationUnavailable, "mfplat.dll not found.", inner: ex);
            }
            catch (EntryPointNotFoundException ex)
            {
                throw new VideoLoadException(VideoLoadError.MediaFoundationUnavailable, "MFStartup entry point not found.", inner: ex);
            }

            if (hr < 0)
            {
                throw new VideoLoadException(VideoLoadError.MediaFoundationUnavailable, $"MFStartup failed with HRESULT 0x{hr:X8}.");
            }

            _started = true;
        }
    }
}
