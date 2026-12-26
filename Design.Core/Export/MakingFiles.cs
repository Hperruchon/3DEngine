using System.Security.Cryptography;
using System.Text;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Making;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Values;

namespace Design.Core.Export;

// One file to make a part, or the sheet.
public sealed record MadeFile(string Name, byte[] Content);

// One part to make. Bodies holds the body of the file and each body that is the same part. Stl is the name of its file, or null when it has none, and
// Error then says why. Shape is the key of its shape and Values the values of its making that can change the file. Hash is the SHA-256 of its triangles.
public sealed record MadePiece(IReadOnlyList<Guid> Bodies, string? Stl, string? Step, ErrorDetail? Error, bool Refused, Guid Shape, string Values, string? Hash);

// What the triangles of the file of a part come from. The values are those of MadePiece.
public sealed record MadeKey(Guid Body, Guid Shape, string Values);

// The files to make the parts of one project. Folder is the name of the project and of its version, without the end of a file name.
public sealed record MadeFiles(string Folder, IReadOnlyList<MadeFile> Files, IReadOnlyList<MadePiece> Pieces);

// ADR-0817 (row B7.6, TASK-1647): the files to make the parts of a project: for each part one STL file in its print position and one STEP file, and one
// text sheet. A part with a bad word or with a fault keeps its files, and its name and the sheet say it.
public static class MakingFiles
{
    // The mark in the name of a file whose part has the word "refused" or a fault.
    public const string RefusedMark = "_refuse";

    // The language of the sheet.
    public const string French = "fr", English = "en";

    private const int MaximumName = 100, MaximumProject = 40;

    // The plain letters of U+00C0 to U+00FF. A point is a sign with its own rule.
    private const string Simple = "AAAAAA.CEEEEIIIIDNOOOOO.OUUUUY..aaaaaa.ceeeeiiiidnooooo.ouuuuy.y";

    internal sealed record Part(List<BodyRecord> Bodies, MadePart Made, MakingRecord? Making, Tessellation? Mesh, ErrorDetail? NoMesh, byte[]? Step, ErrorDetail? NoStep);

