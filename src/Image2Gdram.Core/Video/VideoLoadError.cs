using Image2Gdram.Core.Imaging;

namespace Image2Gdram.Core.Video;

/// <summary>Причина, по которой видео не открыто или кадр не прочитан (решение N-88).</summary>
public enum VideoLoadError
{
    /// <summary>Файл не является поддерживаемым видео (нет бокса ftyp, N-93).</summary>
    Unsupported,

    /// <summary>В контейнере нет видеопотока.</summary>
    NoVideoStream,

    /// <summary>Нет декодера для кодека; FourCC — в <see cref="VideoLoadException.FourCC"/>.</summary>
    CodecMissing,

    /// <summary>Формат узнан, но содержимое оборвано или неверно.</summary>
    Corrupted,

    /// <summary>Файл не удалось прочитать.</summary>
    IoError,

    /// <summary>Сторона кадра больше <see cref="ImageLimits.MaxSide"/> (N-94).</summary>
    TooLarge,

    /// <summary>Media Foundation недоступна (нет mfplat.dll или MFStartup вернул ошибку; N/KN-редакции Windows).</summary>
    MediaFoundationUnavailable,
}

/// <summary>
/// Ошибка видео. Пользователь видит фразу словаря по <see cref="Error"/>; текст исключения — для разработчика,
/// у <see cref="VideoLoadError.IoError"/> причину берут из внутреннего исключения.
/// </summary>
public sealed class VideoLoadException : Exception
{
    public VideoLoadException(VideoLoadError error, string message, string? path = null, string? fourCC = null, Exception? inner = null)
        : base(message, inner)
    {
        Error = error;
        Path = path;
        FourCC = fourCC;
    }

    public VideoLoadError Error { get; }

    public string? Path { get; }

    /// <summary>FourCC кодека при <see cref="VideoLoadError.CodecMissing"/>.</summary>
    public string? FourCC { get; }

    public int? Width { get; init; }

    public int? Height { get; init; }
}
