using Design.Contracts;
using Client.App.Ui;
using Client.Vulkan;
using Design.Core.Persistence;

namespace Client.App;

// ADR-0102 item 2 (phase P9g, TASK-0316): what a dialog of the system was opened for. The result of the dialog gives it back,
// so a late result of "Import STL..." never opens a project, and a late result of "Export STL..." never saves one.
internal enum DialogPurpose
{
    ImportStl = 0,
    OpenProject = 1,
    SaveProject = 2,
    ExportStl = 3,

    // ADR-0170 item 2 (phase R30d, TASK-0412): the export of a sheet in each format.
    ExportPdf = 4,
    ExportSvg = 5,
    ExportDxf = 6,

    // ADR-0268 item 1 (phase K6c, TASK-0584): the STEP export of the live bodies.
    ExportStep = 7,

    // ADR-0817 (row B7.6, TASK-1647): the files to make the parts.
    ExportMake = 8,

    // ADR-0826 (row B11.21, TASK-1659): the project with its STL files and its images.
    ExportComplete = 9,

    // Row S5.16 (TASK-1689): the wiring notice.
    ExportNotice = 10,

    // Row B7.8 (TASK-0697): the picture of a view.
    ExportPicture = 11,
}

// The dialogs of the system, apart from the window so that a test gives the results as samples.
internal interface IFileDialogs
{
    // Opens the dialog for one file with the filters in their order; false when a dialog is open already.
    bool Open(IReadOnlyList<(string Name, string Pattern)> filters, DialogPurpose purpose);

    // Opens the save dialog with the filter at the default location, or where the system chooses with null; false when a
    // dialog is open already.
    bool Save(string filterName, string pattern, DialogPurpose purpose, string? location);

    // Opens the dialog for one folder; false when a dialog is open already, and where the system has no such dialog, as on the phone.
    bool Folder(DialogPurpose purpose, string? location) => false;
}

// The dialogs of SDL in the window (ADR-0102 item 2).
internal sealed class WindowDialogs(Window window) : IFileDialogs
{
    public bool Open(IReadOnlyList<(string Name, string Pattern)> filters, DialogPurpose purpose) => window.OpenFile(filters, (int)purpose);

    public bool Save(string filterName, string pattern, DialogPurpose purpose, string? location) => window.SaveFile(filterName, pattern, (int)purpose, location);

    public bool Folder(DialogPurpose purpose, string? location) => window.OpenFolder((int)purpose, location);
}

// The result of a step of the project path: the line of the document, or null to keep it, and a refusal that the home screen
// shows as its message (finding V127, TASK-0271). ADR-0224 item 4 (phase R41, TASK-0536): Project is true when the refusal
// comes from the open of a project, so that "Choose another file" opens the dialog of a project again, not of an STL file.
internal readonly record struct FileOutcome(string? Line, (string Code, string Text)? Refusal = null, bool Project = false);

// ADR-0102 (phase P9g, TASK-0316): the project path of the window, with no terminal. A person opens a project in each folder,
// saves it in the folder that the person chooses, and exports an STL file apart from the project. The surface of an agent
// keeps the document folder of ADR-0030 item 2.
internal sealed class ProjectFiles(ISessionHost host, IDocumentFiles files, IFileDialogs dialogs, Design.Core.Assets.AssetStore? assets = null)
{
    // ADR-0224 item 2 (phase R41, TASK-0536): the name of each filter gives its extension, so the dialog of the system shows
    // the format that it accepts. Until TASK-0536 the names were "3DEngine project" and "STL file".
    public static string ProjectFilter => WindowTexts.Say("file.project-filter");
    public const string ProjectPattern = "3de";
    public static string StlFilter => WindowTexts.Say("file.stl-filter");
    public const string StlPattern = "stl";

    // ADR-0268 item 1 (phase K6c, TASK-0584): the filter of the STEP export.
    public static string StepFilter => WindowTexts.Say("file.step-filter");
    public const string StepPattern = "step";

