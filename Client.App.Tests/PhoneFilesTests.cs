using Design.Contracts;
using Design.Core;
using Design.Core.Persistence;
using Design.Geometry.Manifold;
using Client.App;

namespace Client.App.Tests;

// ADR-0083 D1 and D6 (phase P9d, TASK-0260): the files of the phone for the run of the program; a new part and its import pass
// to the next session once.
// ADR-0205 (phase R34, TASK-0508): the project files of the phone. A store of content addresses takes the place of the picker
// of Android, and the check opens each working file in a scratch session on the native backend.
public sealed class PhoneFilesTests : IDisposable
{
    private const string Origin = "content://com.android.externalstorage.documents/document/primary%3ADocuments%2Fshelf.3de";

    private const string Other = "content://com.android.externalstorage.documents/document/primary%3ADocuments%2Fplate.3de";

    private readonly string _folder = Directory.CreateTempSubdirectory("3de-phone-").FullName;

    // The content addresses of the store and their bytes.
    private readonly Dictionary<string, byte[]> _store = new(StringComparer.Ordinal);

    // The text of the failure of the next write, or null for a write that succeeds.
    private string? _writeFails;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string Private => Path.Combine(_folder, "projects");

    private PhoneFiles Files() => new(
        Private,
        (address, maximum) => _store.TryGetValue(address, out var content)
            ? content.Length > maximum ? (null, "too large") : (content, null)
            : (null, "no such file"),
        (address, content) =>
        {
            if (_writeFails is { } failure)
                return failure;
            _store[address] = content;
            return null;
        },
        async (path, ct) =>
        {
            using var backend = new ManifoldGeometryBackend();
            return await DocumentFile.Check(path, backend, hold: true, ct);
        });

    // A project file of one box, made on the desktop path, as its bytes.
    private byte[] Project(double width)
    {
        var path = Path.Combine(_folder, $"made-{Guid.NewGuid():N}.3de");
        using (var host = new LocalSessionHost(new ManifoldGeometryBackend(), unsaved: Path.Combine(_folder, "made")))
        {
            Assert.Null(new BodyActions(host.Session).CreateBox(width, 1, 1));
            Assert.Null(host.Session.SaveAs(path, []).GetAwaiter().GetResult());
        }

        return File.ReadAllBytes(path);
    }

    // The bytes of a file that a journal holds with FileShare.Read.
    private static byte[] Held(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return copy.ToArray();
    }

    // ADR-0296 (row P0.274, TASK-0656): each step that the phone writes records the version of the app, in a new project and in a
    // project that it opens.
    [Fact]
    public void Each_Step_Of_The_Phone_Records_The_Version_Of_The_App()
    {
        var path = Path.Combine(_folder, "steps.3de");
        File.WriteAllBytes(path, Project(3));
        using (var host = new LocalSessionHost(new ManifoldGeometryBackend(), open: path))
            Assert.Null(new BodyActions(host.Session).CreateBox(1, 1, 1));

        var steps = File.ReadAllLines(path).Skip(1).ToArray();
        Assert.Equal(2, steps.Length);
        Assert.All(steps, step => Assert.Matches(@"\},""app"":""v\d+\.\d+\+([0-9a-f]{8}(\.modified)?|unknown)"",""command"":", step));
    }

    private static int Bodies(LocalSessionHost host) => host.Session.Read((document, _) => document.Bodies.Count).GetAwaiter().GetResult();

    [Fact]
    public void A_New_Part_And_Its_Import_Pass_To_The_Next_Session_Once()
    {
        var files = new PhoneFiles();
        var import = new StlImport(new string('a', 64), "bracket.stl");
        Assert.True(files.Home);
        Assert.False(files.TakeRequestedNew());

        files.RequestNew(import);

        Assert.True(files.TakeRequestedNew());
        Assert.False(files.TakeRequestedNew());
        Assert.Equal(import, files.TakeImport());
        Assert.Null(files.TakeImport());
        Assert.Null(files.TakeOpen());
    }

    // ADR-0205: a phone with no private folder has no file controls, as before R34.
    [Fact]
    public async Task A_Phone_With_No_Private_Folder_Has_No_File_Controls()
    {
        var files = new PhoneFiles();

        Assert.False(files.HasFolder);
        Assert.Empty(files.Recent(5));
        Assert.Null(files.Resolve("plate", out var refusal));
        Assert.NotNull(refusal);
        Assert.NotNull(await files.Open("plate.3de", CancellationToken.None));
        Assert.False(SessionScreen.LineOf(files, null, null).Files);
    }

