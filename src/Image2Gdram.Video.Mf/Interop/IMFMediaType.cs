using System.Runtime.InteropServices;

namespace Image2Gdram.Video.Mf.Interop;

/// <summary>
/// IMFMediaType (mfobjects.h): IMFAttributes плюс 5 своих методов. Методы базы повторены в том же порядке,
/// потому что COM-interop не наследует объявления интерфейсов (N-82).
/// </summary>
[ComImport]
[Guid("44ae0fa8-ea31-4109-8d2e-4cae4997c555")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IMFMediaType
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

    void GetMajorType(out Guid pguidMajorType);

    void IsCompressedFormat(out bool pfCompressed);

    void IsEqual(IMFMediaType pIMediaType, out uint pdwFlags);

    void GetRepresentation(Guid guidRepresentation, out IntPtr ppvRepresentation);

    void FreeRepresentation(Guid guidRepresentation, IntPtr pvRepresentation);
}