    // ADR-0224 item 1 (phase R41, TASK-0536, Q5 A of 2026-12-05): "Open project..." shows project files only, and "Import
    // STL..." takes an STL file. From TASK-0328 (ADR-0106) to TASK-0536 the dialog of the open showed "Project or STL" first
    // and sent an STL file to the import, and the review of the owner on the PC found the open confusing.
    public static IReadOnlyList<(string Name, string Pattern)> OpenFilters => [(OpenFilter, OpenPattern)];

    // ADR-0826 item 5: a complete project is a project too, so one filter shows both.
    public static string OpenFilter => WindowTexts.Say("file.project-open-filter");
    public const string OpenPattern = "3de;zip";

    public static IReadOnlyList<(string Name, string Pattern)> ImportFilters => [(StlFilter, StlPattern)];
    public static string Busy => WindowTexts.Say("file.busy");

    internal static FileOutcome BusyOutcome => new(Busy, (string.Empty, Busy));

    // Item 5 (Q3 A): the change of project that waits for the answer, or null.
    private Func<FileOutcome>? _waiting;

    // Row B2.6: the parts that wait for their dialog, and the parts of this export that give no file.
    private List<Design.Core.Export.StlExport.PrintPart>? _parts;
    // The bytes that wait for the place that the person chooses, their message, and the way to ask for the place again.
    private (string Extension, byte[] Bytes, Func<string, string> Saved, Func<FileOutcome> Again)? _ready;
    private List<Design.Core.Export.StlExport.PrintPart> _left = [];
    private List<string> _written = [];

    // True while the question before a change of project, or before an export over other files, waits for its answer.
    public bool Asking { get; private set; }

    // The export that waits because its files exist and the person did not name them in a dialog of the system: the names, the write
    // over them, and the dialog for another name (V262).
    private (IReadOnlyList<string> Names, Func<FileOutcome> Write, Func<FileOutcome> Other)? _replace;

    // The names of the files that the question is about, or none for the question before a change of project.
    public IReadOnlyList<string> Replaces => _replace?.Names ?? [];

    // Finding V155 of the codebase review of 2026-11-09 (TASK-0324): true while the save dialog that "Save as..." of the
    // question opened is open. Only the result of that dialog runs or drops the waiting change; a save that the panel or the
    // command line opened keeps the change and the question. Until TASK-0324 each save dialog ran or dropped the change, and
    // the question stayed with no change.
    private bool _saveForChange;

    // Item 5 (Q3 A): a change of project asks first while the document has no file and holds at least one command.
    public bool MustAsk()
        => host.FileName is null && host.Session.Read((document, _) => document.Version, CancellationToken.None).GetAwaiter().GetResult() > 0;

    // A change of project: an open, a recent row, a new part or an import. It runs now, or after the answer to the question.
    public FileOutcome Change(Func<FileOutcome> change)
    {
        ArgumentNullException.ThrowIfNull(change);
        if (!MustAsk())
            return change();
        (_waiting, Asking) = (change, true);
        return default;
    }

    // Item 5: SaveAs opens the save dialog and keeps the change until the save; Discard leaves the journal in the folder of unsaved
    // documents (ADR-0030 item 6) and changes; Cancel drops the change.
    public FileOutcome Answer(ChangeAnswer answer)
    {
        Asking = false;
        if (_replace is { } replace)
        {
            _replace = null;
            var answered = answer switch { ChangeAnswer.Discard => replace.Write(), ChangeAnswer.SaveAs => replace.Other(), _ => default };
            // A change of project that waits behind this question asks its own question after it.
            Asking |= _waiting is not null && !_saveForChange;
            return answered;
        }

        var waiting = _waiting;
        switch (answer)
        {
            case ChangeAnswer.Discard:
                _waiting = null;
                return waiting?.Invoke() ?? default;
            case ChangeAnswer.SaveAs:
                var outcome = SaveAs();
                if (outcome.Line is not null)
                    _waiting = null;
                else
                    _saveForChange = true;
                return outcome;
            default:
                _waiting = null;
                return default;
        }
    }

