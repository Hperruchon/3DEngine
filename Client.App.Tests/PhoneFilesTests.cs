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

    // The text of the failure of the next write, or null for a write that succeeds. The write empties the file first, as SDL does, and
    // _stops is the count of the bytes that a failed write leaves; null for a refusal that changes nothing.
    private string? _writeFails;
    private int? _stops;

    // The count of the writes to the addresses.
    private int _writes;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string Private => Path.Combine(_folder, "projects");

    private PhoneFiles Files() => new(
        Private,
        Assets,
        Read,
        (address, content) =>
        {
            _writes++;
            if (_writeFails is null || _stops is not null)
                _store[address] = _writeFails is null ? content : content[..Math.Min(_stops!.Value, content.Length)];
            return _writeFails;
        },
        async (path, assets, ct) =>
        {
            using var backend = new ManifoldGeometryBackend();
            return await DocumentFile.Check(path, backend, hold: true, ct, assets);
        });

    private Design.Core.Assets.AssetStore Assets => new(Path.Combine(_folder, "assets"));

    private string? Read(string address, Stream to, long maximum)
    {
        if (!_store.TryGetValue(address, out var content))
            return "no such file";
        if (content.Length > maximum)
            return "too large";
        to.Write(content);
        return null;
    }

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

    // The host of the next document, as PhoneHost makes it.
    private static LocalSessionHost Begin(PhoneFiles files, PhoneFiles.OpenRequest? open = null)
        => files.Begin(open, path => new LocalSessionHost(new ManifoldGeometryBackend(), open: path, unsaved: files.UnsavedFolder, name: () => files.OriginName));

    // The project at the address, opened as a person does.
    private static async Task<LocalSessionHost> Opened(PhoneFiles files, string address = Origin)
    {
        Assert.Null(await files.Open(address, CancellationToken.None));
        Assert.True(files.TakeRequestedNew());
        return Begin(files, files.TakeOpen());
    }

    private static void Change(LocalSessionHost host) => Assert.Null(new BodyActions(host.Session).CreateBox(2, 2, 2));

    // The word of the top bar: "saved" or "not saved".
    private static bool Saved(PhoneFiles files, LocalSessionHost host)
        => files.Saved(host.FileName, host.Session.Read((document, _) => document.Log.Count).GetAwaiter().GetResult());

    // Android ends the program with no notice: the files stay as they are, and a new program reads them.
    private PhoneFiles Killed(LocalSessionHost host)
    {
        host.Dispose();
        var files = Files();
        files.Tidy();
        return files;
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

        using var host = Begin(files, open);
        Assert.Equal(1, Bodies(host));
        Assert.True(Saved(files, host));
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

    // ADR-0826 item 4 (row B11.21): a complete project opens on the phone as work with no origin, so nothing writes over the ZIP file.
    [Fact]
    public async Task A_Complete_Project_Opens_With_Its_Stl_File_And_The_Zip_Stays()
    {
        var (zip, asset) = await CompleteProjectFilesTests.Made(_folder);
        _store[Origin] = zip;
        var files = Files();

        _store[Other] = [.. zip[..^1], 1];
        Assert.Equal(DiagnosticCodes.IoCompleteRefused, (await files.Open(Other, CancellationToken.None))?.Code);
        Assert.Empty(Directory.EnumerateFiles(Private));
        Assert.False(Directory.Exists(Assets.Folder));

        Assert.Null(await files.Open(Origin, CancellationToken.None));
        Assert.True(files.TakeRequestedNew());
        var open = files.TakeOpen();
        Assert.Equal((null, true), (open!.Origin, open.Kept));
        Assert.Equal([open.Path], Directory.EnumerateFiles(Private));
        Assert.NotNull((await Assets.Read(asset)).Content);
        Assert.Equal(zip, _store[Origin]);
        Assert.Equal(0, _writes);
    }

    // ADR-0205 item 2: "Save as..." of a new part moves its journal from the unsaved folder to a working file and writes it
    // to the content address. "Save" then writes each later change to the same address, and the last save wins (item 5).
    [Fact]
    public void Save_As_And_Save_Write_The_Working_File_To_The_Content_Address()
    {
        var files = Files();
        using var host = Begin(files);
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

    // ADR-0605 item 6 (row B2.2, TASK-1206): the results of a document stay on the phone after a new start of the program. Another document has none, and a save to another address leaves the results of the first one.
    [Fact]
    public async Task The_Results_Of_A_Document_Are_There_After_A_New_Start()
    {
        _store[Origin] = Project(10);
        var result = new CalculationResult("Q", 1, null, "key", DateTime.UtcNow, new CalculationAnswer([]));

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

    // ADR-0205 item 2 and P0.502 (V251, point 1): a write that fails gives E-IO-SAVE-FAILED with the name of the file and keeps the origin.
    // The person reads the reason in each language, and the top bar says "not saved" until a write is complete.
    [Theory]
    [InlineData("en", "The save to shelf.3de failed: The disk is full.", "Your work stays on this phone.")]
    [InlineData("fr", "shelf.3de n’a pas pu être écrit : The disk is full.", "Ton travail reste sur ce téléphone.")]
    public void A_Write_That_Fails_Shows_Its_Reason_And_Is_Not_Saved(string language, string reason, string kept) => TestLanguage.In(language, () =>
    {
        var files = Files();
        using var host = Begin(files);
        Change(host);
        Assert.False(Saved(files, host));
        Assert.Null(files.SaveTo(host.Session, Origin, []));
        Assert.True(Saved(files, host));
        Assert.Null(files.Notice);

        Change(host);
        Assert.False(Saved(files, host));
        _writeFails = "The disk is full.";
        foreach (var asked in new[] { false, true })
        {
            var error = asked ? files.Save(host.Session) : files.AutoSave(host.Session, out _);
            Assert.Equal(DiagnosticCodes.IoSaveFailed, error?.Code);
            Assert.Equal(Origin, files.Origin);
            Assert.False(Saved(files, host));
            Assert.StartsWith(reason, files.Notice!.Text, StringComparison.Ordinal);
            Assert.Contains(kept, files.Notice.Text, StringComparison.Ordinal);
            Assert.True(files.Notice.SaveAs);
            files.CloseNotice(files.Notice);
        }

        // The same failure at the next pause does not come back over the window.
        Assert.NotNull(files.AutoSave(host.Session, out _));
        Assert.Null(files.Notice);

        _writeFails = null;
        Assert.Null(files.Save(host.Session));
        Assert.True(Saved(files, host));
    });

    // P0.502 (point 1): a provider can say that a write is complete when it is not. The phone reads the file again.
    [Fact]
    public void A_Write_That_Leaves_Another_Content_Is_Not_Saved()
    {
        var files = new PhoneFiles(Private, Assets, Read, (address, content) =>
        {
            _store[address] = [.. content, 0];
            return null;
        }, (_, _, _) => Task.FromResult<ErrorDetail?>(null));
        using var host = Begin(files);
        Change(host);

        Assert.Contains("not written completely", files.SaveTo(host.Session, Origin, [])!.Message, StringComparison.Ordinal);
        Assert.False(Saved(files, host));
        Assert.Null(files.Origin);
    }

    // P0.502 (V251, point 2): the write empties the shared file. When it stops in the middle, and also when Android ends the program there, the
    // working file has each change, the next start offers it, and the next write repairs the file.
    [Fact]
    public async Task A_Write_That_Stops_In_The_Middle_Loses_Nothing()
    {
        _store[Origin] = Project(4);
        var host = await Opened(Files());
        Change(host);
        var files = Killed(host);
        var first = Assert.Single(files.Kept());
        Assert.Equal("shelf.3de", first.Name);

        Assert.Null(await files.OpenKept(first.Path, CancellationToken.None));
        host = Begin(files, files.TakeOpen());
        (_writeFails, _stops) = ("The provider stopped.", 40);
        Assert.NotNull(files.AutoSave(host.Session, out _));
        Assert.Equal(40, _store[Origin].Length);

        files = Killed(host);
        var kept = Assert.Single(files.Kept());
        Assert.Null(await files.OpenKept(kept.Path, CancellationToken.None));
        using var again = Begin(files, files.TakeOpen());
        Assert.Equal(2, Bodies(again));
        Assert.False(Saved(files, again));

        (_writeFails, _stops) = (null, null);
        Assert.Null(files.AutoSave(again.Session, out var written));
        Assert.True(written);
        Assert.Equal(Held(again.Session.FilePath!), _store[Origin]);
    }

    // P0.502 (point 2): "Save" with no change does not empty the file, and a stop in the middle of a "Save" over another content is remembered.
    [Fact]
    public async Task A_Save_With_No_Change_Does_Not_Empty_The_File()
    {
        _store[Origin] = Project(4);
        var files = Files();
        var host = await Opened(files);
        Assert.Null(files.Save(host.Session));
        Assert.Equal(0, _writes);

        _store[Origin] = Project(9);
        (_writeFails, _stops) = ("The provider stopped.", 0);
        Assert.NotNull(files.Save(host.Session));
        Assert.False(Saved(files, host));
        Assert.Single(Killed(host).Kept());
    }

    // P0.502 (V251, point 3): a part that was never saved stays after an end of the program, and after "Continue without saving". The start
    // offers it with its time, and it goes on where it was.
    [Fact]
    public async Task A_Part_That_Was_Never_Saved_Is_Offered_At_The_Start()
    {
        var files = Files();
        var host = Begin(files);
        Change(host);
        Assert.Empty(files.Kept());
        files.End(host);
        Assert.Single(files.Kept());
        var second = Begin(files);
        Change(second);
        Change(second);
        Assert.Single(files.Kept());

        files = Killed(second);
        var kept = files.Kept();
        Assert.Equal(2, kept.Count);
        Assert.All(kept, file => Assert.Null(file.Name));
        Assert.All(kept, file => Assert.Equal(DateTime.Now, file.Written, TimeSpan.FromMinutes(1)));

        var larger = kept.MaxBy(file => new FileInfo(file.Path).Length)!;
        Assert.Null(await files.OpenKept(larger.Path, CancellationToken.None));
        Assert.True(files.TakeRequestedNew());
        Assert.False(files.Home);
        using var again = Begin(files, files.TakeOpen());
        Assert.Equal(2, Bodies(again));
        Assert.Null(again.FileName);
        Assert.NotEqual(larger, Assert.Single(files.Kept()));

        // A save then makes it a project, and its old place is empty.
        Assert.Null(files.SaveTo(again.Session, Origin, []));
        Assert.Single(files.Kept());
        Assert.True(Saved(files, again));
    }

    // P0.502 (point 3): a change of document after a write that failed keeps the work. After a complete write, nothing stays.
    [Fact]
    public async Task The_Working_File_Goes_Only_After_A_Complete_Write()
    {
        _store[Origin] = Project(4);
        var files = Files();
        var host = await Opened(files);
        Change(host);
        Assert.Null(files.AutoSave(host.Session, out var written));
        Assert.True(written);
        files.End(host);
        Assert.Empty(files.Kept());
        Assert.Empty(Directory.EnumerateFiles(Private));

        host = await Opened(files);
        Change(host);
        _writeFails = "The provider refused.";
        Assert.NotNull(files.AutoSave(host.Session, out _));
        files.End(host);
        using var next = Begin(files);

        Assert.Equal("shelf.3de", Assert.Single(files.Kept()).Name);
        // The notice stays for the person, and "Save as..." would save the new part, so it is not there.
        Assert.False(files.Notice!.SaveAs);
        Assert.Contains("shelf.3de", files.Notice.Text, StringComparison.Ordinal);
    }

    // P0.502 (point 3): a change after the last write, with no other write, also keeps the working file.
    [Fact]
    public async Task A_Change_After_The_Last_Write_Keeps_The_Working_File()
    {
        _store[Origin] = Project(4);
        var files = Files();
        var host = await Opened(files);
        Assert.Null(files.AutoSave(host.Session, out _));
        Change(host);

        files.End(host);

        Assert.Single(files.Kept());
    }

    // The review of TASK-0665: the write at the pause fails, the person picks the same file again, and the write before the change of document
    // works. The new session has the content of now, not the bytes that the open read before that write.
    [Fact]
    public async Task The_Same_File_Opened_Again_Has_The_Last_Work()
    {
        _store[Origin] = Project(4);
        var files = Files();
        var host = await Opened(files);
        Change(host);
        Change(host);
        _writeFails = "The provider is busy.";
        Assert.NotNull(files.AutoSave(host.Session, out _));
        Assert.Null(await files.Open(Origin, CancellationToken.None));
        _writeFails = null;
        Assert.Null(files.AutoSave(host.Session, out _));
        files.End(host);
        Assert.True(files.TakeRequestedNew());

        using var again = Begin(files, files.TakeOpen());

        Assert.Equal(3, Bodies(again));
        Assert.True(Saved(files, again));
    }

    // The same review: a file that nobody can read any more does not open with its old bytes.
    [Fact]
    public async Task A_File_That_Is_Gone_Before_The_New_Session_Does_Not_Open()
    {
        _store[Origin] = Project(4);
        var files = Files();
        Assert.Null(await files.Open(Origin, CancellationToken.None));
        _store.Clear();

        using var host = Begin(files, files.TakeOpen());

        Assert.Equal(0, Bodies(host));
        Assert.Contains("no such file", files.Notice!.Text, StringComparison.Ordinal);
        // The phone has the last copy, so it keeps it.
        Assert.Equal("shelf.3de", Assert.Single(files.Kept()).Name);
        Assert.Contains("stays on this phone", files.Notice.Text, StringComparison.Ordinal);
    }

    // The same review: "Save as..." to another address that fails keeps the work, also when the first file held it. The two addresses can be one
    // file. The first file then makes the document saved again when it holds each byte.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_Save_As_That_Fails_Keeps_The_Work(bool ends)
    {
        _store[Origin] = Project(4);
        var files = Files();
        var host = await Opened(files);
        (_writeFails, _stops) = ("The disk is full.", 40);
        Assert.NotNull(files.SaveTo(host.Session, Origin + "2", []));
        Assert.Equal(Origin, files.Origin);
        Assert.False(Saved(files, host));
        if (ends)
        {
            Assert.Single(Killed(host).Kept());
            return;
        }

        (_writeFails, _stops) = (null, null);
        Assert.Null(files.AutoSave(host.Session, out var written));
        Assert.False(written);
        Assert.True(Saved(files, host));
        // The person did not read the failure of the other file yet, and no work waits on the start screen any more.
        Assert.EndsWith("The disk is full.", files.Notice!.Text, StringComparison.Ordinal);
        host.Dispose();
    }

    // The same review: Android ends the program in the middle of a write, so no code comes after it.
    [Fact]
    public async Task An_End_In_The_Middle_Of_A_Write_Is_In_The_Record_Before_It()
    {
        _store[Origin] = Project(4);
        var ends = new PhoneFiles(Private, Assets, Read, (address, _) =>
        {
            _store[address] = [];
            throw new OperationCanceledException();
        }, (_, _, _) => Task.FromResult<ErrorDetail?>(null));
        var host = await Opened(ends);
        _store[Origin] = Project(9);
        Assert.Throws<OperationCanceledException>(() => ends.Save(host.Session));

        Assert.Single(Killed(host).Kept());
    }

    // The same review: a second notice waits behind the first one.
    [Fact]
    public async Task A_Second_Notice_Does_Not_Replace_The_First_One()
    {
        _store[Origin] = Project(4);
        _store[Origin + "2"] = [.. Project(4), .. "{\"version\":2,\"comm"u8];
        var files = Files();
        var host = await Opened(files);
        Change(host);
        _writeFails = "The disk is full.";
        Assert.NotNull(files.AutoSave(host.Session, out _));
        files.End(host);
        using var next = await Opened(files, Origin + "2");

        var first = files.Notice!;
        Assert.Contains("The disk is full.", first.Text, StringComparison.Ordinal);
        files.CloseNotice(first);
        Assert.NotEqual(first.Title, files.Notice!.Title);
        // A second touch on the first notice closes nothing.
        files.CloseNotice(first);
        files.CloseNotice(files.Notice!);
        Assert.Null(files.Notice);
    }

    // The same review: a private folder that cannot take the copy gives a refusal, and the session goes on.
    [Fact]
    public async Task An_Open_With_No_Room_Is_Refused()
    {
        _store[Origin] = Project(4);
        await File.WriteAllTextAsync(Private, "A file at the place of the folder.");
        var files = Files();

        Assert.Equal(DiagnosticCodes.IoLoadFailed, (await files.Open(Origin, CancellationToken.None))?.Code);

        Assert.False(files.TakeRequestedNew());
    }

    // P0.502 (V252, point 4): with no change on the phone the pause writes nothing, so a newer file of the PC stays.
    [Fact]
    public async Task The_Pause_Writes_Nothing_When_The_Phone_Changed_Nothing()
    {
        _store[Origin] = Project(4);
        var files = Files();
        using var host = await Opened(files);
        var newer = _store[Origin] = Project(9);

        Assert.Null(files.AutoSave(host.Session, out var written));

        Assert.False(written);
        Assert.Same(newer, _store[Origin]);
        Assert.Null(files.Notice);
    }

    // P0.502 (V252, point 4): with a change on the phone and a change of another program, the phone writes nothing over it, says so and keeps
    // its own work. "Save" of the person still wins (ADR-0205 item 5).
    [Theory]
    [InlineData("en", "shelf.3de changed in another place")]
    [InlineData("fr", "shelf.3de a changé ailleurs")]
    public async Task The_Pause_Does_Not_Write_Over_A_Change_Of_Another_Program(string language, string text)
    {
        _store[Origin] = Project(4);
        var files = Files();
        var host = await Opened(files);
        Change(host);
        var newer = _store[Origin] = Project(9);

        TestLanguage.In(language, () => Assert.NotNull(files.AutoSave(host.Session, out _)));

        Assert.Same(newer, _store[Origin]);
        Assert.False(Saved(files, host));
        Assert.StartsWith(text, files.Notice!.Text, StringComparison.Ordinal);
        Assert.Null(files.Save(host.Session));
        Assert.True(Saved(files, host));
        Assert.Null(files.Notice);
        host.Dispose();
    }

    // P0.502 (point 4): an old content that a person put back is a change of another program too, also when it is the beginning of the
    // project. A file that the phone cannot read is not written.
    [Fact]
    public async Task The_Pause_Writes_Only_Over_The_Bytes_That_It_Knows()
    {
        var old = _store[Origin] = Project(4);
        var files = Files();
        using var host = await Opened(files);
        Change(host);
        Assert.Null(files.AutoSave(host.Session, out _));
        Change(host);
        _store[Origin] = old;
        Assert.NotNull(files.AutoSave(host.Session, out _));
        Assert.Same(old, _store[Origin]);

        _store.Remove(Origin);
        Assert.Contains("no such file", files.AutoSave(host.Session, out _)!.Message, StringComparison.Ordinal);
        Assert.Empty(_store);
    }

    // P0.502 (V253, point 5): a file with a damaged end opens with a notice, and the pause leaves the original as it is until the person
    // changes the project.
    [Theory]
    [InlineData("en", "The last change of this project is lost, ", "The original file stays as it is")]
    [InlineData("fr", "La dernière modification de ce projet est perdue, ", "Le fichier d’origine reste comme il est")]
    public async Task A_Damaged_File_Says_So_And_Keeps_Its_Bytes(string language, string lost, string original)
    {
        var damaged = _store[Origin] = [.. Project(4), .. "{\"version\":2,\"comm"u8];
        var files = Files();
        Assert.Null(await files.Open(Origin, CancellationToken.None));
        LocalSessionHost? host = null;
        TestLanguage.In(language, () => host = Begin(files, files.TakeOpen()));
        using var open = host!;

        Assert.StartsWith(lost, files.Notice!.Text, StringComparison.Ordinal);
        Assert.Contains(original, files.Notice.Text, StringComparison.Ordinal);
        Assert.Null(files.AutoSave(open.Session, out _));
        Assert.Same(damaged, _store[Origin]);

        Change(open);
        Assert.Null(files.AutoSave(open.Session, out _));
        Assert.Equal(Held(open.Session.FilePath!), _store[Origin]);
    }

    // P0.502 (V253): an open that fails after its check says so, and the kept file stays.
    [Fact]
    public async Task A_Kept_File_That_Does_Not_Open_Stays_And_Says_So()
    {
        var files = Files();
        Directory.CreateDirectory(Private);
        var path = Path.Combine(Private, "broken.3de");
        await File.WriteAllTextAsync(path, "This is\nnot a project.");
        Assert.NotNull(await files.OpenKept(path, CancellationToken.None));
        Assert.Null(files.TakeOpen());

        using var host = Begin(files, new PhoneFiles.OpenRequest(path, null, Kept: true));

        Assert.Equal(0, Bodies(host));
        Assert.NotNull(files.Notice);
        Assert.Equal(path, Assert.Single(files.Kept()).Path);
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

    // ADR-0205 item 4: a delete takes the file, its record and its results, and only inside the private folder, and never the document of
    // the session. A file with its first line only holds no work, so it goes at the start.
    [Fact]
    public void A_Delete_Takes_Only_A_Kept_File_And_An_Empty_One_Goes_At_The_Start()
    {
        var files = Files();
        using var host = Begin(files);
        Change(host);
        var results = Directory.CreateDirectory(Path.Combine(Private, "left.3de-results"));
        var inside = Path.Combine(Private, "left.3de");
        var outside = Path.Combine(_folder, "kept.3de");
        foreach (var path in new[] { inside, inside + ".json", outside })
            File.WriteAllText(path, "one\ntwo\n");

        files.Delete(outside);
        files.Delete(host.Session.FilePath!);
        files.Tidy();
        Assert.All([outside, inside, host.Session.FilePath!], path => Assert.True(File.Exists(path)));
        files.Delete(inside);
        Assert.False(File.Exists(inside) || File.Exists(inside + ".json") || Directory.Exists(results.FullName));

        // The start also deletes the copy of an open that did not come to its end.
        File.WriteAllText(inside, "{\"header\":1}\n");
        var other = Path.Combine(Private, "other.3de");
        foreach (var path in new[] { inside + ".new", other, other + ".new" })
            File.WriteAllText(path, "one\ntw");
        Files().Tidy();
        Assert.False(File.Exists(inside) || File.Exists(inside + ".new") || File.Exists(other + ".new"));
        Assert.True(File.Exists(other));
    }

    // ADR-0205 item 2: the line of a document with an origin gives "Save" and no folder; a new part gives neither.
    [Fact]
    public async Task The_Line_Gives_Save_Only_To_A_Document_With_An_Origin()
    {
        var files = Files();
        _store[Origin] = Project(4);
        var unsaved = SessionScreen.LineOf(files, null, null, Private);
        Assert.True(unsaved.Files);
        Assert.False(unsaved.Save);

        using var host = await Opened(files);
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
