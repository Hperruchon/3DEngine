using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using Design.Contracts;
using Design.Core.Assets;
using Design.Core.Export;
using Microsoft.Win32.SafeHandles;

namespace Design.Core.Persistence;

// ADR-0826 (row B11.21, TASK-1659): one ZIP file with the document and each asset that the document names, so a project with an STL file or an
// image opens on another device. The reader takes only the bytes that Write makes: it makes each head and the end again and compares them. So
// a compressed file, a password, a part, a double name and a false size have no other reading. A project that is open here is the source of its assets.
public sealed class CompleteProject : IAssetSource, IDisposable
{
    public const string DocumentName = "project.3de";
    public const string Extension = ".zip";
    public const int MaximumEntries = 1000;
    public const int MaximumDocument = 64 * 1024 * 1024;

    // The limit of the whole file, so it is the limit of all the contents too.
    public const long MaximumBytes = 256L * 1024 * 1024;

    // The end of the name of a document that is not complete yet.
    public const string Partial = ".new";

    private const string AssetFolder = "assets/";

    private readonly SafeFileHandle _file;
    private readonly Dictionary<string, (long Start, int Size)> _assets = new(StringComparer.Ordinal);
    private byte[] _document = [];

    private CompleteProject(SafeFileHandle file) => _file = file;

    // The bytes of the complete project and the count of its assets. An asset that the store cannot give refuses all: a file with a hole is not a complete project.
    public static async Task<((byte[] Bytes, int Assets)? Content, ErrorDetail? Error)> Write(byte[] document, IAssetSource assets, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(assets);
        if (Names(document) is not { } names)
            return (null, Refused("the document does not read"));
        if (document.Length > MaximumDocument || names.Count >= MaximumEntries)
            return (null, TooLarge());

        var files = new List<(string Name, byte[] Content)> { (DocumentName, document) };
        long size = document.Length;
        foreach (var name in names)
        {
            var (content, error) = await assets.Read(name, ct).ConfigureAwait(false);
            if (content is null)
                return (null, error);
            if ((size += content.Length) > MaximumBytes)
                return (null, TooLarge());
            files.Add((AssetFolder + name, content));
        }

        return StoredZip.Write(files) is { } bytes && bytes.Length <= MaximumBytes ? ((bytes, names.Count), null) : (null, TooLarge());
    }

    // True when the file begins as a ZIP file. The name of a file does not decide, because an address of Android can have no extension.
    public static bool Is(string path)
    {
        try
        {
            using var file = File.OpenHandle(path);
            Span<byte> mark = stackalloc byte[4];
            return RandomAccess.Read(file, mark, 0) == 4 && BinaryPrimitives.ReadUInt32LittleEndian(mark) == StoredZip.HeadMark;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return false;
        }
    }

