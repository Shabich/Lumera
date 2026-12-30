using System.Buffers.Binary;
using System.IO.Compression;

namespace Lumera.Core;

/// <summary>Écriture minimale de fichiers PNG (pour la galerie).</summary>
public static class Png
{
    public static byte[] Encode(Image32 image) => Encode(Image32.Size, Image32.Size, image.Rgba);

    /// <summary>Une image RVBA de n'importe quelle taille.</summary>
    public static byte[] Encode(int width, int height, byte[] rgba)
    {
        var header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), height);
        header[8] = 8; // 8 bits par canal
        header[9] = 6; // RGBA

        var body = new MemoryStream();
        using (var z = new ZLibStream(body, CompressionLevel.Optimal, leaveOpen: true))
            for (var y = 0; y < height; y++)
            {
                z.WriteByte(0); // ligne sans filtre
                z.Write(rgba, y * width * 4, width * 4);
            }

        var png = new MemoryStream();
        png.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        Chunk(png, "IHDR"u8, header);
        Chunk(png, "IDAT"u8, body.ToArray());
        Chunk(png, "IEND"u8, []);
        return png.ToArray();
    }

    private static void Chunk(Stream s, ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        Span<byte> number = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(number, data.Length);
        s.Write(number);
        s.Write(type);
        s.Write(data);
        BinaryPrimitives.WriteUInt32BigEndian(number, Crc(Crc(0xFFFFFFFF, type), data) ^ 0xFFFFFFFF);
        s.Write(number);
    }

    private static uint Crc(uint crc, ReadOnlySpan<byte> data)
    {
        foreach (var b in data)
        {
            crc ^= b;
            for (var k = 0; k < 8; k++) crc = (crc & 1) != 0 ? 0xEDB88320 ^ (crc >> 1) : crc >> 1;
        }
        return crc;
    }
}
