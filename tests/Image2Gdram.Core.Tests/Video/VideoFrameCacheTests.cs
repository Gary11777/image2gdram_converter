using Image2Gdram.Core.Imaging;
using Image2Gdram.Core.Video;

namespace Image2Gdram.Core.Tests.Video;

public class VideoFrameCacheTests
{
    private const int SmallBytes = 100 * 100 * RgbaImage.BytesPerPixel;

    [Fact]
    public void Preview_is_stored_by_requested_position_and_returned_reduced()
    {
        var cache = new VideoFrameCache();
        var frame = Frame(1920, 1080);

        RgbaImage stored = cache.PutPreview(12345, frame);

        Assert.Equal(640, stored.Width);
        Assert.Equal(360, stored.Height);
        Assert.True(cache.TryGetPreview(12345, out RgbaImage? hit));
        Assert.Same(stored, hit);
        Assert.False(cache.TryGetPreview(12346, out RgbaImage? miss));
        Assert.Null(miss);
        Assert.Equal(1, cache.PreviewCount);
        Assert.Equal(640L * 360 * RgbaImage.BytesPerPixel, cache.PreviewBytes);
    }

    [Fact]
    public void Same_key_replaces_the_entry_without_double_counting()
    {
        var cache = new VideoFrameCache();
        cache.PutPreview(1, Frame(100, 100));
        long bytes = cache.PreviewBytes;

        cache.PutPreview(1, Frame(100, 100));

        Assert.Equal(1, cache.PreviewCount);
        Assert.Equal(bytes, cache.PreviewBytes);
    }

    [Fact]
    public void Least_recently_used_entry_is_evicted_when_the_budget_is_exceeded()
    {
        // Бюджет на 2.5 записи по 40 000 байт: третья запись вытесняет самую старую.
        var cache = new VideoFrameCache(previewByteBudget: SmallBytes * 2 + SmallBytes / 2);
        cache.PutPreview(1, Frame(100, 100));
        cache.PutPreview(2, Frame(100, 100));
        cache.PutPreview(3, Frame(100, 100));

        Assert.Equal(2, cache.PreviewCount);
        Assert.False(cache.TryGetPreview(1, out _));
        Assert.True(cache.TryGetPreview(2, out _));
        Assert.True(cache.TryGetPreview(3, out _));

        // Попадание по ключу 2 делает его свежим: при добавлении 4 вытесняется 3, а не 2.
        Assert.True(cache.TryGetPreview(2, out _));
        cache.PutPreview(4, Frame(100, 100));

        Assert.Equal(2, cache.PreviewCount);
        Assert.True(cache.TryGetPreview(2, out _));
        Assert.False(cache.TryGetPreview(3, out _));
        Assert.True(cache.TryGetPreview(4, out _));
    }

    [Fact]
    public void Fresh_entry_is_kept_even_when_it_alone_exceeds_the_budget()
    {
        var cache = new VideoFrameCache(previewByteBudget: 1000);

        cache.PutPreview(1, Frame(100, 100));

        Assert.Equal(1, cache.PreviewCount);
        Assert.Equal(SmallBytes, cache.PreviewBytes);
        Assert.True(cache.TryGetPreview(1, out _));

        cache.PutPreview(2, Frame(100, 100));
        Assert.Equal(1, cache.PreviewCount);
        Assert.False(cache.TryGetPreview(1, out _));
        Assert.True(cache.TryGetPreview(2, out _));
    }

    [Fact]
    public void Last_full_frame_is_a_single_replaceable_slot()
    {
        var cache = new VideoFrameCache();
        Assert.Null(cache.LastFull);

        VideoFrame first = Frame(4, 2);
        cache.PutFull(first);
        Assert.Same(first, cache.LastFull);

        VideoFrame second = Frame(8, 4);
        cache.PutFull(second);
        Assert.Same(second, cache.LastFull);
    }

    [Fact]
    public void Full_frame_does_not_count_against_the_preview_budget()
    {
        var cache = new VideoFrameCache(previewByteBudget: SmallBytes);
        cache.PutPreview(1, Frame(100, 100));
        cache.PutFull(Frame(1920, 1080));

        Assert.Equal(1, cache.PreviewCount);
        Assert.Equal(SmallBytes, cache.PreviewBytes);
        Assert.NotNull(cache.LastFull);
    }

    [Fact]
    public void Clear_removes_everything()
    {
        var cache = new VideoFrameCache();
        cache.PutPreview(1, Frame(100, 100));
        cache.PutFull(Frame(4, 2));

        cache.Clear();

        Assert.Equal(0, cache.PreviewCount);
        Assert.Equal(0, cache.PreviewBytes);
        Assert.Null(cache.LastFull);
        Assert.False(cache.TryGetPreview(1, out _));
    }

    [Fact]
    public void Invalid_arguments_are_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new VideoFrameCache(0));
        var cache = new VideoFrameCache();
        Assert.Throws<ArgumentNullException>(() => cache.PutPreview(1, null!));
        Assert.Throws<ArgumentNullException>(() => cache.PutFull(null!));
    }

    private static VideoFrame Frame(int width, int height) =>
        new(new RgbaImage(width, height, 10, 20, 30, 255), TimeSpan.Zero, TimeSpan.FromMilliseconds(33));
}
