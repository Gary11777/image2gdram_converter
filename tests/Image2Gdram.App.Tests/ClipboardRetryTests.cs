using System.Runtime.InteropServices;
using image2gdram_converter.Services;

namespace Image2Gdram.App.Tests;

/// <summary>Retry clipboard writes when WPF reports CLIPBRD_E_CANT_OPEN after the data is already placed (N-103).</summary>
public class ClipboardRetryTests
{
    [Fact]
    public void Successful_write_does_not_read_the_clipboard()
    {
        int writes = 0;
        int reads = 0;
        ClipboardRetry.Execute(
            () => writes++,
            () =>
            {
                reads++;
                return false;
            },
            attempts: 3,
            delayMs: 0);

        Assert.Equal(1, writes);
        Assert.Equal(0, reads);
    }

    [Fact]
    public void Cant_open_after_data_is_already_on_the_clipboard_is_success()
    {
        int writes = 0;
        ClipboardRetry.Execute(
            () =>
            {
                writes++;
                throw new COMException("OpenClipboard Failed", unchecked((int)0x800401D0));
            },
            () => true,
            attempts: 3,
            delayMs: 0);

        Assert.Equal(1, writes);
    }

    [Fact]
    public void Busy_clipboard_is_retried_until_the_write_succeeds()
    {
        int writes = 0;
        ClipboardRetry.Execute(
            () =>
            {
                writes++;
                if (writes < 3)
                {
                    throw new ExternalException("clipboard busy", unchecked((int)0x800401D0));
                }
            },
            () => false,
            attempts: 4,
            delayMs: 0);

        Assert.Equal(3, writes);
    }

    [Fact]
    public void Persistent_failure_without_clipboard_data_is_rethrown()
    {
        COMException error = Assert.Throws<COMException>(() => ClipboardRetry.Execute(
            () => throw new COMException("OpenClipboard Failed", unchecked((int)0x800401D0)),
            () => false,
            attempts: 3,
            delayMs: 0));

        Assert.Equal(unchecked((int)0x800401D0), error.HResult);
    }

    [Fact]
    public void Failed_clipboard_read_does_not_hide_a_real_write_error()
    {
        Assert.Throws<COMException>(() => ClipboardRetry.Execute(
            () => throw new COMException("OpenClipboard Failed", unchecked((int)0x800401D0)),
            () => throw new COMException("read failed", unchecked((int)0x800401D0)),
            attempts: 2,
            delayMs: 0));
    }
}
