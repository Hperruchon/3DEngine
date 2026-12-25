using System.Security.Cryptography;
using System.Text;
using Design.Contracts;
using Design.Core;

namespace Client.App;

// ADR-0083 D1 and D6 (phase P9d, TASK-0260): the files of the phone. It opens an STL file through the document picker of
// Android, and a new part is a new session in the same window. One object lives for the run of the program, so the import,
// the open and the home screen pass from one session to the next.
// ADR-0205 (phase R34, TASK-0508, the answers Q1 A to Q4 A of the owner of 2026-12-04): the project files of the phone. The
// picker gives a content address, not a path, and a journal cannot append to it. So "Open project..." copies the chosen file
// to a private working file in the folder of the app, and the session holds that file as its journal (item 1). The content
// address is the origin of the working file: "Save", a change of project and the background write the working file to it
// (items 2 and 3). The phone keeps no recent projects (item 4), and the last save wins (item 5).
internal sealed class PhoneFiles : IDocumentFiles
{
    // ADR-0205 item 1: the largest project file that the phone reads, so a file much larger than a project cannot fill the
    // memory of the phone.
    public const long MaximumBytes = 64L * 1024 * 1024;

    private readonly string? _folder;
    private readonly Func<string, long, (byte[]? Content, string? Error)>? _read;
    private readonly Func<string, byte[], string?>? _write;
    private readonly Func<string, CancellationToken, Task<ErrorDetail?>>? _check;
    private StlImport? _import;
    private bool _requested;
    private OpenRequest? _open;
    private string? _origin;
    private string? _originName;

    // ADR-0205 item 11: one write to a content address at a time. "Save" on the thread of the session and the write at the pause
    // of the activity on the thread of Android can come at the same time.
    private readonly Lock _writing = new();

    // A phone with no project files: the form of P9d, for a test of the import.
    public PhoneFiles()
    {
    }

    // folder is the private folder of the working files; read gives the bytes of a content address (at most a count) or the
    // text of the failure; write gives null or the text of the failure; check opens a working file in a scratch session
    // (ADR-0030 item 5).
    public PhoneFiles(string folder, Func<string, long, (byte[]? Content, string? Error)> read, Func<string, byte[], string?> write, Func<string, CancellationToken, Task<ErrorDetail?>> check)
    {
        ArgumentException.ThrowIfNullOrEmpty(folder);
        _folder = Path.GetFullPath(folder);
        _read = read;
        _write = write;
        _check = check;
    }

    // The working file of an accepted open and its origin, for the next session.
    internal sealed record OpenRequest(string Path, string Origin);

    // ADR-0205 item 1: the folder of the journal of a new part, inside the private folder.
    public string? UnsavedFolder => _folder is null ? null : Path.Combine(_folder, "unsaved");

    public string? Resolve(string name, out string? refusal)
    {
        refusal = "The phone has no document folder: it opens a project through the picker of Android.";
        return null;
    }

    // ADR-0205 item 1: the bytes of the content address go to a new working file, and the check opens it in a scratch session.
    // A file that does not open leaves the person with the window, and its working file is deleted.
    public async Task<ErrorDetail?> Open(string path, CancellationToken ct)
    {
        if (_folder is null || _read is null || _check is null)
            return new ErrorDetail(DiagnosticCodes.IoLoadFailed, "This phone has no project files.");
        if (Volatile.Read(ref _requested))
            return new ErrorDetail(DiagnosticCodes.IoLoadFailed, "A change of document is already in progress.");

        var name = StlOpening.FileName(path);
        var (content, error) = _read(path, MaximumBytes);
        if (content is null)
            return new ErrorDetail(DiagnosticCodes.IoLoadFailed, $"The file {name} could not be read: {error}");

        Directory.CreateDirectory(_folder);
        var working = WorkingPath();
        await File.WriteAllBytesAsync(working, content, ct).ConfigureAwait(false);
        if (await _check(working, ct).ConfigureAwait(false) is { } refused)
        {
            Drop(working);
            return refused;
        }

        Volatile.Write(ref _open, new OpenRequest(working, path));
        Volatile.Write(ref _requested, true);
        Home = false;
        return null;
    }

    public IReadOnlyList<string> Recent(int count) => [];

    // ADR-0102 (Q4 A, TASK-0316) and ADR-0205 item 4: the phone keeps no recent projects.
    public void Remember(string path)
    {
    }

    public ErrorDetail? RequestNew(StlImport? import)
    {
        if (Volatile.Read(ref _open) is { } open)
            return new ErrorDetail(DiagnosticCodes.IoLoadFailed, $"An open of {StlOpening.FileName(open.Origin)} is already in progress.");
        Volatile.Write(ref _import, import);
        Volatile.Write(ref _requested, true);
        return null;
    }

