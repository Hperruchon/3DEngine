using System.Globalization;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Queries;

namespace Client.App;

// Row B6.5 (TASK-0694, ADR-0316): the numbers of the copies of a row or of a grid, and the wall that a groove leaves.
internal static class RepeatCopies
{
    // « 3 » for a face of the row (r3/top), and « 3:1 » for a face of the grid (r3/1/top): the numbers that Skip takes.
    public static string Number(string element)
    {
        var parts = element.Split('/');
        return parts.Length > 1 && int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out _) ? $"{parts[0][1..]}:{parts[1]}" : parts[0][1..];
    }

    // The copy at a point of the part, or null: the point is in the outline of the copy, seen from above the face, and between its foot and its end.
    public static string? At(RepeatTrial trial, RepeatPlace place, (double X, double Y, double Z) hit, BodyPlacement at)
    {
        ArgumentNullException.ThrowIfNull(trial);
        ArgumentNullException.ThrowIfNull(place);
        return trial.Ribs.GroupBy(face => Number(face.Reference.Element)).FirstOrDefault(copy => In(copy, place.Along) && (place.Across is not { } across
            || (In(copy, across) && In(copy, BodyActions.Cross((place.Along.X, place.Along.Y, place.Along.Z), (across.X, across.Y, across.Z))))))?.Key;

        bool In(IEnumerable<FaceEntry> copy, DatumPoint way)
        {
            const double Near = 1e-3;
            var far = copy.SelectMany(face => face.Outline).Select(side =>
            {
                var (x, y, z) = BodyActions.InBody((side.Start.X - hit.X, side.Start.Y - hit.Y, side.Start.Z - hit.Z), at);
                return (x * way.X) + (y * way.Y) + (z * way.Z);
            }).ToList();
            return far.Count > 0 && far.Min() <= Near && far.Max() >= -Near;
        }
    }

    // Skip with one more copy.
    public static string Without(string? skip, string number) => string.IsNullOrEmpty(skip) ? number : $"{skip},{number}";

    // What the card says after "Create".
    public static string Made(string shape, long copies) => shape switch
    {
        RepeatShapeCommand.Hole => copies == 1 ? WindowTexts.Say("repeat.made-hole") : WindowTexts.Say("repeat.made-holes", copies),
        RepeatShapeCommand.Groove => copies == 1 ? WindowTexts.Say("repeat.made-one", WindowTexts.Say("repeat.groove")) : WindowTexts.Say("repeat.made", copies, WindowTexts.Say("repeat.grooves")),
        _ => copies == 1 ? WindowTexts.Say("repeat.made-one", WindowTexts.Say("repeat.rib")) : WindowTexts.Say("repeat.made", copies, WindowTexts.Say("repeat.ribs")),
    };

    // What the card says of the wall, from the walls check of the engine. A wall that is not measured is never good, and the limit is the limit of the design.
    public static async Task<string> Wall(DocumentSession copy, Guid body, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(copy);
        return Wall((await copy.Query<WallsAndGapsInfo>(new CheckWallsAndGapsQuery { BodyIds = $"{body}" }, ct).ConfigureAwait(false)).Result, body);
    }

    // A wall near a round face can be drawn below the limit and stay undecided: it warns too.
    internal static string Wall(WallsAndGapsInfo? answer, Guid body)
    {
        if (answer?.Limits.Where(check => check.Measure == LimitCheck.Wall && check.Items.Any(item => IsBelow(item, check.Limit))).MaxBy(check => check.Limit) is { } broken)
            return WindowTexts.Say("repeat.wall-thin", Down(broken.Items.First(item => item.BodyId == body).Value ?? 0), RepeatTrial.Shown(broken.Limit));
        return answer?.Walls.FirstOrDefault(wall => wall.BodyId == body) is { Complete: true, Thickness: { } thickness }
            ? WindowTexts.Say("walls.thickness", Down(thickness)) : WindowTexts.Say("repeat.wall-unknown");

        bool IsBelow(LimitItem item, double limit) => item.BodyId == body && (item.Outcome == LimitCheck.Fail || (item.Outcome != LimitCheck.Pass && item.Value < limit));

        // A wall is never shown larger than it is.
        static string Down(double value) => RepeatTrial.Shown(Math.Floor((value * 100) + 0.0001) / 100);
    }
}
