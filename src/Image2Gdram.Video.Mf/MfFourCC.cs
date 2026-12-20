using System.Text;

namespace Image2Gdram.Video.Mf;

/// <summary>FourCC кодека из GUID подтипа MF_MT_SUBTYPE: Data1 хранит четыре символа little-endian (mfapi.h, макрос FCC).</summary>
internal static class MfFourCC
{
    internal static string FromSubtypeGuid(Guid subtype)
    {
        byte[] bytes = subtype.ToByteArray();
        bool printable = true;
        for (int i = 0; i < 4; i++)
        {
            if (bytes[i] < 0x20 || bytes[i] > 0x7e)
            {
                printable = false;
                break;
            }
        }

        return printable
            ? Encoding.ASCII.GetString(bytes, 0, 4)
            : $"0x{BitConverter.ToUInt32(bytes, 0):X8}";
    }
}
