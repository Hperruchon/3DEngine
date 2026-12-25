using Design.Contracts;
using Design.Contracts.Fits;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Contracts.Sketch;
using Design.Core.Features;
using Design.Core.Queries;
using Design.Core.ShapeSteps;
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
            return (null, "The function 'rest' takes two faces (ADR-0298 item 3).");

        var list = new List<DatumReference>();
        foreach (var name in names)
        {
            if (Face(name.Trim()) is not { } face)
                return (null, $"'{name.Trim()}' is not 'face:<featureId>:<element>' or 'face:<featureId>:<element>:<itemId>' (ADR-0298 item 2).");
            if (list.Contains(face))
                return (null, $"The face '{name.Trim()}' is in the list two times (ADR-0298 item 2).");
            list.Add(face);
        }

        var fit = new FitRecord(id, function, list[0], list[1], list.ElementAtOrDefault(2), list.ElementAtOrDefault(3), minimum, maximum, source);

        // A change that keeps the faces does not look for them again: a face that is lost, or that a copy has now, does not stop a
        // new limit.
        var known = All(document).FirstOrDefault(other => other.Id == id);
        var kept = known is not null && (known.FaceA, known.FaceB, known.OppositeA, known.OppositeB) == (fit.FaceA, fit.FaceB, fit.OppositeA, fit.OppositeB);
        if (!kept && BodyFault(document, list) is { } fault)
            return (null, fault);

        return All(document).FirstOrDefault(other => other.Id != id && Pairs(other).Any(pair => Pairs(fit).Any(pair.SetEquals))) is { } same
            ? (null, $"The function '{same.Id}' already has two of these faces as a pair (ADR-0298 item 2).")
            : (fit, null);
    }

    // The pairs of faces that have a gap between them: A and B, and the two opposite faces.
    private static IEnumerable<HashSet<DatumReference>> Pairs(FitRecord fit)
        => fit is { OppositeA: { } a, OppositeB: { } b } ? [[fit.FaceA, fit.FaceB], [a, b]] : [[fit.FaceA, fit.FaceB]];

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

    private static DatumReference? Face(string name)
    {
        var parts = name.Split(':');
        if (parts.Length is not (3 or 4) || parts[0] != "face" || !Guid.TryParse(parts[1], out var feature) || parts[2].Length == 0)
            return null;
        if (parts.Length == 3)
            return new DatumReference(feature, parts[2], null);
        return Guid.TryParse(parts[3], out var item) ? new DatumReference(feature, parts[2], item) : null;
    }

    // Item 2: A and B are on two bodies, and each opposite face is on the body of its face.
    private static string? BodyFault(Document document, IReadOnlyList<DatumReference> faces)
    {
        var bodies = new List<Guid>();
        foreach (var face in faces)
        {
            var (body, fault) = BodyOf(document, face);
            if (fault is not null)
                return fault;
            bodies.Add(body);
        }

        if (bodies[0] == bodies[1])
            return "The two faces are on one body, and a gap is between two bodies (ADR-0298 item 2).";
        return bodies.Count == 4 && (bodies[2] != bodies[0] || bodies[3] != bodies[1])
            ? "The third face is not on the body of the first one, or the fourth face is not on the body of the second one (ADR-0298 item 2)."
            : null;
    }

    // Item 2: the one live body of a face. A body and its copies have the same face names, so a name on two live bodies does not say
    // which body the person means. A body of the feature that has no solid now could have the face, so it stops the search.
    private static (Guid Body, string? Fault) BodyOf(Document document, DatumReference face)
    {
        var tag = new FaceTag(face.FeatureId, face.Element, face.ItemId);
        var name = $"face:{tag.Feature}:{tag.Element}{(tag.Item is { } item ? ":" + item : "")}";
        var (found, fault) = Holders(document, face);
        if (fault is not null)
            return (default, $"The body '{fault.Value.Body}' can have the face '{name}', and its faces cannot be read: {fault.Value.Message}");
        return found.Count switch
        {
            1 => (found[0], null),
            0 => (default, $"No live body has the face '{name}'. A body of an STL file has no named face (ADR-0298 item 2)."),
            _ => (default, $"{found.Count} live bodies have the face '{name}', because one is a copy of the other, so the name does not give one body (ADR-0298 item 2)."),
        };
    }

    // The live bodies that have a face, or the first body that can have it and has no solid now. CheckFits reads this too (ADR-0299 item 3).
    internal static (List<Guid> Found, (Guid Body, string Message)? Fault) Holders(Document document, DatumReference face)
    {
        var tag = new FaceTag(face.FeatureId, face.Element, face.ItemId);
        var list = FeatureList.Of(document);
        var found = new List<Guid>();
        foreach (var body in document.Bodies.Where(body => body.Kind != ImportStlCommandHandler.MeshKind && CanHold(list, body.Handle.Id, face.FeatureId)))
        {
            var (solid, error) = MeasureTarget.SolidOf(document, body.Handle.Id);
            if (solid is null)
                return (found, (body.Handle.Id, error!.Message));
            if (solid.Polygons.Any(polygon => polygon.Tag == tag))
                found.Add(body.Handle.Id);
        }

        return (found, null);
    }

    // True when the feature is a step of the body, or a step of the source that the body is a copy of. A copy follows its source, so
    // the walk goes to the last step of the source first.
    private static bool CanHold(FeatureList list, Guid body, Guid feature) => Steps(list, body).Contains(feature);

    // The steps that made a body, from its last one, with the steps of the source of a copy.
    internal static IEnumerable<Guid> Steps(FeatureList list, Guid body)
    {
        var open = new Stack<Guid>([body]);
        var seen = new HashSet<Guid>();
        while (open.TryPop(out var step))
        {
            if (!seen.Add(step))
                continue;
            yield return step;
            if (list.Creator(step) is not { } creator)
                continue;
            foreach (var operand in FeatureList.Operands(creator))
                open.Push(operand);
            if (ShapeStepList.Of(creator)?.Source is not { } source)
                continue;
            open.Push(source);
            while (list.Consumer(source) is { } consumer && FeatureList.Creates(consumer) && !seen.Contains(consumer.CommandId))
                open.Push(source = consumer.CommandId);
        }
    }
}
