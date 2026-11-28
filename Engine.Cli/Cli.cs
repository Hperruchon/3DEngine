using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Contracts.Handlers;
using Engine.Core;
using Engine.Core.Assets;
using Engine.Core.Geometry;
using Engine.Core.Hosting;
using Engine.Geometry.Manifold;

namespace Engine.Cli;

// Entry surface for the headless CLI client.
// Per ADR-0002: every user-visible feature must be reachable through the CLI.
// Per ADR-0008 §6: two verbs — `apply` (commands) and `query` (queries).
public static class Cli
{
    internal const int ExitApplied = 0;
    internal const int ExitRejected = 1;
    internal const int ExitInvalidUsage = 2;
    internal const int ExitBackendUnavailable = 3;

    public static int Run(string[] args, TextWriter stdout, TextWriter stderr)
        => RunAsync(args, stdout, stderr, CancellationToken.None, BackendOptions.Native).GetAwaiter().GetResult();

    internal static async Task<int> RunAsync(
        string[] args,
        TextWriter stdout,
        TextWriter stderr,
        CancellationToken ct,
        BackendOptions? backend = null)
    {
        backend ??= BackendOptions.Native;

        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(stdout);
        ArgumentNullException.ThrowIfNull(stderr);

        if (args.Length == 0)
            return InvalidUsage(stderr, reason: null);

        var verb = args[0];
        var rest = args[1..];

        return verb switch
        {
            "help" => Help(stdout),
            "apply" => await Apply(rest, stdout, stderr, ct, backend).ConfigureAwait(false),
            "query" => await Query(rest, stdout, stderr, ct, backend).ConfigureAwait(false),
            "asset" => await Asset(rest, stdout, stderr, ct).ConfigureAwait(false),
            "export" => await Export(rest, stdout, stderr, ct, backend).ConfigureAwait(false),
            _ => InvalidUsage(stderr, $"Unknown verb: {verb}"),
        };
    }

    private static int Help(TextWriter stdout)
    {
        stdout.Write(Usage.Text);
        return ExitApplied;
    }

    private static int InvalidUsage(TextWriter stderr, string? reason)
    {
        if (reason is not null)
            stderr.WriteLine(reason);
        stderr.Write(Usage.Text);
        return ExitInvalidUsage;
    }

