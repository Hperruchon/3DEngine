using System.IO.Compression;
using Client.App;
using Client.App.Ui;
using Client.Desktop;
using Design.Contracts;
using Design.Core.Commands;
using Design.Core.Export;
using Microsoft.Extensions.Configuration;

namespace Client.App.Tests;

// ADR-0817 items 6 and 8 (row B7.6, TASK-1647): the folder of the PC, the ZIP file of the phone, and the list of the device (case M7-18).
[Collection(DearImGui.Collection)]
public sealed class MakingDialogsTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "3de-making-" + Guid.NewGuid().ToString("N"));

    public MakingDialogsTests() => Directory.CreateDirectory(Chosen);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string Chosen => Path.Combine(_folder, "chosen");

    private MadeList List => new(Path.Combine(_folder, "device", MadeList.FileName));

    private sealed class Dialogs : IFileDialogs
    {
        public List<(DialogPurpose Purpose, string? Location, bool Folder)> Asked { get; } = [];

        public bool Open(IReadOnlyList<(string Name, string Pattern)> filters, DialogPurpose purpose) => false;

        public bool Save(string filterName, string pattern, DialogPurpose purpose, string? location) => Ask(purpose, location, false);

        public bool Folder(DialogPurpose purpose, string? location) => Ask(purpose, location, true);

        private bool Ask(DialogPurpose purpose, string? location, bool folder)
        {
            Asked.Add((purpose, location, folder));
            return true;
        }
    }

    private DesktopSession Started()
    {
        var settings = new ConfigurationBuilder().AddCommandLine(
        [
            "--port", "0",
            $"--{DesktopSurface.DocumentFolderSetting}={Path.Combine(_folder, "documents")}",
            $"--{DesktopSurface.UnsavedFolderSetting}={Path.Combine(_folder, "unsaved")}",
            $"--Design:AssetFolder={Path.Combine(_folder, "assets")}",
        ]).Build();
        var (session, code, message) = DesktopSession.Open(settings);
        Assert.True(session is not null, $"{code}: {message}");
        return session;
    }

    private (MakingDialogs Making, ProjectFiles Projects, Dialogs Dialogs) Of(DesktopSession session, bool phone)
    {
        var host = new HostedSession(session.Host);
        var dialogs = new Dialogs();
        var projects = new ProjectFiles(host, session.Document, dialogs);
        return (new MakingDialogs(host, dialogs, projects, List, phone), projects, dialogs);
    }

    // The dialog opens when the files are ready.
    private static FileOutcome Ready(MakingDialogs making, Dialogs dialogs)
    {
        var asked = dialogs.Asked.Count;
        making.Make();
        var outcome = default(FileOutcome);
        Assert.True(SpinWait.SpinUntil(() => (outcome = making.Next()) != default || dialogs.Asked.Count > asked, TimeSpan.FromSeconds(20)));
        return outcome;
    }

    private static MadeState State(MakingDialogs making)
    {
        var state = MadeState.Checking;
        Assert.True(SpinWait.SpinUntil(() => (state = Assert.Single(making.States()).Value) != MadeState.Checking, TimeSpan.FromSeconds(20)));
        return state;
    }

    [Fact]
    public async Task The_Folder_Of_The_Pc_Gets_The_Files_And_Case_M7_18_Says_If_They_Are_Up_To_Date()
    {
        using var session = Started();
        var (making, projects, dialogs) = Of(session, phone: false);
        Assert.Equal((string.Empty, WindowTexts.Say("file.no-part")), Ready(making, dialogs).Refusal);
        Assert.Empty(dialogs.Asked);

        await session.Host.Session.Apply(new CreateBoxCommand { SizeX = 10, SizeY = 20, SizeZ = 30 });
        var box = await session.Host.Session.Read((document, _) => document.Bodies.Single().Handle.Id);
        Assert.Equal(MadeState.None, State(making));

        Assert.Equal(new FileOutcome(string.Empty), Ready(making, dialogs));
        Assert.Equal((DialogPurpose.ExportMake, true), (dialogs.Asked[^1].Purpose, dialogs.Asked[^1].Folder));
        Assert.Equal(default, making.Take(null, null));
        Assert.NotNull(making.Take(null, "no dialog").Refusal);
        Assert.Empty(Directory.GetFiles(Chosen));

        var written = making.Take(Chosen, null);
        Assert.Null(written.Refusal);
        Assert.Contains(Chosen, written.Line, StringComparison.Ordinal);
        string[] files = [.. Directory.GetFiles(Chosen).Select(file => Path.GetExtension(file)).Order()];
        Assert.Equal([".step", ".stl", ".txt"], files);

        // The same files again: the question comes first, and "replace" writes them.
        var stl = Directory.GetFiles(Chosen, "*.stl").Single();
        File.WriteAllText(stl, "old");
        Assert.Equal(default, making.Take(Chosen, null));
        Assert.Equal(3, projects.Replaces.Count);
        Assert.Equal("old", File.ReadAllText(stl));
        Assert.NotNull(projects.Answer(ChangeAnswer.Discard).Line);
        Assert.NotEqual("old", File.ReadAllText(stl));

        Assert.Equal(MadeState.UpToDate, State(making));
        await session.Host.Session.Apply(new RenameBodyCommand { BodyId = box, NewName = "Pied" });
        Assert.Equal(MadeState.UpToDate, State(making));
        await session.Host.Session.Apply(new SetBoxSizeCommand { BoxId = box, SizeX = 10, SizeY = 20, SizeZ = 31 });
        Assert.Equal(MadeState.Checking, Assert.Single(making.States()).Value);
        Assert.Equal(MadeState.Stale, State(making));

        // The same size by another way: the triangles decide. A second window reads the list of the device.
        await session.Host.Session.Apply(new SetBoxSizeCommand { BoxId = box, SizeX = 10, SizeY = 20, SizeZ = 30 });
        Assert.Equal(MadeState.UpToDate, State(making));
        Assert.Equal(MadeState.UpToDate, State(Of(session, phone: false).Making));
        await session.Host.Session.Apply(new SetBoxSizeCommand { BoxId = box, SizeX = 10, SizeY = 20, SizeZ = 32 });
        Assert.Equal(MadeState.Stale, State(making));
        await session.Host.Session.Apply(new UndoCommand());
        Assert.Equal(MadeState.UpToDate, State(making));
    }

    [Fact]
    public async Task The_Phone_Gets_One_Zip_File()
    {
        using var session = Started();
        await session.Host.Session.Apply(new CreateBoxCommand { SizeX = 10, SizeY = 20, SizeZ = 30 });
        var (making, _, dialogs) = Of(session, phone: true);
        Assert.Equal(new FileOutcome(string.Empty), Ready(making, dialogs));
        var asked = Assert.Single(dialogs.Asked);
        Assert.Equal((DialogPurpose.ExportMake, false), (asked.Purpose, asked.Folder));
        Assert.EndsWith(".zip", asked.Location, StringComparison.Ordinal);

        Assert.Null(making.Take(Path.Combine(Chosen, "all.zip"), null).Refusal);
        using var zip = ZipFile.OpenRead(Path.Combine(Chosen, "all.zip"));
        Assert.Equal(3, zip.Entries.Count);
        Assert.Equal(MadeState.UpToDate, State(making));
    }

    [Fact]
    public void A_List_That_Does_Not_Read_Knows_No_File_And_Then_Works()
    {
        var file = Path.Combine(_folder, MadeList.FileName);
        var list = new MadeList(file);
        var (body, shape) = (Guid.NewGuid(), Guid.NewGuid());
        foreach (var bad in new[] { "{", "[]", "{\"a\":1,\"a\":2}", $"{{\"{body:D}\":{{\"shape\":1}}}}" })
        {
            File.WriteAllText(file, bad);
            Assert.Null(list.Of(body));
        }

        list.Remember([new MadePiece([body], "a.stl", null, null, false, shape, "|", "00"), new MadePiece([shape], null, null, null, false, shape, "|", null)]);
        Assert.Equal((shape, "|", "00"), list.Of(body));
        Assert.Null(list.Of(shape));
    }
}
