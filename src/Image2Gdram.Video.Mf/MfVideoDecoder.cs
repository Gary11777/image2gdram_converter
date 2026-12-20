using System.Runtime.InteropServices;
using Image2Gdram.Core.Video;
using Image2Gdram.Video.Mf.Interop;

namespace Image2Gdram.Video.Mf;

/// <summary>
/// Декодер видео на Media Foundation (N-82, N-83). Открывает файлы с боксом ftyp — MP4/MOV/M4V/3GP (N-93).
/// Основной режим — ADVANCED-видеопроцессинг, запасной — обычный (N-89).
/// </summary>
public sealed class MfVideoDecoder : IVideoDecoder
{
    private const int SniffBytes = 4096;

    public IVideoFrameSource Open(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        MediaFoundationRuntime.EnsureStarted();

        if (!HasFtypBox(path))
        {
            throw new VideoLoadException(VideoLoadError.Unsupported, "File has no ISO BMFF ftyp box.", path);
        }

        for (int attempt = 0; attempt < 2; attempt++)
        {
            // Режимы взаимоисключающи: оба флага вместе дают E_INVALIDARG (проверено 2026-12-20),
            // поэтому ADVANCED и ENABLE пробуются по очереди (N-89).
            bool advanced = attempt == 0;
            IMFAttributes? attributes = null;
            IMFSourceReader? reader = null;
            try
            {
                CheckHr(MfNativeMethods.MFCreateAttributes(out attributes, 2));
                if (attributes is null)
                {
                    throw new VideoLoadException(VideoLoadError.Corrupted, "MFCreateAttributes returned null.", path);
                }

                Guid key = advanced
                    ? MfGuids.MF_SOURCE_READER_ENABLE_ADVANCED_VIDEO_PROCESSING
                    : MfGuids.MF_SOURCE_READER_ENABLE_VIDEO_PROCESSING;
                attributes.SetUINT32(ref key, 1u);

                CheckHr(MfNativeMethods.MFCreateSourceReaderFromURL(path, attributes, out reader));
                if (reader is null)
                {
                    throw new VideoLoadException(VideoLoadError.Corrupted, "MFCreateSourceReaderFromURL returned null.", path);
                }

                ComRelease.Release(ref attributes);

                MfVideoFrameSource source;
                try
                {
                    source = new MfVideoFrameSource(reader, path);
                }
                catch
                {
                    reader = null; // конструктор сам освободил reader
                    throw;
                }

                reader = null; // владение reader перешло источнику
                return source;
            }
            catch (COMException ex)
            {
                if (attempt == 0)
                {
                    continue; // сбой режима ADVANCED — пробуем запасной ENABLE
                }

                throw MfErrors.MapOpen(ex, path, null);
            }
            catch (VideoLoadException ex) when (attempt == 0 && ex.Error == VideoLoadError.CodecMissing)
            {
                // Запасной режим может декодировать то, что ADVANCED не смог.
            }
            finally
            {
                ComRelease.Release(ref reader);
                ComRelease.Release(ref attributes);
            }
        }

        throw new VideoLoadException(VideoLoadError.Unsupported, "Both video processing modes failed.", path);
    }

    private static bool HasFtypBox(string path)
    {
        try
        {
            using FileStream stream = new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            byte[] header = new byte[SniffBytes];
            int total = 0;
            while (total < header.Length)
            {
                int read = stream.Read(header, total, header.Length - total);
                if (read == 0)
                {
                    break;
                }

                total += read;
            }

            return VideoFileSniffer.IsVideo(header.AsSpan(0, total));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new VideoLoadException(VideoLoadError.IoError, ex.Message, path, null, ex);
        }
    }

    private static void CheckHr(int hr)
    {
        if (hr < 0)
        {
            throw new COMException($"Media Foundation call failed (HRESULT 0x{hr:X8}).", hr);
        }
    }
}
