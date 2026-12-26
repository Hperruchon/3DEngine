using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.RegularExpressions;
using Client.App.Ui;
using Client.Core.Picking;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Queries;

namespace Client.App;

// A number of the card of the repeat, in the order of its pad.
internal enum RepeatField
{
    Width,
    Height,
    Pitch,
    Count,
    Margin,
    Low,
    High,
    Clearance,
    Pitch2,
    Count2,
}

// Rows B6.4 (TASK-0689) and B6.5: what the person chose for a row of ribs, grooves or holes, or for a grid of them. Skip names the copies left out. Turned is the way across the face, a quarter turn from its longest side.
internal sealed record RepeatChoice
{
    public double Width { get; init; } = 2;
    public double Height { get; init; } = 2;
    public string Mode { get; init; } = RepeatShapeCommand.Spacing;
    public double Pitch { get; init; } = 10;
    public long Count { get; init; } = 5;
    public double Margin { get; init; }
    public double? Low { get; init; }
    public double? High { get; init; }
    public double? Clearance { get; init; }
    public bool Turned { get; init; }
    public string Shape { get; init; } = RepeatShapeCommand.Rib;
    public bool Grid { get; init; }
    public double Pitch2 { get; init; } = 10;
    public long Count2 { get; init; } = 5;
    public string? Skip { get; init; }

    public double Value(RepeatField field) => field switch
    {
        RepeatField.Width => Width,
        RepeatField.Height => Height,
        RepeatField.Pitch => Pitch,
        RepeatField.Count => Count,
        RepeatField.Margin => Margin,
        RepeatField.Low => Low ?? 0,
        RepeatField.High => High ?? 0,
        RepeatField.Pitch2 => Pitch2,
        RepeatField.Count2 => Count2,
        _ => Clearance ?? Width,
    };

    // Null for a number that the field does not take.
    public RepeatChoice? With(RepeatField field, double value)
        => !double.IsFinite(value) || value < (field is RepeatField.Width or RepeatField.Height or RepeatField.Pitch or RepeatField.Pitch2 ? 0.001 : IsCount(field) ? 1 : 0)
            || (IsCount(field) && (value > 1_000_000 || Math.Floor(value) != value)) ? null : field switch
        {
            RepeatField.Width => this with { Width = value },
            RepeatField.Height => this with { Height = value },
            RepeatField.Pitch => this with { Pitch = value },
            RepeatField.Count => this with { Count = (long)value },
            RepeatField.Margin => this with { Margin = value },
            RepeatField.Low => this with { Low = value },
            RepeatField.High => this with { High = value },
            RepeatField.Pitch2 => this with { Pitch2 = value },
            RepeatField.Count2 => this with { Count2 = (long)value },
            _ => this with { Clearance = value },
        };

    public static bool IsCount(RepeatField field) => field is RepeatField.Count or RepeatField.Count2;
}

// The place of a row: its part, its face, and the two ways of the face in the frame of the part. Row is the row that exists, or null.
// Across is null when the face of the row is gone.
internal sealed record RepeatPlace(Guid Body, DatumReference? Face, Guid? Row, DatumPoint Along, DatumPoint? Across)
{
    public Command Command(RepeatChoice choice)
    {
        ArgumentNullException.ThrowIfNull(choice);
        var way = choice.Turned && Across is { } across ? across : Along;
        double? pitch = choice.Mode == RepeatShapeCommand.FixedCount ? null : choice.Pitch;
        long? count = choice.Mode == RepeatShapeCommand.Spacing ? null : choice.Count;
        double? pitch2 = choice.Grid && pitch is not null ? choice.Pitch2 : null;
        long? count2 = choice.Grid && count is not null ? choice.Count2 : null;
        // A grid takes one margin on each side.
        var (low, high) = choice.Grid ? (null, null) : (choice.Low, choice.High);
        return Row is { } row
            ? new SetRepeatCommand
            {
                RepeatId = row, Shape = choice.Shape, Width = choice.Width, Height = choice.Height, DirectionX = way.X, DirectionY = way.Y, DirectionZ = way.Z,
                Mode = choice.Mode, Pitch = pitch, Count = count, Margin = choice.Margin, MarginLow = low, MarginHigh = high, Clearance = choice.Clearance,
                Pitch2 = pitch2, Count2 = count2, Skip = choice.Skip,
            }
            : new RepeatShapeCommand
            {
                BodyId = Body, FeatureId = Face!.FeatureId, Element = Face.Element, ItemId = Face.ItemId,
                Shape = choice.Shape, Width = choice.Width, Height = choice.Height, DirectionX = way.X, DirectionY = way.Y, DirectionZ = way.Z,
                Mode = choice.Mode, Pitch = pitch, Count = count, Margin = choice.Margin, MarginLow = low, MarginHigh = high, Clearance = choice.Clearance,
                Pitch2 = pitch2, Count2 = count2, Skip = choice.Skip,
            };
    }

