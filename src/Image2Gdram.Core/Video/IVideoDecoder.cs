namespace Image2Gdram.Core.Video;

/// <summary>
/// Открытие видеоисточника. Реализация на Media Foundation живёт в проекте
/// net8.0-windows Image2Gdram.Video.Mf (решения N-82, N-83), как декодер WIC в N-39.
/// </summary>
public interface IVideoDecoder
{
    /// <summary>
    /// Открывает ролик и возвращает источник кадров. Файл остаётся занятым,
    /// пока источник не освобождён через <see cref="IDisposable.Dispose"/>.
    /// Ошибки — <see cref="VideoLoadException"/> с кодом из <see cref="VideoLoadError"/>.
    /// </summary>
    IVideoFrameSource Open(string path);
}
