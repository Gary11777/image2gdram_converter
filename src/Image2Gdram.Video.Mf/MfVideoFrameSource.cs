using System.Runtime.InteropServices;
using Image2Gdram.Core.Imaging;
using Image2Gdram.Core.Processing;
using Image2Gdram.Core.Video;
using Image2Gdram.Video.Mf.Interop;

namespace Image2Gdram.Video.Mf;

/// <summary>
/// Источник кадров на IMFSourceReader (N-83). Владеет reader: конструктор освобождает его при ошибке,
/// Dispose — при закрытии. Позиция — метка времени; выбирается кадр с наибольшей меткой ≤ запрошенной (N-92).
/// </summary>
internal sealed class MfVideoFrameSource : IVideoFrameSource
{
    private const long SeekBackoffTicks = 20_000_000; // 2 с в тиках (100 нс)

    private readonly string _path;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly VideoInfo _info;
    private readonly int _codedWidth;
    private readonly int _codedHeight;
    private readonly int _stride;
    private readonly MfVideoArea? _aperture;
    private readonly int _rotation;
    private IMFSourceReader? _reader;
    private bool _disposed;

    /// <summary>Последний возвращённый кадр; для быстрого пути N-85 и повторных запросов той же позиции.</summary>
    private VideoFrame? _lastReturned;

    /// <summary>Кадр, прочитанный вперёд, но не возвращённый (overshoot); его первым отдаст ReadNextFrame.</summary>
    private VideoFrame? _pending;

    /// <summary>Число переходов (SetCurrentPosition) — для тестов быстрого пути N-85.</summary>
    internal int SeekCount { get; private set; }

    /// <summary>Число декодированных кадров — для тестов (N-85).</summary>
    internal int DecodedCount { get; private set; }

