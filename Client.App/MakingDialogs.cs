using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Design.Core.Export;

namespace Client.App;

// ADR-0817 item 8 (row B7.6, TASK-1647): how the last files of a part agree with the part now. Checking is a comparison that runs.
internal enum MadeState
{
    None,
    Checking,
    UpToDate,
    Stale,
}

// ADR-0817 item 8: the parts whose files this device wrote, in a small file of the device. It is a help: a file that does not read gives no part, and a
// write that fails keeps the old list.
internal sealed class MadeList(string file)
{
    // The name of the file of the list.
    public const string FileName = "made-files.json";

    // The parts that the list keeps, the newest last.
    public const int Capacity = 2000;

    public (Guid Shape, string Values, string? Hash)? Of(Guid body)
    {
        try
        {
            return Read()[body.ToString("D")] is JsonObject part && Guid.TryParse((string?)part["shape"], out var shape) && (string?)part["values"] is { } values
                ? (shape, values, (string?)part["hash"])
                : null;
        }
        catch (Exception ex) when (ex is InvalidOperationException or FormatException)
        {
            return null;
        }
    }

    public void Remember(IEnumerable<MadePiece> pieces)
    {
        var all = Read();
        foreach (var piece in pieces.Where(piece => piece.Stl is not null))
        {
            foreach (var body in piece.Bodies.Select(id => id.ToString("D")))
            {
                all.Remove(body);
                all[body] = new JsonObject { ["shape"] = piece.Shape.ToString("D"), ["values"] = piece.Values, ["hash"] = piece.Hash };
            }
        }

        while (all.Count > Capacity)
            all.RemoveAt(0);
        try
        {
            if (Path.GetDirectoryName(file) is { Length: > 0 } folder)
                Directory.CreateDirectory(folder);
            File.WriteAllText(file + ".new", all.ToJsonString());
            File.Move(file + ".new", file, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The file keeps its old list.
        }
    }

    private JsonObject Read()
    {
        try
        {
            // The count reads the names, and a name that comes two times fails here.
            return File.Exists(file) && JsonNode.Parse(File.ReadAllText(file)) is JsonObject { Count: > 0 } all ? all : [];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            return [];
        }
    }
}

// ADR-0817 item 6 (row B7.6, TASK-1647): "all the files" of the page of making. The PC puts them in a folder, and the phone in one ZIP file, because its
// picker gives one address for each dialog. The files are made in the background first, so the folder gets the files of one version of the project.
internal sealed class MakingDialogs(ISessionHost host, IFileDialogs dialogs, ProjectFiles projects, MadeList list, bool phone)
{
    public const string ZipPattern = "zip";

    private readonly Dictionary<(Guid Shape, string Values), string?> _hashes = [];
    private Task<MadeFiles>? _work;
    private Task<MadeFiles>? _compared;
    private MadeFiles? _made;

    // Starts the work. Next opens the dialog when the files are ready.
    public FileOutcome Make()
    {
        _work ??= Files();
        return new FileOutcome(WindowTexts.Say("file.making"));
    }

    // One time in each frame.
    public FileOutcome Next()
    {
        if (_work is not { IsCompleted: true } work)
            return default;
        _work = null;
        _made = work.GetAwaiter().GetResult();
        if (_made.Pieces.Count > 0)
            return Ask();
        var none = WindowTexts.Say("file.no-part");
        return new FileOutcome(none, (string.Empty, none));
    }

    // The folder or the ZIP file that the person chose.
    public FileOutcome Take(string? path, string? failure)
    {
        if (_made is not { } made)
            return default;
        if (path is not null)
            return phone ? Zip(path, made) : Folder(path, made, false);
        if (failure is null)
            return default;
        var text = WindowTexts.Say("file.dialog-failed", failure);
        return new FileOutcome(text, (string.Empty, text));
    }

    // The state of the files of each part that the person makes, for the version of the project now. The person sees Checking while the triangles are
    // compared, so a caller asks again.
    public IReadOnlyDictionary<Guid, MadeState> States()
    {
        if (_compared is { IsCompleted: true } done)
        {
            _compared = null;
            foreach (var piece in done.GetAwaiter().GetResult().Pieces)
                _hashes[(piece.Shape, piece.Values)] = piece.Hash;
        }

        var states = host.Session.Read((document, _) => MakingFiles.Keys(document)).GetAwaiter().GetResult().ToDictionary(key => key.Body, State);
        if (states.ContainsValue(MadeState.Checking))
            _compared ??= Files();
        return states;
    }

    private MadeState State(MadeKey key)
    {
        if (list.Of(key.Body) is not { } made)
            return MadeState.None;
        if (made.Shape == key.Shape && made.Values == key.Values)
            return MadeState.UpToDate;
        if (!_hashes.TryGetValue((key.Shape, key.Values), out var hash))
            return MadeState.Checking;
        return hash is not null && hash == made.Hash ? MadeState.UpToDate : MadeState.Stale;
    }

    private Task<MadeFiles> Files()
    {
        var name = host.FileName is { } file ? Path.GetFileNameWithoutExtension(file) : null;
        var language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == MakingFiles.English ? MakingFiles.English : MakingFiles.French;
        return Task.Run(async () => (await host.Session.ReadGeometry((document, backend) => MakingFiles.Begin(document, backend, name, language, default)).ConfigureAwait(false))(default));
    }

    private FileOutcome Ask()
    {
        var opened = phone
            ? dialogs.Save(WindowTexts.Say("file.zip-filter"), ZipPattern, DialogPurpose.ExportMake, _made!.Folder + ".zip")
            : dialogs.Folder(DialogPurpose.ExportMake, projects.Project() is { } project ? Path.GetDirectoryName(project) : null);
        // The line « Préparation des fichiers… » goes away when the dialog opens: a person who cancels the dialog waits for nothing.
        return opened ? new FileOutcome(string.Empty) : ProjectFiles.BusyOutcome;
    }

    // The save dialog of the phone names the file, and it asks before it replaces one.
    private FileOutcome Zip(string path, MadeFiles made)
    {
        if (StoredZip.Write([.. made.Files.Select(file => (file.Name, file.Content))]) is not { } content)
        {
            var large = WindowTexts.Say("file.zip-too-large");
            return new FileOutcome(large, (string.Empty, large));
        }

        return ProjectFiles.WriteBytes(path, content) ?? Written(made, ProjectFiles.NameOf(path));
    }

    private FileOutcome Folder(string folder, MadeFiles made, bool agreed)
    {
        string[] old = [.. made.Files.Select(file => Path.Combine(folder, file.Name)).Where(File.Exists)];
        if (!agreed && old.Length > 0)
            return projects.AskReplace(old, () => Folder(folder, made, true), Ask);
        foreach (var file in made.Files)
        {
            if (ProjectFiles.WriteBytes(Path.Combine(folder, file.Name), file.Content) is { } failed)
                return failed;
        }

        return Written(made, folder);
    }

    private FileOutcome Written(MadeFiles made, string place)
    {
        list.Remember(made.Pieces);
        var missing = made.Pieces.Count(piece => piece.Stl is null);
        var refused = made.Pieces.Count(piece => piece.Refused);
        var line = string.Join(' ', new[]
        {
            WindowTexts.Say("file.made", made.Files.Count, place),
            refused > 0 ? WindowTexts.Say("file.made-refused", refused, MakingFiles.RefusedMark) : null,
            missing > 0 ? WindowTexts.Say("file.made-missing", missing) : null,
        }.OfType<string>());
        return missing > 0 ? new FileOutcome(line, (string.Empty, line)) : new FileOutcome(line);
    }
}
