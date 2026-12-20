using System.Text;
using Image2Gdram.Core.Video;

namespace Image2Gdram.Core.Tests.Video;

public class VideoFileSnifferTests
{
    [Theory]
    [InlineData("isom")]
    [InlineData("qt  ")]
    [InlineData("3gp4")]
    [InlineData("M4V ")]
    public void Ftyp_box_as_first_box_is_video(string brand)
    {
        byte[] header = Box("ftyp", Encoding.ASCII.GetBytes(brand + "\0\0\0\0" + brand));
        Assert.True(VideoFileSniffer.IsVideo(header));
    }

    [Fact]
    public void Ftyp_after_another_complete_box_is_video()
    {
        byte[] header = Concat(Box("free", new byte[8]), Box("ftyp", Encoding.ASCII.GetBytes("isom")));
        Assert.True(VideoFileSniffer.IsVideo(header));
    }

    [Fact]
    public void Ftyp_bytes_inside_payload_of_another_box_are_not_video()
    {
        Assert.False(VideoFileSniffer.IsVideo(Box("free", "ftyp"u8.ToArray())));
        Assert.False(VideoFileSniffer.IsVideo(Box("mdat", Concat("ftyp"u8.ToArray(), new byte[8]))));
    }

    [Fact]
    public void Png_signature_is_not_video()
    {
        byte[] png = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0x0D, 0x49, 0x48, 0x44, 0x52 };
        Assert.False(VideoFileSniffer.IsVideo(png));
    }

    [Fact]
    public void Empty_short_and_plain_text_headers_are_not_video()
    {
        Assert.False(VideoFileSniffer.IsVideo(ReadOnlySpan<byte>.Empty));
        Assert.False(VideoFileSniffer.IsVideo(new byte[] { 1, 2, 3, 4 }));
        Assert.False(VideoFileSniffer.IsVideo(Encoding.ASCII.GetBytes("hello world, this is text")));
    }

    [Fact]
    public void Box_claiming_size_beyond_the_buffer_stops_the_scan()
    {
        byte[] ftyp = Box("ftyp", Encoding.ASCII.GetBytes("isom"));
        byte[] header = new byte[8 + ftyp.Length];
        WriteBigEndian32(header.AsSpan(0, 4), 1000);
        WriteFourCC(header.AsSpan(4, 4), "moov");
        ftyp.CopyTo(header, 8);
        Assert.False(VideoFileSniffer.IsVideo(header));
    }

    [Fact]
    public void Largesize_ftyp_box_is_video()
    {
        byte[] payload = Encoding.ASCII.GetBytes("isom");
        byte[] header = new byte[16 + payload.Length];
        WriteBigEndian32(header.AsSpan(0, 4), 1);
        WriteFourCC(header.AsSpan(4, 4), "ftyp");
        WriteBigEndian64(header.AsSpan(8, 8), (ulong)header.Length);
        payload.CopyTo(header, 16);
        Assert.True(VideoFileSniffer.IsVideo(header));
    }

    [Fact]
    public void Zero_size_box_extends_to_the_end_of_the_buffer()
    {
        byte[] ftyp = new byte[12];
        WriteBigEndian32(ftyp.AsSpan(0, 4), 0);
        WriteFourCC(ftyp.AsSpan(4, 4), "ftyp");
        Assert.True(VideoFileSniffer.IsVideo(ftyp));

        byte[] free = new byte[12];
        WriteBigEndian32(free.AsSpan(0, 4), 0);
        WriteFourCC(free.AsSpan(4, 4), "free");
        Assert.False(VideoFileSniffer.IsVideo(free));
    }

    [Fact]
    public void Box_size_smaller_than_its_header_is_not_video()
    {
        byte[] header = new byte[16];
        WriteBigEndian32(header.AsSpan(0, 4), 4);
        WriteFourCC(header.AsSpan(4, 4), "free");
        Assert.False(VideoFileSniffer.IsVideo(header));
    }

    [Fact]
    public void IsVideoFile_reads_the_header_from_disk()
    {
        string dir = Path.Combine(Path.GetTempPath(), "i2g-sniffer-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            string video = Path.Combine(dir, "clip.bin");
            File.WriteAllBytes(video, Box("ftyp", Encoding.ASCII.GetBytes("isom")));
            Assert.True(VideoFileSniffer.IsVideoFile(video));

            string text = Path.Combine(dir, "notes.txt");
            File.WriteAllText(text, "hello world, this is text");
            Assert.False(VideoFileSniffer.IsVideoFile(text));

            Assert.False(VideoFileSniffer.IsVideoFile(Path.Combine(dir, "missing.mp4")));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    private static byte[] Box(string fourCC, byte[] payload)
    {
        byte[] box = new byte[8 + payload.Length];
        WriteBigEndian32(box.AsSpan(0, 4), (uint)box.Length);
        WriteFourCC(box.AsSpan(4, 4), fourCC);
        payload.CopyTo(box, 8);
        return box;
    }

    private static byte[] Concat(params byte[][] parts)
    {
        byte[] result = new byte[parts.Sum(p => p.Length)];
        int offset = 0;
        foreach (byte[] part in parts)
        {
            part.CopyTo(result, offset);
            offset += part.Length;
        }

        return result;
    }

    private static void WriteFourCC(Span<byte> destination, string fourCC)
    {
        for (int i = 0; i < 4; i++)
        {
            destination[i] = (byte)fourCC[i];
        }
    }

    private static void WriteBigEndian32(Span<byte> destination, uint value)
    {
        destination[0] = (byte)(value >> 24);
        destination[1] = (byte)(value >> 16);
        destination[2] = (byte)(value >> 8);
        destination[3] = (byte)value;
    }

    private static void WriteBigEndian64(Span<byte> destination, ulong value)
    {
        for (int i = 7; i >= 0; i--)
        {
            destination[i] = (byte)(value & 0xFF);
            value >>= 8;
        }
    }
}
