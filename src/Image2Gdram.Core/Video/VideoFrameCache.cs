using Image2Gdram.Core.Imaging;

namespace Image2Gdram.Core.Video;

/// <summary>
/// Кэш кадров диалога выбора (N-85): LRU уменьшенных превью по байтам (бюджет 64 МБ)
/// плюс последний полноразмерный кадр. Ключ превью — запрошенная позиция в тиках (100 нс).
/// Потокобезопасность не требуется: владелец — один поток диалога.
/// </summary>
public sealed class VideoFrameCache
{
    /// <summary>Бюджет превью в байтах (N-85).</summary>
    public const int PreviewByteBudget = 64 * 1024 * 1024;

    private readonly int _budget;
    private readonly LinkedList<Entry> _lru = new();
    private readonly Dictionary<long, LinkedListNode<Entry>> _map = new();
    private long _bytes;
    private VideoFrame? _lastFull;

    public VideoFrameCache(int previewByteBudget = PreviewByteBudget)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(previewByteBudget, 1);
        _budget = previewByteBudget;
    }

    /// <summary>Число превью в кэше.</summary>
    public int PreviewCount => _map.Count;

    /// <summary>Суммарный размер превью в байтах.</summary>
    public long PreviewBytes => _bytes;

    /// <summary>Последний полноразмерный кадр, переданный в <see cref="PutFull"/>.</summary>
    public VideoFrame? LastFull => _lastFull;

    /// <summary>Превью для запрошенной позиции; при попадании запись становится самой свежей.</summary>
    public bool TryGetPreview(long positionTicks, out RgbaImage? image)
    {
        if (_map.TryGetValue(positionTicks, out LinkedListNode<Entry>? node))
        {
            _lru.Remove(node);
            _lru.AddFirst(node);
            image = node.Value.Image;
            return true;
        }

        image = null;
        return false;
    }

    /// <summary>
    /// Кладёт превью кадра для запрошенной позиции (уменьшение — <see cref="VideoPreviewScaler.Reduce"/>)
    /// и возвращает сохранённый растр. При превышении бюджета вытесняются самые старые записи,
    /// но свежая запись остаётся всегда.
    /// </summary>
    public RgbaImage PutPreview(long positionTicks, VideoFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        RgbaImage preview = VideoPreviewScaler.Reduce(frame.Image);
        int bytes = checked(preview.Width * preview.Height * RgbaImage.BytesPerPixel);
        if (_map.TryGetValue(positionTicks, out LinkedListNode<Entry>? existing))
        {
            _bytes -= existing.Value.Bytes;
            _lru.Remove(existing);
            _map.Remove(positionTicks);
        }

        LinkedListNode<Entry> node = _lru.AddFirst(new Entry(positionTicks, preview, bytes));
        _map[positionTicks] = node;
        _bytes += bytes;
        while (_bytes > _budget && _lru.Count > 1)
        {
            LinkedListNode<Entry> last = _lru.Last!;
            _lru.RemoveLast();
            _map.Remove(last.Value.Key);
            _bytes -= last.Value.Bytes;
        }

        return preview;
    }

    /// <summary>Запоминает полноразмерный кадр, заменяя предыдущий.</summary>
    public void PutFull(VideoFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        _lastFull = frame;
    }

    /// <summary>Очищает превью и полноразмерный кадр.</summary>
    public void Clear()
    {
        _lru.Clear();
        _map.Clear();
        _bytes = 0;
        _lastFull = null;
    }

    private sealed record Entry(long Key, RgbaImage Image, int Bytes);
}