    // Item 1: "Open project..." in each folder, and "Import STL..." as before (phase P9c).
    public FileOutcome OpenProject() => dialogs.Open(OpenFilters, DialogPurpose.OpenProject) ? default : BusyOutcome;

    public FileOutcome ImportStl() => dialogs.Open(ImportFilters, DialogPurpose.ImportStl) ? default : BusyOutcome;

    // Items 3 and 4: the save dialog starts at the file of the project, and the export dialog at its name with ".stl".
    public FileOutcome SaveAs()
        => dialogs.Save(ProjectFilter, ProjectPattern, DialogPurpose.SaveProject, Project()) ? default : BusyOutcome;

    public FileOutcome Export()
    {
        if (!dialogs.Save(StlFilter, StlPattern, DialogPurpose.ExportStl, Project() is { } project ? Path.ChangeExtension(project, ".stl") : null))
            return BusyOutcome;
        // Only a dialog that opened ends the export that waits.
        _parts = null;
        return default;
    }

    // ADR-0268 item 1: the export dialog of a STEP file starts at the name of the project with ".step".
    public FileOutcome ExportStep()
        => dialogs.Save(StepFilter, StepPattern, DialogPurpose.ExportStep, Project() is { } project ? Path.ChangeExtension(project, ".step") : null) ? default : BusyOutcome;

    // ADR-0826 item 5: the dialog of a complete project starts at the name of the project with ".zip".
    public FileOutcome ExportComplete()
        => dialogs.Save(WindowTexts.Say("file.zip-filter"), CompleteProject.Extension[1..], DialogPurpose.ExportComplete, Project() is { } project ? Path.ChangeExtension(project, CompleteProject.Extension) : null) ? default : BusyOutcome;

    // Row S5.16 (TASK-1689): the notice of now. The dialog starts beside the project.
    public FileOutcome ExportNotice(string extension, Func<string, byte[]> bytes)
    {
        var project = Project();
        var name = project is null ? WindowTexts.Say("bar.no-name") : Path.GetFileNameWithoutExtension(StlOpening.FileName(project));
        var filter = extension switch { WiringNotice.Pdf => "wiring.notice.filter.pdf", WiringNotice.Svg => "wiring.notice.filter.svg", _ => "wiring.notice.filter.csv" };
        return Ask(DialogPurpose.ExportNotice, filter, "wiring.notice.file", extension, bytes(name), file => WindowTexts.Say("wiring.notice.saved", file));
    }

    // ADR-0889: the list to buy, as a table.
    public FileOutcome ExportShopping(byte[] table)
        => Ask(DialogPurpose.ExportNotice, "wiring.notice.filter.csv", "shopping.file", ".csv", table, file => WindowTexts.Say("shopping.saved", file));

    // Row B7.8 (TASK-0697): the picture of a view. The message names the view.
    public FileOutcome ExportPicture(byte[] picture, string view)
        => Ask(DialogPurpose.ExportPicture, "making.picture.filter", "making.picture.file", ".png", picture, file => WindowTexts.Say("making.picture.saved", file, view));

    private FileOutcome Ask(DialogPurpose purpose, string filter, string name, string extension, byte[] bytes, Func<string, string> saved)
    {
        var beside = Project() is { } project
            ? Path.Combine(Path.GetDirectoryName(project) ?? string.Empty, $"{Path.GetFileNameWithoutExtension(StlOpening.FileName(project))}-{WindowTexts.Say(name)}{extension}")
            : null;
        if (!dialogs.Save(WindowTexts.Say(filter), extension[1..], purpose, beside))
            return BusyOutcome;
        // A refused dialog keeps the bytes of the one that is open.
        _ready = (extension, bytes, saved, () => Ask(purpose, filter, name, extension, bytes, saved));
        return default;
    }