    // ADR-0205 item 1: an open copies the bytes of the content address to a working file, the check accepts it, and the next
    // session opens the working file with the address as its origin.
    [Fact]
    public async Task An_Open_Gives_A_Working_File_With_The_Content_Address_As_Its_Origin()
    {
        _store[Origin] = Project(4);
        var files = Files();

        Assert.Null(await files.Open(Origin, CancellationToken.None));

        Assert.False(files.Home);
        Assert.True(files.TakeRequestedNew());
        var open = files.TakeOpen();
        Assert.NotNull(open);
        Assert.Null(files.TakeOpen());
        Assert.Equal(Origin, open.Origin);
        Assert.StartsWith(Private + Path.DirectorySeparatorChar, open.Path, StringComparison.Ordinal);
        Assert.Equal(_store[Origin], Held(open.Path));

        files.Start(open.Origin);
        using var host = new LocalSessionHost(new ManifoldGeometryBackend(), open: open.Path, unsaved: files.UnsavedFolder, name: () => files.OriginName);
        Assert.Equal(1, Bodies(host));
        Assert.Equal("shelf.3de", host.FileName);
        Assert.Equal(open.Path, host.Session.FilePath);
    }

    // ADR-0205 item 1: a file that the check refuses leaves the person with the window, and its working file is deleted.
    [Fact]
    public async Task A_File_That_Does_Not_Open_Leaves_No_Working_File_And_No_Request()
    {
        _store[Origin] = "This is not a project."u8.ToArray();
        var files = Files();

        Assert.NotNull(await files.Open(Origin, CancellationToken.None));
        var missing = await files.Open(Other, CancellationToken.None);

        Assert.Equal(DiagnosticCodes.IoLoadFailed, missing?.Code);
        Assert.Contains("plate.3de", missing!.Message, StringComparison.Ordinal);
        Assert.True(files.Home);
        Assert.False(files.TakeRequestedNew());
        Assert.Null(files.TakeOpen());
        Assert.Empty(Directory.EnumerateFiles(Private));
    }

    // ADR-0205 item 2: "Save as..." of a new part moves its journal from the unsaved folder to a working file and writes it
    // to the content address. "Save" then writes each later change to the same address, and the last save wins (item 5).
    [Fact]
    public void Save_As_And_Save_Write_The_Working_File_To_The_Content_Address()
    {
        var files = Files();
        using var host = new LocalSessionHost(new ManifoldGeometryBackend(), unsaved: files.UnsavedFolder, name: () => files.OriginName);
        var actions = new BodyActions(host.Session);
        Assert.Null(actions.CreateBox(3, 1, 1));
        Assert.StartsWith(files.UnsavedFolder! + Path.DirectorySeparatorChar, host.Session.FilePath, StringComparison.Ordinal);
        Assert.Null(host.FileName);
        Assert.NotNull(files.Save(host.Session));

        Assert.Null(files.SaveTo(host.Session, Origin, []));

        Assert.Equal(Origin, files.Origin);
        Assert.Equal("shelf.3de", host.FileName);
        Assert.StartsWith(Private + Path.DirectorySeparatorChar, host.Session.FilePath, StringComparison.Ordinal);
        Assert.False(host.Session.FilePath!.StartsWith(files.UnsavedFolder!, StringComparison.Ordinal));
        Assert.Equal(Held(host.Session.FilePath), _store[Origin]);
        var first = _store[Origin];

        Assert.Null(actions.CreateBox(1, 1, 1));
        _store[Origin] = Project(9);
        Assert.Null(files.Save(host.Session));

        Assert.True(_store[Origin].Length > first.Length);
        Assert.Equal(Held(host.Session.FilePath), _store[Origin]);
    }

    // ADR-0605 item 6 (row B2.2, TASK-1206): the results of a document stay on the phone after a new start of the program, which empties the
    // private folder. Another document has none, and a save to another address leaves the results of the first one.
    [Fact]
    public async Task The_Results_Of_A_Document_Are_There_After_A_New_Start()
    {
        _store[Origin] = Project(10);
        var result = new CalculationResult("Q", 1, null, "key", DateTime.UtcNow, new CalculationAnswer([]));

        async Task<LocalSessionHost> Opened(PhoneFiles files, string address)
        {
            files.Clear();
            Assert.Null(await files.Open(address, CancellationToken.None));
            var open = files.TakeOpen()!;
            files.Start(open.Origin);
            var host = new LocalSessionHost(new ManifoldGeometryBackend(), open: open.Path);
            files.KeepResults(host.Session);
            return host;
        }

        var first = Files();
        using (var host = await Opened(first, Origin))
        {
            Assert.Null(host.Session.Results.Write("a", result));
            Assert.Null(first.SaveTo(host.Session, Other, []));
        }

        foreach (var address in new[] { Origin, Other })
        {
            using var next = await Opened(Files(), address);
            Assert.Equal("key", next.Session.Results.Read("a")!.Inputs);
        }

        _store["content://third"] = Project(10);
        using var third = await Opened(Files(), "content://third");
        Assert.Null(third.Session.Results.Read("a"));
    }

