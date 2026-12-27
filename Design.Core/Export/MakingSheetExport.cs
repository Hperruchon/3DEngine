using System.Globalization;
using System.Text;
using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Fits;
using Design.Contracts.Making;
using Design.Contracts.Sketch;
using Design.Contracts.Strength;
using Design.Core.Commands;
using Design.Core.Data;
using Design.Core.Queries;
using Design.Values;

namespace Design.Core.Export;

// ADR-0817 item 5 (row B7.6, TASK-1647): the text sheet that goes with the files. A line with no answer says "not verified", and never "good". It reads
// the Document when it is made and does not keep it.
internal sealed class MakingSheetExport
{

    private readonly bool _french;
    private readonly Dictionary<Guid, string> _names;
    private readonly Dictionary<Guid, DataSheetRecord> _sheets;
    private readonly Dictionary<Guid, StrengthCheckRecord> _checks;
    private readonly HashSet<Guid> _meshes;
    private readonly List<Guid> _bought;

    public MakingSheetExport(Document document, string language, IEnumerable<BodyRecord> bought)
    {
        _french = language != MakingFiles.English;
        _names = document.Bodies.ToDictionary(body => body.Handle.Id, body => string.IsNullOrWhiteSpace(body.Name) ? $"{Say("pièce", "part")} {body.Handle.Id.ToString("N")[..8]}" : body.Name);
        _sheets = DataSheetResults.All(document).ToDictionary(sheet => sheet.Id);
        _checks = ((IDocumentView)document).Records<StrengthCheckRecord>().ToDictionary(check => check.Id);
        _meshes = [.. document.Bodies.Where(body => !body.HasExactSolid()).Select(body => body.Handle.Id)];
        _bought = [.. bought.Select(body => body.Handle.Id)];
    }

    public string? HashOf(Guid? sheet) => sheet is { } id && _sheets.TryGetValue(id, out var found) ? found.Hash : null;

    // A line with the word "refused" names this body.
    public bool IsRefused(MakingCheckInfo info, Guid body)
        => info.Parts.Any(part => part.BodyId == body && (Refused(part.Plate.Verdict) || Refused(part.Wall.Verdict)))
            || info.Lines.Any(line => Refused(line.Verdict) && (line.BodyIdA == body || line.BodyIdB == body || line.SurfaceBodyId == body))
            || info.Catches.Any(line => Refused(line.Verdict) && _checks.GetValueOrDefault(line.StrengthCheckId) is { } check && (check.BodyId == body || check.OtherBodyId == body));

    private static bool Refused(string verdict) => Verdicts.Of(verdict) == Verdict.Refused;

