using Image2Gdram.Core.Processing;
using Image2Gdram.Core.Video;

namespace Image2Gdram.Core.Tests.Video;

public class VideoOrientationTests
{
    [Theory]
    [InlineData(0, Rotation.Rotate0)]
    [InlineData(90, Rotation.Rotate270)]
    [InlineData(180, Rotation.Rotate180)]
    [InlineData(270, Rotation.Rotate90)]
    public void Mf_counterclockwise_degrees_map_to_clockwise_pipeline_rotation(int mfDegrees, Rotation expected)
    {
        Assert.Equal(expected, VideoOrientation.ToRotation(mfDegrees));
    }

    [Theory]
    [InlineData(45)]
    [InlineData(-90)]
    [InlineData(360)]
    public void Other_degree_values_are_rejected(int mfDegrees)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => VideoOrientation.ToRotation(mfDegrees));
    }
}