    private FileOutcome WriteReady(string chosen, bool agreed)
    {
        if (_ready is not { } ready)
            return BusyOutcome;
        var path = WithExtension(chosen, ready.Extension);
        if (!agreed && path != chosen && File.Exists(path))
            return AskReplace([path], () => WriteReady(chosen, true), ready.Again);
        return WriteBytes(path, ready.Bytes) ?? new FileOutcome(ready.Saved(NameOf(path)));
    }

    // The path of the file of the project, or null for a document with no file.
    internal string? Project() => host.FileName is not null ? host.Session.FilePath : null;

    // Row P0.502 (TASK-0665): the work that the phone keeps opens in the next session. A file that does not open stays.
    public FileOutcome OpenKept(string path)
    {
        if (files.OpenKept(path, CancellationToken.None).GetAwaiter().GetResult() is not { } error)
            return default;
        Console.Error.WriteLine($"3DEngine: {path} did not open: {error.Code}: {error.Message}");
        return new FileOutcome(ReasonTexts.Line(error), (error.Code, ReasonTexts.Of(error)), Project: true);
    }

    // Item 1: the check of ADR-0030 item 5 and the next session (R14b), for a path in each folder.
    // ADR-0224 items 3 and 4 (phase R41, TASK-0536): an STL file is refused before the check, with the way to import it, and
    // a failed open says in words what happened and what to do. The message of the engine can name a command of the log, so
    // it goes to the error output only. Until TASK-0536 the line and the message of the home screen gave the message of the
    // engine, for example "The entry of version 3 (CreateBox) does not bind".
    public FileOutcome OpenPath(string path)
    {
        var name = NameOf(path);
        if (name.EndsWith(".stl", StringComparison.OrdinalIgnoreCase))
        {
            var stl = StlText(name);
            return new FileOutcome(stl, (string.Empty, stl), Project: true);
        }

        var error = files.Open(path, CancellationToken.None).GetAwaiter().GetResult();
        if (error is null)
            return new FileOutcome(WindowTexts.Say("file.opening", name));

        Console.Error.WriteLine($"3DEngine: {name} did not open: {error.Code}: {error.Message}");
        var text = error.Code == Design.Core.DiagnosticCodes.IoCompleteRefused ? ReasonTexts.Of(error) : FailureText(path, error.Message);
        return new FileOutcome(WindowTexts.Say("reason.line", error.Code, text), (error.Code, text), Project: true);
    }

    // ADR-0224 item 3: the words for an STL file that the person chose as a project.
    internal static string StlText(string name)
        => WindowTexts.Say("file.stl-not-project", name);

    // ADR-0224 item 4: what happened, in words, and what to do; the words name no command of the log and no code.
    internal static string FailureText(string path, string engineMessage)
    {
        // ADR-0205 item 1 (TASK-0508): a content address of the phone has no folder to look in.
        var name = NameOf(path);
        if (engineMessage.Contains("cannot be made", StringComparison.Ordinal))
            return WindowTexts.Say("file.not-made", name);
        if (!IsContent(path) && !File.Exists(path))
            return WindowTexts.Say("file.moved", name);
        if (engineMessage.Contains("could not be read", StringComparison.Ordinal) || engineMessage.Contains("cannot be read", StringComparison.Ordinal))
            return WindowTexts.Say("file.unreadable", name);
        if (engineMessage.Contains("cannot be held", StringComparison.Ordinal))
            return WindowTexts.Say("file.held", name);
        if (engineMessage.Contains("already in progress", StringComparison.Ordinal))
            return WindowTexts.Say("file.other-open", name);
        return WindowTexts.Say("file.not-project", name);
    }

