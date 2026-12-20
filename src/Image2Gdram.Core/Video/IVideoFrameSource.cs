namespace Image2Gdram.Core.Video;

/// <summary>
/// Источник кадров видео. Кадры извлекаются по запросу: видео нельзя материализовать целиком (N-83).
/// Доступ — с одного потока за раз; реализация сериализует вызовы сама.
/// В этапе V2 добавятся ReadNextFrame и ReadKeyFrameNear (N-85).
/// </summary>
public interface IVideoFrameSource : IDisposable
{
    /// <summary>Сведения о ролике.</summary>
    VideoInfo Info { get; }

    /// <summary>
    /// Кадр с наибольшей меткой времени ≤ <paramref name="position"/> (N-92).
    /// Позиция за концом ролика даёт последний кадр. Ошибки — <see cref="VideoLoadException"/>.
    /// </summary>
    VideoFrame ReadFrameAt(TimeSpan position, CancellationToken cancellationToken = default);
}