    // The row of a feature and its choice, or null for a feature that is not a row of ribs.
    public static (RepeatPlace Place, RepeatChoice Choice)? Of(DocumentSession session, Guid body, Guid feature)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (Features(session).FirstOrDefault(one => one.FeatureId == feature) is not { Values: { } values, Choices: { } choices } || !choices.ContainsKey(Shape))
            return null;
        double? Value(string name) => values.TryGetValue(name, out var value) ? value : null;
        var along = new DatumPoint(values["directionX"], values["directionY"], values["directionZ"]);
        var choice = new RepeatChoice
        {
            Width = values["width"], Height = values["height"], Mode = choices.GetValueOrDefault("mode") ?? RepeatShapeCommand.Spacing,
            Margin = values["margin"], Low = Value("marginLow"), High = Value("marginHigh"), Clearance = Value("clearance"),
            Shape = choices[Shape], Grid = (Value("pitch2") ?? Value("count2")) is not null, Skip = choices.GetValueOrDefault("skip"),
        };
        choice = choice with { Pitch = Value("pitch") ?? choice.Pitch, Count = (long)(Value("count") ?? choice.Count), Pitch2 = Value("pitch2") ?? choice.Pitch2, Count2 = (long)(Value("count2") ?? choice.Count2) };
        var actions = new BodyActions(session);
        var at = actions.PlacementOf(body) ?? BodyPlacement.Identity;
        var normals = RibsOf(session, body, feature).Where(face => face.Normal is not null).OrderByDescending(RepeatTrial.IsTop)
            .Select(face => (Flat: RepeatTrial.IsTop(face), Way: BodyActions.InBody((face.Normal!.X, face.Normal.Y, face.Normal.Z), at)));
        // A hole has no top and no floor: a side of it that looks across the row gives the way.
        DatumPoint? across = normals.Where(one => one.Flat || Math.Abs((one.Way.X * along.X) + (one.Way.Y * along.Y) + (one.Way.Z * along.Z)) < 1e-6)
            .Select(one => one.Flat ? BodyActions.Cross(one.Way, (along.X, along.Y, along.Z)) : new DatumPoint(one.Way.X, one.Way.Y, one.Way.Z)).FirstOrDefault();
        return (new RepeatPlace(body, null, feature, along, across), choice);
    }

    // The rows of a part, with the count of their ribs.
    public static IReadOnlyDictionary<Guid, int> Rows(DocumentSession session, Guid body)
    {
        ArgumentNullException.ThrowIfNull(session);
        var rows = Features(session).Where(feature => IsRow(feature)).Select(feature => feature.FeatureId).ToHashSet();
        return rows.Count == 0 ? new Dictionary<Guid, int>() : Faces(session, body).Where(face => rows.Contains(face.Reference.FeatureId)).GroupBy(face => face.Reference.FeatureId)
            .ToDictionary(row => row.Key, row => row.Select(face => RepeatCopies.Number(face.Reference.Element)).Distinct().Count());
    }

    // The row whose rib has this point of the screen, or null. A face of a rib is no datum, so GetFaceAt does not name it.
    public static Guid? RowAt(DocumentSession session, PickHit hit)
    {
        var rows = Features(session).Where(IsRow).Select(feature => feature.FeatureId).ToHashSet();
        return rows.Count == 0 ? null : Faces(session, hit.Id).FirstOrDefault(face => rows.Contains(face.Reference.FeatureId) && Covers(face, hit.Point))?.Reference.FeatureId;
    }

    // The point is on the plane of the face and in the box of its outline.
    internal static bool Covers(FaceEntry face, (double X, double Y, double Z) at)
    {
        const double Near = 1e-3;
        if (face.Normal is not { } n || Math.Abs(((at.X - face.Point.X) * n.X) + ((at.Y - face.Point.Y) * n.Y) + ((at.Z - face.Point.Z) * n.Z)) > Near)
            return false;
        return In(point => point.X, at.X) && In(point => point.Y, at.Y) && In(point => point.Z, at.Z);
        bool In(Func<DatumPoint, double> axis, double value) => value >= face.Outline.Min(side => axis(side.Start)) - Near && value <= face.Outline.Max(side => axis(side.Start)) + Near;
    }

    public static bool IsRow(FeatureInfo? feature) => feature?.Choices?.ContainsKey(Shape) == true;

    private const string Shape = "shape";

    private static IReadOnlyList<FeatureInfo> Features(DocumentSession session)
        => session.Query<FeaturesInfo>(new GetFeaturesQuery()).GetAwaiter().GetResult().Result?.Features ?? [];

    private static IReadOnlyList<FaceEntry> Faces(DocumentSession session, Guid body)
        => session.Query<FacesInfo>(new GetFacesQuery { BodyId = body }).GetAwaiter().GetResult().Result?.Faces ?? [];

    private static IEnumerable<FaceEntry> RibsOf(DocumentSession session, Guid body, Guid row) => Faces(session, body).Where(face => face.Reference.FeatureId == row);
}

