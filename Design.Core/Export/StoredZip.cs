using System.Text;

namespace Design.Core.Export;

// ADR-0817 item 6 (row B7.6, TASK-1647): the one ZIP writer of the app. No file is compressed, the files are in the order of their names and each one
// has the same date, so equal files give equal bytes on each platform. A compressed file depends on the version of the library that made it.
public static class StoredZip
{
    // 1980-01-01, 00:00, the first date of the form.
    private const uint Date = 0x0021_0000;

    // Version 2.0, and the flag of a name in UTF-8.
    private const ushort Version = 20, Utf8 = 0x0800;

    private static readonly uint[] Table = [.. Enumerable.Range(0, 256).Select(index =>
    {
        var value = (uint)index;
        for (var bit = 0; bit < 8; bit++)
            value = (value & 1) != 0 ? 0xEDB88320 ^ (value >> 1) : value >> 1;
        return value;
    })];

    // The first four bytes of the head of a file, and the size of a head without its name.
    internal const uint HeadMark = 0x04034b50;
    internal const int HeadSize = 30;

    // One file of the ZIP: the bytes of its name, the count of its bytes and their CRC-32.
    internal readonly record struct Entry(byte[] Name, uint Size, uint Crc);

    // The bytes of one ZIP file, or null when the files do not fit in the form with 32 bits.
    public static byte[]? Write(IReadOnlyList<(string Name, byte[] Content)> files)
    {
        ArgumentNullException.ThrowIfNull(files);
        var ordered = files.OrderBy(file => file.Name, StringComparer.Ordinal).ToList();
        var entries = ordered.Select(file => new Entry(Encoding.UTF8.GetBytes(file.Name), (uint)file.Content.Length, Crc(file.Content))).ToList();
        if (entries.Sum(entry => 76L + (2L * entry.Name.Length) + entry.Size) + 22 > Array.MaxLength || entries.Count >= ushort.MaxValue)
            return null;

        var parts = new List<byte[]>();
        for (var i = 0; i < entries.Count; i++)
            parts.AddRange([Head(entries[i]), ordered[i].Content]);
        parts.Add(Tail(entries));
        var bytes = new byte[parts.Sum(part => part.Length)];
        var at = 0;
        foreach (var part in parts)
        {
            part.CopyTo(bytes, at);
            at += part.Length;
        }

        return bytes;
    }

    // The bytes before the content of a file. The reader of a complete project makes them again and compares them (ADR-0826).
    internal static byte[] Head(Entry entry)
    {
        var bytes = new List<byte>();
        Four(bytes, HeadMark);
        Common(bytes, entry);
        bytes.AddRange(entry.Name);
        return [.. bytes];
    }

    // The bytes after the last content: the list of the files, which begin one after the other, and the end of the ZIP.
    internal static byte[] Tail(IReadOnlyList<Entry> entries)
    {
        var bytes = new List<byte>();
        long start = 0;
        foreach (var entry in entries)
        {
            Four(bytes, 0x02014b50);
            Two(bytes, Version);
            Common(bytes, entry);
            bytes.AddRange(new byte[10]);
            Four(bytes, (uint)start);
            bytes.AddRange(entry.Name);
            start += HeadSize + entry.Name.Length + entry.Size;
        }

        var length = (uint)bytes.Count;
        Four(bytes, 0x06054b50);
        Four(bytes, 0);
        Two(bytes, (ushort)entries.Count);
        Two(bytes, (ushort)entries.Count);
        Four(bytes, length);
        Four(bytes, (uint)start);
        Two(bytes, 0);
        return [.. bytes];
    }

    internal static uint Crc(ReadOnlySpan<byte> content)
    {
        var crc = uint.MaxValue;
        foreach (var value in content)
            crc = Table[(crc ^ value) & 0xFF] ^ (crc >> 8);
        return ~crc;
    }

    // The 26 bytes that a file has at its start and again in the list at the end.
    private static void Common(List<byte> bytes, Entry entry)
    {
        Two(bytes, Version);
        Two(bytes, Utf8);
        Two(bytes, 0);
        Four(bytes, Date);
        Four(bytes, entry.Crc);
        Four(bytes, entry.Size);
        Four(bytes, entry.Size);
        Two(bytes, (ushort)entry.Name.Length);
        Two(bytes, 0);
    }

    private static void Two(List<byte> bytes, ushort value) => bytes.AddRange([(byte)value, (byte)(value >> 8)]);

    private static void Four(List<byte> bytes, uint value)
    {
        Two(bytes, (ushort)value);
        Two(bytes, (ushort)(value >> 16));
    }
}
