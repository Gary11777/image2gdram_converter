namespace Image2Gdram.Core.Imaging;

/// <summary>Форматы исходных изображений (п. 4.1.1 ТЗ). Video — вне ТЗ 1.0, решение N-93.</summary>
public enum ImageFileFormat
{
    Bmp,
    Png,
    Jpeg,
    Gif,

    /// <summary>Видео: в конвейер приходит однокадровый DecodedImage (N-83).</summary>
    Video,
}
