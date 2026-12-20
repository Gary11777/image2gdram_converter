namespace Image2Gdram.Core.Video;

/// <summary>
/// Шлюз «в силе только последний запрос» (N-85): каждый новый запрос делает предыдущие устаревшими,
/// поэтому поздний результат устаревшего запроса отбрасывается. Потокобезопасен, тестируется без UI.
/// </summary>
public sealed class LatestRequestGate
{
    private long _latest;

    /// <summary>Регистрирует новый запрос и возвращает его идентификатор (с 1, по возрастанию).</summary>
    public long BeginRequest() => Interlocked.Increment(ref _latest);

    /// <summary>Признак, что запрос <paramref name="id"/> всё ещё последний и его результат применим.</summary>
    public bool IsLatest(long id) => id > 0 && Interlocked.Read(ref _latest) == id;

    /// <summary>Делает устаревшими все выданные идентификаторы (например, при закрытии диалога).</summary>
    public void Invalidate() => Interlocked.Increment(ref _latest);
}