    // Item 2: the result of a dialog that is not an import. A dialog that the person closes gives nothing; a dialog that
    // fails gives its reason (V131).
    public FileOutcome Take(string? path, string? failure, DialogPurpose purpose)
    {
        if (path is null)
        {
            if (purpose == DialogPurpose.SaveProject && _saveForChange)
                (_waiting, _saveForChange) = (null, false);
            // Row B2.6: a person who closes the dialog of a next part hears which parts have no file.
            if (purpose == DialogPurpose.ExportStl && _parts is { } open)
            {
                _parts = null;
                return Exported(_written, open, failure is null ? null : WindowTexts.Say("file.dialog-failed", failure));
            }

            return failure is null ? default : new FileOutcome(WindowTexts.Say("file.dialog-failed", failure), (string.Empty, WindowTexts.Say("file.dialog-failed", failure)));
        }

        switch (purpose)
        {
            case DialogPurpose.OpenProject:
                return OpenPath(path);
            case DialogPurpose.SaveProject:
                var (saved, done) = Save(path);
                if (!_saveForChange)
                    return saved;
                var waiting = _waiting;
                (_waiting, _saveForChange) = (null, false);
                return done && waiting is not null && waiting() is { Line: not null } next ? next : saved;
            case DialogPurpose.ExportStl:
                return Write(path, []);
            case DialogPurpose.ExportStep:
                return WriteStep(path, false);
            case DialogPurpose.ExportComplete:
                return WriteComplete(path, false);
            case DialogPurpose.ExportNotice or DialogPurpose.ExportPicture:
                return WriteReady(path, false);
            default:
                return default;
        }
    }

    // Item 3: the session moves its journal to the path (ADR-0015 item 9), and the recent projects remember it.
    // ADR-0205 item 2 (phase R34, TASK-0508): the files of the host save; the phone writes a copy to a content address.
    private (FileOutcome Outcome, bool Done) Save(string path)
    {
        path = WithExtension(path, ".3de");
        var warnings = new List<Diagnostic>();
        var error = files.SaveTo(host.Session, path, warnings);
        if (error is not null)
            return (Refused(error), false);
        files.Remember(path);
        var saved = WindowTexts.Say("file.saved-as", NameOf(path));
        return (new FileOutcome(warnings.Count == 0 ? saved : WindowTexts.Say("file.saved-warnings", saved, string.Join(" ", warnings.Select(w => ReasonTexts.Line(w.Code, w.Message))))), true);
    }

    // ADR-0205 item 2: "Save" writes the document to its origin with no dialog; with no origin it is "Save as...".
    public FileOutcome Save()
    {
        if (files.Origin is not { } origin)
            return SaveAs();
        return files.Save(host.Session) is { } error
            ? Refused(error)
            : new FileOutcome(WindowTexts.Say("file.saved", NameOf(origin)));
    }

    // Item 4, and row B2.6: one STL file for each printed part; the file of the project does not
    // change. One part takes the name of the dialog. More parts go beside it, as "name-part.stl". The phone gives one content
    // address for each dialog, so each next part has its own dialog. ADR-0205 item 6: a content address takes the bytes
    // through SDL, as the export of a sheet (ADR-0170 item 3).
    // The dialog of the system asks before it replaces the file that it names. It does not know the file with the extension that the
    // window adds, and not the files of the parts, so the window asks for these. `agreed` holds the files of that answer.
    private FileOutcome Write(string chosen, IReadOnlyCollection<string> agreed)
    {
        var path = WithExtension(chosen, ".stl");
        if (_parts is { } waiting)
        {
            _parts = null;
            return WriteBytes(path, waiting[0].Content!) is { } lost ? Exported(_written, waiting, lost.Line) : Next(path, waiting);
        }

        var parts = host.Session.ReadGeometry(Design.Core.Export.StlExport.Print).GetAwaiter().GetResult();
        _left = [.. parts.Where(part => part.Content is null)];
        _written = [];
        var good = parts.Where(part => part.Content is not null).ToList();
        if (good.Count == 0)
            return _left.Count > 0 ? Refused(_left[0].Error!) : new FileOutcome(WindowTexts.Say("file.no-part"), (string.Empty, WindowTexts.Say("file.no-part")));
        if (!IsContent(path))
        {
            string[] files = [.. (parts.Count > 1 ? good.Select(PartFile) : new[] { path }.Where(_ => path != chosen)).Where(File.Exists)];
            if (files.Except(agreed).Any())
                return AskReplace(files, () => Write(chosen, files), Export);
        }

        if (parts.Count == 1)
            return WriteBytes(path, good[0].Content!) ?? new FileOutcome(WindowTexts.Say("file.exported-triangles", good[0].Triangles, NameOf(path)));
        if (IsContent(path))
            return WriteBytes(path, good[0].Content!) is { } lost ? Exported(_written, good, lost.Line) : Next(path, good);

        for (var i = 0; i < good.Count; i++)
        {
            var file = PartFile(good[i]);
            if (WriteBytes(file, good[i].Content!) is { } failed)
                return Exported(_written, good.Skip(i), failed.Line);
            _written.Add(Path.GetFileName(file));
        }

        return Exported(_written);

        string PartFile(Design.Core.Export.StlExport.PrintPart part)
            => Path.Combine(Path.GetDirectoryName(path) ?? string.Empty, $"{Path.GetFileNameWithoutExtension(path)}-{part.File}");
    }