    public string Text(string? project, long version, IReadOnlyList<(MadePiece Piece, MakingFiles.Part Part, PlateFace? Plate)> pieces, MakingCheckInfo? info, ErrorDetail? error)
    {
        var text = new StringBuilder();
        void Line(string line = "") => text.Append(line).Append("\r\n");
        void Title(string french, string english)
        {
            Line();
            Line(Say(french, english).ToUpperInvariant());
        }

        Line(Say("Fiche de fabrication", "Sheet to make the parts").ToUpperInvariant());
        Line(Say($"Projet : {project ?? "projet"}, version {version}", $"Project: {project ?? "project"}, version {version}"));
        Line(Say("Toutes les longueurs sont en millimètres.", "All lengths are in millimetres."));

        // A part with no file is not verified, whatever the checks say.
        var whole = Word(info is null ? null : Verdicts.Token(Verdicts.Worst([Verdicts.Of(info.Verdict), .. pieces.Where(item => item.Piece.Error is not null).Select(_ => Verdict.NotVerified)])));
        Line(Say($"Mot de l'ensemble : {whole}", $"Word of the whole: {whole}"));
        if (info is null)
            Line(Say($"Les contrôles n'ont pas donné de réponse ({error?.Code}). Rien n'est vérifié.", $"The checks gave no answer ({error?.Code}). Nothing is verified."));

        var open = new List<string>();
        Title("Pièces à faire", "Parts to make");
        if (pieces.Count == 0)
            Line(Say("Aucune pièce à faire.", "No part to make."));
        for (var i = 0; i < pieces.Count; i++)
        {
            var (piece, part, plate) = pieces[i];
            var (name, making) = (_names[piece.Bodies[0]], part.Making);
            Line();
            Line($"{i + 1}. {name}{(piece.Bodies.Count == 1 ? "" : Say($" : à faire {piece.Bodies.Count} fois", $": make {piece.Bodies.Count}"))}");
            if (piece.Refused)
                Line(Say("   REFUSÉ : les fichiers existent, mais la pièce a un défaut. Il est écrit plus bas.", "   REFUSED: the files exist, but the part has a fault. It is written below."));
            Line(Say("   Fichiers : ", "   Files: ") + string.Join(", ", new[] { piece.Stl, piece.Step }.OfType<string>().DefaultIfEmpty(Say("aucun", "none"))));
            foreach (var body in part.Bodies.Where(body => body.Fault is not null))
            {
                Line(Say($"   La forme de {_names[body.Handle.Id]} a l'erreur {body.Fault!.Code}. Le fichier STL montre un état plus ancien de la pièce.",
                    $"   The shape of {_names[body.Handle.Id]} has the error {body.Fault!.Code}. The STL file shows an older state of the part."));
                open.Add(Say($"{_names[body.Handle.Id]} : la forme a une erreur", $"{_names[body.Handle.Id]}: the shape has an error"));
            }

            if (piece.Error is { } noStl)
                Line(Say($"   Pas de fichier STL : {Why(noStl)}.", $"   No STL file: {Why(noStl)}."));
            if (part.NoStep is { } noStep)
                Line(_meshes.Contains(piece.Bodies[0]) ? Say("   STL seulement : la pièce vient d'un fichier STL, sans faces exactes.", "   STL only: the part comes from an STL file, with no exact faces.")
                    : Say($"   Pas de fichier STEP : {Why(noStep)}.", $"   No STEP file: {Why(noStep)}."));
            Line(Say("   Procédé : ", "   Process: ") + Sheet(making?.ProcessId));
            Line(Say("   Matière : ", "   Material: ") + Sheet(making?.MaterialId) + (making?.Filling is not { } filling ? "" : filling == MakingRecord.Full ? Say(", pièce pleine", ", full part")
                : Say($", remplie à {filling} %", $", filling {filling} %")));
            if (part.Made.Layered)
            {
                Line(Say("   Face sur le plateau : ", "   Face on the plate: ") + (plate?.Face is { } face
                    ? Named(face) + (plate.Calculated ? Say(" (choisie par l'app)", " (chosen by the app)") : Say(" (choisie par une personne)", " (chosen by a person)"))
                    : part.Made.Down is not null ? Say("la direction est choisie, et aucune face plate n'est connue dessous", "the direction is chosen, and no flat face is known there")
                    : Say("pas vérifié. Le fichier garde le sens du dessin", "not verified. The file keeps the direction of the drawing")));
                if (plate?.Face is null)
                    open.Add(Say($"{name} : la face sur le plateau", $"{name}: the face on the plate"));
            }

            Layers(info, piece.Bodies, making, Line);
            foreach (var body in piece.Bodies)
            {
                var check = info?.Parts.FirstOrDefault(other => other.BodyId == body);
                var which = piece.Bodies.Count == 1 ? "" : $" ({_names[body]})";
                Answer(Say($"   Taille et plateau{which} : ", $"   Size and plate{which}: "), check?.Plate.Verdict, check?.Plate.Reason, check?.Plate.Missing,
                    check?.Plate is { Length: { } length, Width: { } width, Height: { } height } ? $"{Number(length)} x {Number(width)} x {Number(height)}" : null, name);
                Answer(Say($"   Murs{which} : ", $"   Walls{which}: "), check?.Wall.Verdict, check?.Wall.Reason, check?.Wall.Missing, check?.Wall is not { Thickness: { } thick } ? null
                    : check.Wall.Limit is { } limit ? Say($"{Number(thick)}, il faut {Number(limit)}", $"{Number(thick)}, limit {Number(limit)}") : Number(thick), name);
                if (check?.InAir is { Area: > 0 and var area })
                    Line(Say($"   Surface dans le vide : {Number(area)} mm²", $"   Surface in the air: {Number(area)} mm²"));
            }
        }

        Title("Jeux entre les pièces", "Gaps between the parts");
        foreach (var line in info?.Lines ?? [])
        {
            var pair = string.Join(Say(" et ", " and "), new[] { line.BodyIdA, line.BodyIdB }.OfType<Guid>().Select(Name).DefaultIfEmpty(Say("un jeu", "a gap")));
            var numbers = line.Worst is { } worst ? Say($"le jeu fabriqué va de {Number(worst.Low)} à {Number(worst.High)}", $"the made gap goes from {Number(worst.Low)} to {Number(worst.High)}")
                : line.TotalGap is { } gap ? Say($"le jeu dessiné est {Number(gap)}", $"the drawn gap is {Number(gap)}") : null;
            Answer($"- {pair}, {(line.Function is { } function ? Text(function) : Say("sans fonction", "no function"))}{Say(" : ", ": ")}", line.Verdict,
                line.Reason == MakingReason.Drawing ? line.DrawnReason ?? line.Reason : line.Reason, line.Missing, numbers, pair);
            if (line.SurfaceBodyId is { } surface)
                Line(Say($"   Une face de {Name(surface)} est dans le vide.", $"   A face of {Name(surface)} is in the air."));
            if (line.NotCounted is { } left)
                open.Add($"{pair}{Say(" : ", ": ")}{Text(left)}");
        }

        if (info is not { Lines.Count: > 0 })
            Line(Say("Aucun jeu vérifié.", "No gap is verified."));

        foreach (var (made, i) in (info?.Catches ?? []).Select((made, i) => (made, i)))
        {
            if (i == 0)
                Title("Languettes", "Catches");
            var check = _checks.GetValueOrDefault(made.StrengthCheckId);
            var name = check?.Name ?? Say("languette", "catch");
            Answer($"- {name}{Say(" : ", ": ")}", made.Verdict, made.Reason, made.Missing, null, name);
            open.AddRange(made.Supposes.Concat(made.NotCounted is { } left ? [left] : []).Select(word => $"{name}{Say(" : ", ": ")}{Text(word)}"));
        }

        if (_bought.Count > 0)
        {
            Title("Pièces achetées, sans fichier", "Bought parts, with no file");
            foreach (var body in _bought)
                Line($"- {_names[body]}");
        }

        Title("Ce qui n'est pas vérifié", "What is not verified");
        if (info is not null && info.Parts.Any(part => part.Plate.NotCounted is not null))
            open.Add(Text(PlateLineNotCounted));
        foreach (var line in open.Append(Say("la mesure des pièces après la fabrication", "the measure of the parts after they are made")).Distinct())
            Line($"- {line}");

        Title("Sources", "Sources");
        var used = pieces.SelectMany(piece => new[] { piece.Part.Making?.ProcessId, piece.Part.Making?.MaterialId }).OfType<Guid>().Distinct().Where(_sheets.ContainsKey).Select(id => _sheets[id]).ToList();
        foreach (var sheet in used)
            Line($"- {sheet.Name} ({sheet.Key}, {sheet.Version}){Say(" : ", ": ")}{string.Join(" ; ", DataValues.InEffect(sheet).Select(value => value.Source).Distinct())}");
        if (used.Count == 0)
            Line(Say("Aucune fiche de procédé ou de matière.", "No sheet of a process or of a material."));
        return text.ToString();

        // One answer. An answer that does not exist, or a word that is not known, is "not verified".
        void Answer(string start, string? verdict, string? reason, IReadOnlyList<MissingValue>? missing, string? numbers, string subject)
        {
            var lacks = missing is { Count: > 0 } ? Say("il manque ", "missing: ") + string.Join(", ", missing.Select(value => $"{Text(value.Key)}{Say(" pour ", " for ")}{Name(value.BodyId)}").Distinct()) : null;
            Line(start + string.Join(Say(" ; ", "; "), new[] { Word(verdict), numbers, reason is null ? null : Text(reason), lacks }.OfType<string>()));
            if (verdict is null || Verdicts.Of(verdict) == Verdict.NotVerified)
                open.Add($"{subject}{Say(" : ", ": ")}{(reason is null ? Say("pas de réponse", "no answer") : Text(reason))}");
        }
    }

