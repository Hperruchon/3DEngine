using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Design.Contracts;
using Design.Core;
using Design.Core.Assets;
using Design.Core.Persistence;

namespace Client.App;

// ADR-0083 D1 and D6 (phase P9d, TASK-0260): the files of the phone. It opens an STL file through the document picker of
// Android, and a new part is a new session in the same window. One object lives for the run of the program, so the import,
// the open and the home screen pass from one session to the next.
// ADR-0205 (phase R34, TASK-0508, the answers Q1 A to Q4 A of the owner of 2026-12-04): the project files of the phone. The
// picker gives a content address, not a path, and a journal cannot append to it. So "Open project..." copies the chosen file
// to a private working file in the folder of the app, and the session holds that file as its journal (item 1). The content
// address is the origin of the working file: "Save", a change of project and the background write the working file to it
// (items 2 and 3). The phone keeps no recent projects (item 4), and the last "Save" of the person wins (item 5).
// Row P0.502 (TASK-0665, findings V251 to V253 of the codebase review of 2026-12-25): a working file stays until its origin holds
// it completely, or until the person deletes it. A small file beside it, <working file>.json, says what the origin holds.
internal sealed class PhoneFiles : IDocumentFiles
{
    // ADR-0205 item 1: the largest project file that the phone reads, so a file much larger than a project cannot fill the
    // memory of the phone.
    public const long MaximumBytes = 64L * 1024 * 1024;

    private readonly string? _folder;
    private readonly Func<string, Stream, long, string?>? _read;
    private readonly Func<string, byte[], string?>? _write;
    private readonly Func<string, IAssetSource, CancellationToken, Task<ErrorDetail?>>? _check;
    private readonly AssetStore? _assets;
    private StlImport? _import;
    private bool _requested;
    private OpenRequest? _open;

    // The working file of the session now, and what its origin holds; null for each when there is none.
    private string? _held;
    private SharedCopy? _shared;

    // The count of the entries of the log that the origin holds, or -1 when it does not hold the document.
    private int _written = -1;

    // The last failure of an automatic write that the person read, so the same failure does not come back at each pause.
    private (string Text, int Log) _told;

    // The address of the last write that failed, or null.
    private string? _failed;

    // The notices that the person did not close yet, the oldest first. The thread of the session and the pause write them.
    private readonly Lock _telling = new();
    private FileNotice[] _notices = [];

    // ADR-0205 item 11: one write to a content address at a time. "Save" on the thread of the session and the write at the pause
    // of the activity on the thread of Android can come at the same time.
    private readonly Lock _writing = new();

    // A phone with no project files: the form of P9d, for a test of the import.
    public PhoneFiles()
    {
    }

    // folder is the private folder of the working files; read copies the bytes of a content address (at most a count) to a
    // stream, and gives null or the text of the failure; write gives null or the text of the failure; check opens a working file in a
    // scratch session with the assets of a source (ADR-0030 item 5), which is the store or a complete project (ADR-0826).
    public PhoneFiles(string folder, AssetStore assets, Func<string, Stream, long, string?> read, Func<string, byte[], string?> write, Func<string, IAssetSource, CancellationToken, Task<ErrorDetail?>> check)
    {
        ArgumentException.ThrowIfNullOrEmpty(folder);
        _folder = Path.GetFullPath(folder);
        _assets = assets;
        _read = read;
        _write = write;
        _check = check;
    }

    // The working file of an accepted open and its origin, for the next session. Kept is true for work with no complete write.
    internal sealed record OpenRequest(string Path, string? Origin, bool Kept = false);

    // What the origin of a working file holds. Known is the SHA-256 of the last bytes that the phone read there or wrote there. Complete
    // is the SHA-256 of the working file that the origin holds completely, or null. Cut is true from the start of a write until it is
    // complete: the origin can then hold only the beginning of the working file.
    private sealed record SharedCopy(string Origin, string Name, string Known, string? Complete, bool Cut = false);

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
        if (_folder is null || _assets is null || _read is null || _check is null)
            return new ErrorDetail(DiagnosticCodes.IoLoadFailed, "This phone has no project files.");
        if (Volatile.Read(ref _requested))
            return new ErrorDetail(DiagnosticCodes.IoLoadFailed, "A change of document is already in progress.");

