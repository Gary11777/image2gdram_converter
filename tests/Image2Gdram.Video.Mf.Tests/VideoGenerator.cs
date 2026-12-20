using System.Runtime.InteropServices;
using Image2Gdram.Video.Mf.Interop;
using Image2Gdram.Video.Mf.Tests.Interop;

namespace Image2Gdram.Video.Mf.Tests;

/// <summary>
/// Генерация тестового H.264 MP4 через Sink Writer (N-91): 320×240, 30 fps, 90 кадров.
/// Возвращает null, если ролик не удалось сгенерировать (нет кодировщика) — тесты тогда пропускаются.
/// </summary>
internal static class VideoGenerator
{
    internal const int Width = 320;
    internal const int Height = 240;
    internal const int Fps = 30;
    internal const int FrameCount = 90; // 3 с
    internal const long FrameDurationTicks = 10_000_000L / Fps;

    internal static string? TryCreateH264(string path)
    {
        MediaFoundationRuntime.EnsureStarted();
        IMFSinkWriter? writer = null;
        IMFMediaType? outputType = null;
        IMFMediaType? inputType = null;
        try
        {
            int hr = MfSinkNativeMethods.MFCreateSinkWriterFromURL(path, IntPtr.Zero, null, out writer);
            if (hr < 0 || writer is null)
            {
                return null;
            }

            CheckHr(MfNativeMethods.MFCreateMediaType(out outputType));
            if (outputType is null)
            {
                return null;
            }

            SetGuid(outputType, MfGuids.MF_MT_MAJOR_TYPE, MfGuids.MFMediaType_Video);
            SetGuid(outputType, MfGuids.MF_MT_SUBTYPE, MfGuids.MFVideoFormat_H264);
            SetUInt64(outputType, MfGuids.MF_MT_FRAME_SIZE, PackPair(Width, Height));
            SetUInt64(outputType, MfGuids.MF_MT_FRAME_RATE, PackPair(Fps, 1));
            SetUInt64(outputType, MfGuids.MF_MT_PIXEL_ASPECT_RATIO, PackPair(1, 1));
            SetUInt32(outputType, MfGuids.MF_MT_INTERLACE_MODE, MfConstants.VideoInterlaceProgressive);
            SetUInt32(outputType, MfGuids.MF_MT_AVG_BITRATE, 4_000_000u);

            uint streamIndex;
            try
            {
                writer.AddStream(outputType, out streamIndex);
            }
            catch (COMException)
            {
                return null; // нет кодировщика H.264 — тесты пропускаются (N-91)
            }

            CheckHr(MfNativeMethods.MFCreateMediaType(out inputType));
            if (inputType is null)
            {
                return null;
            }

            SetGuid(inputType, MfGuids.MF_MT_MAJOR_TYPE, MfGuids.MFMediaType_Video);
            SetGuid(inputType, MfGuids.MF_MT_SUBTYPE, MfGuids.MFVideoFormat_RGB32);
            SetUInt64(inputType, MfGuids.MF_MT_FRAME_SIZE, PackPair(Width, Height));
            SetUInt64(inputType, MfGuids.MF_MT_FRAME_RATE, PackPair(Fps, 1));
            SetUInt64(inputType, MfGuids.MF_MT_PIXEL_ASPECT_RATIO, PackPair(1, 1));
            SetUInt32(inputType, MfGuids.MF_MT_INTERLACE_MODE, MfConstants.VideoInterlaceProgressive);
            SetUInt32(inputType, MfGuids.MF_MT_DEFAULT_STRIDE, (uint)(Width * 4));
            try
            {
                writer.SetInputMediaType(streamIndex, inputType, null);
            }
            catch (COMException)
            {
                return null; // кодировщик не принимает RGB32 на вход
            }

            writer.BeginWriting();
            byte[] frame = new byte[Width * Height * 4];
            for (int k = 0; k < FrameCount; k++)
            {
                TestFrames.Draw(frame, k);
                WriteFrame(writer, streamIndex, frame, k);
            }

            writer.Finalize_();
            return path;
        }
        catch (COMException)
        {
            return null;
        }
        finally
        {
            ComRelease.Release(ref writer);
            ComRelease.Release(ref outputType);
            ComRelease.Release(ref inputType);
        }
    }

    internal static long FrameTimeTicks(int k) => (long)k * 10_000_000L / Fps;

    private static ulong PackPair(int high, int low) => ((ulong)(uint)high << 32) | (uint)low;

    private static void WriteFrame(IMFSinkWriter writer, uint streamIndex, byte[] frame, int k)
    {
        IMFSample? sample = null;
        IMFMediaBuffer? buffer = null;
        try
        {
            CheckHr(MfSinkNativeMethods.MFCreateMemoryBuffer((uint)frame.Length, out buffer));
            if (buffer is null)
            {
                throw new COMException("MFCreateMemoryBuffer returned null.");
            }

            buffer.Lock(out IntPtr ptr, out _, out _);
            try
            {
                Marshal.Copy(frame, 0, ptr, frame.Length);
            }
            finally
            {
                buffer.Unlock();
            }

            buffer.SetCurrentLength(frame.Length);

            CheckHr(MfSinkNativeMethods.MFCreateSample(out sample));
            if (sample is null)
            {
                throw new COMException("MFCreateSample returned null.");
            }

            sample.AddBuffer(buffer);
            sample.SetSampleTime(FrameTimeTicks(k));
            sample.SetSampleDuration(FrameDurationTicks);
            writer.WriteSample(streamIndex, sample);
        }
        finally
        {
            ComRelease.Release(ref sample);
            ComRelease.Release(ref buffer);
        }
    }

    private static void CheckHr(int hr)
    {
        if (hr < 0)
        {
            throw new COMException($"Media Foundation call failed (HRESULT 0x{hr:X8}).", hr);
        }
    }

    private static void SetGuid(IMFMediaType type, Guid key, Guid value)
    {
        Guid k = key;
        Guid v = value;
        type.SetGUID(ref k, ref v);
    }

    private static void SetUInt32(IMFMediaType type, Guid key, uint value)
    {
        Guid k = key;
        type.SetUINT32(ref k, value);
    }

    private static void SetUInt64(IMFMediaType type, Guid key, ulong value)
    {
        Guid k = key;
        type.SetUINT64(ref k, value);
    }
}
