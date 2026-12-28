using System.Numerics;
using Design.Contracts;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Determinism;
using Design.Geometry.Manifold;
using Microsoft.Extensions.Configuration;
using Client.App;
using Client.Desktop;
using Client.App.Ui;

namespace Client.App.Tests;

// ADR-0102 (phase P9g, TASK-0316): the project path of the window, with no terminal, with no GPU. The dialogs of the system
// are samples: a test records each dialog that the path asks for and gives its result as the person would. ADR-0102 names
// this file in its enforced-by field. The open of a file ends the home screen of the process (a static field of
// DesktopDocument), so these tests run in the collection of the other tests of that state.
[Collection(DearImGui.Collection)]
public sealed class ProjectPathTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "3de-project-path-" + Guid.NewGuid().ToString("N"));

    public ProjectPathTests() => Directory.CreateDirectory(Projects);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    // A folder that is not the document folder, as the folder of the shelf of the owner.
    private string Projects => Path.Combine(_folder, "EntryHallShelf");

    private IConfiguration Settings(string? file = null) => new ConfigurationBuilder().AddCommandLine(Arguments(file)).Build();

    // The arguments of the settings, which the surface of the desktop takes too (E197, TASK-0324).
    private string[] Arguments(string? file = null) =>
    [
        "--port", "0",
        .. file is null ? Array.Empty<string>() : ["--file", file],
        $"--{DesktopSurface.DocumentFolderSetting}={Path.Combine(_folder, "documents")}",
        $"--{DesktopSurface.UnsavedFolderSetting}={Path.Combine(_folder, "unsaved")}",
        $"--Design:AssetFolder={Path.Combine(_folder, "assets")}",
    ];

    // The dialogs that the path asks for, and an open dialog that refuses a second one.
    private sealed class Dialogs : IFileDialogs
    {
        public List<(string Filter, string Pattern, DialogPurpose Purpose, string? Location, bool Save)> Asked { get; } = [];

        // ADR-0106 (TASK-0328): each list of filters of an open dialog, in its order; Asked holds the first filter.
        public List<IReadOnlyList<(string Name, string Pattern)>> Filters { get; } = [];

        public bool Busy { get; set; }

        public bool Open(IReadOnlyList<(string Name, string Pattern)> filters, DialogPurpose purpose)
        {
            if (Busy)
                return false;
            Asked.Add((filters[0].Name, filters[0].Pattern, purpose, null, false));
            Filters.Add(filters);
            return true;
        }

        public bool Save(string filterName, string pattern, DialogPurpose purpose, string? location)
        {
            if (Busy)
                return false;
            Asked.Add((filterName, pattern, purpose, location, true));
            return true;
        }
    }

    private static DesktopSession Started(IConfiguration settings)
    {
        var (session, code, message) = DesktopSession.Open(settings);
        Assert.True(session is not null, $"{code}: {message}");
        return session;
    }

    // The bytes of a file that the session holds: the journal shares the read only with a writer allowed.
    private static byte[] Bytes(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return copy.ToArray();
    }

    private static async Task<int> Bodies(DesktopSession session) => await session.Host.Session.Read((document, _) => document.Bodies.Count);

    // Steps 1 and 2: a new part has no file and no folder in the top bar; "Save as..." asks for the save dialog of a project
    // with no default location, and the chosen path, with no extension, gives the file <name>.3de there, its name, a recent
    // project and the line "Saved as". A save onto a file that exists is refused, and that file stays.
    [Fact]
    public async Task Save_As_Puts_A_New_Part_In_The_Folder_That_The_Person_Chooses()
    {
        using var session = Started(Settings());
        var host = new HostedSession(session.Host);
        Assert.Null(host.FileName);
        using (var ui = new AppWindow(Document.Millimetre))
        await session.Host.Session.Apply(new CreateBoxCommand { SizeX = 1200, SizeY = 18, SizeZ = 370 });
        var dialogs = new Dialogs();
        var projects = new ProjectFiles(host, session.Document, dialogs);

        Assert.Equal(default, projects.SaveAs());
        Assert.Equal([(ProjectFiles.ProjectFilter, "3de", DialogPurpose.SaveProject, (string?)null, true)], dialogs.Asked);
        var outcome = projects.Take(Path.Combine(Projects, "EntryHallShelf"), null, DialogPurpose.SaveProject);

        var file = Path.Combine(Projects, "EntryHallShelf.3de");
        Assert.Equal("Saved as EntryHallShelf.3de", outcome.Line);
        Assert.True(File.Exists(file));
        Assert.Equal("EntryHallShelf.3de", host.FileName);
        Assert.Equal([Path.GetFullPath(file)], session.Document.Recent(8));
        var line = SessionScreen.LineOf(session.Document, host.FileName, null, Path.GetDirectoryName(session.Host.Session.FilePath));
        Assert.Equal(Path.GetFullPath(Projects), line.Folder);

        // ADR-0102 item 3: the session does not replace a file that exists.
        var other = Path.Combine(Projects, "Other.3de");
        File.WriteAllText(other, "kept");
        Assert.Equal(DiagnosticCodes.IoSaveFailed, projects.Take(other, null, DialogPurpose.SaveProject).Refusal?.Code);
        Assert.Equal("kept", File.ReadAllText(other));
        Assert.Equal("EntryHallShelf.3de", host.FileName);
    }

    // Steps 3 to 6: after a start again with no file, the home screen holds the project; "Open project..." asks for the
    // dialog of a project, and its result opens the project for the next session; a change in that session is in the file
    // after a start again, with no save.
    [Fact]
    public async Task A_Start_Again_Shows_The_Project_And_A_Change_Stays_With_No_Save()
    {
        var file = Path.Combine(Projects, "EntryHallShelf.3de");
        using (var first = Started(Settings(file)))
            await first.Host.Session.Apply(new CreateBoxCommand { SizeX = 1200, SizeY = 18, SizeZ = 370 });

        using (var again = Started(Settings()))
        {
            Assert.Equal([Path.GetFullPath(file)], again.Document.Recent(8));
            var dialogs = new Dialogs();
            var projects = new ProjectFiles(new HostedSession(again.Host), again.Document, dialogs);
            Assert.Equal(default, projects.Change(projects.OpenProject));
            Assert.Equal([(ProjectFiles.OpenFilter, "3de;zip", DialogPurpose.OpenProject, (string?)null, false)], dialogs.Asked);

            Assert.Equal("Opening EntryHallShelf.3de", projects.Take(file, null, DialogPurpose.OpenProject).Line);
            Assert.Equal(file, again.Document.RequestedOpen);
        }

        using (var opened = Started(Settings(file)))
        {
            Assert.Equal(1, await Bodies(opened));
            await opened.Host.Session.Apply(new CreateBoxCommand { SizeX = 400, SizeY = 18, SizeZ = 370 });
        }

        using var last = Started(Settings(file));
        Assert.Equal(2, await Bodies(last));
    }

    // Step 7: "Export STL..." asks for the save dialog of an STL file at the name of the project; the export writes <name>.stl
    // in the chosen folder, says "Exported", and the file of the project keeps its bytes.
    [Fact]
    public async Task Export_Writes_An_Stl_File_And_The_Project_Keeps_Its_Bytes()
    {
        var file = Path.Combine(Projects, "EntryHallShelf.3de");
        using var session = Started(Settings(file));
        await session.Host.Session.Apply(new CreateBoxCommand { SizeX = 1200, SizeY = 18, SizeZ = 370 });
        var before = Bytes(file);
        var dialogs = new Dialogs();
        var projects = new ProjectFiles(new HostedSession(session.Host), session.Document, dialogs);

        Assert.Equal(default, projects.Export());
        Assert.Equal([(ProjectFiles.StlFilter, "stl", DialogPurpose.ExportStl, (string?)Path.ChangeExtension(Path.GetFullPath(file), ".stl"), true)], dialogs.Asked);
        var exported = Path.Combine(_folder, "export");
        var outcome = projects.Take(exported, null, DialogPurpose.ExportStl);

        Assert.Equal("Exported 12 triangles to export.stl", outcome.Line);
        Assert.True(File.Exists(exported + ".stl"));
        Assert.Equal(before, Bytes(file));
    }

    // V262: the dialog of the system does not know the files of the parts, nor a name with no extension, so the window asks before it
    // writes over them. No answer writes nothing, and each answer has its result.
    [Theory]
    [InlineData(2, false)]
    [InlineData(1, false)]
    [InlineData(1, true)]
    public async Task An_Export_Asks_Before_It_Replaces_A_File_That_The_Person_Did_Not_Name(int parts, bool step)
    {
        var purpose = step ? DialogPurpose.ExportStep : DialogPurpose.ExportStl;
        using var session = Started(Settings(Path.Combine(Projects, "EntryHallShelf.3de")));
        for (var i = 0; i < parts; i++)
            await session.Host.Session.Apply(new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 + i });
        var dialogs = new Dialogs();
        var projects = new ProjectFiles(new HostedSession(session.Host), session.Document, dialogs);
        var exported = Path.Combine(_folder, "export");
        Assert.NotNull(projects.Take(exported, null, purpose).Line);
        var file = Directory.GetFiles(_folder, "export*").Order().First();
        Assert.False(projects.Asking);
        File.WriteAllText(file, "work");

        foreach (var answer in new[] { ChangeAnswer.Cancel, ChangeAnswer.SaveAs })
        {
            Assert.Equal(default, projects.Take(exported, null, purpose));
            Assert.True(projects.Asking);
            Assert.Contains(Path.GetFileName(file), projects.Replaces);
            var before = dialogs.Asked.Count;
            Assert.Equal(default, projects.Answer(answer));
            Assert.Equal((false, 0), (projects.Asking, projects.Replaces.Count));
            Assert.Equal(answer == ChangeAnswer.SaveAs ? 1 : 0, dialogs.Asked.Count - before);
            Assert.Equal("work", File.ReadAllText(file));
        }

        projects.Take(exported, null, purpose);
        Assert.Null(projects.Answer(ChangeAnswer.Discard).Refusal);
        Assert.NotEqual("work", File.ReadAllText(file));
    }

    // V262 for a drawing: "plan" typed beside a file "plan.pdf". A change of project that waits asks its own question after this one.
    [Fact]
    public async Task The_File_Of_A_Drawing_Asks_Too_And_A_Waiting_Change_Asks_After_It()
    {
        using var session = Started(Settings());
        await session.Host.Session.Apply(new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 });
        var dialogs = new Dialogs();
        var projects = new ProjectFiles(new HostedSession(session.Host), session.Document, dialogs);
        var (chosen, file, written, again) = (Path.Combine(_folder, "plan"), Path.Combine(_folder, "plan.pdf"), new List<string>(), 0);
        void Export(string path) => projects.ExportSheet(SheetFormat.Pdf, path, written.Add, () => again++);

        Export(chosen);
        Assert.Equal([file], written);
        File.WriteAllText(file, "work");
        Export(file);
        Assert.Equal((2, false), (written.Count, projects.Asking));

        Export(chosen);
        Assert.Equal((2, true), (written.Count, projects.Asking));
        Assert.Equal(["plan.pdf"], projects.Replaces);
        projects.Answer(ChangeAnswer.Cancel);
        Export(chosen);
        projects.Answer(ChangeAnswer.SaveAs);
        Assert.Equal((2, 1, 1), (written.Count, again, dialogs.Asked.Count));

        projects.Change(() => new FileOutcome("changed"));
        Export(chosen);
        projects.Answer(ChangeAnswer.Discard);
        Assert.Equal((3, true, 0), (written.Count, projects.Asking, projects.Replaces.Count));
        Assert.Equal("changed", projects.Answer(ChangeAnswer.Discard).Line);
        Assert.False(projects.Asking);
    }

    // Row B2.6: a phone gives a content address. A write of the first part that fails names each part with no file.
    [Fact]
    public async Task A_First_Part_That_Is_Not_Written_Is_Named()
    {
        using var session = Started(Settings(Path.Combine(Projects, "EntryHallShelf.3de")));
        await session.Host.Session.Apply(new CreateBoxCommand { SizeX = 1200, SizeY = 18, SizeZ = 370 });
        await session.Host.Session.Apply(new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 });
        var projects = new ProjectFiles(new HostedSession(session.Host), session.Document, new Dialogs());
        var parts = await session.Host.Session.ReadGeometry(Design.Core.Export.StlExport.Print);

        projects.Export();
        var outcome = projects.Take("content://downloads/document/1", null, DialogPurpose.ExportStl);

        Assert.All(parts, part => Assert.Contains(part.File, outcome.Line));
    }

    // ADR-0268 (phase K6c, TASK-0584): "Export STEP..." asks for the save dialog of a STEP file at the name of the project; the
    // export writes <name>.step with the bytes of StepExport, says how many bodies it wrote, and the file of the project keeps its
    // bytes. A body that the export refuses gives E-EXPORT-BODY-FAILED and writes no file.
    [Fact]
    public async Task Export_Step_Writes_The_Step_File_Of_The_Engine_And_A_Refusal_Writes_Nothing()
    {
        var file = Path.Combine(Projects, "EntryHallShelf.3de");
        using var session = Started(Settings(file));
        await session.Host.Session.Apply(new CreateBoxCommand { SizeX = 1200, SizeY = 18, SizeZ = 370 });
        var small = (await session.Host.Session.Apply(new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 })).Outputs.TryGet<Guid>("bodyId", out var id) ? id : Guid.Empty;
        var before = Bytes(file);
        var dialogs = new Dialogs();
        var projects = new ProjectFiles(new HostedSession(session.Host), session.Document, dialogs);

        Assert.Equal(default, projects.ExportStep());
        Assert.Equal([(ProjectFiles.StepFilter, "step", DialogPurpose.ExportStep, (string?)Path.ChangeExtension(Path.GetFullPath(file), ".step"), true)], dialogs.Asked);
        var exported = Path.Combine(_folder, "export");
        var outcome = projects.Take(exported, null, DialogPurpose.ExportStep);

        Assert.Equal("Exported 2 parts to export.step", outcome.Line);
        var expected = await session.Host.Session.Read((document, _) => Design.Core.Export.StepExport.Write(document).Content);
        Assert.Equal(expected, File.ReadAllBytes(exported + ".step"));
        Assert.Equal(before, Bytes(file));

        // ADR-0898 item 3: a texture does not go into the file, and the line says it.
        Assert.Equal(CommandStatus.Applied, (await session.Host.Session.Apply(new SetBodyLookCommand { BodyId = small, Texture = "dots" })).Status);
        Assert.Equal("Exported 2 parts to dots.step. The textures are not in the STEP file.", projects.Take(Path.Combine(_folder, "dots"), null, DialogPurpose.ExportStep).Line);

        // An instance whose source is gone has a fault, so the export refuses it and writes no file.
        var source = (await session.Host.Session.Apply(new CreateBoxCommand { SizeX = 5, SizeY = 5, SizeZ = 5 })).Outputs.TryGet<Guid>("bodyId", out var made) ? made : Guid.Empty;
        Assert.Equal(CommandStatus.Applied, (await session.Host.Session.Apply(new AddInstanceCommand { SourceId = source, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 50, Dy = 0, Dz = 0 })).Status);
        Assert.Equal(CommandStatus.Applied, (await session.Host.Session.Apply(new RemoveBodyCommand { BodyId = source })).Status);
        var failed = Path.Combine(_folder, "failed");
        var refusal = projects.Take(failed, null, DialogPurpose.ExportStep);
        Assert.Equal(Design.Core.DiagnosticCodes.ExportBodyFailed, refusal.Refusal?.Code);
        Assert.StartsWith("E-EXPORT-BODY-FAILED: ", refusal.Line, StringComparison.Ordinal);
        Assert.False(File.Exists(failed + ".step"));
    }

    // Steps 9 and 10: a text file and an STL file with the extension .3de each give the code of an open that fails, and the
    // current document stays; "Import STL..." asks for the filter stl only, so it offers no project.
    [Fact]
    public void A_File_That_Is_Not_A_Project_Gives_Its_Code_And_The_Document_Stays()
    {
        using var session = Started(Settings());
        var dialogs = new Dialogs();
        var projects = new ProjectFiles(new HostedSession(session.Host), session.Document, dialogs);
        var text = Path.Combine(Projects, "notes.3de");
        File.WriteAllText(text, "a shopping list");
        var stl = Path.Combine(Projects, "bracket.3de");
        File.WriteAllBytes(stl, new byte[84]);

        foreach (var path in new[] { text, stl })
        {
            var outcome = projects.Take(path, null, DialogPurpose.OpenProject);
            Assert.True(outcome.Refusal is { } refusal && refusal.Code is DiagnosticCodes.IoLoadFailed or DiagnosticCodes.IoBackendMismatch, $"{path}: {outcome.Line}");
            Assert.Null(session.Document.RequestedOpen);
        }

        projects.Change(projects.ImportStl);
        Assert.Equal([(ProjectFiles.StlFilter, "stl", DialogPurpose.ImportStl, (string?)null, false)], dialogs.Asked);
    }

    // Step 11 (Q3 A): while the document has no file and holds a command, a change of project asks first. "Cancel" drops the
    // change; "Discard" makes it; "Save as..." asks for the save dialog, and the change follows the save. With no command, or
    // with a file, no question comes.
    [Fact]
    public async Task A_Change_Of_Project_Asks_While_The_Document_Has_No_File()
    {
        using var session = Started(Settings());
        var dialogs = new Dialogs();
        var projects = new ProjectFiles(new HostedSession(session.Host), session.Document, dialogs);
        var changes = 0;
        FileOutcome Change()
        {
            changes++;
            return new FileOutcome("changed");
        }

        Assert.Equal("changed", projects.Change(Change).Line);
        await session.Host.Session.Apply(new CreateBoxCommand { SizeX = 1, SizeY = 2, SizeZ = 3 });

        Assert.Equal(default, projects.Change(Change));
        Assert.True(projects.Asking);
        Assert.Equal(default, projects.Answer(ChangeAnswer.Cancel));
        Assert.False(projects.Asking);
        Assert.Equal(1, changes);

        projects.Change(Change);
        Assert.Equal("changed", projects.Answer(ChangeAnswer.Discard).Line);
        Assert.Equal(2, changes);

        projects.Change(Change);
        Assert.Equal(default, projects.Answer(ChangeAnswer.SaveAs));
        Assert.Equal(DialogPurpose.SaveProject, dialogs.Asked[^1].Purpose);
        Assert.Equal(2, changes);
        Assert.Equal("changed", projects.Take(Path.Combine(Projects, "plate.3de"), null, DialogPurpose.SaveProject).Line);
        Assert.Equal(3, changes);

        Assert.Equal("changed", projects.Change(Change).Line);
        Assert.False(projects.Asking);
    }

    // Step 11: a save dialog that the person closes after "Save as..." drops the change.
    [Fact]
    public async Task A_Closed_Save_Dialog_After_The_Question_Drops_The_Change()
    {
        using var session = Started(Settings());
        await session.Host.Session.Apply(new CreateBoxCommand { SizeX = 1, SizeY = 2, SizeZ = 3 });
        var projects = new ProjectFiles(new HostedSession(session.Host), session.Document, new Dialogs());
        var changes = 0;

        projects.Change(() => new FileOutcome($"changed {++changes}"));
        projects.Answer(ChangeAnswer.SaveAs);
        projects.Take(null, null, DialogPurpose.SaveProject);
        projects.Take(Path.Combine(Projects, "late.3de"), null, DialogPurpose.SaveProject);

        Assert.Equal(0, changes);
    }

    // Finding V155 of the codebase review of 2026-11-09 (TASK-0324): a save dialog that the panel or the command line opened
    // while the question is open keeps the waiting change and the question. A closed dialog drops nothing, so "Discard" then
    // makes the change; a save saves only, and "Discard" then makes the change.
    [Fact]
    public async Task A_Save_From_The_Panel_Keeps_The_Waiting_Change_And_The_Question()
    {
        using var session = Started(Settings());
        await session.Host.Session.Apply(new CreateBoxCommand { SizeX = 1, SizeY = 2, SizeZ = 3 });
        var projects = new ProjectFiles(new HostedSession(session.Host), session.Document, new Dialogs());
        var changes = 0;
        FileOutcome Change() => new($"changed {++changes}");

        projects.Change(Change);
        Assert.Equal(default, projects.SaveAs());
        Assert.Equal(default, projects.Take(null, null, DialogPurpose.SaveProject));
        Assert.True(projects.Asking);
        Assert.Equal("changed 1", projects.Answer(ChangeAnswer.Discard).Line);

        projects.Change(Change);
        Assert.True(projects.Asking);
        Assert.Equal(default, projects.SaveAs());
        Assert.Equal("Saved as panel.3de", projects.Take(Path.Combine(Projects, "panel.3de"), null, DialogPurpose.SaveProject).Line);
        Assert.Equal(1, changes);
        Assert.True(projects.Asking);
        Assert.Equal("changed 2", projects.Answer(ChangeAnswer.Discard).Line);
    }

    // ADR-0102 item 1: a project file from the dialog of the open is a request to open that project.
    [Fact]
    public async Task A_Project_File_From_The_Open_Dialog_Opens_The_Project()
    {
        var file = Path.Combine(Projects, "EntryHallShelf.3de");
        using (var first = Started(Settings(file)))
            await first.Host.Session.Apply(new CreateBoxCommand { SizeX = 1200, SizeY = 18, SizeZ = 370 });

        using var again = Started(Settings());
        var projects = new ProjectFiles(new HostedSession(again.Host), again.Document, new Dialogs());

        Assert.Equal("Opening EntryHallShelf.3de", projects.Take(file, null, DialogPurpose.OpenProject).Line);
        Assert.Equal(file, again.Document.RequestedOpen);
        Assert.Null(again.Document.TakeImport());
    }
}