    // ADR-0044 item 5 (phase V1b, TASK-0147): the store of the assets of the account, which is outside
    // each session, so the command line keeps no state of a session between two runs.
    //
    //   engine asset put <file> [--folder <path>]          { asset, size }
    //   engine asset get <name> <file> [--folder <path>]   { asset, size }
    private static async Task<int> Asset(string[] args, TextWriter stdout, TextWriter stderr, CancellationToken ct)
    {
        var folder = AssetStore.Default;
        var positional = new List<string>();
        for (var i = 0; i < args.Length; i++)
        {
            if (args[i] == "--folder")
            {
                if (i + 1 >= args.Length || args[i + 1].Length == 0)
                    return InvalidUsage(stderr, "--folder requires a path.");
                // Finding E185 of the codebase review of 2026-11-07 (c) (TASK-0282): a blank folder is a usage error here too;
                // until TASK-0282 the store threw, and the exception ended the program.
                if (ValidFolder(args[i + 1]) is not { } valid)
                    return InvalidUsage(stderr, $"--folder requires a valid path; '{args[i + 1]}' is not one.");
                folder = valid;
                i++;
            }
            else
            {
                positional.Add(args[i]);
            }
        }

        var store = new AssetStore(folder);
        switch (positional)
        {
            case ["put", var file]:
            {
                FileStream input;
                try
                {
                    input = File.OpenRead(file);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
                {
                    return InvalidUsage(stderr, $"asset put cannot read {file}: {ex.Message}");
                }

                await using (input)
                {
                    var (name, size, error) = await store.Put(input, ct).ConfigureAwait(false);
                    return AssetResult(stdout, name, size, error);
                }
            }
            case ["get", var name, var file]:
            {
                var (content, error) = await store.Read(name, ct).ConfigureAwait(false);
                if (error is null)
                {
                    try
                    {
                        await File.WriteAllBytesAsync(file, content!, ct).ConfigureAwait(false);
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
                    {
                        error = new ErrorDetail(DiagnosticCodes.AssetWriteFailed, $"The asset {name} could not be written to {file}: {ex.Message}");
                    }
                }

                return AssetResult(stdout, name, content?.Length ?? 0, error);
            }
            default:
                return InvalidUsage(stderr, "asset requires 'put <file>' or 'get <name> <file>'.");
        }
    }

    // ADR-0048 item 5 (phase P8g, TASK-0157): the live bodies of a document file as one binary STL file. The
    // command line keeps no session between two runs, so it reads the document file first. Finding E119 of the
    // codebase review of 2026-11-01 (TASK-0160): the read has no journal and read access only, so the document
    // file does not change and a file that the desktop holds reads; the output gives the warnings of the read.
    // Finding E122: a write of the STL file that fails gives E-EXPORT-WRITE-FAILED, not a code of a save.
    // ADR-0070 item 5 (phase K6a, TASK-0200): the same verb writes a STEP file of the owned kernel, with the same read.
    //
    //   engine export stl <document.3de> <file.stl>     { file, triangles, warnings }
    //   engine export step <document.3de> <file.step>   { file, bodies, warnings }
    //   engine export print <document.3de> <folder>     { folder, files, refused, warnings }
    // ADR-0197 items 3 to 5 (phase P14, TASK-0494, the answers Q3 A and Q4 A): one STL file for each body with the role print,
    // in the folder; a part whose mesh fails the check is in "refused", the other parts are written, and the exit code is 1.
    // True when the two paths name one file: the full paths after the link of each of their parts, with no case on
    // Windows and macOS. A hard link to the document is a second name that this test does not see.
    // The review of Codex of v0.200 (TASK-0221): finding 1, a link of a parent folder passed the compare, because only a
    // link of the last part was resolved; finding 2, a path that GetFullPath refuses threw out of Cli.Run. A path of the
    // export that is not valid gives its reason; a path of the document that is not valid is not the same file, so the
    // read gives its own error.
    private static bool SameFile(string document, string file, out string? invalid)
    {
        invalid = null;
        if (string.IsNullOrWhiteSpace(file))
            return false;
        string target;
        try
        {
            target = Resolve(file);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or IOException or UnauthorizedAccessException)
        {
            invalid = ex.Message;
            return false;
        }

        try
        {
            return string.Equals(Resolve(document), target, OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    // The full path after the link of each part, from the root: a symbolic link, or a junction on Windows. A target that
    // holds a link in one of its folders resolves again, at most 32 times.
    private static string Resolve(string path, int depth = 0)
    {
        if (depth > 32)
            throw new IOException($"The path {path} holds too many links.");
        var full = Path.GetFullPath(path);
        var root = Path.GetPathRoot(full) ?? "";
        var current = root;
        foreach (var part in full[root.Length..].Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries))
        {
            current = Path.Combine(current, part);
            FileSystemInfo entry = Directory.Exists(current) ? new DirectoryInfo(current) : new FileInfo(current);
            if (entry.Exists && entry.LinkTarget is not null && entry.ResolveLinkTarget(returnFinalTarget: true) is { } target)
                current = Resolve(target.FullName, depth + 1);
        }

        return current;
    }

    private static async Task<int> Export(string[] args, TextWriter stdout, TextWriter stderr, CancellationToken ct, BackendOptions backend)
    {
        // Finding E171 of the codebase review of 2026-11-07 (TASK-0263): the store of the import of an STL file, after the
        // three words, as "asset" has it. Until TASK-0263 the export read the default store only.
        // ADR-0159 item 7 (TASK-0396): an SVG export names its sheet with --sheet, before or after --folder. ADR-0160 item 8
        // (TASK-0398): a DXF export too, and ADR-0161 item 8 (TASK-0401) a PDF export.
        var folder = AssetStore.Default;
        Guid? sheet = null;
        while (args.Length >= 5 && args[3] is "--folder" or "--sheet")
        {
            if (args[3] == "--folder")
            {
                if (ValidFolder(args[4]) is not { } valid)
                    return InvalidUsage(stderr, $"--folder requires a valid path; '{args[4]}' is not one.");
                folder = valid;
            }
            else
            {
                if (!Guid.TryParse(args[4], out var id))
                    return InvalidUsage(stderr, $"--sheet requires the id of a sheet; '{args[4]}' is not one.");
                sheet = id;
            }
            args = [.. args[..3], .. args[5..]];
        }

        if (args is not [var format and ("stl" or "step" or "svg" or "dxf" or "pdf" or "print"), var document, var file] || (format is "svg" or "dxf" or "pdf") != sheet.HasValue)
            return InvalidUsage(stderr, "export requires 'stl <document.3de> <file.stl>', 'step <document.3de> <file.step>', 'svg <document.3de> <file.svg> --sheet <id>', 'dxf <document.3de> <file.dxf> --sheet <id>', 'pdf <document.3de> <file.pdf> --sheet <id>' or 'print <document.3de> <folder>', and then '--folder <path>' or nothing.");
        var step = format == "step";
        var print = format == "print";
        var label = print ? "print" : format.ToUpperInvariant();

        if (string.IsNullOrWhiteSpace(document))
            return ExportFailure(stdout, new ErrorDetail(DiagnosticCodes.IoLoadFailed, "The path of the document file is empty."));

        // The review of Codex of v0.198, finding 1 (TASK-0220): the read holds no journal, so an export onto its own
        // document file wrote the STL or STEP bytes over the document, and the document no longer opened.
        var same = SameFile(document, file, out var invalid);
        if (invalid is not null)
            return ExportFailure(stdout, new ErrorDetail(DiagnosticCodes.ExportWriteFailed,
                $"The path of the {label} file {file} is not valid: {invalid}"));
        if (same)
            return ExportFailure(stdout, new ErrorDetail(DiagnosticCodes.ExportWriteFailed,
                $"The {label} file {file} is the document file {document}, and an export does not write over its document."));

        // Finding E155 of the codebase review of 2026-11-06 (b) (TASK-0224): the export made a part session, so an assembly
        // gave E-IO-LOAD-FAILED with the reason "the Document is a part". A file that does not read gives its error later.
        // Finding E156 of the codebase review of 2026-11-06 (c) (TASK-0231): a path that is not valid threw out of Cli.Run
        // here, so the read of the kind lets each exception of the read below give its code there.
        string kind;
        try
        {
            kind = Engine.Core.Persistence.DocumentFile.ReadKind(document);
        }
        catch (Exception ex) when (ex is Engine.Core.Persistence.DocumentFileException or IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            kind = Document.Part;
        }

        if (kind == Document.Assembly)
            return ExportFailure(stdout, new ErrorDetail(DiagnosticCodes.ExportKindRefused,
                $"The document file {document} is an {Document.Assembly}. An assembly holds references to parts and no body, and the engine does not resolve a reference yet (ADR-0071 item 7), so the {label} export has nothing to write."));

        var session = BuildSession(backend, stderr, Document.Part, folder);
        if (session is null)
            return ExitBackendUnavailable;

        ErrorDetail? error;
        byte[]? content = null;
        var bodies = 0;
        IReadOnlyList<Engine.Core.Queries.SheetSkippedBody> skipped = [];
        IReadOnlyList<Diagnostic> warnings = [];
        IReadOnlyList<Engine.Core.Export.StlExport.PrintPart> parts = [];
        var writing = false;
        try
        {
            warnings = await Engine.Core.Persistence.DocumentFile.Read(session, document, ct).ConfigureAwait(false);
            if (print)
            {
                parts = await session.ReadGeometry((read, geometry) => Engine.Core.Export.StlExport.Print(read, geometry), ct).ConfigureAwait(false);
                writing = true;
                Directory.CreateDirectory(file);
                foreach (var part in parts.Where(part => part.Content is not null))
                    await File.WriteAllBytesAsync(Path.Combine(file, part.File), part.Content!, ct).ConfigureAwait(false);
                error = null;
            }
            else
            {
                (content, error, bodies) = await session.ReadGeometry((read, geometry) =>
                {
                    if (sheet is { } id)
                    {
                        var (drawing, unshown, refused) = format switch
                        {
                            "dxf" => Engine.Core.Export.DxfExport.Write(read, id, ct),
                            "pdf" => Engine.Core.Export.PdfExport.Write(read, id, ct),
                            _ => Engine.Core.Export.SvgExport.Write(read, id, ct),
                        };
                        skipped = unshown;
                        return (drawing, refused, read.Bodies.Count);
                    }
                    var (bytes, failure) = step ? Engine.Core.Export.StepExport.Write(read) : Engine.Core.Export.StlExport.Write(read, geometry);
                    return (bytes, failure, read.Bodies.Count);
                }, ct).ConfigureAwait(false);
                writing = true;
                if (content is not null)
                    await File.WriteAllBytesAsync(file, content, ct).ConfigureAwait(false);
            }
        }
        catch (Engine.Core.Persistence.DocumentFileException ex)
        {
            // The message of the exception starts with its code (DocumentFileException).
            error = new ErrorDetail(ex.Code, ex.Message.StartsWith(ex.Code + ": ", StringComparison.Ordinal) ? ex.Message[(ex.Code.Length + 2)..] : ex.Message);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            error = writing
                ? new ErrorDetail(DiagnosticCodes.ExportWriteFailed, $"The {label} file of {document} could not be written at {file}: {ex.Message}")
                : new ErrorDetail(DiagnosticCodes.IoLoadFailed, $"The document file {document} could not be read: {ex.Message}");
        }
        finally
        {
            session.Close();
        }

        if (error is not null)
            return ExportFailure(stdout, error);

        var written = warnings.Select(warning => new { code = warning.Code, message = warning.Message }).ToArray();
        if (print)
        {
            JsonRenderer.WriteValue(new
            {
                folder = file,
                files = parts.Where(part => part.Error is null).Select(part => new { body = part.BodyId, file = part.File, triangles = part.Triangles }).ToArray(),
                refused = parts.Where(part => part.Error is not null).Select(part => new { body = part.BodyId, code = part.Error!.Code, message = part.Error.Message }).ToArray(),
                warnings = written,
            }, stdout);
            return parts.Any(part => part.Error is not null) ? ExitRejected : ExitApplied;
        }

        if (sheet is not null)
            JsonRenderer.WriteValue(new { file, skipped = skipped.Select(body => new { body = body.Body, reason = body.Reason }).ToArray(), warnings = written }, stdout);
        else if (step)
            JsonRenderer.WriteValue(new { file, bodies, warnings = written }, stdout);
        else
            JsonRenderer.WriteValue(new { file, triangles = (content!.Length - 84) / 50, warnings = written }, stdout);
        return ExitApplied;
    }

    private static int ExportFailure(TextWriter stdout, ErrorDetail error)
    {
        JsonRenderer.WriteValue(new { error = new { code = error.Code, message = error.Message } }, stdout);
        return ExitRejected;
    }

    private static int AssetResult(TextWriter stdout, string? name, long size, ErrorDetail? error)
    {
        if (error is not null)
        {
            JsonRenderer.WriteValue(new { error = new { code = error.Code, message = error.Message } }, stdout);
            return ExitRejected;
        }

        JsonRenderer.WriteValue(new { asset = name, size }, stdout);
        return ExitApplied;
    }

    private static async Task<int> Apply(
        string[] args,
        TextWriter stdout,
        TextWriter stderr,
        CancellationToken ct,
        BackendOptions backend)
    {
        if (args.Length == 0)
            return InvalidUsage(stderr, "apply requires a command name.");

        var name = args[0];
        // Finding E17 of the codebase review of 2026-09-30, part 9 (register entry R-0028, TASK-0481): the name comes first, and
        // an option in its place is a usage error. Until TASK-0481 'apply --kind part CreateBox' took '--kind' as the name and gave
        // E-CMD-UNKNOWN with the exit code 1.
        if (name.StartsWith("--", StringComparison.Ordinal))
            return InvalidUsage(stderr, $"apply requires the command name before the options; '{name}' is an option.");
        Dictionary<string, string> parameters;
        string kind;
        string folder;
        try
        {
            (kind, folder, var rest) = Options(args[1..]);
            parameters = ArgParser.ParseParams(rest);
        }
        catch (ArgParseException ex)
        {
            return InvalidUsage(stderr, ex.Message);
        }

        // Per ADR-0016: find the handler, bind the parameters, then let the
        // handler build its command. No command name appears in this file.
        // Finding E37 of the codebase review of 2026-10-08 (TASK-0137): the session came first, so
        // with no native library a misspelled command gave the exit code 3 and not E-CMD-UNKNOWN.
        // The catalog needs no backend, so the name and the parameters come before the backend.
        var (commands, _) = Catalog();
        if (!commands.TryFind(name, DefaultSchemaVersion, out var handler))
        {
            // No sentinel command: produce the Rejected result client-side.
            // CommandBus.Apply requires a concrete Command; constructing one
            // for an unknown name would itself be the sentinel we are forbidden.
            JsonRenderer.WriteCommandResult(
                UnknownCommand(name),
                stdout);
            return ExitRejected;
        }

        var bound = ParameterBinder.Bind(handler.Parameters, AsRaw(parameters));
        if (!bound.IsSuccess)
            return InvalidUsage(stderr, bound.FirstMessage);

        var command = handler.Create(
            new CommandInput(bound.Values!, Guid.NewGuid(), ExpectedDocumentVersion: null));

        var session = BuildSession(backend, stderr, kind, folder);
        if (session is null)
            return ExitBackendUnavailable;

        var result = await session.Apply(command, ct).ConfigureAwait(false);

        JsonRenderer.WriteCommandResult(result, stdout);
        return result.Status == CommandStatus.Applied ? ExitApplied : ExitRejected;
    }

    private static async Task<int> Query(
        string[] args,
        TextWriter stdout,
        TextWriter stderr,
        CancellationToken ct,
        BackendOptions backend)
    {
        if (args.Length == 0)
            return InvalidUsage(stderr, "query requires a query name.");

        var name = args[0];
        // Finding E17 of the codebase review of 2026-09-30, part 9 (register entry R-0028, TASK-0481): the name comes first, and
        // an option in its place is a usage error. Until TASK-0481 'query --kind part GetBodies' took '--kind' as the name and gave
        // E-QRY-UNKNOWN with the exit code 1.
        if (name.StartsWith("--", StringComparison.Ordinal))
            return InvalidUsage(stderr, $"query requires the query name before the options; '{name}' is an option.");
        Dictionary<string, string> parameters;
        string kind;
        string folder;
        try
        {
            (kind, folder, var rest) = Options(args[1..]);
            parameters = ArgParser.ParseParams(rest);
        }
        catch (ArgParseException ex)
        {
            return InvalidUsage(stderr, ex.Message);
        }

        // Per ADR-0016: same three steps as Apply. No query name appears here.
        var (_, queries) = Catalog();
        if (!queries.TryFind(name, DefaultSchemaVersion, out var handler))
        {
            var unknown = new QueryResult<object>(
                QueryName: name,
                AsOfDocumentVersion: 0,
                Result: null,
                Diagnostics: Array.Empty<Diagnostic>(),
                Error: new ErrorDetail(
                    DiagnosticCodes.QueryUnknown,
                    $"No handler registered for query '{name}'."),
                DurationMs: 0);
            JsonRenderer.WriteQueryResult(unknown, stdout);
            return ExitRejected;
        }

        var bound = ParameterBinder.Bind(handler.Parameters, AsRaw(parameters));
        if (!bound.IsSuccess)
            return InvalidUsage(stderr, bound.FirstMessage);

        var query = handler.Create(new QueryInput(bound.Values!, Guid.NewGuid()));

        var session = BuildSession(backend, stderr, kind, folder);
        if (session is null)
            return ExitBackendUnavailable;

        // The CLI holds each result as an object and writes its fields as JSON,
        // so a new query needs no change here (ADR-0018 item 7, TASK-0028).
        // Until TASK-0028 the CLI read each result as an Aabb.
        var typed = await session.Query<object>(query, ct).ConfigureAwait(false);
        JsonRenderer.WriteQueryResult(typed, stdout);
        return typed.Error is null ? ExitApplied : ExitRejected;

    }

    private static IReadOnlyDictionary<string, object?> AsRaw(Dictionary<string, string> parameters)
    {
        var raw = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var (key, value) in parameters)
            raw[key] = value;
        return raw;
    }

    // The handlers of HandlerCatalog with no backend, so that the name and the parameters are
    // checked before the backend loads (E37). The session holds the same catalog.
    private static (CommandRegistry Commands, QueryRegistry Queries) Catalog()
    {
        var commands = new CommandRegistry();
        var queries = new QueryRegistry();
        HandlerCatalog.RegisterAll(commands, queries);
        return (commands, queries);
    }

    private static CommandResult UnknownCommand(string name) => new(
        CommandId: Guid.NewGuid(),
        CommandName: name,
        Status: CommandStatus.Rejected,
        AppliedAtSeq: null,
        DocumentVersion: 0,
        Outputs: Outputs.Empty,
        Diagnostics: Array.Empty<Diagnostic>(),
        Error: new ErrorDetail(
            DiagnosticCodes.CommandUnknown,
            $"No handler registered for command '{name}'."),
        DurationMs: 0);

    // Every registered handler comes from HandlerCatalog per ADR-0016, so the
    // CLI, the HTTP host and the canonical replay gate use one set. The CLI has
    // one caller and one command, and it still uses the session, so that each
    // host reaches the engine in the same way (TASK-0034).
    //
    // The CLI requires the native backend (TASK-0036). When its library does not
    // load, the CLI writes E-GEOM-BACKEND-INIT and stops before the command, with
    // the exit code 3. Until TASK-0036 it took the managed backend with no message,
    // which holds boxes only, and anti-objective 9 refuses that silent fallback.
    // The one-shot process reclaims the native backend on exit. This choice stays
    // here, because only a composition root may name Engine.Geometry.Manifold.
    // ADR-0071 item 4 (phase P8b1, TASK-0202): --kind assembly makes the one-shot Document of apply and query an assembly;
    // with no --kind it is a part. Finding E171 (TASK-0263): --folder names the store of the assets, as "asset" has it.
    // Each option comes one time, in any order, before the first --param.
    private static (string Kind, string Folder, string[] Others) Options(string[] args)
    {
        string? kind = null;
        string? folder = null;
        var at = 0;
        while (at < args.Length && args[at] is "--kind" or "--folder")
        {
            var option = args[at];
            if ((option == "--kind" ? kind : folder) is not null)
                throw new ArgParseException($"'{option}' comes one time only.");
            if (at + 1 >= args.Length || args[at + 1].Length == 0)
                throw new ArgParseException(option == "--kind" ? $"'--kind' requires '{Document.Part}' or '{Document.Assembly}'." : "--folder requires a path.");
            var value = args[at + 1];
            if (option == "--kind")
            {
                if (value is not (Document.Part or Document.Assembly))
                    throw new ArgParseException($"'--kind' requires '{Document.Part}' or '{Document.Assembly}'.");
                kind = value;
            }
            else
            {
                folder = ValidFolder(value) ?? throw new ArgParseException($"--folder requires a valid path; '{value}' is not one.");
            }

            at += 2;
        }

        return (kind ?? Document.Part, folder ?? AssetStore.Default, args[at..]);
    }

    // The review of Codex of v0.250 (TASK-0272): a blank folder, or one that is not a path, is a usage error; until TASK-0272
    // it reached Path.GetFullPath in the store, and the exception ended the program.
    private static string? ValidFolder(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        try
        {
            _ = Path.GetFullPath(value);
            return value;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }

    private static DocumentSession? BuildSession(BackendOptions options, TextWriter stderr, string kind, string folder)
    {
        IGeometryBackend backend;
        if (options.UseManagedBackend)
        {
            backend = new InProcessMeshBackend();
        }
        else if (options.IsNativeAvailable())
        {
            backend = new ManifoldGeometryBackend();
        }
        else
        {
            stderr.WriteLine($"{DiagnosticCodes.GeomBackendInit}: {ManifoldGeometryBackend.UnavailableReason()}");
            return null;
        }

        // ADR-0083 item 2 (TASK-0258): the store of the account, which the import of an STL file reads.
        return new DocumentSession(EngineHosting.CreateDefault(backend, kind: kind, assets: new AssetStore(folder)));
    }

    // The CLI dispatches by name only. It has no argument for a schema
    // version, therefore it asks for version 1. A second version of a command
    // needs a CLI argument; see ADR-0016 "Next".
    private const int DefaultSchemaVersion = 1;
}

// The backend of the command line. A person has one choice: the native backend,
// or a stop with E-GEOM-BACKEND-INIT. A test can select the managed backend, and a
// test can replace the probe to show the stop (TASK-0036). Neither choice is in the
// usage text, and neither has an argument.
internal sealed record BackendOptions(bool UseManagedBackend, Func<bool> IsNativeAvailable)
{
    public static BackendOptions Native { get; } = new(false, ManifoldGeometryBackend.IsNativeAvailable);

    public static BackendOptions ManagedForTests { get; } = new(true, () => false);
}
