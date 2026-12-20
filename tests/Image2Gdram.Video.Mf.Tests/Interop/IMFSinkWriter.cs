using System.Runtime.InteropServices;
using Image2Gdram.Video.Mf.Interop;

namespace Image2Gdram.Video.Mf.Tests.Interop;

/// <summary>
/// IMFSinkWriter (mfreadwrite.h) — только для генерации тестовых роликов (N-91).
/// Порядок методов — как в заголовке SDK; имя Finalize_ не важно, позиция слота важна.
/// </summary>
[ComImport]
[Guid("3137f1cd-fe5e-4805-a5d8-fb477448cb3d")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMFSinkWriter
{
    void AddStream(IMFMediaType pType, out uint pdwStreamIndex);

    void SetInputMediaType(uint dwStreamIndex, IMFMediaType pMediaType, IMFAttributes? pEncodingParameters);

    void BeginWriting();

    void WriteSample(uint dwStreamIndex, IMFSample pSample);

    void SendStreamTick(uint dwStreamIndex, long hnsTimestamp);

    void PlaceMarker(uint dwStreamIndex, IntPtr pvContext);

    void NotifyEndOfSegment(uint dwStreamIndex);

    void Flush(uint dwStreamIndex);

    void Finalize_();

    void GetServiceForStream(uint dwStreamIndex, ref Guid guidService, ref Guid riid, out IntPtr ppv);

    void GetStatistics(uint dwStreamIndex, IntPtr pStats);
}
