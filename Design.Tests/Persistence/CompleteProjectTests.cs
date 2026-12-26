using System.IO.Compression;
using System.Text;
using Design.Contracts;
using Design.Core;
using Design.Core.Assets;
using Design.Core.Export;
using Design.Core.Persistence;

namespace Design.Tests.Persistence;

// ADR-0826 (row B11.21, TASK-1659), case C35 of the sheet: a complete project opens with its assets, and each other ZIP file leaves nothing.
public sealed class CompleteProjectTests : IDisposable
{
    private const string Document = CompleteProject.DocumentName;

    private readonly string _folder = Directory.CreateTempSubdirectory("3de-complete-").FullName;

    // The checks of a document that an unpack asked for.
    private int _checks;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string Zip => Path.Combine(_folder, "lamp.zip");

    private AssetStore Store => new(Path.Combine(_folder, "store"));

    private static byte[] Content(int seed) => Encoding.UTF8.GetBytes($"asset {seed}");

    private static (string Name, byte[] Content) Asset(int seed) => ("assets/" + AssetStore.NameOf(Content(seed)), Content(seed));

    // A document with one line for each asset, as ImportStl and PlaceImage write it.
    private static byte[] Lines(params int[] seeds)
        => Encoding.UTF8.GetBytes("{\"format\":\"3dengine-document\"}\n" + string.Concat(seeds.Select(seed => $"{{\"command\":{{\"parameters\":{{\"asset\":\"{AssetStore.NameOf(Content(seed))}\"}}}}}}\n")));

    private static byte[] Made(params (string Name, byte[] Content)[] files) => StoredZip.Write(files)!;

    private Task<ErrorDetail?> Unpack(ErrorDetail? answer = null) => CompleteProject.Unpack(Zip, CompleteProject.Beside(Zip), Store, async (path, assets, ct) =>
    {
        _checks++;
        Assert.Equal(Lines(1, 2), await File.ReadAllBytesAsync(path, ct));
        Assert.Equal(Content(2), (await assets.Read(AssetStore.NameOf(Content(2)), ct)).Content);
        Assert.False(Directory.Exists(Store.Folder));
        return answer;
    });

    [Fact]
    public async Task A_Complete_Project_Opens_With_Its_Assets_And_Has_The_Same_Bytes_On_Each_System()
    {
        var assets = new AssetBytes();
        assets.Add(Content(2));
        assets.Add(Content(1));
        var (content, error) = await CompleteProject.Write(Lines(1, 2, 1), assets);
        Assert.Null(error);
        Assert.Equal(2, content!.Value.Assets);
        Assert.Equal("0f924c5815fae93e", AssetStore.NameOf(content.Value.Bytes)[..16]);

        // The reader of .NET is the second way: it finds the same files.
        using (var zip = new ZipArchive(new MemoryStream(content.Value.Bytes)))
        {
            Assert.Equal(new[] { Asset(1).Name, Asset(2).Name }.Order(StringComparer.Ordinal).Append(Document), zip.Entries.Select(entry => entry.FullName));
            using var document = new MemoryStream();
            zip.GetEntry(Document)!.Open().CopyTo(document);
            Assert.Equal(Lines(1, 2, 1), document.ToArray());
        }

        await File.WriteAllBytesAsync(Zip, (await CompleteProject.Write(Lines(1, 2), assets)).Content!.Value.Bytes);
        Assert.True(CompleteProject.Is(Zip));
        Assert.Null(await Unpack());
        Assert.Equal(Lines(1, 2), await File.ReadAllBytesAsync(Path.Combine(_folder, "lamp.3de")));
        Assert.Equal(Content(1), (await Store.Read(AssetStore.NameOf(Content(1)))).Content);

        // A second open takes a free name, and an asset that the store does not have refuses the export.
        Assert.EndsWith("lamp (2).3de", CompleteProject.Beside(Zip), StringComparison.Ordinal);
        Assert.Equal(DiagnosticCodes.AssetNotFound, (await CompleteProject.Write(Lines(1, 2, 3), assets)).Error?.Code);
    }

