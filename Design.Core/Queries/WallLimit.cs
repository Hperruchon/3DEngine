using Design.Contracts;
using Design.Contracts.Requirements;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Kernel;
using Design.Values;

namespace Design.Core.Queries;

// ADR-0307 (row B2.4, TASK-0671): the limits of the walls of a design, and the word of a wall against one of them. A requirement with the measure
// "wall" is a limit of each part that it names, or of each printed part when it names none, and no client chooses it.
internal static class WallLimit
{
    // One limit in mm. Bodies is null when the query names the requirement: it is then the limit of each body of the query. Guess is true when
    // nobody confirmed the value, so a wall never passes by it. Measured is false for an older requirement with no measure, whose query names it.
    internal sealed record Rule(Guid Id, double Limit, string? Source, bool Measured, bool Guess, IReadOnlySet<Guid>? Bodies)
    {
        public bool Covers(Guid body) => Bodies is null || Bodies.Contains(body);
    }

    // The named requirement, else each requirement of the Document with the measure "wall" that is for a body of the query.
    public static (IReadOnlyList<Rule> Rules, ErrorDetail? Error) Rules(Document document, Guid? named, IReadOnlyList<Guid> bodies)
    {
        if (named is not null)
        {
            var (limit, error) = CheckWallsAndGapsQueryHandler.LimitOf(document, named, "wallRequirementId");
            return limit is not { } known ? ([], error) : ([RuleOf(document.Requirements.First(requirement => requirement.Id == known.Id), null)], null);
        }

        var walls = GetSheetsQueryHandler.InLogOrder(document, document.Requirements.Where(requirement => requirement.Measure == RequirementRecord.Wall).ToDictionary(wall => wall.Id)).ToList();
        if (walls.Count == 0)
            return ([], null);
        var features = FeatureList.Of(document);
        var chains = bodies.ToDictionary(body => body, body => Dependants.Chain(features, body));
        var printed = document.Bodies.Where(body => body.RoleOrPrint == BodyRecord.Print).Select(body => body.Handle.Id).ToHashSet();
        return ([.. walls.Select(wall => RuleOf(wall, bodies.Where(body => wall.References.Count == 0 ? printed.Contains(body)
                : wall.References.Any(reference => chains[body].Contains(reference.Id))).ToHashSet())).Where(rule => rule.Bodies!.Count > 0)], null);
    }

    private static Rule RuleOf(RequirementRecord requirement, IReadOnlySet<Guid>? bodies)
        => new(requirement.Id, requirement.Value!.Value, requirement.Source, requirement.Measure is not null, requirement.Measure is not null && !Confirmed(requirement), bodies);

    // A value that a person or a test gave. An assumption, an estimate, a value that waits for its test and a value whose test failed are none.
    private static bool Confirmed(RequirementRecord requirement) => requirement.Kind == RequirementRecord.Requirement
        && (requirement.Status == RequirementRecord.Measured || requirement.Verification?.Result == RequirementVerification.Pass);

    // The word of one wall. The facets of a hole hold a little more material than the true part, and the facets of a shaft a little less
    // (ADR-0403 item 1). So a wall passes when the true one cannot be below the limit, and fails when the true one cannot reach it.
    public static string Word(CheckInterferenceQueryHandler.Body body, IReadOnlyDictionary<FaceTag, SideCurve>? curves, WallMeasure wall, Rule rule, CancellationToken ct)
    {
        var word = CheckWallsAndGapsQueryHandler.WallOutcome(wall, rule.Limit);
        if (wall.Thickness is { } thickness && curves is not null && word != LimitCheck.Undecided)
        {
            var faces = new RoundFaces(body.Solid, curves);
            if (word == LimitCheck.Fail ? thickness + Out(body, faces, wall) >= rule.Limit : !HolesPass(body, faces, thickness, rule.Limit, ct))
                word = LimitCheck.Undecided;
        }

        // A body of triangles has no curves: nobody knows which of its faces is round.
        return word == LimitCheck.Pass && (rule.Guess || (rule.Measured && curves is null)) ? LimitCheck.Undecided : word;
    }

    // How much thicker the true wall can be at the two ends of the drawn one.
    private static double Out(CheckInterferenceQueryHandler.Body body, RoundFaces faces, WallMeasure wall)
    {
        var drawn = new DrawnPieces(body);
        return new[] { wall.PointA!, wall.PointB! }.Sum(end => faces.Outward
            .Where(face => drawn.Holds(face.Key, new FlatGap.Point(end.X, end.Y, end.Z), 1e-6)).Select(face => face.Value).DefaultIfEmpty(0).Max());
    }

    // The thinnest wall that has a hole at one end, with the distance that the true hole can be nearer. The walls of flat faces are as drawn.
    private static bool HolesPass(CheckInterferenceQueryHandler.Body body, RoundFaces faces, double thickness, double limit, CancellationToken ct)
    {
        var reach = 2 * faces.Inward.Values.DefaultIfEmpty(0).Max();
        if (thickness - reach >= limit)
            return true;
        var polygons = body.Solid.Polygons;
        var found = CheckWallsAndGapsQueryHandler.Thinnest(body.Tree, new NearestPoints.WorkCount(CheckInterferenceQueryHandler.WorkLimit), ct, only: piece => faces.Inward.ContainsKey(polygons[piece].Tag));
        return found is { Complete: true } && (found.Pair is not { } pair || Math.Sqrt(pair.Squared.ToDouble()) - reach >= limit);
    }
}
