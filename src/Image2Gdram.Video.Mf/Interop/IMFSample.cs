using System.Runtime.InteropServices;

namespace Image2Gdram.Video.Mf.Interop;

/// <summary>
/// IMFSample (mfobjects.h): IMFAttributes плюс 14 своих методов. Методы базы повторены в том же порядке (N-82).
/// </summary>
[ComImport]
[Guid("c40a00f2-b93a-4d80-ae8c-5a1c634f58e4")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMFSample
{
    void GetItem(ref Guid guidKey, out PropVariant pValue);

    void GetItemType(ref Guid guidKey, out int pType);

    void CompareItem(ref Guid guidKey, ref PropVariant value, out bool pbResult);

    void Compare(IMFAttributes pTheirs, int matchType, out bool pbResult);

    void GetUINT32(ref Guid guidKey, out uint punValue);

    void GetUINT64(ref Guid guidKey, out ulong punValue);

    void GetDouble(ref Guid guidKey, out double pfValue);

    void GetGUID(ref Guid guidKey, out Guid pguidValue);

    void GetStringLength(ref Guid guidKey, out uint pcchLength);

    void GetString(ref Guid guidKey, IntPtr pwszValue, uint cchBufSize, out uint pcchLength);

    void GetAllocatedString(ref Guid guidKey, out IntPtr ppwszValue, out uint pcchLength);

    void GetBlobSize(ref Guid guidKey, out uint pcbBlobSize);

    void GetBlob(ref Guid guidKey, IntPtr pBuf, uint cbBufSize, out uint pcbBlobSize);

    void GetAllocatedBlob(ref Guid guidKey, out IntPtr ppBuf, out uint pcbSize);

    void GetUnknown(ref Guid guidKey, ref Guid riid, out IntPtr ppv);

    void SetItem(ref Guid guidKey, ref PropVariant value);

    void DeleteItem(ref Guid guidKey);

    void DeleteAllItems();

    void SetUINT32(ref Guid guidKey, uint unValue);

    void SetUINT64(ref Guid guidKey, ulong unValue);

    void SetDouble(ref Guid guidKey, double fValue);

    void SetGUID(ref Guid guidKey, ref Guid guidValue);

    void SetString(ref Guid guidKey, [MarshalAs(UnmanagedType.LPWStr)] string wszValue);

    void SetBlob(ref Guid guidKey, IntPtr pBuf, uint cbBufSize);

    void SetUnknown(ref Guid guidKey, IntPtr pUnknown);

    void LockStore();

    void UnlockStore();

    void GetCount(out uint pcItems);

    void GetItemByIndex(uint unIndex, out Guid pguidKey, out PropVariant pValue);

    void CopyAllItems(IMFAttributes pDest);

    void GetSampleFlags(out uint pdwSampleFlags);

    void SetSampleFlags(uint dwSampleFlags);

    void GetSampleTime(out long phnsSampleTime);

    void SetSampleTime(long hnsSampleTime);

    void GetSampleDuration(out long phnsSampleDuration);

    void SetSampleDuration(long hnsSampleDuration);

    void GetBufferCount(out uint pdwBufferCount);

    void GetBufferByIndex(uint dwIndex, out IMFMediaBuffer? ppBuffer);

    void ConvertToContiguousBuffer(out IMFMediaBuffer? ppBuffer);

    void AddBuffer(IMFMediaBuffer pBuffer);

    void RemoveBufferByIndex(uint dwIndex);

    void RemoveAllBuffers();

    void GetTotalLength(out uint pcbTotalLength);

    void CopyToBuffer(IMFMediaBuffer pBuffer);
}