        var name = StlOpening.FileName(path);
        // The copy gets its name after its last byte and its record, so an end of the program here leaves no part of a file on the start screen.
        var working = WorkingPath();
        try
        {
            Directory.CreateDirectory(_folder);
            string? error;
            await using (var copy = File.Create(working + Partial))
                error = _read(path, copy, CompleteProject.MaximumBytes);
            var complete = error is null && CompleteProject.Is(working + Partial);
            if (error is null && !complete && new FileInfo(working + Partial).Length > MaximumBytes)
                error = $"The file has more than {MaximumBytes} bytes.";
            if (error is not null)
                throw new IOException(error);
            if (complete)
                return await OpenComplete(working + Partial, ct).ConfigureAwait(false);

            var hash = Hash(await File.ReadAllBytesAsync(working + Partial, ct).ConfigureAwait(false));
            if (Record(working, new SharedCopy(path, name, hash, hash)) is { } full)
                throw new IOException(full);
            File.Move(working + Partial, working);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Delete(working);
            return new ErrorDetail(DiagnosticCodes.IoLoadFailed, $"The file {name} could not be read: {ex.Message}");
        }

        if (await _check(working, _assets, ct).ConfigureAwait(false) is { } refused)
        {
            Delete(working);
            return refused;
        }

        Volatile.Write(ref _open, new OpenRequest(working, path));
        Volatile.Write(ref _requested, true);
        Home = false;
        return null;
    }

    // ADR-0826 item 4: the document of a complete project is a working file with no origin. So the write at the pause never puts a plain document
    // over the ZIP file, and the start screen offers the work until the person saves it.
    private async Task<ErrorDetail?> OpenComplete(string copy, CancellationToken ct)
    {
        try
        {
            var working = WorkingPath();
            if (await CompleteProject.Unpack(copy, working, _assets!, _check!, ct).ConfigureAwait(false) is { } refused)
                return refused;
            Volatile.Write(ref _open, new OpenRequest(working, null, Kept: true));
            Volatile.Write(ref _requested, true);
            Home = false;
            return null;
        }
        finally
        {
            Remove(copy);
        }
    }

    public IReadOnlyList<string> Recent(int count) => [];

    // P0.502: the work with no complete write, the newest first, for the start screen. The document of the session now is not in it.
    public IReadOnlyList<KeptFile> Kept()
        => [.. WorkingFiles().Where(path => path != Volatile.Read(ref _held) && path != Volatile.Read(ref _open)?.Path && !Finished(path))
            .Select(path => new KeptFile(path, RecordOf(path)?.Name, File.GetLastWriteTime(path))).OrderByDescending(file => file.Written)];

    // P0.502: the next session goes on with a kept file. A file that does not open stays.
    public async Task<ErrorDetail?> OpenKept(string path, CancellationToken ct)
    {
        if (_assets is null || _check is null || Volatile.Read(ref _requested))
            return new ErrorDetail(DiagnosticCodes.IoLoadFailed, "A change of document is already in progress.");
        if (await _check(path, _assets, ct).ConfigureAwait(false) is { } refused)
            return refused;
        Volatile.Write(ref _open, new OpenRequest(path, RecordOf(path)?.Origin, Kept: true));
        Volatile.Write(ref _requested, true);
        Home = false;
        return null;
    }

    public FileNotice? Notice => Volatile.Read(ref _notices) is [var first, ..] ? first : null;

    public void CloseNotice(FileNotice notice)
    {
        lock (_telling)
            Volatile.Write(ref _notices, [.. _notices.Where(one => one != notice)]);
    }

    // ADR-0102 (Q4 A, TASK-0316) and ADR-0205 item 4: the phone keeps no recent projects.
    public void Remember(string path)
    {
    }

    public ErrorDetail? RequestNew(StlImport? import)
    {
        if (Volatile.Read(ref _open) is { } open)
            return new ErrorDetail(DiagnosticCodes.IoLoadFailed, $"An open of {StlOpening.FileName(open.Origin ?? open.Path)} is already in progress.");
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

    public bool HasFolder => _folder is not null;

    public string? Origin => Volatile.Read(ref _shared)?.Origin;

    // The name of the origin for the top bar, or null for a document that has none. ADR-0205 item 9: the name is read one time, because
    // the top bar reads it at each frame and the provider of the address answers through a query.
    public string? OriginName => Volatile.Read(ref _shared)?.Name;

    // P0.502: true when the origin holds each entry of the log completely.
    public bool Saved(string? fileName, int? log) => log == Volatile.Read(ref _written);

    // The session of the next document: the working file of an accepted open, or a new part with null. make gives the host of a working
    // file, or of a new part. A file that does not open after its check stays, and a new part starts with a notice.
    public LocalSessionHost Begin(OpenRequest? open, Func<string?, LocalSessionHost> make)
    {
        ArgumentNullException.ThrowIfNull(make);
        LocalSessionHost host;
        try
        {
            if (open is { Kept: false, Origin: { } origin })
                ReadAgain(open.Path, origin);
            host = make(open?.Path);
        }
        catch (Exception ex) when (open is not null && ex is IOException or UnauthorizedAccessException)
        {
            var name = RecordOf(open.Path)?.Name ?? WindowTexts.Say("kept.no-name");
            Console.Error.WriteLine($"3DEngine: the project {name} did not open: {ex.Message}");
            var next = Begin(null, make);
            Tell(WindowTexts.Say("notice.not-open"), WindowTexts.Say("notice.open-failed", name, ex.Message), Finished(open.Path) ? null : WindowTexts.Say("notice.kept"));
            return next;
        }

        lock (_writing)
        {
            var shared = open is null ? null : RecordOf(open.Path);
            var written = -1;
            // The open can cut a damaged end, so the working file is not the origin any more. With no change of the person the origin
            // stays as it is (V253).
            if (open is { Kept: false } && shared is not null && Content(host.Session, -1) is { } now)
                (shared, written) = (shared with { Complete = Hash(now.Bytes) }, now.Log);
            if (shared is not null)
                Record(open!.Path, shared);
            // A new part has the path of its journal before its first command.
            Volatile.Write(ref _held, host.Session.FilePath);
            Volatile.Write(ref _shared, shared);
            Volatile.Write(ref _written, written);
            _told = default;
        }

        // ADR-0605 item 6 (row B2.2, TASK-1206): the results of this document from an earlier run of the program.
        KeepResults(host.Session);
        foreach (var warning in host.OpenWarnings)
            Console.Error.WriteLine($"3DEngine: {warning.Code}: {warning.Message}");
        // V253: the other warnings of an open ask nothing of the person, as on the desktop (StartMessage).
        if (host.OpenWarnings.Any(warning => warning.Code == DiagnosticCodes.IoTruncated))
            Tell(WindowTexts.Say("notice.damaged"), WindowTexts.Say("notice.last-change"), open is { Kept: false } ? WindowTexts.Say("notice.original") : null);
        return host;
    }

    // The document before can write its last changes to the same file after the open read it. So the new session takes the bytes of now, and a
    // file that nobody can read any more does not open. The phone then keeps its copy, which can be the last one.
    private void ReadAgain(string working, string origin)
    {
        if (RecordOf(working) is not { } shared)
            return;
        if (ReadAt(origin, MaximumBytes, out var reason) is not { } now)
        {
            _ = Record(working, shared with { Complete = null });
            throw new IOException(reason);
        }

        if (Hash(now) == shared.Known)
            return;
        File.WriteAllBytes(working + Partial, now);
        File.Move(working + Partial, working, overwrite: true);
        _ = Record(working, shared with { Known = Hash(now), Complete = Hash(now) });
    }

    // The end of the document of the session. Its working file goes only when its origin holds it completely, which the bytes prove after
    // the last commit.
    public void End(LocalSessionHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        host.Dispose();
        // "Save as..." would save the next document.
        lock (_telling)
            Volatile.Write(ref _notices, [.. _notices.Select(notice => notice with { SaveAs = false })]);
        Volatile.Write(ref _held, null);
        Tidy();
    }

    // ADR-0605 item 6 (row B2.2, TASK-1206): the results of a document with an origin go to a folder of this origin, beside the folder of the
    // working files. So the phone finds them after it opens the document again. A content address is no name of a folder, so its SHA-256
    // is. A document with no origin has its results beside its working file. copy leaves the results of the last origin, whose document stays there.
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
            if (!Moved(session, warnings, out var reason))
                return Refuse(session, reason, asked: true, path);
            Volatile.Write(ref _held, session.FilePath);
        }

        var copy = Origin is not null;
        if (Write(session, path, asked: true, out _) is { } failed)
            return failed;
        KeepResults(session, copy);
        return null;
    }

    // ADR-0205 item 2: "Save" writes the working file to its origin. The last save of the person wins (item 5).
    public ErrorDetail? Save(DocumentSession session)
        => Origin is { } origin ? Write(session, origin, asked: true, out _) : new ErrorDetail(DiagnosticCodes.IoSaveFailed, WindowTexts.Say("file.no-origin"));

    // ADR-0205 item 3: the write with no order of the person, at the pause, in the background, at the end and before a change of document.
    // It does nothing when the origin holds each change already, and it never writes over a change of another program.
    public ErrorDetail? AutoSave(DocumentSession session, out bool written)
    {
        written = false;
        return Origin is { } origin ? Write(session, origin, asked: false, out written) : null;
    }

    // P0.502: the person says that a kept file can go. It also removes the copy of a file that does not open.
    public void Delete(string path)
    {
        if (_folder is null || !Inside(path, _folder) || path == Volatile.Read(ref _held))
            return;
        Remove(path);
        Remove(path + Partial);
        // The record goes only after its file, because a file with no record has no origin.
        if (File.Exists(path))
            return;
        Remove(RecordPath(path));
        // ADR-0605 item 4: the results of a part that was never saved are beside its working file.
        Remove(path + "-results");
    }

    private static void Remove(string path)
    {
        try
        {
            if (Directory.Exists(path))
                Directory.Delete(path, recursive: true);
            else
                File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"3DEngine: a working file stays: {ex.Message}");
        }
    }

    // ADR-0205 item 4: at the start of the program and at the end of a document, each working file that its origin holds completely goes.
    // Each other one stays.
    public void Tidy()
    {
        // The copy of an open that did not come to its end. No open is in progress at the start of the program.
        if (_held is null && _open is null && Directory.Exists(_folder))
        {
            foreach (var path in Directory.EnumerateFiles(_folder, "*" + DocumentFile.Extension + Partial))
            {
                Remove(path);
                if (!File.Exists(path[..^Partial.Length]))
                    Remove(RecordPath(path[..^Partial.Length]));
            }
        }

        foreach (var path in WorkingFiles())
        {
            if (path != Volatile.Read(ref _held) && path != Volatile.Read(ref _open)?.Path && Finished(path))
                Delete(path);
        }
    }

    private List<string> WorkingFiles()
        => _folder is null || !Directory.Exists(_folder) ? [] : [.. Directory.EnumerateFiles(_folder, "*" + DocumentFile.Extension, new EnumerationOptions { RecurseSubdirectories = true })];

    // True when the origin holds the working file completely, or when the file has its first line only, so no work.
    private static bool Finished(string path)
    {
        try
        {
            var content = ReadShared(path);
            return content.Length == 0 || content.AsSpan().IndexOf((byte)'\n') == content.Length - 1
                || (RecordOf(path) is { Complete: { } complete } && complete == Hash(content));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    // The bytes of the journal of the session go to the address. Null when the address holds each of them. asked is true for an order of
    // the person. One write at a time: "Save" and the pause of the activity are on two threads (ADR-0205 item 11).
    private ErrorDetail? Write(DocumentSession session, string address, bool asked, out bool written)
    {
        written = false;
        lock (_writing)
        {
            if (_read is null || session.FilePath is not { } held)
                return Refuse(session, WindowTexts.Say("file.no-working-file"), asked, address);
            (byte[] Bytes, int Log)? read;
            try
            {
                read = Content(session, asked ? -1 : _written);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return Refuse(session, WindowTexts.Say("file.working-unreadable", ex.Message), asked, address);
            }

            if (read is not { } now)
                return null;
            var shared = _shared is { } last && last.Origin == address ? _shared : null;
            var name = shared?.Name ?? StlOpening.FileName(address);
            var limit = Math.Max(MaximumBytes, now.Bytes.Length);
            var there = ReadAt(address, limit, out var error);
            if (there is null || !there.AsSpan().SequenceEqual(now.Bytes))
            {
                if (!asked && there is null)
                    return Refuse(session, WindowTexts.Say("file.not-compared", name, error), asked, address);
                if (!asked && Hash(there!) != shared!.Known && !(shared.Cut && now.Bytes.AsSpan().StartsWith(there)))
                    return Refuse(session, WindowTexts.Say("file.changed-elsewhere", name), asked, address);

                // The write empties the file first, because a content address permits no replacement. The working file is the complete
                // copy, and its record says before the write that the file is not complete, so an end of the program here loses nothing.
                // A write to another address does the same, because the two addresses can be one file.
                Volatile.Write(ref _written, -1);
                if (_shared is { } before)
                {
                    before = before with { Complete = null, Cut = before.Cut || shared is not null };
                    Volatile.Write(ref _shared, before);
                    if (Record(held, before) is { } full)
                        return Refuse(session, WindowTexts.Say("file.write-failed", name, full), asked, address);
                }

                if (!WriteAt(address, now.Bytes, out var failure))
                    return Refuse(session, WindowTexts.Say("file.write-failed", name, failure), asked, address);
                there = ReadAt(address, limit, out _);
                if (there is null || !there.AsSpan().SequenceEqual(now.Bytes))
                    return Refuse(session, WindowTexts.Say("file.not-complete", name), asked, address);
                written = true;
            }

            shared = new SharedCopy(address, name, Hash(now.Bytes), Hash(now.Bytes));
            _ = Record(held, shared);
            Volatile.Write(ref _shared, shared);
            Volatile.Write(ref _written, now.Log);
            _told = default;
            // The failure is over. A failure at another address stays until the person closes it or saves, but no work waits any more.
            var over = asked || _failed == address;
            var kept = "\n\n" + WindowTexts.Say("notice.kept");
            lock (_telling)
                Volatile.Write(ref _notices, [.. _notices.Where(notice => !(over && notice.SaveAs)).Select(notice => notice.SaveAs ? notice with { Text = notice.Text.Replace(kept, string.Empty, StringComparison.Ordinal) } : notice)]);
            if (over)
                _failed = null;
            return null;
        }
    }

    // The bytes at a content address, or null with the reason of the system.
    private byte[]? ReadAt(string address, long limit, out string? reason)
    {
        using var content = new MemoryStream();
        reason = _read!(address, content, limit);
        return reason is null ? content.ToArray() : null;
    }

    // False with the reason of the system when the write fails.
    private bool WriteAt(string address, byte[] content, out string? reason) => (reason = _write!(address, content)) is null;

    // Moves the journal of a new part to a working file, or gives the reason of the engine.
    private bool Moved(DocumentSession session, ICollection<Diagnostic> warnings, out string reason)
    {
        try
        {
            Directory.CreateDirectory(_folder!);
            var error = session.SaveAs(WorkingPath(), warnings).GetAwaiter().GetResult();
            reason = error?.Message ?? string.Empty;
            return error is null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            reason = ex.Message;
            return false;
        }
    }

    // The bytes of the journal and the count of the log, read in the serial section of the session, so no commit writes at the same time.
    // Null when the log still has the count known.
    internal static (byte[] Bytes, int Log)? Content(DocumentSession session, int known)
        => session.Read<(byte[], int)?>((document, _) => document.Log.Count == known || session.FilePath is not { } held ? null : (ReadShared(held), document.Log.Count)).GetAwaiter().GetResult();

    // V251: the person reads each failure. The same failure of the same document at the next pause does not come again.
    private ErrorDetail Refuse(DocumentSession session, string reason, bool asked, string address)
    {
        _failed = address;
        var told = (reason, session.Read((document, _) => document.Log.Count).GetAwaiter().GetResult());
        if (asked || told != _told)
            Tell(WindowTexts.Say("notice.not-saved"), reason, WindowTexts.Say("notice.kept"), saveAs: true);
        _told = told;
        return new ErrorDetail(DiagnosticCodes.IoSaveFailed, reason);
    }

    // more is the last sentence, which says where the work is, or null.
    private void Tell(string title, string text, string? more, bool saveAs = false)
    {
        var notice = new FileNotice(title, more is null ? text : text + "\n\n" + more, saveAs);
        // One notice for the save of the document: the last one. Each other notice waits for the person.
        lock (_telling)
            Volatile.Write(ref _notices, [.. _notices.Where(one => one != notice && !(saveAs && one.SaveAs)), notice]);
    }

    // The end of the name of a copy that is not complete.
    private const string Partial = CompleteProject.Partial;

    private static string RecordPath(string path) => path + ".json";

    // A record that is absent or damaged gives null: the working file then stays, with no origin.
    private static SharedCopy? RecordOf(string path)
    {
        try
        {
            return JsonSerializer.Deserialize<SharedCopy>(ReadShared(RecordPath(path)));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    // Writes the record beside its place and then moves it, so an end of the program leaves the old record or the new one. The text of
    // the failure, or null.
    private static string? Record(string path, SharedCopy shared)
    {
        try
        {
            File.WriteAllBytes(RecordPath(path) + ".new", JsonSerializer.SerializeToUtf8Bytes(shared));
            File.Move(RecordPath(path) + ".new", RecordPath(path), overwrite: true);
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return ex.Message;
        }
    }

    private static string Hash(byte[] content) => Convert.ToHexStringLower(SHA256.HashData(content));

    // The journal holds its file with FileShare.Read, so a reader must permit the write of the journal.
    private static byte[] ReadShared(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        var content = new byte[stream.Length];
        stream.ReadExactly(content);
        return content;
    }

    private string WorkingPath() => Path.Combine(_folder!, Guid.NewGuid().ToString("N") + DocumentFile.Extension);

    private static bool Inside(string path, string folder)
        => Path.GetFullPath(path).StartsWith(Path.TrimEndingDirectorySeparator(folder) + Path.DirectorySeparatorChar, StringComparison.Ordinal);
}