    private static readonly Dictionary<string, (string Reason, Func<byte[]> Bytes)> Bad = new()
    {
        ["compressed"] = ("is compressed", () => Compressed()),
        ["password"] = ("password", () => Changed(6, 0x01)),
        ["1001 files"] = ("more than 1000 files", () => Made([.. Enumerable.Range(0, 1001).Select(Asset), (Document, Lines())])),
        ["double name"] = ("one name", () => Made(Asset(1), Asset(1), (Document, Lines(1)))),
        ["two documents"] = ("one name", () => Made((Document, Lines()), (Document, Lines()))),
        ["another document"] = ("a name that the app does not write", () => Made((Document, Lines()), ("second.3de", Lines()))),
        ["a name with a capital"] = ("a name that the app does not write", () => Made(("assets/" + AssetStore.NameOf(Content(1)).ToUpperInvariant(), Content(1)), Asset(1), (Document, Lines(1)))),
        ["a name of another folder"] = ("a name that the app does not write", () => Made(("../" + Document, Lines()), (Document, Lines()))),
        ["a size too small"] = ("does not agree", () => Changed(22, 0x01)),
        ["a size of 4 GB"] = ("too large", () => Changed(25, 0xFF)),
        ["a size after the end"] = ("not complete", () => Changed(24, 0x10)),
        ["an asset of more than 16 MiB"] = ("too large", () => Made(("assets/" + new string('a', 64), new byte[AssetStore.MaximumBytes + 1]))),
        ["more than 256 MiB"] = ("more than 268435456 bytes", () => Made((Document, Lines()))),
        ["a wrong hash"] = ("other bytes than its name", () => Made((Asset(1).Name, Content(2)), (Document, Lines(1)))),
        ["another CRC"] = ("does not agree", () => Changed(14, 0x01)),
        ["another list at the end"] = ("list of files", () => [.. Made((Document, Lines()))[..^1], 1]),
        ["bytes after the end"] = ("list of files", () => [.. Made((Document, Lines())), 0]),
        ["no document"] = ("no document", () => Made(Asset(1))),
        ["an asset is missing"] = ("not the assets", () => Made(Asset(1), (Document, Lines(1, 2)))),
        ["an asset too many"] = ("not the assets", () => Made(Asset(1), (Document, Lines()))),
        ["a document that does not read"] = ("not the assets", () => Made((Document, "{\"asset"u8.ToArray()))),
    };

    public static TheoryData<string> BadNames => [.. Bad.Keys];

    [Theory]
    [MemberData(nameof(BadNames))]
    public async Task A_Zip_File_That_The_App_Did_Not_Write_Leaves_No_File(string name)
    {
        var (reason, bytes) = Bad[name];
        await File.WriteAllBytesAsync(Zip, bytes());
        if (name == "more than 256 MiB")
        {
            using var file = File.OpenWrite(Zip);
            file.SetLength(CompleteProject.MaximumBytes + 1);
        }

        // The first pass has no wait, so the count of this thread is the whole memory of the refusal. Other tests run at the same time.
        var before = GC.GetAllocatedBytesForCurrentThread();
        var refusal = Unpack();
        var taken = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.True(refusal.IsCompleted);
        var error = await refusal;

        Assert.Equal(DiagnosticCodes.IoCompleteRefused, error?.Code);
        Assert.Contains(reason, error!.Message, StringComparison.Ordinal);
        Assert.Equal(0, _checks);
        Assert.Equal([Zip], Directory.EnumerateFileSystemEntries(_folder));
        Assert.True(taken < 100_000_000, $"The refusal took {taken} bytes. It can take at most 100 MB.");
    }

    // The engine refuses the document of a good ZIP file, so its assets do not go to the store.
    [Fact]
    public async Task A_Document_That_Does_Not_Open_Leaves_No_File()
    {
        await File.WriteAllBytesAsync(Zip, Made(Asset(1), Asset(2), (Document, Lines(1, 2))));

        Assert.Equal("E-IO-LOAD-FAILED", (await Unpack(new ErrorDetail(DiagnosticCodes.IoLoadFailed, "bad")))?.Code);

        Assert.Equal(1, _checks);
        Assert.Equal([Zip], Directory.EnumerateFileSystemEntries(_folder));
    }

    // One byte of the first head has another value.
    private static byte[] Changed(int at, byte value)
    {
        var bytes = Made((Document, Lines()));
        bytes[at] ^= value;
        return bytes;
    }

    private static byte[] Compressed()
    {
        using var file = new MemoryStream();
        using (var zip = new ZipArchive(file, ZipArchiveMode.Create))
        using (var entry = zip.CreateEntry(Document).Open())
            entry.Write(new byte[1_000_000]);
        return file.ToArray();
    }
}