    // The first free name for the document beside the file.
    public static string Beside(string path)
    {
        var name = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, Path.GetFileNameWithoutExtension(path));
        var target = name + DocumentFile.Extension;
        for (var number = 2; File.Exists(target); number++)
            target = $"{name} ({number}){DocumentFile.Extension}";
        return target;
    }

    // Puts the document at the target and its assets in the store. The first pass reads the whole file, and check opens the document with the
    // assets of the file. Only then a second pass gives each asset to the store. The document gets its name last, so a refusal leaves no document.
    public static async Task<ErrorDetail?> Unpack(string path, string target, AssetStore store, Func<string, IAssetSource, CancellationToken, Task<ErrorDetail?>> check, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(check);
        var scratch = target + Partial;
        var made = false;
        try
        {
            using var project = new CompleteProject(File.OpenHandle(path));
            if (project.Check() is { } reason)
                return Refused(reason);

            await using (var file = new FileStream(scratch, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                made = true;
                await file.WriteAsync(project._document, ct).ConfigureAwait(false);
            }

            if (await check(scratch, project, ct).ConfigureAwait(false) is { } refused)
                return refused;
            foreach (var name in project._assets.Keys)
            {
                var (content, error) = await project.Read(name, ct).ConfigureAwait(false);
                if (content is not null)
                    (_, _, error) = await store.Put(new MemoryStream(content), ct).ConfigureAwait(false);
                if (error is not null)
                    return error;
            }

            File.Move(scratch, target);
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new ErrorDetail(DiagnosticCodes.IoLoadFailed, $"The file {Path.GetFileName(target)} cannot be made: {ex.Message}");
        }
        finally
        {
            if (made)
                Remove(scratch);
        }
    }

    // The bytes of an asset of this file. Its name is checked at each read.
    public Task<(byte[]? Content, ErrorDetail? Error)> Read(string name, CancellationToken ct = default)
    {
        if (!_assets.TryGetValue(name, out var place))
            return Task.FromResult<(byte[]?, ErrorDetail?)>((null, new ErrorDetail(DiagnosticCodes.AssetNotFound, $"The complete project has no asset {name}.")));
        var content = Bytes(place.Start, place.Size);
        return Task.FromResult<(byte[]?, ErrorDetail?)>(content is not null && AssetStore.NameOf(content) == name
            ? (content, null)
            : (null, new ErrorDetail(DiagnosticCodes.AssetCorrupt, $"The asset {name} of the complete project has other bytes than its name says.")));
    }

    public void Dispose() => _file.Dispose();

    // Reads the whole file, and keeps the document and the place of each asset. Null, or why the file is refused.
    private string? Check()
    {
        var length = RandomAccess.GetLength(_file);
        if (length > MaximumBytes)
            return $"the file has more than {MaximumBytes} bytes";

        var entries = new List<StoredZip.Entry>();
        var last = string.Empty;
        long at = 0;
        while (Bytes(at, StoredZip.HeadSize) is { } head && BinaryPrimitives.ReadUInt32LittleEndian(head) == StoredZip.HeadMark)
        {
            if (entries.Count == MaximumEntries)
                return $"it has more than {MaximumEntries} files";
            if ((head[6] & 1) != 0)
                return "a file in it has a password";
            if (BinaryPrimitives.ReadUInt16LittleEndian(head.AsSpan(8)) != 0)
                return "a file in it is compressed";

            var size = BinaryPrimitives.ReadUInt32LittleEndian(head.AsSpan(22));
            var bytes = Bytes(at + StoredZip.HeadSize, BinaryPrimitives.ReadUInt16LittleEndian(head.AsSpan(26)));
            var name = bytes is null ? string.Empty : Encoding.UTF8.GetString(bytes);
            var asset = name.StartsWith(AssetFolder, StringComparison.Ordinal) && AssetStore.IsName(name[AssetFolder.Length..]) ? name[AssetFolder.Length..] : null;
            if (asset is null && name != DocumentName)
                return "a file in it has a name that the app does not write";
            if (string.CompareOrdinal(last, name) >= 0)
                return "two files in it have one name, or their names are not in order";
            if (size > (asset is null ? MaximumDocument : AssetStore.MaximumBytes))
                return "a file in it is too large";

            // The size of a head is only a place to look: the bytes must be there, and the next head or the end must follow them.
            var start = at + StoredZip.HeadSize + bytes!.Length;
            if (Bytes(start, (int)size) is not { } content)
                return "a file in it is not complete";
            var entry = new StoredZip.Entry(bytes, size, StoredZip.Crc(content));
            if (!Same(at, StoredZip.Head(entry)))
                return "a file in it does not agree with its head";
            if (asset is null)
                _document = content;
            else if (AssetStore.NameOf(content) != asset)
                return $"the asset {asset} has other bytes than its name says";
            else
                _assets.Add(asset, (start, (int)size));

            entries.Add(entry);
            last = name;
            at = start + size;
        }

        var tail = StoredZip.Tail(entries);
        if (at + tail.Length != length || !Same(at, tail))
            return "its list of files does not agree with its files";
        if (last != DocumentName)
            return "it has no document";
        return Names(_document) is { } names && names.SetEquals(_assets.Keys) ? null : "its assets are not the assets that its document names";
    }

    // The assets that a document names: each member "asset" of its lines that is the name of an asset. Null when a line does not read.
    private static SortedSet<string>? Names(byte[] document)
    {
        var names = new SortedSet<string>(StringComparer.Ordinal);
        try
        {
            var reader = new Utf8JsonReader(document, new JsonReaderOptions { AllowMultipleValues = true });
            while (reader.Read())
            {
                if (reader.TokenType != JsonTokenType.PropertyName || !reader.ValueTextEquals("asset"u8) || !reader.Read() || reader.TokenType != JsonTokenType.String)
                    continue;
                if (reader.GetString() is { } name && AssetStore.IsName(name))
                    names.Add(name);
            }

            return names;
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            return null;
        }
    }

    private bool Same(long at, byte[] expected) => Bytes(at, expected.Length) is { } bytes && bytes.AsSpan().SequenceEqual(expected);

    // The bytes at a place, or null when the file ends before the last one. No memory is taken for a size that the file does not have.
    private byte[]? Bytes(long at, int count)
    {
        if (at + count > RandomAccess.GetLength(_file))
            return null;
        var bytes = new byte[count];
        for (var read = 0; read < count;)
        {
            var part = RandomAccess.Read(_file, bytes.AsSpan(read), at + read);
            if (part == 0)
                return null;
            read += part;
        }

        return bytes;
    }

    // A file that stays keeps the end ".new", which no open shows. The answer of the open stays the reason of the person.
    private static void Remove(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }

    private static ErrorDetail Refused(string reason) => new(DiagnosticCodes.IoCompleteRefused, $"The complete project is refused: {reason}.");

    private static ErrorDetail TooLarge()
        => Refused($"it can have at most {MaximumEntries} files, {MaximumDocument} bytes of document and {MaximumBytes} bytes in all");
}
