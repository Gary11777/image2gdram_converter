namespace Image2Gdram.Core.Video;

/// <summary>
/// Сведения о видеоисточнике (решения N-83, N-89, N-92).
/// Размер — после обрезки по апертуре отображения, но до поворота.
/// </summary>
/// <param name="CodecFourCC">Четырёхбуквенный код кодека видеопотока.</param>
/// <param name="Width">Ширина кадра после апертуры, до поворота.</param>
/// <param name="Height">Высота кадра после апертуры, до поворота.</param>
/// <param name="Rotation">Поворот из MF_MT_VIDEO_ROTATION, градусы против часовой стрелки: 0, 90, 180 или 270.</param>
/// <param name="Duration">Длительность ролика.</param>
/// <param name="FrameRate">Номинальная частота кадров; при VFR фактическая отличается (N-92).</param>
public sealed record VideoInfo(
    string CodecFourCC,
    int Width,
    int Height,
    int Rotation,
    TimeSpan Duration,
    double? FrameRate);