    internal MfVideoFrameSource(IMFSourceReader reader, string path)
    {
        _reader = reader;
        _path = path;
        try
        {
            uint stream = MfConstants.FirstVideoStream;

            try
            {
                reader.SetStreamSelection(MfConstants.AllStreams, false);
                reader.SetStreamSelection(stream, true);
            }
            catch (COMException ex) when (ex.HResult == MfConstants.MF_E_INVALIDSTREAMNUMBER)
            {
                throw NoVideoStream(ex);
            }

            IMFMediaType? native = null;
            IMFMediaType? current = null;
            IMFMediaType? output = null;
            int codedWidth;
            int codedHeight;
            int stride;
            int rotation;
            MfVideoArea? aperture;
            VideoInfo info;
            try
            {
                try
                {
                    reader.GetNativeMediaType(stream, 0, out native);
                }
                catch (COMException ex) when (ex.HResult == MfConstants.MF_E_INVALIDSTREAMNUMBER || ex.HResult == MfConstants.MF_E_NO_MORE_TYPES)
                {
                    throw NoVideoStream(ex);
                }

                if (native is null || GetGuid(native, MfGuids.MF_MT_MAJOR_TYPE) != MfGuids.MFMediaType_Video)
                {
                    throw NoVideoStream(null);
                }

                string fourCC = MfFourCC.FromSubtypeGuid(GetGuid(native, MfGuids.MF_MT_SUBTYPE));

                rotation = 0;
                if (TryGetUInt32(native, MfGuids.MF_MT_VIDEO_ROTATION, out uint rot) && rot is 0 or 90 or 180 or 270)
                {
                    rotation = (int)rot;
                }

                double? frameRate = null;
                if (TryGetUInt64(native, MfGuids.MF_MT_FRAME_RATE, out ulong rate) && (rate & 0xffffffff) != 0)
                {
                    frameRate = (double)(rate >> 32) / (rate & 0xffffffff);
                }

                long durationTicks = 0;
                try
                {
                    Guid durationKey = MfGuids.MF_PD_DURATION;
                    reader.GetPresentationAttribute(MfConstants.MediaSource, ref durationKey, out PropVariant duration);
                    if (duration.Vt is MfConstants.VtI8 or MfConstants.VtUI8)
                    {
                        durationTicks = duration.Int64Value;
                    }
                }
                catch (COMException)
                {
                    // Длительности в файле нет — остаётся 0.
                }

                CheckHr(MfNativeMethods.MFCreateMediaType(out output));
                if (output is null)
                {
                    throw new VideoLoadException(VideoLoadError.Corrupted, "MFCreateMediaType returned null.", path);
                }

                SetGuid(output, MfGuids.MF_MT_MAJOR_TYPE, MfGuids.MFMediaType_Video);
                SetGuid(output, MfGuids.MF_MT_SUBTYPE, MfGuids.MFVideoFormat_RGB32);
                try
                {
                    reader.SetCurrentMediaType(stream, IntPtr.Zero, output);
                }
                catch (COMException ex) when (ex.HResult == MfConstants.MF_E_TOPO_CODEC_NOT_FOUND)
                {
                    throw new VideoLoadException(VideoLoadError.CodecMissing, $"No decoder for {fourCC}.", path, fourCC, ex);
                }

                reader.GetCurrentMediaType(stream, out current);
                if (current is null)
                {
                    throw new VideoLoadException(VideoLoadError.Corrupted, "No current media type.", path);
                }

                ulong packedCurrent = GetUInt64(current, MfGuids.MF_MT_FRAME_SIZE);
                codedWidth = (int)(packedCurrent >> 32);
                codedHeight = (int)(packedCurrent & 0xffffffff);
                stride = TryGetUInt32(current, MfGuids.MF_MT_DEFAULT_STRIDE, out uint rawStride)
                    ? (int)rawStride
                    : codedWidth * RgbaImage.BytesPerPixel;
                aperture = TryGetAperture(native) ?? TryGetAperture(current);

                if (ImageLimits.SideExceedsLimit(codedWidth, codedHeight) || ImageLimits.MemoryExceedsLimit(codedWidth, codedHeight, 1))
                {
                    throw new VideoLoadException(VideoLoadError.TooLarge, $"Frame {codedWidth}x{codedHeight} exceeds ImageLimits.", path)
                    {
                        Width = codedWidth,
                        Height = codedHeight,
                    };
                }

                FrameCopy.GetCopyRect(codedWidth, codedHeight, aperture, path, out _, out _, out int displayWidth, out int displayHeight);
                info = new VideoInfo(fourCC, displayWidth, displayHeight, rotation, TimeSpan.FromTicks(durationTicks), frameRate);
            }
            finally
            {
                ComRelease.Release(ref native);
                ComRelease.Release(ref current);
                ComRelease.Release(ref output);
            }

            _codedWidth = codedWidth;
            _codedHeight = codedHeight;
            _stride = stride;
            _rotation = rotation;
            _aperture = aperture;
            _info = info;
        }
        catch
        {
            ReleaseReader();
            throw;
        }
    }

    public VideoInfo Info => _info;

    public VideoFrame ReadFrameAt(TimeSpan position, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (position < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(position), position, "Position must not be negative.");
        }

