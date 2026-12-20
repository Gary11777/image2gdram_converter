using System.Globalization;
using Image2Gdram.Core.Video;

namespace Image2Gdram.Core.Tests.Video;

public class VideoTimeTests
{
    [Theory]
    [InlineData(0L, "00:00.000")]
    [InlineData(12345L, "00:12.345")]
    [InlineData(59999L, "00:59.999")]
    [InlineData(60000L, "01:00.000")]
    [InlineData(3600000L, "60:00.000")]
    [InlineData(3723004L, "62:03.004")]
    [InlineData(4500000L, "75:00.000")]
    public void Format_is_mm_ss_fff_with_total_minutes(long milliseconds, string expected)
    {
        Assert.Equal(expected, VideoTime.Format(TimeSpan.FromMilliseconds(milliseconds)));
    }

    [Fact]
    public void Sub_millisecond_ticks_are_truncated()
    {
        Assert.Equal("00:12.345", VideoTime.Format(TimeSpan.FromTicks(123456789)));
    }

    [Fact]
    public void Negative_position_is_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => VideoTime.Format(TimeSpan.FromMilliseconds(-1)));
    }

    [Fact]
    public void Format_does_not_depend_on_the_current_culture()
    {
        CultureInfo old = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("ar-SA");
            Assert.Equal("00:12.345", VideoTime.Format(TimeSpan.FromMilliseconds(12345)));
        }
        finally
        {
            CultureInfo.CurrentCulture = old;
        }
    }
}
