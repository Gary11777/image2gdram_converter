using Image2Gdram.Core.Imaging;

namespace Image2Gdram.Core.Video;

/// <summary>
/// Кадр видео, отданный в конвейер (решение N-83).
/// Растр уже повёрнут по MF_MT_VIDEO_ROTATION и обрезан по апертуре (N-89).
/// </summary>
/// <param name="Image">Кадр в прямом RGBA, A = 255.</param>
/// <param name="Timestamp">Метка времени кадра; выбирается кадр с наибольшей меткой ≤ запрошенной позиции (N-92).</param>
/// <param name="Duration">Длительность показа кадра.</param>
public sealed record VideoFrame(RgbaImage Image, TimeSpan Timestamp, TimeSpan Duration);