    // The thickness of the layers that works for each gap of the part, or the one of its process.
    private void Layers(MakingCheckInfo? info, IReadOnlyList<Guid> bodies, MakingRecord? making, Action<string> line)
    {
        var lines = info?.Lines.Where(gap => gap.Layers.Count > 0 && (bodies.Contains(gap.BodyIdA ?? Guid.Empty) || bodies.Contains(gap.BodyIdB ?? Guid.Empty))).ToList() ?? [];
        if (lines.Count > 0)
        {
            var good = lines.Select(gap => gap.Layers.Where(layer => Verdicts.Of(layer.Verdict) == Verdict.Good).Select(layer => layer.Layer)).Aggregate((first, second) => first.Intersect(second)).ToList();
            line(Say("   Épaisseur de couche qui marche : ", "   Thickness of the layers that works: ") + (good.Count == 0 ? Say("aucune", "none") : string.Join(Say(" ou ", " or "), good.Select(Number))));
        }
        else if (making?.ProcessId is { } id && _sheets.TryGetValue(id, out var sheet) && DataValues.InEffect(sheet).FirstOrDefault(value => value is { Key: "layer", Condition: null }) is { } layer)
        {
            line(Say("   Épaisseur de couche du procédé : ", "   Thickness of the layers of the process: ")
                + (layer.Value is { } value ? Text(value) : Say($"de {layer.Low} à {layer.High}", $"from {layer.Low} to {layer.High}").Replace('.', _french ? ',' : '.')));
        }
    }

