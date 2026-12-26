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
}

// Row B6.4 (TASK-0689): what the person chose for a row of ribs. Turned is the way across the face, a quarter turn from its longest side.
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

    public double Value(RepeatField field) => field switch
    {
        RepeatField.Width => Width,
        RepeatField.Height => Height,
        RepeatField.Pitch => Pitch,
        RepeatField.Count => Count,
        RepeatField.Margin => Margin,
        RepeatField.Low => Low ?? 0,
        RepeatField.High => High ?? 0,
        _ => Clearance ?? Width,
    };

    // Null for a number that the field does not take.
    public RepeatChoice? With(RepeatField field, double value)
        => !double.IsFinite(value) || value < (field is RepeatField.Width or RepeatField.Height or RepeatField.Pitch ? 0.001 : field == RepeatField.Count ? 1 : 0) ? null : field switch
        {
            RepeatField.Width => this with { Width = value },
            RepeatField.Height => this with { Height = value },
            RepeatField.Pitch => this with { Pitch = value },
            RepeatField.Count => value > 1_000_000 || Math.Floor(value) != value ? null : this with { Count = (long)value },
            RepeatField.Margin => this with { Margin = value },
            RepeatField.Low => this with { Low = value },
            RepeatField.High => this with { High = value },
            _ => this with { Clearance = value },
        };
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
        return Row is { } row
            ? new SetRepeatCommand
            {
                RepeatId = row, Shape = RepeatShapeCommand.Rib, Width = choice.Width, Height = choice.Height, DirectionX = way.X, DirectionY = way.Y, DirectionZ = way.Z,
                Mode = choice.Mode, Pitch = pitch, Count = count, Margin = choice.Margin, MarginLow = choice.Low, MarginHigh = choice.High, Clearance = choice.Clearance,
            }
            : new RepeatShapeCommand
            {
                BodyId = Body, FeatureId = Face!.FeatureId, Element = Face.Element, ItemId = Face.ItemId,
                Shape = RepeatShapeCommand.Rib, Width = choice.Width, Height = choice.Height, DirectionX = way.X, DirectionY = way.Y, DirectionZ = way.Z,
                Mode = choice.Mode, Pitch = pitch, Count = count, Margin = choice.Margin, MarginLow = choice.Low, MarginHigh = choice.High, Clearance = choice.Clearance,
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
        };
        choice = choice with { Pitch = Value("pitch") ?? choice.Pitch, Count = (long)(Value("count") ?? choice.Count) };
        var actions = new BodyActions(session);
        DatumPoint? across = RibsOf(session, body, feature).FirstOrDefault(face => face is { Normal: not null } && RepeatTrial.IsTop(face)) is { Normal: { } up }
            ? BodyActions.Cross(BodyActions.InBody((up.X, up.Y, up.Z), actions.PlacementOf(body) ?? BodyPlacement.Identity), (along.X, along.Y, along.Z)) : null;
        return (new RepeatPlace(body, null, feature, along, across), choice);
    }

    // The rows of a part, with the count of their ribs.
    public static IReadOnlyDictionary<Guid, int> Rows(DocumentSession session, Guid body)
    {
        ArgumentNullException.ThrowIfNull(session);
        var rows = Features(session).Where(feature => IsRow(feature)).Select(feature => feature.FeatureId).ToHashSet();
        return rows.Count == 0 ? new Dictionary<Guid, int>() : Faces(session, body).Where(face => rows.Contains(face.Reference.FeatureId)).GroupBy(face => face.Reference.FeatureId)
            .ToDictionary(row => row.Key, row => row.Select(face => face.Reference.Element.Split('/')[0]).Distinct().Count());
    }

    // The row whose rib has this point of the screen, or null. A face of a rib is no datum, so GetFaceAt does not name it.
    public static Guid? RowAt(DocumentSession session, PickHit hit)
    {
        var rows = Features(session).Where(IsRow).Select(feature => feature.FeatureId).ToHashSet();
        return rows.Count == 0 ? null : Faces(session, hit.Id).FirstOrDefault(face => rows.Contains(face.Reference.FeatureId) && Holds(face, hit))?.Reference.FeatureId;
    }

    // The point is on the plane of the face and in the box of its outline.
    private static bool Holds(FaceEntry face, PickHit hit)
    {
        const double Near = 1e-3;
        if (face.Normal is not { } n || Math.Abs(((hit.Point.X - face.Point.X) * n.X) + ((hit.Point.Y - face.Point.Y) * n.Y) + ((hit.Point.Z - face.Point.Z) * n.Z)) > Near)
            return false;
        return In(point => point.X, hit.Point.X) && In(point => point.Y, hit.Point.Y) && In(point => point.Z, hit.Point.Z);
        bool In(Func<DatumPoint, double> axis, double at) => at >= face.Outline.Min(side => axis(side.Start)) - Near && at <= face.Outline.Max(side => axis(side.Start)) + Near;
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
    public static bool IsTop(FaceEntry face) => face?.Reference.Element.EndsWith("/top", StringComparison.Ordinal) == true;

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
        foreach (var body in bodies)
        {
            var faces = await copy.Query<FacesInfo>(new GetFacesQuery { BodyId = body }, ct);
            ribs = [.. (faces.Result?.Faces ?? []).Where(face => face.Reference.FeatureId == row)];
            if (ribs.Count > 0)
                break;
        }

        return new RepeatTrial(null, null, result.Outputs.TryGet<long>("copies", out var copies) ? copies : 0, result.Outputs.TryGet<double>("space", out var space) ? space : null, CutRibs(result), ribs);
    }

    public static int CutRibs(CommandResult result)
        => result?.Diagnostics.FirstOrDefault(diagnostic => diagnostic.Code == DiagnosticCodes.RepeatCut)?.Data is { } data
            ? data.Where(pair => pair.Key.EndsWith("Copies", StringComparison.Ordinal)).SelectMany(pair => pair.Value as IEnumerable<int> ?? []).Distinct().Count() : 0;

    // What the card says of the row before « Créer ».
    public IReadOnlyList<string> Lines(string unit)
    {
        if (Code is not null)
            return [Refused(Code, Message!, unit)];
        List<string> lines = [Copies == 1 ? WindowTexts.Say("repeat.one") : Space is { } space ? WindowTexts.Say("repeat.ready", Copies, Shown(space), unit) : WindowTexts.Say("repeat.count-only", Copies)];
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

    [GeneratedRegex(@"(\d+) ribs would touch.* There is room for (\d+)\.")]
    private static partial Regex Touch();

    [GeneratedRegex(@"The row needs ([\d.]+) mm, and the face has ([\d.]+) mm")]
    private static partial Regex Needs();
}
