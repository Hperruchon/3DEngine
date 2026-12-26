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

    // Row B2.6: each printed part has its own STL file, beside the name that the person chose. A cancel writes nothing.
    [Fact]
    public async Task Two_Printed_Parts_Give_Two_Stl_Files()
    {
        var file = Path.Combine(Projects, "EntryHallShelf.3de");
        using var session = Started(Settings(file));
        await session.Host.Session.Apply(new CreateBoxCommand { SizeX = 1200, SizeY = 18, SizeZ = 370 });
        await session.Host.Session.Apply(new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 });
        var projects = new ProjectFiles(new HostedSession(session.Host), session.Document, new Dialogs());
        var exported = Path.Combine(_folder, "export");

        projects.Export();
        projects.Take(null, null, DialogPurpose.ExportStl);
        projects.Export();
        var outcome = projects.Take(exported, null, DialogPurpose.ExportStl);

        var files = Directory.GetFiles(_folder, "export*.stl");
        Assert.Equal(2, files.Length);
        Assert.All(files, part => Assert.Equal(84 + (12 * 50), new FileInfo(part).Length));
        Assert.StartsWith("STL files saved", outcome.Line);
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
        await session.Host.Session.Apply(new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 });
        var before = Bytes(file);
        var dialogs = new Dialogs();
        var projects = new ProjectFiles(new HostedSession(session.Host), session.Document, dialogs);

        Assert.Equal(default, projects.ExportStep());
        Assert.Equal([(ProjectFiles.StepFilter, "step", DialogPurpose.ExportStep, (string?)Path.ChangeExtension(Path.GetFullPath(file), ".step"), true)], dialogs.Asked);
        var exported = Path.Combine(_folder, "export");
        var outcome = projects.Take(exported, null, DialogPurpose.ExportStep);

        Assert.Equal("Exported 2 bodies to export.step", outcome.Line);
        var expected = await session.Host.Session.Read((document, _) => Design.Core.Export.StepExport.Write(document).Content);
        Assert.Equal(expected, File.ReadAllBytes(exported + ".step"));
        Assert.Equal(before, Bytes(file));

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

    // Step 8: a dialog that the person closes changes nothing and shows nothing; a dialog that fails gives its reason; a
    // second dialog while one is open gives "A file dialog is open already".
    [Fact]
    public void Cancel_In_Each_Dialog_Changes_Nothing_And_Shows_No_Message()
    {
        using var session = Started(Settings());
        var dialogs = new Dialogs();
        var projects = new ProjectFiles(new HostedSession(session.Host), session.Document, dialogs);

        foreach (var purpose in new[] { DialogPurpose.OpenProject, DialogPurpose.SaveProject, DialogPurpose.ExportStl, DialogPurpose.ExportStep })
            Assert.Equal(default, projects.Take(null, null, purpose));
        Assert.Null(session.Document.RequestedOpen);
        Assert.Empty(Directory.GetFiles(Projects));
        Assert.Equal("The file dialog did not open: no portal", projects.Take(null, "no portal", DialogPurpose.OpenProject).Line);

        projects.ExportPicture([7], "open");
        dialogs.Busy = true;
        Assert.Equal(ProjectFiles.Busy, projects.OpenProject().Line);
        Assert.Equal(ProjectFiles.Busy, projects.SaveAs().Line);
        // TASK-0697: the refused picture does not go into the file of the open dialog.
        Assert.Equal(ProjectFiles.Busy, projects.ExportPicture([8], "refused").Line);
        var picture = Path.Combine(Projects, "view.png");
        projects.Take(picture, null, DialogPurpose.ExportPicture);
        Assert.Equal([7], File.ReadAllBytes(picture));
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

    // Finding E197 of the codebase review of 2026-11-09 (TASK-0324): a save of the surface, POST /document/save, puts the file
    // into the recent projects, as a save from the window does (ADR-0102 item 6). ADR-0223 item 3 (phase P17b, TASK-0533): the
    // desktop refuses a save of an agent unless the run has the setting "Desktop:AgentDirect", so this test gives it.
    [Fact]
    public async Task A_Save_Of_The_Surface_Goes_Into_The_Recent_Projects()
    {
        var (surface, code, message) = DesktopSurface.Start([.. Arguments(), $"--{DesktopSurface.AgentDirectSetting}=true"]);
        Assert.True(surface is not null, $"{code}: {message}");
        using (surface.Session)
        using (surface)
        {
            await surface.Host.Session.Apply(new CreateBoxCommand { SizeX = 1, SizeY = 2, SizeZ = 3 });
            Assert.Empty(surface.Document.Recent(8));
            using var client = new HttpClient { BaseAddress = new Uri(surface.Address) };
            using var body = new StringContent("{\"name\":\"agent\"}", System.Text.Encoding.UTF8, "application/json");
            using var response = await client.PostAsync("/document/save", body);

            Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
            Assert.Equal([Path.GetFullPath(Path.Combine(_folder, "documents", "agent.3de"))], surface.Document.Recent(8));
        }
    }

    // ADR-0102 item 6 (Q2 A): the list keeps eight paths, newest first, one time each with no regard to the case on Windows
    // and macOS; a path that no longer exists leaves the list.
    [Fact]
    public void The_Recent_Projects_Keep_Eight_Paths_That_Exist()
    {
        var recent = new RecentProjects(Path.Combine(_folder, RecentProjects.FileName));
        var paths = Enumerable.Range(0, 10).Select(i => Path.Combine(Projects, $"p{i}.3de")).ToList();
        foreach (var path in paths)
        {
            File.WriteAllText(path, string.Empty);
            recent.Remember(path);
        }

        recent.Remember(paths[5]);
        Assert.Equal([paths[5], paths[9], paths[8], paths[7], paths[6], paths[4], paths[3], paths[2]], recent.Paths(8));
        File.Delete(paths[9]);
        Assert.Equal([paths[5], paths[8], paths[7]], recent.Paths(3));
        Assert.Equal(7, File.ReadAllLines(recent.File).Length);
        Assert.Equal(Path.Combine(_folder, RecentProjects.FileName), RecentProjects.Beside(Path.Combine(_folder, "unsaved")));
    }

    // ADR-0102 item 1 and row B2.10: a host with no files has no project, so « Ouvrir un fichier » opens the dialog of an import.
    [Fact]
    public void A_Host_With_No_Files_Shows_No_Project_On_The_Home_Screen()
    {
        using var ui = new AppWindow(Document.Millimetre);
        ui.Pieces.StartSheet.Show([], projects: false);
        for (var frame = 0; frame < 2; frame++)
        {
            ui.Route([]);
            ui.Frame(1f / 60f, new Vector2(390, 844), Vector2.One, []);
        }

        BarHand.Press(ui, StartSheet.OpenItem, samples =>
        {
            ui.Route(samples);
            ui.Frame(1f / 60f, new Vector2(390, 844), Vector2.One, []);
        });
        Assert.Equal([new ImportStlAction()], ui.TakeActions());
    }

    // ADR-0102 items 1 and 5: the command line holds the four controls of a file while the host has files, and the question
    // gives its answer as an action.
    [Fact]
    public void The_Command_Line_And_The_Question_Give_Their_Actions()
    {
        using var ui = new AppWindow(Document.Millimetre);
        ui.Pieces.FileMessages.Ask(true);
        for (var frame = 0; frame < 2; frame++)
        {
            ui.Route([]);
            ui.Frame(1f / 60f, new Vector2(1440, 900), Vector2.One, [], null, new DocumentLine(null, null));
        }

        var names = ui.Commands.Of([], null).Select(command => command.Name).ToList();
        Assert.Contains(WindowCommands.OpenProjectLabel, names);
        Assert.Contains(WindowCommands.SaveAsLabel, names);
        Assert.Contains(WindowCommands.ExportStlLabel, names);
        Assert.Contains(WindowCommands.ExportStepLabel, names);
        Assert.Contains(WindowCommands.ExportCompleteLabel, names);
        Assert.Contains(WindowCommands.ImportStlLabel, names);

        var discard = ui.ItemRectangle(FileMessages.AnswerItem(ChangeAnswer.Discard)) ?? throw new InvalidOperationException("No question.");
        var (x, y) = ((discard.X + discard.Z) / 2, (discard.Y + discard.W) / 2);
        foreach (var phase in new[] { Core.Input.PointerPhase.Down, Core.Input.PointerPhase.Up })
        {
            ui.Route([new Core.Input.PointerSample(Core.Input.DeviceKind.Touch, 1, 3, x, y, 1, Core.Input.PointerButtons.None, Core.Input.KeyModifiers.None, phase, 0)]);
            ui.Frame(1f / 60f, new Vector2(1440, 900), Vector2.One, [], null, new DocumentLine(null, null));
        }

        ui.Route([]);
        ui.Frame(1f / 60f, new Vector2(1440, 900), Vector2.One, [], null, new DocumentLine(null, null));
        Assert.Equal([new AnswerAction(ChangeAnswer.Discard)], ui.TakeActions());
        Assert.False(ui.Pieces.FileMessages.Asking);
    }

    // ADR-0224 items 1 and 2 (phase R41, TASK-0536): "Open project..." shows project files only, and "Import STL..." STL files
    // only; the name of each filter gives its extension. From TASK-0328 (ADR-0106) to TASK-0536 the open showed "Project or
    // STL" first.
    [Fact]
    public void Open_Project_Shows_Project_Files_Only()
    {
        using var session = Started(Settings());
        var dialogs = new Dialogs();
        var projects = new ProjectFiles(new HostedSession(session.Host), session.Document, dialogs);

        Assert.Equal(default, projects.Change(projects.OpenProject));
        Assert.Equal(default, projects.Change(projects.ImportStl));

        Assert.Equal([("3DEngine project (.3de, .zip)", "3de;zip")], dialogs.Filters[0]);
        Assert.Equal([("STL file (.stl)", "stl")], dialogs.Filters[1]);
        Assert.Equal([DialogPurpose.OpenProject, DialogPurpose.ImportStl], dialogs.Asked.Select(asked => asked.Purpose));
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

    // ADR-0224 item 3 (phase R41, TASK-0536): an STL file that the person chooses as a project, with each case of the letters,
    // is refused before the check, with the way to import it; no project opens and no import waits. From TASK-0328 (ADR-0106)
    // to TASK-0536 it went to the import.
    [Fact]
    public async Task An_Stl_File_From_The_Open_Dialog_Is_Refused_With_The_Way_To_Import_It()
    {
        byte[] stl;
        using (var probe = new ManifoldGeometryBackend())
            stl = await CrossPlatformProbe.BracketStl(probe);
        var file = Path.Combine(_folder, "Downloads", "BRACKET.STL");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        await File.WriteAllBytesAsync(file, stl);

        using var session = Started(Settings());
        var projects = new ProjectFiles(new HostedSession(session.Host), session.Document, new Dialogs());
        var outcome = projects.Take(file, null, DialogPurpose.OpenProject);

        Assert.Equal((string.Empty, "BRACKET.STL is an STL file, not a project. To make a new part from it, use \"Import STL...\"."), outcome.Refusal);
        Assert.True(outcome.Project);
        Assert.Null(session.Document.RequestedOpen);
        Assert.Null(session.Document.TakeImport());
    }

    // ADR-0224 item 4 (phase R41, TASK-0536): a project whose log does not bind gives a message in words that names no command,
    // although the message of the engine names CreateBox; the message says what to do, and the document stays.
    [Fact]
    public async Task A_Failed_Open_Says_What_To_Do_And_Names_No_Command()
    {
        var file = Path.Combine(Projects, "EntryHallShelf.3de");
        using (var first = Started(Settings(file)))
            await first.Host.Session.Apply(new CreateBoxCommand { SizeX = 1200, SizeY = 18, SizeZ = 370 });
        var text = await File.ReadAllTextAsync(file);
        Assert.Contains("1200", text, StringComparison.Ordinal);
        await File.WriteAllTextAsync(file, text.Replace("1200", "\"wide\"", StringComparison.Ordinal));

        using var session = Started(Settings());
        var engine = await session.Document.Open(file, CancellationToken.None);
        Assert.Contains(nameof(CreateBoxCommand)[..^"Command".Length], engine?.Message ?? string.Empty, StringComparison.Ordinal);

        var projects = new ProjectFiles(new HostedSession(session.Host), session.Document, new Dialogs());
        var outcome = projects.Take(file, null, DialogPurpose.OpenProject);

        Assert.Equal((DiagnosticCodes.IoLoadFailed, "EntryHallShelf.3de is not a project that this version of 3DEngine can open, or the file is damaged. Choose a project file (.3de)."), outcome.Refusal);
        Assert.Equal($"{DiagnosticCodes.IoLoadFailed}: {outcome.Refusal!.Value.Text}", outcome.Line);
        Assert.DoesNotContain("CreateBox", outcome.Line, StringComparison.Ordinal);
        Assert.True(outcome.Project);
        Assert.Null(session.Document.RequestedOpen);
    }

    // ADR-0224 item 4: a recent project that was moved, and a project that another window holds, each give their own words. On
    // Linux and macOS the lock of a journal is advisory, so only Windows refuses the hold (ADR-0015 item 13, DocumentFileTests).
    [Fact]
    public async Task A_Moved_Project_And_A_Held_Project_Each_Say_What_To_Do()
    {
        var file = Path.Combine(Projects, "EntryHallShelf.3de");
        using (var first = Started(Settings(file)))
            await first.Host.Session.Apply(new CreateBoxCommand { SizeX = 1200, SizeY = 18, SizeZ = 370 });

        using (var holder = Started(Settings(file)))
        {
            using var other = Started(Settings());
            var projects = new ProjectFiles(new HostedSession(other.Host), other.Document, new Dialogs());
            var held = projects.OpenPath(file);
            if (OperatingSystem.IsWindows())
                Assert.Equal("EntryHallShelf.3de is open in another place, or it is read-only. Close it there or change its rights, then try again.",
                    held.Refusal?.Text);
        }

        var moved = Path.Combine(_folder, "Moved.3de");
        File.Move(file, moved);
        using var session = Started(Settings());
        var again = new ProjectFiles(new HostedSession(session.Host), session.Document, new Dialogs());
        Assert.Equal("EntryHallShelf.3de is not in its folder any more: it was moved, renamed or deleted. Choose the project in its new folder.",
            again.OpenPath(file).Refusal?.Text);
    }
}
