using System.Text.RegularExpressions;

namespace Design.Core.Persistence;

// ADR-0605 items 4 to 6 (row B2.2, TASK-1206): the one store of the results of the calculations of a session. Each kept result is one
// JSON file in the folder "<file of the project>-results". No result goes in the Document, in the log or in the file of the project.
//
// A write goes to a scratch file, then to the disk, and only then takes the name. So a cut in the middle of a write leaves the old
// file. A result that no file can hold stays in the memory of the session.
public sealed partial class ResultStore
{
    // No file is larger, because the memory of a phone is small. A larger result stays in the session.
    internal const int MaximumBytes = 64 * 1024 * 1024;

    private const string Extension = ".json";
    private const string Scratch = ".tmp";

    private readonly Lock _lock = new();
    private readonly Dictionary<string, CalculationResult> _session = new(StringComparer.Ordinal);
    private readonly Func<string, Stream> _create;
    private readonly int _most;
    private string? _folder;
    private bool _closed;

    // create opens the scratch file of a write, and most is the limit of one file. A test gives a stream that fails, or a small limit.
    internal ResultStore(Func<string, Stream>? create = null, int most = MaximumBytes)
        => (_create, _most) = (create ?? (path => new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None)), most);

    // The name of a run of a motion that a person keeps. No calculation writes it (row S7.15).
    public static string TrialName(Guid motion, int number) => $"trial-{motion:N}-{number}";

    // The folder of the results of a project file.
    internal static string FolderOf(string projectPath) => Path.GetFullPath(projectPath) + "-results";

    // The results go to another folder, with those that the store has already. keep leaves them in the old folder too, for a save of a
    // copy. A file that cannot go there stays where it is, and its result stays in the session. A file that is no result stays too. The same folder
    // again only tries the results of the session again.
    public void MoveTo(string folder, bool keep = false)
    {
        ArgumentException.ThrowIfNullOrEmpty(folder);
        lock (_lock)
        {
            var old = _folder;
            _folder = Path.GetFullPath(folder);
            // A program that was cut in a write left its scratch file. One session at a time has the project, so no write uses it.
            foreach (var cut in Files(_folder, Scratch))
                Delete(cut);
            foreach (var file in old is null || old == _folder ? [] : Files(old, Extension))
            {
                var name = Path.GetFileNameWithoutExtension(file);
                // The session has a newer result of this name, and the loop below writes it.
                if (_session.ContainsKey(name) || !Name().IsMatch(name) || ReadFile(file) is not { } result)
                    continue;
                if (WriteFile(name, result) is not null)
                    _session[name] = result;
                else if (!keep)
                    Delete(file);
            }

            foreach (var (name, result) in _session.ToList())
            {
                if (WriteFile(name, result) is not null)
                    continue;
                _session.Remove(name);
                if (old is not null && old != _folder && !keep)
                    Delete(Path.Combine(old, name + Extension));
            }

            if (old is not null && old != _folder && !keep)
                DeleteEmpty(old);
        }
    }

    // Keeps the result under a name and replaces the last one. It gives null when a file holds it, or the reason why only the session
    // holds it.
    public string? Write(string name, CalculationResult result)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(result);
        if (!Name().IsMatch(name))
            throw new ArgumentException($"'{name}' is not a name of a result: 1 to 100 characters from a to z, 0 to 9 and '-'.", nameof(name));

        lock (_lock)
        {
            var failure = WriteFile(name, result);
            if (failure is null)
                _session.Remove(name);
            else
                _session[name] = result;
            return failure;
        }
    }

    // The last result under a name, or null. A file that is damaged, or that another format wrote, is no result.
    public CalculationResult? Read(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        lock (_lock)
        {
            return _session.TryGetValue(name, out var result) ? result
                : _folder is { } folder && Name().IsMatch(name) ? ReadFile(Path.Combine(folder, name + Extension))
                : null;
        }
    }

    // The session ends: a write in progress ends first, and no later write makes a file.
    internal void Close()
    {
        lock (_lock)
            _closed = true;
    }

    private string? WriteFile(string name, CalculationResult result)
    {
        if (_closed)
            return "The project is closed.";
        if (_folder is not { } folder)
            return "The project has no file.";

        var path = Path.Combine(folder, name + Extension);
        var text = ResultText.Of(result);
        if (text.Length > _most)
            return $"The result has {text.Length} bytes, and a file has {_most} at most.";

        var scratch = Path.Combine(folder, $"{name}.{Guid.NewGuid():N}{Scratch}");
        try
        {
            Directory.CreateDirectory(folder);
            using (var stream = _create(scratch))
            {
                stream.Write(text);
                if (stream is FileStream file)
                    file.Flush(flushToDisk: true);
            }

            File.Move(scratch, path, overwrite: true);
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            Delete(scratch);
            return $"The file {path} cannot be written: {ex.Message}";
        }
    }

    private CalculationResult? ReadFile(string path)
    {
        try
        {
            return new FileInfo(path) is { Exists: true, Length: var length } && length <= _most ? ResultText.Read(File.ReadAllBytes(path)) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static string[] Files(string folder, string extension)
    {
        try
        {
            return Directory.Exists(folder) ? Directory.GetFiles(folder, "*" + extension) : [];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    // The folder goes when it holds nothing but the scratch files of a program that was cut.
    private static void DeleteEmpty(string folder)
    {
        try
        {
            if (!Directory.Exists(folder) || Directory.EnumerateFileSystemEntries(folder).Any(path => !path.EndsWith(Scratch, StringComparison.Ordinal)))
                return;
            Directory.Delete(folder, recursive: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // An empty folder stays, and nothing reads it.
        }
    }

    private static void Delete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The file stays. No read takes a scratch file, and an old result keeps its key.
        }
    }

    [GeneratedRegex(@"^[a-z0-9-]{1,100}\z", RegexOptions.CultureInvariant)]
    private static partial Regex Name();
}