    internal FileOutcome AskReplace(IEnumerable<string> files, Func<FileOutcome> write, Func<FileOutcome> other)
    {
        (_replace, Asking) = (([.. files.Select(NameOf)], write, other), true);
        return default;
    }

    // The file of a drawing sheet. Write starts the export to the path; again keeps the export for the second dialog.
    public FileOutcome ExportSheet(SheetFormat format, string chosen, Action<string> write, Action again)
    {
        ArgumentNullException.ThrowIfNull(write);
        ArgumentNullException.ThrowIfNull(again);
        var (filter, pattern) = SheetExports.Filter(format);
        var path = WithExtension(chosen, "." + pattern);
        if (path != chosen && File.Exists(path))
            return AskReplace([path], Write, Other);
        return Write();

        FileOutcome Write()
        {
            write(path);
            return default;
        }

        FileOutcome Other()
        {
            if (!dialogs.Save(filter, pattern, SheetExports.Purpose(format), path))
                return BusyOutcome;
            again();
            return default;
        }
    }

    // The part at the head of the list has its file. The next part asks for its own file.
    private FileOutcome Next(string path, List<Design.Core.Export.StlExport.PrintPart> parts)
    {
        var done = parts[0].File;
        _written.Add(done);
        parts.RemoveAt(0);
        if (parts.Count == 0)
            return Exported(_written);
        if (!dialogs.Save(StlFilter, StlPattern, DialogPurpose.ExportStl, parts[0].File))
            return Exported(_written, parts, BusyOutcome.Line);
        _parts = parts;
        return new FileOutcome(WindowTexts.Say("file.exported-next", done, parts[0].File));
    }

    // The files that are there, then each part with no file: those not chosen, then those refused, with their reason.
    private FileOutcome Exported(IReadOnlyList<string> written, IEnumerable<Design.Core.Export.StlExport.PrintPart>? missing = null, string? why = null)
    {
        var left = (missing ?? []).Select(part => part.File).Concat(_left.Select(part => $"{part.File} ({ReasonTexts.Of(part.Error!)})")).ToList();
        var line = string.Join(' ', new[]
        {
            written.Count > 0 ? WindowTexts.Say("file.exported-parts", string.Join(", ", written)) : null,
            left.Count > 0 ? WindowTexts.Say("file.part-left", string.Join(", ", left)) : null,
            why,
        }.OfType<string>());
        return left.Count == 0 && why is null ? new FileOutcome(line) : new FileOutcome(line, (_left.Count > 0 ? _left[0].Error!.Code : string.Empty, line));
    }

