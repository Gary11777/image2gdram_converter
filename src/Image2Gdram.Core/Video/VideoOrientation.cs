using Image2Gdram.Core.Processing;

namespace Image2Gdram.Core.Video;

/// <summary>
/// Перевод поворота видео в поворот конвейера (решение N-89).
/// MF_MT_VIDEO_ROTATION задаёт градусы против часовой стрелки, а <see cref="Rotation"/> — по часовой (N-10).
/// Таблица сверена с документацией Media Foundation; проверка на реальном портретном ролике — заказчику (Q-15, N-95).
/// </summary>
public static class VideoOrientation
{
    /// <summary>
    /// Поворот конвейера для градусов MF_MT_VIDEO_ROTATION (0, 90, 180, 270 против часовой стрелки).
    /// </summary>
    public static Rotation ToRotation(int mfDegrees) =>
        mfDegrees switch
        {
            0 => Rotation.Rotate0,
            90 => Rotation.Rotate270,
            180 => Rotation.Rotate180,
            270 => Rotation.Rotate90,
            _ => throw new ArgumentOutOfRangeException(nameof(mfDegrees), mfDegrees, "MF_MT_VIDEO_ROTATION must be 0, 90, 180 or 270 degrees."),
        };
}
