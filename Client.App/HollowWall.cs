using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Client.App.Ui;
using Design.Contracts;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Queries;

namespace Client.App;

// Row B4.4 (TASK-0690, annex 8): the wall of a hollow at its later rounds and chamfers. The inside of the hollow is sharp there, so a round that is
// larger than the wall leaves less material. Thin is the thinnest place that is known, null when nothing is. Offer is the radius of an inside round
// that gives the wall back, or null.
internal sealed record HollowWall(double Wall, double? Thin, bool Through, double? Offer)
{
    // The mesh of a round has 64 facets for a turn, so a whole wall measures a little less: HOL-W11 of walls.json.
    private const double Facets = 0.9987;

    // Never "good" with no measure.
    public bool Whole => !Through && Thin is { } thin && thin >= Wall * Facets;

    // Null for a part with no hollow, or with no round and no chamfer after it.
    [SuppressMessage("Reliability", "CA2007", Justification = "The work runs on a thread of the pool.")]
    public static async Task<HollowWall?> Of(DocumentSession session, Guid body, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(session);
        var chain = LidPlan.Chain(LidPlan.Rows(session), body);
        var place = chain.FindIndex(HollowPlace.IsHollow);
        var later = chain.Take(Math.Max(place, 0)).Where(step => step.Edges is not null).ToList();
        if (later.Count == 0)
            return null;
        var (hollow, wall) = (chain[place], chain[place].Values!["thickness"]);
        var known = later.Select(step => Known(step, hollow, chain[^1], wall)).OfType<double>().DefaultIfEmpty(double.PositiveInfinity).Min();
        var answer = (await session.Query<WallsAndGapsInfo>(new CheckWallsAndGapsQuery { BodyIds = $"{body}" }, ct)).Result?.Walls.FirstOrDefault();
        double? measured = answer is { Complete: true, Thickness: { } thickness } ? thickness : null;
        // The true value has the place of the value of the facets (two bends at a ball), and a place that is thinner still stays.
        var facets = later.Max(step => step.Values!.GetValueOrDefault("radius")) * 0.0026;
        var thin = known < wall && !(measured < known - facets) ? known : measured;
        double? offer = Rebuild(chain, body, Guid.Empty) is not null && known < wall ? later[0].Values!["radius"] - wall : null;
        return new HollowWall(wall, thin, known <= 0, offer);
    }

    public string Line(string unit)
        => Through ? WindowTexts.Say("hollow.through") : Thin is not { } thin ? WindowTexts.Say("hollow.not-measured")
            : WindowTexts.Say(Whole ? "hollow.whole" : "hollow.thin", LidPlan.Shown(Math.Round(Whole ? Wall : thin, 2)), unit, LidPlan.Shown(Wall));

    // The true wall at the edges of a round or a chamfer of a box or a cylinder with a sharp inside, or null when the step has no such edge. In the
    // plane across an edge, the centre of the round is at (r, r) and the inside corner at (w, w); three edges that meet are a ball.
    private static double? Known(FeatureInfo step, FeatureInfo hollow, FeatureInfo first, double wall)
    {
        var edges = Corners(step, hollow, first);
        if (edges.Count == 0)
            return null;
        if (step.Values!.TryGetValue("size", out var size))
            return ((2 * wall) - size) / Math.Sqrt(2);
        var radius = step.Values["radius"];
        var ball = edges.Any(edge => edge[0].Length == 2 && edge.All(side => edges.Any(other => other != edge && other.Contains(side) && other.Except(edge).Any(end => edges.Any(last => last.Contains(end) && last.Contains(edge.Single(one => one != side)))))));
        return radius <= wall ? null : radius - ((radius - wall) * Math.Sqrt(ball ? 3 : 2));
    }

    // The edges of a step between two closed sides of the outside, as the two sides.
    private static List<string[]> Corners(FeatureInfo step, FeatureInfo hollow, FeatureInfo first)
    {
        var open = hollow.Choices!["openFaces"].Split('|', StringSplitOptions.TrimEntries);
        var outside = Outside(hollow, first);
        return first.Kind is not (PartSizes.Box or PartSizes.Cylinder) ? []
            : [.. step.Edges!.Split('|').Select(edge => edge.Split(',').Select(face => face.Trim().Split(':')).ToList())
                .Where(faces => faces.All(face => face.Length > 2 && Guid.TryParse(face[1], out var id) && id == outside && !open.Contains(face[2])))
                .Select(faces => faces.Select(face => face[2]).ToArray())];
    }

    // The step that names the outside faces.
    private static Guid Outside(FeatureInfo hollow, FeatureInfo first) => hollow.Choices!["keep"] == HollowBodyCommand.Inside ? hollow.FeatureId : first.FeatureId;

    // « Arrondir aussi le dedans »: the round goes before the hollow, which then gives the two radii (reading R9 of walls.json). Null when the round
    // is not the last step, right after the hollow, or when one of its edges is on an open side.
    public static (IReadOnlyList<Command> Commands, Guid Body)? Rebuild(DocumentSession session, Guid body) => Rebuild(LidPlan.Chain(LidPlan.Rows(session), body), body, Guid.NewGuid());

    private static (IReadOnlyList<Command> Commands, Guid Body)? Rebuild(List<FeatureInfo> chain, Guid body, Guid group)
    {
        if (chain.Count < 3 || chain[0] is not { Edges: { } edges, Values: { } values } round || !values.TryGetValue("radius", out var radius) || !HollowPlace.IsHollow(chain[1]))
            return null;
        var (hollow, first) = (chain[1], chain[^1]);
        var wall = hollow.Values!["thickness"];
        if (radius <= wall || Corners(round, hollow, first).Count != edges.Split('|').Length)
            return null;
        var keep = hollow.Choices!["keep"];
        // The part keeps its name when its last steps leave.
        var before = new RoundEdgesCommand
        {
            GroupId = group, BodyId = body, Radius = keep == HollowBodyCommand.Inside ? radius - wall : radius,
            Edges = edges.Replace(Outside(hollow, first).ToString("D", CultureInfo.InvariantCulture), first.FeatureId.ToString("D", CultureInfo.InvariantCulture), StringComparison.OrdinalIgnoreCase),
        };
        var again = new HollowBodyCommand { GroupId = group, BodyId = before.CommandId, Thickness = wall, OpenFaces = hollow.Choices["openFaces"], Keep = keep };
        return ([new RemoveFeatureCommand { GroupId = group, FeatureId = round.FeatureId }, new RemoveFeatureCommand { GroupId = group, FeatureId = hollow.FeatureId }, before, again], again.CommandId);
    }
}
