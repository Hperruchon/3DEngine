using System.Buffers.Binary;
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

    // The bytes of one ZIP file, or null when the files do not fit in the form with 32 bits.
    public static byte[]? Write(IReadOnlyList<(string Name, byte[] Content)> files)
    {
        ArgumentNullException.ThrowIfNull(files);
        var entries = files.OrderBy(file => file.Name, StringComparer.Ordinal).Select(file => (Name: Encoding.UTF8.GetBytes(file.Name), file.Content, Crc: Crc(file.Content))).ToList();
        var size = entries.Sum(entry => 76L + (2L * entry.Name.Length) + entry.Content.Length) + 22;
        if (size > Array.MaxLength || entries.Count >= ushort.MaxValue)
            return null;

        var bytes = new byte[size];
        var at = 0;
        var starts = new List<int>();
        foreach (var (name, content, crc) in entries)
        {
            starts.Add(at);
            Four(0x04034b50);
            Common(name, content, crc);
            Copy(name);
            Copy(content);
        }

        var directory = at;
        for (var i = 0; i < entries.Count; i++)
        {
            var (name, content, crc) = entries[i];
            Four(0x02014b50);
            Two(Version);
            Common(name, content, crc);
            at += 10;
            Four((uint)starts[i]);
            Copy(name);
        }

        var length = at - directory;
        Four(0x06054b50);
        Four(0);
        Two((ushort)entries.Count);
        Two((ushort)entries.Count);
        Four((uint)length);
        Four((uint)directory);
        return bytes;

        // The 26 bytes that a file has at its start and again in the list at the end.
        void Common(byte[] name, byte[] content, uint crc)
        {
            Two(Version);
            Two(Utf8);
            Two(0);
            Four(Date);
            Four(crc);
            Four((uint)content.Length);
            Four((uint)content.Length);
            Two((ushort)name.Length);
            Two(0);
        }

        void Two(ushort value)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(at), value);
            at += 2;
        }

        void Four(uint value)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(at), value);
            at += 4;
        }

        void Copy(byte[] part)
        {
            part.CopyTo(bytes, at);
            at += part.Length;
        }
    }

    private static uint Crc(byte[] content)
    {
        var crc = uint.MaxValue;
        foreach (var value in content)
            crc = Table[(crc ^ value) & 0xFF] ^ (crc >> 8);
        return ~crc;
    }
}