    // It reads the Document and the triangles now. The function that it gives does the long work and reads neither.
    public static Func<CancellationToken, MadeFiles> Begin(IDocumentView view, IGeometryBackend backend, string? project, string language, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(backend);
        var document = SectionView.Live(view);
        var ops = backend.TryGet<ITessellationOps>();
        var live = LogOrder.Bodies(document).Where(body => body.RoleOrPrint == BodyRecord.Print).ToList();
        var made = live.ToDictionary(body => body.Handle.Id, body => MadePart.Of(document, body, null));
        var plates = new PlateFaces(document, backend, made.Values);
        var parts = new List<Part>();
        var known = new Dictionary<(Guid, MakingRecord?, bool), Part>();
        foreach (var body in live.Where(body => !made[body.Handle.Id].Bought))
        {
            ct.ThrowIfCancellationRequested();
            var making = MakingResults.Of(document, body).Making;

            // The body of the record and its mass do not change the part.
            var key = (body.GeometryKey, making is null ? null : making with { BodyId = Guid.Empty, Filling = MakingResults.Number(making.Filling), Mass = null, MassGeometry = null }, body.Fault is null);
            if (known.TryGetValue(key, out var same))
            {
                same.Bodies.Add(body);
                continue;
            }

            var (mesh, noMesh) = Triangles(ops, body);
            var (step, noStep) = StepExport.Write(document, [body]);
            parts.Add(known[key] = new Part([body], made[body.Handle.Id], making, mesh, noMesh, step, noStep));
        }

        var sheet = new MakingSheetExport(document, language, live.Where(body => made[body.Handle.Id].Bought));
        var check = new CheckMakingQueryHandler().Begin(new CheckMakingQuery(), document, backend, ct);
        var version = document.Version;
        return token =>
        {
            var answer = check(token);
            var info = answer.Result as MakingCheckInfo;
            var name = Cut(SimpleName(project, "projet"), MaximumProject);
            var folder = $"{name}_v{version}";
            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var files = new List<MadeFile>();
            var pieces = new List<(MadePiece Piece, Part Part, PlateFace? Plate)>();
            foreach (var part in parts)
            {
                token.ThrowIfCancellationRequested();
                var ids = part.Bodies.Select(body => body.Handle.Id).ToList();
                var refused = part.Bodies.Any(body => body.Fault is not null || (info is not null && sheet.IsRefused(info, body.Handle.Id)));
                var tail = $"_v{version}{(refused ? RefusedMark : "")}";
                var file = Unique(name, SimpleName(part.Bodies[0].Name, "piece"), tail, used);
                var lying = plates.On(part.Made);
                var (stl, hash, error) = part.Mesh is null ? (null, null, part.NoMesh) : Stl(ids[0], PrintPosition.Of(part.Mesh, lying.Down), version);
                if (stl is not null)
                    files.Add(new MadeFile(file + ".stl", stl));
                if (part.Step is not null)
                    files.Add(new MadeFile(file + ".step", part.Step));
                pieces.Add((new MadePiece(ids, stl is null ? null : file + ".stl", part.Step is null ? null : file + ".step", error, refused, part.Bodies[0].GeometryKey,
                    ValuesOf(part.Making, sheet), hash), part, lying.Plate));
            }

            files.Add(new MadeFile(folder + "_fiche.txt", Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sheet.Text(project, version, pieces, info, answer.Error))).ToArray()));
            return new MadeFiles(folder, files, [.. pieces.Select(piece => piece.Piece)]);
        };
    }

    // The words of the sheet for one reason or one missing value, for a page that shows the same check. A word that it does not know comes back as it is.
    public static string WordOf(string word, string language)
        => !MakingSheetExport.Words.TryGetValue(word, out var texts) ? word : language == English ? texts.English : texts.French;

    // The parts that Begin makes, without their triangles. It is fast.
    public static IReadOnlyList<MadeKey> Keys(IDocumentView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        var document = SectionView.Live(view);
        var sheet = new MakingSheetExport(document, French, []);
        return [.. LogOrder.Bodies(document).Where(body => body.RoleOrPrint == BodyRecord.Print && !MadePart.Of(document, body, null).Bought)
            .Select(body => new MadeKey(body.Handle.Id, body.GeometryKey, ValuesOf(MakingResults.Of(document, body).Making, sheet)))];
    }

    private static string ValuesOf(MakingRecord? making, MakingSheetExport sheet) => $"{making?.Down}|{sheet.HashOf(making?.ProcessId)}";

    // An accent that is a sign of its own goes away. A name with letters, digits, spaces and "-" and "_" of ASCII only, so it cannot leave its folder and it is one name on each platform.
    internal static string SimpleName(string? name, string empty)
    {
        var text = new StringBuilder();
        foreach (var letter in (name ?? "").Where(sign => sign is not (>= '\u0300' and <= '\u036F')))
        {
            text.Append(letter switch
            {
                'Œ' => "Oe",
                'œ' => "oe",
                'Æ' => "Ae",
                'æ' => "ae",
                'ß' => "ss",
                'Þ' => "Th",
                'þ' => "th",
                >= 'À' and <= 'ÿ' when Simple[letter - 'À'] != '.' => Simple[letter - 'À'].ToString(),
                _ when char.IsAsciiLetterOrDigit(letter) || letter is ' ' or '-' or '_' => letter.ToString(),
                _ => "-",
            });
        }

        var plain = text.ToString().Trim(' ');
        return plain.Length == 0 ? empty : StlExport.Reserved.Contains(plain) ? "piece-" + plain : plain;
    }

    // Two parts with one name are "Pied" and "Pied-2".
    private static string Unique(string project, string part, string tail, HashSet<string> used)
    {
        var longest = MaximumName - project.Length - 1 - tail.Length - ".step".Length;
        for (var number = 1; ; number++)
        {
            var end = number == 1 ? "" : $"-{number}";
            var name = Cut(part, longest - end.Length) + end;
            if (used.Add(name))
                return $"{project}_{name}{tail}";
        }
    }

    private static string Cut(string text, int length) => text.Length <= length ? text : text[..length].TrimEnd(' ');

    private static (Tessellation? Mesh, ErrorDetail? Error) Triangles(ITessellationOps? ops, BodyRecord body)
    {
        if (ops is null)
            return (null, new ErrorDetail(DiagnosticCodes.GeomCapMissing, "The backend does not implement ITessellationOps, so it gives no triangles for an STL file."));
        try
        {
            return (Placements.Tessellate(ops, body), null);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return (null, new ErrorDetail(DiagnosticCodes.GeomNativeOp, $"The backend gave no triangles of the body '{body.Handle.Id}': {ex.Message}"));
        }
    }

    // The file with the version and the start of the hash of its triangles in the header, and the whole hash.
    private static (byte[]? Content, string? Hash, ErrorDetail? Error) Stl(Guid body, Tessellation mesh, long version)
    {
        if (StlExport.MeshFault(body, mesh) is { } fault)
            return (null, null, fault);
        var (content, error) = StlExport.Bytes([(body, mesh)]);
        if (content is null)
            return (null, null, error);
        var hash = Convert.ToHexStringLower(SHA256.HashData(content.AsSpan(80)));
        Encoding.ASCII.GetBytes($"{StlExport.Header}; v{version}; {hash[..8]}".PadRight(80)).CopyTo(content, 0);
        return (content, hash, null);
    }
}