// The answer of the engine to the choice, on a copy of the document. Code and Message are the refusal, or null. Space is the free length
// between two ribs, and NotWhole the count of the ribs that an opening or an edge cuts or leaves out.
internal sealed partial record RepeatTrial(string? Code, string? Message, long Copies, double? Space, int NotWhole, IReadOnlyList<FaceEntry> Ribs)
{
    public string Shape { get; init; } = RepeatShapeCommand.Rib;

    // The copies of a grid in its two directions, or null for a row.
    public (long Along, long Across)? Grid { get; init; }

    // The sentence on the wall that stays behind a groove, or null.
    public string? Wall { get; init; }

    // The top of a rib and the floor of a groove. A hole has neither.
    public static bool IsTop(FaceEntry face) => face?.Reference.Element is { } name && (name.EndsWith("/top", StringComparison.Ordinal) || name.EndsWith("/bottom", StringComparison.Ordinal));

    [SuppressMessage("Reliability", "CA2007", Justification = "The work runs on a thread of the pool.")]
    public static async Task<RepeatTrial> Run(DocumentSession copy, RepeatPlace place, RepeatChoice choice, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(copy);
        ArgumentNullException.ThrowIfNull(place);
        var command = place.Command(choice);
        var result = await copy.Apply(command, ct);
        if (result.Status != CommandStatus.Applied)
            return new RepeatTrial(result.Error?.Code ?? "", result.Error?.Message ?? "", 0, null, 0, []);
        var row = place.Row ?? command.CommandId;
        var bodies = result.Outputs.TryGet<Guid>("bodyId", out var made) ? [made]
            : await copy.Read((document, _) => document.Bodies.Select(body => body.Handle.Id).OrderBy(id => id != place.Body).ToList(), ct);
        IReadOnlyList<FaceEntry> ribs = [];
        string? wall = null;
        foreach (var body in bodies)
        {
            var faces = await copy.Query<FacesInfo>(new GetFacesQuery { BodyId = body }, ct);
            ribs = [.. (faces.Result?.Faces ?? []).Where(face => face.Reference.FeatureId == row)];
            if (ribs.Count == 0)
                continue;
            if (choice.Shape == RepeatShapeCommand.Groove)
                wall = await RepeatCopies.Wall(copy, body, ct);
            break;
        }

        return new RepeatTrial(null, null, result.Outputs.TryGet<long>("copies", out var copies) ? copies : 0, result.Outputs.TryGet<double>("space", out var space) ? space : null, CutRibs(result), ribs)
        {
            Shape = choice.Shape, Wall = wall, Grid = result.Outputs.TryGet<long>("along", out var along) && result.Outputs.TryGet<long>("across", out var across) ? (along, across) : null,
        };
    }