    // True one time after a request of a new part or an accepted open; the loop of the phone then makes a new session.
    public bool TakeRequestedNew() => Interlocked.Exchange(ref _requested, false);

    public StlImport? TakeImport() => Interlocked.Exchange(ref _import, null);

    // The accepted open for the next session, taken one time, or null for a new part.
    public OpenRequest? TakeOpen() => Interlocked.Exchange(ref _open, null);

    public bool Home { get; set; } = true;

    public bool HomeBack { get; set; }

    public bool HasFolder => _folder is not null;

    public string? Origin => Volatile.Read(ref _origin);

    // ADR-0205 item 2: the session of the next document starts with this origin, or with none for a new part.
    // ADR-0205 item 9: the name of the origin is read one time here, because the top bar reads it at each frame and the provider
    // of the address answers through a query.
    public void Start(string? origin)
    {
        Volatile.Write(ref _originName, origin is null ? null : StlOpening.FileName(origin));
        Volatile.Write(ref _origin, origin);
    }

    // The name of the origin for the top bar, or null for a document that has none.
    public string? OriginName => Volatile.Read(ref _originName);

    // ADR-0605 item 6 (row B2.2, TASK-1206): the results of a document with an origin go to a folder of this origin, beside the folder of the
    // working files, which starts empty (ADR-0205 item 4). So the phone finds them after it opens the document again. A content address
    // is no name of a folder, so its SHA-256 is. A document with no origin has its results in the folder that starts empty.
    // The host calls this after it opened the document. copy leaves the results of the last origin, whose document stays there.
    public void KeepResults(DocumentSession session, bool copy = false)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (_folder is not null && Origin is { } origin)
            session.Results.MoveTo(Path.Combine(Path.GetDirectoryName(_folder)!, "results", Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(origin)))), copy);
    }

    // ADR-0205 item 2: "Save as..." with a content address. A new part moves its journal from the unsaved folder to a working
    // file first. Then the bytes of the working file go to the address, which is the origin from then on.
    public ErrorDetail? SaveTo(DocumentSession session, string path, ICollection<Diagnostic> warnings)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (_folder is null)
            return new ErrorDetail(DiagnosticCodes.IoSaveFailed, WindowTexts.Say("file.no-phone-files"));
        if (session.FilePath is not { } held || !Inside(held, _folder) || Inside(held, UnsavedFolder!))
        {
            Directory.CreateDirectory(_folder);
            if (session.SaveAs(WorkingPath(), warnings).GetAwaiter().GetResult() is { } moved)
                return moved;
        }

        if (Write(session, path) is { } failed)
            return failed;
        var copy = Origin is not null;
        Start(path);
        KeepResults(session, copy);
        return null;
    }

    // ADR-0205 item 2: "Save" writes the working file to its origin.
    public ErrorDetail? Save(DocumentSession session)
        => Origin is { } origin ? Write(session, origin) : new ErrorDetail(DiagnosticCodes.IoSaveFailed, WindowTexts.Say("file.no-origin"));

    // Deletes a working file of the private folder, when the session that held it is closed.
    public void Drop(string? path)
    {
        if (_folder is null || path is null || !Inside(path, _folder))
            return;
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // A file that stays is deleted at the next start of the program (Clear).
        }
    }

    // ADR-0205 item 4: the program starts with an empty private folder, because no list names its files.
    public void Clear()
    {
        if (_folder is not null && Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    // The bytes of the journal of the session, read in its serial section so no commit writes at the same time, go to the
    // address.
    private ErrorDetail? Write(DocumentSession session, string address)
    {
        if (_write is null || session.FilePath is not { } held)
            return new ErrorDetail(DiagnosticCodes.IoSaveFailed, WindowTexts.Say("file.no-working-file"));
        byte[] content;
        try
        {
            content = session.Read((_, _) => ReadShared(held)).GetAwaiter().GetResult();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new ErrorDetail(DiagnosticCodes.IoSaveFailed, WindowTexts.Say("file.working-unreadable", ex.Message));
        }

        string? failure;
        lock (_writing)
            failure = _write(address, content);
        return failure is not null
            ? new ErrorDetail(DiagnosticCodes.IoSaveFailed, WindowTexts.Say("file.write-failed", StlOpening.FileName(address), failure))
            : null;
    }

    // The journal holds its file with FileShare.Read, so a reader must permit the write of the journal.
    private static byte[] ReadShared(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return copy.ToArray();
    }

    private string WorkingPath() => Path.Combine(_folder!, Guid.NewGuid().ToString("N") + Design.Core.Persistence.DocumentFile.Extension);

    private static bool Inside(string path, string folder)
        => Path.GetFullPath(path).StartsWith(Path.TrimEndingDirectorySeparator(folder) + Path.DirectorySeparatorChar, StringComparison.Ordinal);
}
