using System.Globalization;

namespace Image2Gdram.Core.Video;

/// <summary>
/// Формат позиции кадра видео (решение N-92): mm:ss.fff, инвариантная культура.
/// Минуты — общее число, поэтому у длинных роликов их больше 59. Доли миллисекунды отбрасываются.
/// </summary>
public static class VideoTime
{
    public static string Format(TimeSpan value)
    {
        if (value < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, "Position must not be negative.");
        }

        return string.Format(
            CultureInfo.InvariantCulture,
            "{0:00}:{1:00}.{2:000}",
            (long)value.TotalMinutes,
            value.Seconds,
            value.Milliseconds);
    }
}