    public static int CutRibs(CommandResult result)
        => result?.Diagnostics.FirstOrDefault(diagnostic => diagnostic.Code == DiagnosticCodes.RepeatCut)?.Data is { } data
            ? data.Where(pair => pair.Key.EndsWith("Copies", StringComparison.Ordinal)).SelectMany(pair => (pair.Value as System.Collections.IEnumerable)?.Cast<object>() ?? []).Distinct().Count() : 0;

    // What the card says of the row before « Créer ».
    public IReadOnlyList<string> Lines(string unit)
    {
        if (Code is not null)
            return [Refused(Code, Message!, unit)];
        var many = WindowTexts.Say(Shape switch { RepeatShapeCommand.Groove => "repeat.grooves", RepeatShapeCommand.Hole => "repeat.holes", _ => "repeat.ribs" });
        List<string> lines =
        [
            Grid is { } grid ? WindowTexts.Say("repeat.grid-ready", Copies, many, grid.Along, grid.Across)
                : Copies == 1 ? WindowTexts.Say("repeat.one", WindowTexts.Say(Shape switch { RepeatShapeCommand.Groove => "repeat.groove", RepeatShapeCommand.Hole => "repeat.hole", _ => "repeat.rib" }))
                : Space is { } space ? WindowTexts.Say("repeat.ready", Copies, Shown(space), unit, many) : WindowTexts.Say("repeat.count-only", Copies, many),
        ];
        if (Wall is not null)
            lines.Add(Wall);
        if (NotWhole > 0)
            lines.Add(WindowTexts.Say("repeat.cut", NotWhole));
        return lines;
    }

    // The refusal with its numbers, when the sentence of the engine gives them; else the text of its code.
    public static string Refused(string code, string message, string unit)
    {
        if (Touch().Match(message) is { Success: true } touch)
            return WindowTexts.Say("repeat.refused-touch", Of(touch, 1), Of(touch, 2));
        if (Needs().Match(message) is { Success: true } needs)
            return WindowTexts.Say("repeat.refused-room", Of(needs, 1), Of(needs, 2), unit);
        if (message.Contains("must be larger than the width", StringComparison.Ordinal))
            return WindowTexts.Say("repeat.refused-pitch");
        if (message.Contains("goes into another shape", StringComparison.Ordinal))
            return WindowTexts.Say("repeat.refused-enter");
        if (message.Contains("A groove goes through the wall", StringComparison.Ordinal))
            return WindowTexts.Say("repeat.refused-through");
        if (message.Contains("A hole does not go through one flat wall", StringComparison.Ordinal))
            return WindowTexts.Say("repeat.refused-not-through");
        if (message.Contains("is open at a side", StringComparison.Ordinal))
            return WindowTexts.Say("repeat.refused-open");
        if (message.StartsWith("Each copy is left out", StringComparison.Ordinal))
            return WindowTexts.Say("repeat.refused-none");
        return code switch
        {
            DiagnosticCodes.RepeatTooMany => WindowTexts.Say("repeat.refused-many"),
            DiagnosticCodes.RepeatFaceCurved => WindowTexts.Say("repeat.not-flat"),
            DiagnosticCodes.RepeatFaceNotFound => WindowTexts.Say("repeat.lost"),
            _ => WindowTexts.Say(ReasonTexts.Key(code) ?? "reason.other", code),
        };
        static string Of(Match match, int group) => Shown(double.Parse(match.Groups[group].Value, CultureInfo.InvariantCulture));
    }

    public static string Shown(double value) => LidPlan.Shown(value);

    [GeneratedRegex(@"(\d+) \w+ would touch.* There is room for (\d+)\.")]
    private static partial Regex Touch();

    [GeneratedRegex(@"The row needs ([\d.]+) mm, and the face has ([\d.]+) mm")]
    private static partial Regex Needs();
}
