using Design.Contracts;
using Design.Contracts.Fits;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Contracts.Sketch;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Kernel;
using Design.Values;

namespace Design.Core.Commands;

// ADR-0298 items 2 to 4 (row B1.1, TASK-0659): the shared fields, checks and results of the commands of a function.
internal static class FitResults
{
    public const int MaxSource = 200;

    // The fields that AddFit and SetFit share.
    public static Dictionary<string, FieldSchema> Fields() => new()
    {
        ["function"] = new("string", Required: true),
        ["faces"] = new("string", Required: true),
        ["minimum"] = new("number", Unit: UnitKinds.Length),
        ["maximum"] = new("number", Unit: UnitKinds.Length),
        ["source"] = new("string"),
    };

    public static IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["fitId"] = new("guid") };

    // Item 4: the class of the table that gives the range of a function, or null: "rest" has the gap 0, and "lock-turn" and
    // "never-touch" have typed limits.
    public static string? ClassOf(string function) => function switch
    {
        FitRecord.SlideFine => FitTable.SlideFine,
        FitRecord.SlideWide or FitRecord.TurnWide or FitRecord.DropIn => FitTable.Wide,
        FitRecord.TurnFine => FitTable.TurnFine,
        FitRecord.Center => FitTable.Center,
        FitRecord.Press => FitTable.Press,
        _ => null,
    };

    public static CommandHandlerResult Success(RecordChange change)
        => CommandHandlerResult.Success(new Outputs(new Dictionary<string, object?> { ["fitId"] = change.Id }), changes: [change]);

    public static CommandHandlerResult Failure(string code, string message) => CommandHandlerResult.Failure(new ErrorDetail(code, message));

    public static IReadOnlyCollection<FitRecord> All(IDocumentView document) => document.Records<FitRecord>();

    public static CommandHandlerResult NotFound(Guid id)
        => Failure(DiagnosticCodes.FitNotFound, $"No function of a gap with id '{id}' exists in the document.");

    // The record of the fields, or the reason of the refusal.
    public static (FitRecord? Fit, string? Fault) Read(Document document, Guid id, string function, string faces, double? minimum, double? maximum, string? source)
    {
        if (!FitRecord.Functions.Contains(function))
            return (null, $"The function '{function}' is not in the list: {string.Join(", ", FitRecord.Functions)} (ADR-0298 item 1).");
        if (LimitFault(function, minimum, maximum, source) is { } limit)
            return (null, limit);

        var names = faces.Split(',');
        if (names.Length is not (2 or 4))
            return (null, $"'faces' gives {names.Length} names, and a function takes 2 or 4 (ADR-0298 item 2).");
        if (function == FitRecord.Rest && names.Length == 4)
            return (null, "The function 'rest' takes two faces (ADR-0298 item 2).");

        var list = new List<(DatumReference Face, Guid Body)>();
        foreach (var name in names)
        {
            var (face, body, fault) = Face(document, name.Trim());
            if (face is null)
                return (null, fault);
            if (list.Any(item => item.Face == face))
                return (null, $"The face '{name.Trim()}' is in the list two times (ADR-0298 item 2).");
            list.Add((face, body));
        }

        if (list[0].Body == list[1].Body)
            return (null, "The two faces are on one body, and a gap is between two bodies (ADR-0298 item 2).");
        if (list.Count == 4 && (list[2].Body != list[0].Body || list[3].Body != list[1].Body))
            return (null, "The third face is not on the body of the first one, or the fourth face is not on the body of the second one (ADR-0298 item 2).");

        var fit = new FitRecord(id, function, list[0].Face, list[1].Face, list.ElementAtOrDefault(2).Face, list.ElementAtOrDefault(3).Face, minimum, maximum, source);
        var same = FacesOf(fit);
        return All(document).FirstOrDefault(other => other.Id != id && FacesOf(other).SetEquals(same)) is { } known
            ? (null, $"The function '{known.Id}' already has these faces (ADR-0298 item 2).")
            : (fit, null);
    }

    private static HashSet<DatumReference> FacesOf(FitRecord fit)
        => new DatumReference?[] { fit.FaceA, fit.FaceB, fit.OppositeA, fit.OppositeB }.OfType<DatumReference>().ToHashSet();

    // Item 3: the typed limits that each function takes.
    private static string? LimitFault(string function, double? minimum, double? maximum, string? source)
    {
        if (minimum is { } a && !double.IsFinite(a) || maximum is { } b && !double.IsFinite(b))
            return "A limit of the gap is not a finite number (ADR-0298 item 3).";
        if (source is not null && (minimum is null || string.IsNullOrWhiteSpace(source) || source.Length > MaxSource))
            return $"A source has 1 to {MaxSource} characters and needs a typed limit (ADR-0298 item 3).";
        switch (function)
        {
            case FitRecord.Rest:
                return minimum is null && maximum is null ? null : "The function 'rest' has the gap 0 and takes no limit (ADR-0298 item 3).";
            case FitRecord.NeverTouch:
                return minimum > 0 && maximum is null ? null : "The function 'never-touch' takes a minimum above 0 and no maximum (ADR-0298 item 3).";
            case FitRecord.LockTurn when minimum is null:
                return "The function 'lock-turn' has no range in the table, so it takes a minimum and a maximum (ADR-0298 item 3).";
        }

        if (minimum is null != maximum is null)
            return "A typed range has a minimum and a maximum (ADR-0298 item 3).";
        if (minimum > maximum)
            return $"The minimum {minimum} is above the maximum {maximum} (ADR-0298 item 3).";
        return minimum < 0 && function != FitRecord.Press ? "Only the function 'press' takes a limit below 0 (ADR-0298 item 3)." : null;
    }

    // Item 2: the face of a name and its one live body. A body and its copies have the same face names, so a name on two live
    // bodies does not say which body the person means.
    private static (DatumReference? Face, Guid Body, string? Fault) Face(Document document, string name)
    {
        var parts = name.Split(':');
        Guid? item = null;
        if (parts.Length == 4 && Guid.TryParse(parts[3], out var parsed))
            item = parsed;
        if (parts.Length is not (3 or 4) || parts[0] != "face" || !Guid.TryParse(parts[1], out var feature) || parts[2].Length == 0 || (parts.Length == 4 && item is null))
            return (null, default, $"'{name}' is not 'face:<featureId>:<element>' or 'face:<featureId>:<element>:<itemId>' (ADR-0298 item 2).");

        var tag = new FaceTag(feature, parts[2], item);
        var list = FeatureList.Of(document);
        var bodies = document.Bodies
            .Where(body => Dependants.Chain(list, body.Handle.Id).Any(step => step == feature || list.Creator(step) is AddInstanceCommand or AddPatternCommand))
            .Where(body => MeasureTarget.SolidOf(document, body.Handle.Id).Solid?.Polygons.Any(polygon => polygon.Tag == tag) == true)
            .Select(body => body.Handle.Id)
            .ToList();
        return bodies.Count switch
        {
            1 => (new DatumReference(feature, parts[2], item), bodies[0], null),
            0 => (null, default, $"No live body has the face '{name}'. A body of an STL file has no named face (ADR-0298 item 2)."),
            _ => (null, default, $"{bodies.Count} live bodies have the face '{name}', because one is a copy of the other, so the name does not give one body (ADR-0298 item 2)."),
        };
    }
}