    private const string PlateLineNotCounted = "border around the part";

    private string Say(string french, string english) => _french ? french : english;

    private string Name(Guid body) => _names.GetValueOrDefault(body) ?? body.ToString("D");

    private string Sheet(Guid? id) => id is { } sheet && _sheets.TryGetValue(sheet, out var found) ? found.Name : Say("pas choisi, donc pas vérifié", "not chosen, so not verified");

    private string Named(DatumReference face) => _french ? $"« {face.Element} »" : $"\"{face.Element}\"";

    private string Why(ErrorDetail error) => error.Code switch
    {
        DiagnosticCodes.ExportMeshOpen => Say("ses triangles laissent un trou", "its triangles leave a hole"),
        DiagnosticCodes.ExportMeshDegenerate => Say("un triangle n'a pas de surface", "a triangle has no area"),
        DiagnosticCodes.ExportRange or DiagnosticCodes.ExportTooLarge => Say("la pièce est trop grande pour ce fichier", "the part is too large for this file"),
        _ => Say("la forme ne se calcule pas", "the shape cannot be calculated"),
    } + $" ({error.Code})";

    private string Number(double value) => Text(value.ToString("0.####", CultureInfo.InvariantCulture));

    private string Word(string? verdict) => Verdicts.Of(verdict ?? "") switch
    {
        Verdict.Good => Say("bon", "good"),
        Verdict.Depends => Say("ça dépend", "it depends"),
        Verdict.Refused => Say("refusé", "refused"),
        _ => Say("pas vérifié", "not verified"),
    };

    // A number, or a word of the checks. A word with no text shows as it is.
    private string Text(string word)
        => Words.TryGetValue(word, out var texts) ? _french ? texts.French : texts.English
            : _french && word.All(sign => char.IsAsciiDigit(sign) || sign is '.' or '-') ? word.Replace('.', ',') : word;

