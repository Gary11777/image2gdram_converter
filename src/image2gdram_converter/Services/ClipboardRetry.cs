using System.Runtime.InteropServices;

namespace image2gdram_converter.Services;

/// <summary>
/// Повтор записи в буфер обмена. WPF <c>Clipboard.SetText</c> сначала кладёт данные,
/// затем вызывает <c>OleFlushClipboard</c>; если буфер в этот момент занят, бросается
/// <c>CLIPBRD_E_CANT_OPEN</c>, хотя текст уже в буфере (N-103).
/// </summary>
public static class ClipboardRetry
{
    public const int DefaultAttempts = 8;

    public const int DefaultDelayMs = 40;

    public static void Execute(Action write, Func<bool> alreadyDone, int attempts = DefaultAttempts, int delayMs = DefaultDelayMs)
    {
        ArgumentNullException.ThrowIfNull(write);
        ArgumentNullException.ThrowIfNull(alreadyDone);
        ArgumentOutOfRangeException.ThrowIfLessThan(attempts, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(delayMs);

        Exception? last = null;
        for (int attempt = 0; attempt < attempts; attempt++)
        {
            try
            {
                write();
                return;
            }
            catch (Exception ex) when (IsClipboardFailure(ex))
            {
                last = ex;
                if (SafeAlreadyDone(alreadyDone))
                {
                    return;
                }

                if (attempt + 1 < attempts && delayMs > 0)
                {
                    Thread.Sleep(delayMs);
                }
            }
        }

        if (SafeAlreadyDone(alreadyDone))
        {
            return;
        }

        throw last ?? new InvalidOperationException("Clipboard write failed.");
    }

    public static bool IsClipboardFailure(Exception exception) =>
        exception is COMException or ExternalException;

    private static bool SafeAlreadyDone(Func<bool> alreadyDone)
    {
        try
        {
            return alreadyDone();
        }
        catch (Exception ex) when (IsClipboardFailure(ex))
        {
            return false;
        }
    }
}
