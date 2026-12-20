namespace Image2Gdram.Core.Video;

/// <summary>
/// Источник кадров видео. Кадры извлекаются по запросу: видео нельзя материализовать целиком (N-83).
/// Доступ — с одного потока за раз; реализация сериализует вызовы сама.
/// </summary>
public interface IVideoFrameSource : IDisposable
{
    /// <summary>Сведения о ролике.</summary>
    VideoInfo Info { get; }

    /// <summary>
    /// Кадр с наибольшей меткой времени ≤ <paramref name="position"/> (N-92).
    /// Позиция за концом ролика даёт последний кадр. Ошибки — <see cref="VideoLoadException"/>.
    /// Если цель впереди последнего возвращённого кадра меньше чем на 2 с, чтение идёт вперёд
    /// без перехода (N-85); иначе выполняется переход к ключевому кадру.
    /// </summary>
    VideoFrame ReadFrameAt(TimeSpan position, CancellationToken cancellationToken = default);

    /// <summary>
    /// Следующий кадр после последнего возвращённого любым методом чтения, без перехода (N-85).
    /// До первого чтения — первый кадр ролика. <c>null</c> — поток закончился.
    /// Ошибки — <see cref="VideoLoadException"/>.
    /// </summary>
    VideoFrame? ReadNextFrame(CancellationToken cancellationToken = default);

    /// <summary>
    /// Переход к ключевому кадру рядом с <paramref name="position"/> и ровно один декод (N-85):
    /// дёшево, используется при перетаскивании ползунка. Возвращается кадр, к которому перешёл
    /// читатель (ключевой кадр не позже позиции). Ошибки — <see cref="VideoLoadException"/>.
    /// </summary>
    VideoFrame ReadKeyFrameNear(TimeSpan position, CancellationToken cancellationToken = default);
}