        IMFSourceReader reader = _reader ?? throw new ObjectDisposedException(nameof(MfVideoFrameSource));
        _gate.Wait(cancellationToken);
        try
        {
            try
            {
                long target = position.Ticks;
                VideoFrame? last = _lastReturned;
                if (last is not null)
                {
                    long lastTicks = last.Timestamp.Ticks;
                    if (target == lastTicks)
                    {
                        return last; // тот же кадр: декодирование не нужно
                    }

                    if (target > lastTicks && target - lastTicks < SeekBackoffTicks)
                    {
                        // N-85: цель впереди последнего кадра меньше чем на 2 с — дочитывание без перехода.
                        VideoFrame best = last;
                        while (true)
                        {
                            VideoFrame? next = NextFrameInternal(reader, cancellationToken);
                            if (next is null)
                            {
                                return Remember(best); // поток закончился
                            }

                            if (next.Timestamp.Ticks <= target)
                            {
                                best = next;
                            }
                            else
                            {
                                _pending = next; // прочитан вперёд, но не возвращён
                                return Remember(best);
                            }
                        }
                    }
                }

                // Переход к ключевому кадру (прежний путь): позиция за концом ролика клампится
                // к последнему тику длительности (N-92), иначе SetCurrentPosition бросает MF_E_INVALID_POSITION.
                _pending = null;
                long durationTicks = _info.Duration.Ticks;
                long seek = durationTicks > 0 ? Math.Min(target, durationTicks - 1) : target;
                while (true)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    try
                    {
                        SeekTo(reader, seek);
                    }
                    catch (COMException ex)
                    {
                        if (seek == 0)
                        {
                            throw new VideoLoadException(VideoLoadError.Corrupted, $"Seek failed (HRESULT 0x{ex.HResult:X8}).", _path, null, ex);
                        }

                        seek = 0; // запасной переход в начало; повторную ошибку маппит внешний catch
                        SeekTo(reader, seek);
                    }

                    VideoFrame? best = null;
                    VideoFrame? first = null;
                    while (true)
                    {
                        VideoFrame? frame = NextFrameInternal(reader, cancellationToken);
                        if (frame is null)
                        {
                            if (best is not null)
                            {
                                return Remember(best);
                            }

                            if (first is not null)
                            {
                                return Remember(first); // все кадры позже target — клампинг к первому кадру
                            }

                            throw new VideoLoadException(VideoLoadError.Corrupted, "Stream has no frames.", _path);
                        }

                        if (first is null)
                        {
                            first = frame;
                        }

                        if (frame.Timestamp.Ticks <= target)
                        {
                            best = frame; // читаем вперёд: последняя метка ≤ target — наибольшая (N-92)
                        }
                        else if (best is not null)
                        {
                            _pending = frame; // прочитан вперёд, но не возвращён (N-85)
                            return Remember(best);
                        }
                        else if (seek == 0)
                        {
                            return Remember(first); // target раньше первого кадра — клампинг к началу
                        }
                        else
                        {
                            break; // первый кадр после перехода позже target — отступаем назад и повторяем
                        }
                    }

                    seek = Math.Max(0, seek - SeekBackoffTicks);
                }
            }
            catch (COMException ex)
            {
                throw new VideoLoadException(VideoLoadError.Corrupted, $"Media Foundation error 0x{ex.HResult:X8}.", _path, null, ex);
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    public VideoFrame? ReadNextFrame(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        IMFSourceReader reader = _reader ?? throw new ObjectDisposedException(nameof(MfVideoFrameSource));
        _gate.Wait(cancellationToken);
        try
        {
            try
            {
                VideoFrame? frame = NextFrameInternal(reader, cancellationToken);
                return frame is null ? null : Remember(frame);
            }
            catch (COMException ex)
            {
                throw new VideoLoadException(VideoLoadError.Corrupted, $"Media Foundation error 0x{ex.HResult:X8}.", _path, null, ex);
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    public VideoFrame ReadKeyFrameNear(TimeSpan position, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (position < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(position), position, "Position must not be negative.");
        }

        IMFSourceReader reader = _reader ?? throw new ObjectDisposedException(nameof(MfVideoFrameSource));
        _gate.Wait(cancellationToken);
        try
        {
            try
            {
                _pending = null; // переход отменяет дочитанный вперёд кадр
                long target = position.Ticks;
                long durationTicks = _info.Duration.Ticks;
                long seek = durationTicks > 0 ? Math.Min(target, durationTicks - 1) : target;
                while (true)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    try
                    {
                        SeekTo(reader, seek);
                    }
                    catch (COMException ex)
                    {
                        if (seek == 0)
                        {
                            throw new VideoLoadException(VideoLoadError.Corrupted, $"Seek failed (HRESULT 0x{ex.HResult:X8}).", _path, null, ex);
                        }

                        seek = 0;
                        SeekTo(reader, seek);
                    }

                    // Ровно один декод (N-85); поток, закончившийся сразу после перехода,
                    // лечится отступом назад, как в ReadFrameAt.
                    VideoFrame? frame = NextFrameInternal(reader, cancellationToken);
                    if (frame is not null)
                    {
                        return Remember(frame);
                    }

                    if (seek == 0)
                    {
                        throw new VideoLoadException(VideoLoadError.Corrupted, "Stream has no frames.", _path);
                    }

                    seek = Math.Max(0, seek - SeekBackoffTicks);
                }
            }
            catch (COMException ex)
            {
                throw new VideoLoadException(VideoLoadError.Corrupted, $"Media Foundation error 0x{ex.HResult:X8}.", _path, null, ex);
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>
    /// Один кадр вперёд без перехода: сначала отдаёт отложенный кадр (_pending),
    /// иначе читает очередной сэмпл. <c>null</c> — конец потока.
    /// </summary>
    private VideoFrame? NextFrameInternal(IMFSourceReader reader, CancellationToken cancellationToken)
    {
        if (_pending is not null)
        {
            VideoFrame pending = _pending;
            _pending = null;
            return pending;
        }

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            reader.ReadSample(MfConstants.FirstVideoStream, 0, out _, out uint flags, out long timestamp, out IMFSample? sample);
            if ((flags & MfConstants.ReaderFlagError) != 0)
            {
                ComRelease.Release(ref sample);
                throw new VideoLoadException(VideoLoadError.Corrupted, "ReadSample returned an error flag.", _path);
            }

            if ((flags & MfConstants.ReaderFlagEndOfStream) != 0)
            {
                ComRelease.Release(ref sample);
                return null;
            }

            if (sample is null)
            {
                continue;
            }

            return ConvertAndRelease(sample, timestamp);
        }
    }

    private VideoFrame Remember(VideoFrame frame)
    {
        _lastReturned = frame;
        return frame;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _gate.Wait();
        try
        {
            ReleaseReader();
        }
        finally
        {
            _gate.Release();
            _gate.Dispose();
        }
    }

    private VideoFrame ConvertAndRelease(IMFSample sample, long timestamp)
    {
        DecodedCount++;
        IMFMediaBuffer? buffer = null;
        IMF2DBuffer? buffer2D = null;
        try
        {
            long duration = 0;
            try
            {
                sample.GetSampleDuration(out duration);
            }
            catch (COMException)
            {
                // Длительности у сэмпла нет — остаётся 0.
            }

            sample.GetBufferByIndex(0, out buffer);
            if (buffer is null)
            {
                throw new VideoLoadException(VideoLoadError.Corrupted, "Sample has no buffer.", _path);
            }

            buffer2D = buffer as IMF2DBuffer;
            RgbaImage image;
            if (buffer2D is not null)
            {
                buffer2D.Lock2D(out IntPtr scanline0, out int pitch);
                try
                {
                    image = FrameCopy.From2DBuffer(scanline0, pitch, _codedWidth, _codedHeight, _aperture, _path);
                }
                finally
                {
                    buffer2D.Unlock2D();
                }
            }
            else
            {
                buffer.Lock(out IntPtr ptr, out _, out _);
                try
                {
                    image = FrameCopy.FromContiguousBuffer(ptr, _stride, _codedWidth, _codedHeight, _aperture, _path);
                }
                finally
                {
                    buffer.Unlock();
                }
            }

            if (_rotation != 0)
            {
                image = RotateFlipStep.Rotate(image, VideoOrientation.ToRotation(_rotation));
            }

            return new VideoFrame(image, TimeSpan.FromTicks(timestamp), TimeSpan.FromTicks(duration));
        }
        finally
        {
            if (buffer2D is not null && !ReferenceEquals(buffer2D, buffer))
            {
                Marshal.FinalReleaseComObject(buffer2D);
            }

            if (buffer is not null)
            {
                Marshal.FinalReleaseComObject(buffer);
            }

            Marshal.FinalReleaseComObject(sample);
        }
    }

    private void SeekTo(IMFSourceReader reader, long ticks)
    {
        SeekCount++;
        Guid format = Guid.Empty; // GUID_NULL — позиции в 100 нс
        PropVariant position = new() { Vt = MfConstants.VtI8, Int64Value = ticks };
        reader.SetCurrentPosition(ref format, ref position);
    }

    private VideoLoadException NoVideoStream(Exception? inner) =>
        new(VideoLoadError.NoVideoStream, "File has no video stream.", _path, null, inner);

    private void ReleaseReader()
    {
        ComRelease.Release(ref _reader);
    }

    private static void CheckHr(int hr)
    {
        if (hr < 0)
        {
            throw new COMException($"Media Foundation call failed (HRESULT 0x{hr:X8}).", hr);
        }
    }

    private static uint GetUInt32(IMFMediaType type, Guid key)
    {
        Guid k = key;
        type.GetUINT32(ref k, out uint value);
        return value;
    }

    private static bool TryGetUInt32(IMFMediaType type, Guid key, out uint value)
    {
        Guid k = key;
        try
        {
            type.GetUINT32(ref k, out value);
            return true;
        }
        catch (COMException ex) when (ex.HResult == MfConstants.MF_E_ATTRIBUTENOTFOUND)
        {
            value = 0;
            return false;
        }
    }

    private static ulong GetUInt64(IMFMediaType type, Guid key)
    {
        Guid k = key;
        type.GetUINT64(ref k, out ulong value);
        return value;
    }

    private static bool TryGetUInt64(IMFMediaType type, Guid key, out ulong value)
    {
        Guid k = key;
        try
        {
            type.GetUINT64(ref k, out value);
            return true;
        }
        catch (COMException ex) when (ex.HResult == MfConstants.MF_E_ATTRIBUTENOTFOUND)
        {
            value = 0;
            return false;
        }
    }

    private static Guid GetGuid(IMFMediaType type, Guid key)
    {
        Guid k = key;
        type.GetGUID(ref k, out Guid value);
        return value;
    }

    private static void SetGuid(IMFMediaType type, Guid key, Guid value)
    {
        Guid k = key;
        Guid v = value;
        type.SetGUID(ref k, ref v);
    }

    private static MfVideoArea? TryGetAperture(IMFMediaType type)
    {
        Guid key = MfGuids.MF_MT_MINIMUM_DISPLAY_APERTURE;
        uint size;
        try
        {
            type.GetBlobSize(ref key, out size);
        }
        catch (COMException ex) when (ex.HResult == MfConstants.MF_E_ATTRIBUTENOTFOUND)
        {
            return null;
        }

        if (size < 16)
        {
            return null;
        }

        IntPtr buffer = Marshal.AllocHGlobal((int)size);
        try
        {
            type.GetBlob(ref key, buffer, size, out uint written);
            if (written < 16)
            {
                return null;
            }

            byte[] managed = new byte[16];
            Marshal.Copy(buffer, managed, 0, 16);
            return new MfVideoArea
            {
                OffsetXFract = BitConverter.ToUInt16(managed, 0),
                OffsetXValue = BitConverter.ToInt16(managed, 2),
                OffsetYFract = BitConverter.ToUInt16(managed, 4),
                OffsetYValue = BitConverter.ToInt16(managed, 6),
                AreaCx = BitConverter.ToInt32(managed, 8),
                AreaCy = BitConverter.ToInt32(managed, 12),
            };
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }
}
