namespace Image2Gdram.Core.Video;

/// <summary>
/// Распознавание видео по содержимому файла: бокс ftyp ISO BMFF (решение N-93).
/// Расширение файла не учитывается.
/// </summary>
public static class VideoFileSniffer
{
    /// <summary>
    /// Признак видео по содержимому файла: читаются первые 4096 байт и проверяются на бокс ftyp.
    /// Ошибки чтения (файл отсутствует, нет доступа) дают false — файл считается не видео.
    /// </summary>
    public static bool IsVideoFile(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        try
        {
            byte[] header = new byte[4096];
            int read;
            using (FileStream stream = new(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                read = stream.Read(header, 0, header.Length);
            }

            return IsVideo(header.AsSpan(0, read));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>
    /// true, если в заголовке есть бокс ftyp. Боксы читаются с начала буфера по их размерам;
    /// байты ftyp внутри полезной нагрузки другого бокса не считаются.
    /// </summary>
    public static bool IsVideo(ReadOnlySpan<byte> header)
    {
        int offset = 0;
        while (offset + 8 <= header.Length)
        {
            uint size32 = ReadBigEndian32(header.Slice(offset, 4));
            ReadOnlySpan<byte> type = header.Slice(offset + 4, 4);
            long boxSize = size32;
            int boxHeader = 8;
            if (size32 == 1)
            {
                if (offset + 16 > header.Length)
                {
                    return false;
                }

                boxSize = ReadBigEndian64(header.Slice(offset + 8, 8));
                boxHeader = 16;
            }
            else if (size32 == 0)
            {
                boxSize = header.Length - offset;
            }

            if (type.SequenceEqual("ftyp"u8))
            {
                return true;
            }

            if (boxSize < boxHeader)
            {
                return false;
            }

            long next = offset + boxSize;
            if (next <= offset || next > header.Length)
            {
                return false;
            }

            offset = (int)next;
        }

        return false;
    }

    private static uint ReadBigEndian32(ReadOnlySpan<byte> bytes) =>
        (uint)((bytes[0] << 24) | (bytes[1] << 16) | (bytes[2] << 8) | bytes[3]);

    private static long ReadBigEndian64(ReadOnlySpan<byte> bytes)
    {
        long value = 0;
        for (int i = 0; i < 8; i++)
        {
            value = (value << 8) | bytes[i];
        }

        return value;
    }
}