    // ADR-0205 item 2: a write that fails gives E-IO-SAVE-FAILED with the name of the file and keeps the origin.
    [Fact]
    public void A_Failed_Write_Gives_The_Save_Code_And_Keeps_The_Origin()
    {
        var files = Files();
        using var host = new LocalSessionHost(new ManifoldGeometryBackend(), unsaved: files.UnsavedFolder);
        Assert.Null(new BodyActions(host.Session).CreateBox(3, 1, 1));
        Assert.Null(files.SaveTo(host.Session, Origin, []));

        _writeFails = "The provider refused the write.";
        var error = files.Save(host.Session);

        Assert.Equal(DiagnosticCodes.IoSaveFailed, error?.Code);
        Assert.Contains("shelf.3de", error!.Message, StringComparison.Ordinal);
        Assert.Equal(Origin, files.Origin);
    }

    // ADR-0205 item 1: one change of document at a time; an open waits for no new part, and a new part waits for no open.
    [Fact]
    public async Task One_Change_Of_Document_Waits_For_The_Next_Session()
    {
        _store[Origin] = Project(4);
        var files = Files();
        Assert.Null(files.RequestNew(null));
        Assert.NotNull(await files.Open(Origin, CancellationToken.None));
        Assert.True(files.TakeRequestedNew());

        Assert.Null(await files.Open(Origin, CancellationToken.None));
        Assert.NotNull(files.RequestNew(null));
    }

    // ADR-0205 item 4: the program starts with an empty private folder; a dropped working file goes, and a path outside the
    // folder stays.
    [Fact]
    public void Clear_Empties_The_Private_Folder_And_Drop_Deletes_Only_Inside_It()
    {
        var files = Files();
        Directory.CreateDirectory(files.UnsavedFolder!);
        var inside = Path.Combine(Private, "left.3de");
        var outside = Path.Combine(_folder, "kept.3de");
        File.WriteAllText(inside, "left");
        File.WriteAllText(outside, "kept");

        files.Drop(outside);
        files.Drop(inside);
        Assert.True(File.Exists(outside));
        Assert.False(File.Exists(inside));

        File.WriteAllText(Path.Combine(files.UnsavedFolder!, "journal.3de"), "left");
        files.Clear();
        Assert.False(Directory.Exists(Private));
        Assert.True(File.Exists(outside));
    }

    // ADR-0205 item 2: the line of a document with an origin gives "Save" and no folder; a new part gives neither.
    [Fact]
    public void The_Line_Gives_Save_Only_To_A_Document_With_An_Origin()
    {
        var files = Files();
        var unsaved = SessionScreen.LineOf(files, null, null, Private);
        Assert.True(unsaved.Files);
        Assert.False(unsaved.Save);

        files.Start(Origin);
        var saved = SessionScreen.LineOf(files, files.OriginName, null, Private);

        Assert.True(saved.Save);
        Assert.Null(saved.Folder);
        Assert.Equal("shelf.3de", saved.FileName);
    }

    // ADR-0205 item 6: a content address keeps its name; the name in a message is the last part of the address.
    [Fact]
    public void A_Content_Address_Keeps_Its_Name()
    {
        Assert.Equal(Origin, ProjectFiles.WithExtension(Origin, ".3de"));
        Assert.Equal("plate.stl", ProjectFiles.WithExtension("plate", ".stl"));
        Assert.Equal("shelf.3de", ProjectFiles.NameOf(Origin));
        Assert.Equal("plate.3de", ProjectFiles.NameOf(Path.Combine(_folder, "plate.3de")));
    }

    // ADR-0205 item 9 (TASK-0508): the address of the downloads has a number and no name, so the name of its provider counts.
    [Fact]
    public void A_Content_Address_Takes_The_Name_That_Its_Provider_Gives()
    {
        const string downloads = "content://com.android.providers.downloads.documents/document/8409";
        Assert.Equal("shelf.3de", StlOpening.FileName(downloads, address => address == downloads ? "shelf.3de" : null));
        Assert.Equal("8409", StlOpening.FileName(downloads, _ => null));
        Assert.Equal("plate.3de", StlOpening.FileName("/data/plate.3de", _ => "other.3de"));
    }
}
