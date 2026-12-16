using System.Buffers.Binary;
using System.IO.Compression;
namespace AirPlay;

// Narrow PNG subset. Permit only noninterlaced 8-bit RGB(A), discard metadata.
public static class Pictures
{
    public const int Limit = 2 * 1024 * 1024;
    static void Check(bool ok) => Rules.Require(ok, "Choose a valid RGB or RGBA PNG up to 2 MB and 2048 × 2048.");
    public static byte[] Clean(byte[] raw)
    {
        Check(raw.Length is >= 57 and <= Limit && raw.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }));
        using var output = new MemoryStream();
        using var compressed = new MemoryStream();
        output.Write(raw, 0, 8);
        int height = 0, stride = 0;
        for (int i = 8; i <= raw.Length - 12;)
        {
            int n = BinaryPrimitives.ReadInt32BigEndian(raw.AsSpan(i));
            Check(n >= 0 && n <= raw.Length - i - 12);
            var type = System.Text.Encoding.ASCII.GetString(raw, i + 4, 4);
            uint crc = uint.MaxValue;
            foreach (byte b in raw.AsSpan(i + 4, n + 4))
            {
                crc ^= b; for (int j = 0; j < 8; j++) crc = (crc >> 1) ^ ((crc & 1) != 0 ? 0xedb88320u : 0);
            }
            Check(~crc == BinaryPrimitives.ReadUInt32BigEndian(raw.AsSpan(i + 8 + n)));
            if (type == "IHDR")
            {
                Check(i == 8 && n == 13);
                int width = BinaryPrimitives.ReadInt32BigEndian(raw.AsSpan(i + 8));
                height = BinaryPrimitives.ReadInt32BigEndian(raw.AsSpan(i + 12));
                Check(width is > 0 and <= 2048 && height is > 0 and <= 2048 && raw[i + 16] == 8 && raw[i + 17] is 2 or 6 && raw[i + 18] + raw[i + 19] + raw[i + 20] == 0);
                stride = width * (raw[i + 17] == 2 ? 3 : 4);
            }
            else Check(height > 0);
            if (type == "IDAT") compressed.Write(raw, i + 8, n);
            if (type is "IHDR" or "IDAT" or "IEND") output.Write(raw, i, n + 12);
            i += n + 12;
            if (type == "IEND")
            {
                Check(n == 0 && i == raw.Length && compressed.Length > 0);
                compressed.Position = 0;
                using var z = new ZLibStream(compressed, CompressionMode.Decompress);
                var line = new byte[stride];
                for (int y = 0; y < height; y++) { Check(z.ReadByte() is >= 0 and <= 4); z.ReadExactly(line); }
                Check(z.ReadByte() == -1); return output.ToArray();
            }
        }
        throw new Refused("Incomplete PNG.");
    }
}