    // ADR-0268 item 2: the live bodies as one STEP file at the path (ADR-0070); the file of the project does not change. A body that
    // the export refuses gives E-EXPORT-BODY-FAILED with its reason, and no file.
    private FileOutcome WriteStep(string chosen, bool agreed)
    {
        var path = WithExtension(chosen, ".step");
        if (!agreed && path != chosen && File.Exists(path))
            return AskReplace([path], () => WriteStep(chosen, true), ExportStep);
        var ((content, error), textured) = host.Session.ReadGeometry((document, _) => (Design.Core.Export.StepExport.Write(document), Design.Core.Export.StepExport.LeavesTexture(document))).GetAwaiter().GetResult();
        if (error is not null)
            return Refused(error);
        if (WriteBytes(path, content!) is { } failed)
            return failed;

        var bodies = host.Session.Read((document, _) => document.Bodies.Count).GetAwaiter().GetResult();
        var exported = bodies == 1 ? WindowTexts.Say("file.exported-body", NameOf(path)) : WindowTexts.Say("file.exported-bodies", bodies, NameOf(path));
        // ADR-0898 item 3: the file holds the colours and no texture, and the line says it.
        return new FileOutcome(textured ? WindowTexts.Say("file.step-no-texture", exported) : exported);
    }

    // ADR-0826: the document of now and each asset that it names, in one ZIP file. The session and its file do not change.
    private FileOutcome WriteComplete(string chosen, bool agreed)
    {
        var path = WithExtension(chosen, CompleteProject.Extension);
        if (!agreed && path != chosen && File.Exists(path))
            return AskReplace([path], () => WriteComplete(chosen, true), ExportComplete);
        if (assets is null)
            return new FileOutcome(WindowTexts.Say("file.no-store"), (string.Empty, WindowTexts.Say("file.no-store")));
        if (PhoneFiles.Content(host.Session, -1) is not { } now)
            return new FileOutcome(WindowTexts.Say("file.no-origin"), (string.Empty, WindowTexts.Say("file.no-origin")));
        var (content, error) = CompleteProject.Write(now.Bytes, assets).GetAwaiter().GetResult();
        if (error is not null)
            return Refused(error);
        return WriteBytes(path, content!.Value.Bytes) ?? new FileOutcome(WindowTexts.Say("file.complete", NameOf(path), content.Value.Assets));
    }

    // Row P0.278 (TASK-1204): a refusal with its code, in the language of the person.
    private static FileOutcome Refused(ErrorDetail error) => new(ReasonTexts.Line(error), (error.Code, ReasonTexts.Of(error)));

    // ADR-0205 item 6 (phase R34, TASK-0508): the bytes of an export go to a file, or through SDL to a content address of the
    // phone, as for the export of a sheet (ADR-0170 item 3); null when the write is complete.
    internal static FileOutcome? WriteBytes(string path, byte[] content)
    {
        string? failure = null;
        if (IsContent(path))
        {
            failure = Window.WriteFile(path, content);
        }
        else
        {
            try
            {
                File.WriteAllBytes(path, content);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                failure = ex.Message;
            }
        }

        if (failure is null)
            return null;
        var text = WindowTexts.Say("reason.export-write", failure);
        return new FileOutcome(WindowTexts.Say("reason.line", Design.Core.DiagnosticCodes.IoSaveFailed, text), (Design.Core.DiagnosticCodes.IoSaveFailed, text));
    }

    // The path with the extension, which a dialog of the system can leave out. ADR-0205 item 6: a content address keeps its
    // name, as for the export of a sheet (ADR-0170 item 3).
    internal static string WithExtension(string path, string extension)
        => IsContent(path) || path.EndsWith(extension, StringComparison.OrdinalIgnoreCase) ? path : path + extension;

    // ADR-0205: a content address of the document picker of Android.
    internal static bool IsContent(string path) => path.StartsWith("content:", StringComparison.Ordinal);

    // The name of the file of a path or of a content address, for a message.
    internal static string NameOf(string path) => IsContent(path) ? StlOpening.FileName(path) : Path.GetFileName(path);
}