    internal static IReadOnlyDictionary<string, (string French, string English)> Words { get; } = new Dictionary<string, (string, string)>
    {
        [FitRecord.Rest] = ("poser", "rest"),
        [FitRecord.SlideFine] = ("glisser précis", "slide, fine"),
        [FitRecord.SlideWide] = ("glisser large", "slide, wide"),
        [FitRecord.TurnFine] = ("tourner précis", "turn, fine"),
        [FitRecord.TurnWide] = ("tourner large", "turn, wide"),
        [FitRecord.Center] = ("centrer", "center"),
        [FitRecord.DropIn] = ("entrer facilement", "drop in"),
        [FitRecord.Press] = ("serrer", "press"),
        [FitRecord.LockTurn] = ("bloquer la rotation", "lock the turn"),
        [FitRecord.NeverTouch] = ("ne jamais toucher", "never touch"),

        [MakingReason.NoProcess] = ("aucun procédé choisi", "no process is chosen"),
        [MakingReason.ValueMissing] = ("une valeur manque", "a value is missing"),
        [MakingReason.NotConfirmed] = ("une valeur n'est pas confirmée", "a value is not confirmed"),
        [MakingReason.Guessed] = ("une valeur est supposée", "a value is supposed"),
        [MakingReason.Drawing] = ("le jeu dessiné décide", "the drawn gap decides"),
        [MakingReason.NoRule] = ("l'app n'a pas de règle pour cette fonction", "the app has no rule for this function"),
        [MakingReason.Tilted] = ("le jeu est penché", "the gap is tilted"),
        [MakingReason.LayersDecide] = ("l'épaisseur des couches décide", "the thickness of the layers decides"),
        [MakingReason.FixedLayers] = ("toutes les couches ont la même épaisseur", "all layers have one thickness"),
        [MakingReason.NoPlateFace] = ("aucune face plate connue sur le plateau", "no flat face is known on the plate"),
        [MakingReason.AcrossLayers] = ("la languette n'est pas à plat dans les couches", "the arm does not lie flat in the layers"),
        [MakingReason.Catch] = ("le contrôle de la languette dit pourquoi", "the check of the catch says why"),
        [MakingReason.PartsDecide] = ("les pièces fabriquées décident", "the made parts decide"),
        [MakingReason.LongSize] = ("la pièce est plus longue que les pièces mesurées", "the size is longer than the measured parts"),
        [MakingReason.MeasuredErrors] = ("les erreurs mesurées sont plus grandes que le jeu permis", "the measured errors are larger than the range"),
        [MakingReason.OutOfRange] = ("les erreurs de fabrication sont plus grandes que ce qui est permis", "the errors of the process are larger than the range"),
        [MakingReason.SurfaceInAir] = ("une surface s'imprime dans le vide", "a surface is printed in the air"),
        [MakingReason.TooHigh] = ("trop haut pour la machine", "too high for the machine"),
        [MakingReason.TooLarge] = ("trop grand pour le plateau", "too large for the plate"),
        [MakingReason.ClosedCorner] = ("un coin du plateau est interdit", "a corner of the plate is closed"),
        [MakingReason.TurnThePart] = ("tourner la pièce sur le plateau", "turn the part on the plate"),
        [MakingReason.NoTurnFound] = ("l'app n'a pas trouvé de sens où la pièce entre", "the app found no turn that fits"),
        [MakingReason.NearLimit] = ("trop près de la limite", "too near the limit"),
        [MakingReason.ThinWall] = ("un mur est trop mince", "a wall is too thin"),
        [MakingReason.NoOppositeSide] = ("un mur n'a pas d'autre côté", "a wall has no opposite side"),
        [MakingReason.SearchStopped] = ("la recherche n'est pas allée au bout", "the search did not reach its end"),

        [FitReason.TooTight] = ("trop serré", "too tight"),
        [FitReason.TooWide] = ("trop large", "too wide"),
        [FitReason.Overlap] = ("les deux pièces sont au même endroit", "the two parts are at one place"),
        [FitReason.NoFunction] = ("personne n'a dit ce que doit faire le jeu", "nobody said what the gap must do"),
        [FitReason.Contact] = ("les pièces se touchent, et personne n'a dit pourquoi", "the parts touch, and nobody said why"),
        [FitReason.EdgeOrPoint] = ("contact par une arête ou un point", "contact on an edge or a point"),
        [FitReason.MeshBody] = ("une pièce vient d'un fichier STL, sans faces exactes", "a part comes from an STL file, with no exact faces"),
        [FitReason.FreeForm] = ("une pièce est une forme libre, sans faces exactes", "a part is a free form, with no exact faces"),
        [FitReason.LostFace] = ("une face n'existe plus", "a face does not exist now"),
        [FitReason.FaceOnTwoBodies] = ("une face est sur deux pièces", "a face is on two parts"),
        [FitReason.OneBody] = ("les deux faces sont sur une seule pièce", "the two faces are on one part"),
        [FitReason.BodyFault] = ("la forme de la pièce a une erreur", "the shape of the part has an error"),
        [FitReason.RoundFace] = ("une face est ronde", "a face is round"),
        [FitReason.NoRadius] = ("une face ronde n'a pas un seul rayon", "a round face has no known radius"),
        [FitReason.NotWhole] = ("une face ronde ne fait pas le tour", "a round face is not a whole turn"),
        [FitReason.NoOppositeFace] = ("il manque la face opposée", "the opposite face is missing"),
        [FitReason.NotParallel] = ("les faces ne sont pas parallèles", "the faces are not parallel"),
        [FitReason.NotFacing] = ("les faces ne sont pas l'une devant l'autre", "the faces are not in front of each other"),
        [FitReason.NotASlot] = ("les faces ne forment pas une pièce dans une rainure", "the faces are not a slot and a part"),
        [FitReason.NoRange] = ("l'app n'a pas de limites pour cette taille", "the app has no range for this size"),
        [FitReason.NotInLine] = ("les axes ne sont pas alignés", "the axes are not in line"),
        [FitReason.HoldNotCalculated] = ("la tenue n'est pas calculée", "the hold is not calculated"),
        [FitReason.TurnNotCalculated] = ("la rotation n'est pas calculée : il faut deux formes à côtés plats, avec le même nombre de côtés, et un jeu assez petit", "the turn is not calculated: it needs two forms with flat sides, the same number of sides, and a gap that is small enough"),
        [FitReason.JointOpen] = ("une articulation est ouverte : fermez-la pour vérifier", "a joint is open: close it to check"),
        [FitReason.DeclaredOverlap] = ("quelqu'un a permis que les pièces entrent l'une dans l'autre", "a person permitted this overlap"),
        [FitReason.HiddenPart] = ("un morceau peut entrer dans le bord du trou", "a part can be hidden by the facets of the hole"),
        [FitReason.RoundFaceNear] = ("une face ronde est tout près", "a round face is near"),
        [FitReason.NearerPlace] = ("les pièces sont plus proches à un autre endroit", "another place is nearer"),
        [FitReason.WorkLimit] = ("trop de travail pour l'app", "too much work for the app"),

        ["the travel"] = ("la course", "the travel"),
        ["the turn"] = ("la rotation", "the turn"),
        ["the way in"] = ("le chemin d'entrée", "the way in"),
        ["the movement"] = ("le mouvement", "the movement"),
        ["the corners"] = ("les coins de la poche", "the corners of the pocket"),
        [PlateLineNotCounted] = ("le bord que le logiciel d'impression ajoute autour de la pièce", "the border that the print software adds around the part"),
        ["things that lie on the lid"] = ("ce qui est posé sur le couvercle", "the things that lie on the lid"),
        [CatchWords.LibraryFriction] = ("le frottement est celui de la bibliothèque", "the friction comes from the library"),

        ["process"] = ("le procédé", "the process"),
        ["material"] = ("la matière", "the material"),
        ["down"] = ("la face sur le plateau", "the face on the plate"),
        ["error for this size"] = ("l'erreur du procédé pour cette taille", "the error of the process for this size"),
        ["firstLayer"] = ("la première couche", "the first layer"),
        ["layer"] = ("l'épaisseur de couche", "the thickness of the layers"),
        ["line"] = ("la largeur du trait", "the width of the line"),
        ["minWall"] = ("le mur le plus mince", "the thinnest wall"),
        [MadePart.DropKey] = ("l'affaissement dans le vide", "the drop in the air"),
        ["plateX"] = ("la longueur du plateau", "the length of the plate"),
        ["plateY"] = ("la largeur du plateau", "the width of the plate"),
        ["cornerX"] = ("le coin interdit du plateau en longueur", "the forbidden corner of the plate in length"),
        ["cornerY"] = ("le coin interdit du plateau en largeur", "the forbidden corner of the plate in width"),
        ["plateZ"] = ("la hauteur de la machine", "the height of the machine"),
        ["insideLow"] = ("la plus petite erreur des trous", "the low error of the holes"),
        ["insideHigh"] = ("la plus grande erreur des trous", "the high error of the holes"),
        ["outsideLow"] = ("la plus petite erreur de l'extérieur", "the low error of the outside"),
        ["outsideHigh"] = ("la plus grande erreur de l'extérieur", "the high error of the outside"),
        ["gradeBestInside"] = ("la meilleure précision des trous", "the best grade of the holes"),
        ["gradeWorstInside"] = ("la moins bonne précision des trous", "the worst grade of the holes"),
        ["gradeBestOutside"] = ("la meilleure précision de l'extérieur", "the best grade of the outside"),
        ["gradeWorstOutside"] = ("la moins bonne précision de l'extérieur", "the worst grade of the outside"),
    };
}
