using System.Runtime.InteropServices;
using System.Windows;
using Image2Gdram.Core.Packing;

namespace image2gdram_converter.Services;

public sealed class ClipboardService : IClipboardService
{
    public void SetText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        ClipboardRetry.Execute(() => Clipboard.SetText(text), () => HasText(text));
    }

    public void SetGlyph(MonoBitmap glyph, bool invert)
    {
        ArgumentNullException.ThrowIfNull(glyph);
        string payload = GlyphClipboard.ToPayload(glyph);
        var data = new DataObject();
        data.SetData(GlyphClipboard.Format, payload);
        data.SetText(GlyphClipboard.ToText(glyph, invert));
        ClipboardRetry.Execute(() => Clipboard.SetDataObject(data), () => HasGlyph(payload));
    }

    public bool TryGetGlyph(bool invert, out MonoBitmap? glyph)
    {
        glyph = null;
        try
        {
            if (Clipboard.ContainsData(GlyphClipboard.Format)
                && Clipboard.GetData(GlyphClipboard.Format) is string payload
                && GlyphClipboard.TryParsePayload(payload, out glyph))
            {
                return true;
            }

            if (Clipboard.ContainsText())
            {
                return GlyphClipboard.TryParseText(Clipboard.GetText(), invert, out glyph);
            }
        }
        catch (COMException)
        {
            return false;
        }

        return false;
    }

    private static bool HasText(string text)
    {
        try
        {
            return Clipboard.ContainsText()
                && string.Equals(Clipboard.GetText(), text, StringComparison.Ordinal);
        }
        catch (Exception ex) when (ClipboardRetry.IsClipboardFailure(ex))
        {
            return false;
        }
    }

    private static bool HasGlyph(string payload)
    {
        try
        {
            return Clipboard.ContainsData(GlyphClipboard.Format)
                && Clipboard.GetData(GlyphClipboard.Format) is string got
                && string.Equals(got, payload, StringComparison.Ordinal);
        }
        catch (Exception ex) when (ClipboardRetry.IsClipboardFailure(ex))
        {
            return false;
        }
    }
}
