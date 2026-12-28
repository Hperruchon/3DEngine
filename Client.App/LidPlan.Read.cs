using Design.Contracts;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Features;
using Design.Core.Hosting;
using Design.Core.Queries;

namespace Client.App;

// Row B5.3 (TASK-0685): the box and the lid of a part, from the steps, the fits and the joints of the document.
internal sealed partial record LidPlan
{
    private const string LidKind = "CreateLid", CutKind = "CutForLid";

    internal const string HollowKind = "HollowBody";
    internal const string TongueKind = "AddTongue";

    // The plan of a part, or of the part that a step became. It is null for a part that comes from no box. A tap on the lid or on the pin gives the plan of their box.
    public static LidPlan? Read(DocumentSession session, Guid body)
    {
        ArgumentNullException.ThrowIfNull(session);
        var rows = Rows(session);
        var (hollows, cuts, moves, places) = session.Read((document, _) =>
        {
            var steps = FeatureList.Of(document);
            return (rows.Keys.ToDictionary(id => id, steps.Hollow), rows.Keys.ToDictionary(id => id, steps.CutOfLid), rows.Keys.ToDictionary(id => id, steps.Move),
                document.Bodies.ToDictionary(record => record.Handle.Id, record => record.Placement ?? BodyPlacement.Identity));
        }).GetAwaiter().GetResult();
        var joints = session.Query<JointsInfo>(new GetJointsQuery()).GetAwaiter().GetResult().Result?.Joints ?? [];
        if (joints.FirstOrDefault(joint => JointKinds.Of(joint.Kind, @fixed: false, pivot: true, slider: false, planar: false, ball: false, turningSlide: false) && joint.ParentBodyId == body && Chain(rows, joint.ChildBodyId).Any(step => step.Kind == LidKind)) is { } holds)
            body = holds.ChildBodyId;
        body = End(rows, body);
        var chain = Chain(rows, body);
        if (chain.FirstOrDefault(step => step.Kind == LidKind) is { } made && cuts[made.FeatureId] is { } closed)
            (body, chain) = (End(rows, closed), Chain(rows, End(rows, closed)));
        if (chain.Count == 0 || chain[^1] is not { Kind: PartSizes.Box, Values: { } size } box)
            return null;
        var cut = chain.FirstOrDefault(step => step.Kind == CutKind);
        var before = cut is null ? chain : [.. chain.SkipWhile(step => step != cut).Skip(1)];
        var hollow = before.FirstOrDefault(step => step.Kind == HollowKind);
        var plan = new LidPlan { Body = body, Box = box.FeatureId, Placement = places.GetValueOrDefault(body, BodyPlacement.Identity) };
        if (hollow is null || hollows[hollow.FeatureId] is not { } shell)
            return plan with { Refusal = WindowTexts.Say("lid.hollow-first") };
        if (shell.OpenFaces.Trim() is not [('+' or '-') and var sign, ('x' or 'y' or 'z') and var axis] || before.Any(step => step.Kind is not (HollowKind or PartSizes.Box or "Translate" or "Rotate")))
            return plan with { Refusal = WindowTexts.Say("lid.plain-box") };

        double[] sizes = [size["sizeX"], size["sizeY"], size["sizeZ"]];
        var (open, keeps) = ("xyz".IndexOf(axis), shell.Keep == HollowBodyCommand.Inside);
        var inside = sizes.Select((length, i) => keeps || i == open ? length : length - (2 * shell.Thickness)).ToArray();
        var outside = sizes.Select((length, i) => keeps ? length + ((i == open ? 1 : 2) * shell.Thickness) : length).ToArray();
        var (first, second) = open == 0 ? (1, 2) : open == 1 ? (0, 2) : (0, 1);
        plan = plan with
        {
            Hollow = hollow.FeatureId,
            RimStep = keeps ? hollow.FeatureId : box.FeatureId,
            Inside = inside,
            Outside = outside,
            Rim = sizes[open] / 2,
            Wall = shell.Thickness,
            Open = open,
            OpenSign = sign == '-' ? -1 : 1,
            Along = inside[second] > inside[first] ? second : first,
            Steps = Moves(before, moves),
        };
        if (cut is not { Values: { } values, Choices: { } choices })
            return plan;

        // The way of the cut is in the frame of the body, so the steps turn it back.
        var way = Placements.Direction(Placements.Inverse(plan.Steps), values["directionX"], values["directionY"], values["directionZ"]);
        double[] ways = [way.X, way.Y, way.Z];
        var along = Array.IndexOf(ways, ways.MaxBy(Math.Abs));
        var hinge = choices["kind"] == CutForLidCommand.Hinge;
        double At(string name) => values.GetValueOrDefault(name);
        plan = plan with
        {
            Cut = cut.FeatureId,
            Along = hinge ? 3 - open - along : along,
            WaySign = ways[along] < 0 ? -1 : 1,
            Values = values,
            Gap = choices.GetValueOrDefault("gapFunction"),
            WallExtra = At("wallSide") - At("grooveDepth"),
            HeightExtra = hinge ? At("lidHeight") - At("wall") : At("grooveHeight") - At("lidThickness"),
            Loaded = hinge ? new LidChoice(CutForLidCommand.Hinge, Thickness: At("wall"), LengthExtra: At("lidWidthExtra"), WidthExtra: At("lidLengthExtra"))
                : IsRim(choices["kind"]) ? new LidChoice(choices["kind"], choices.GetValueOrDefault("catch") == CutForLidCommand.Arms, At("lidThickness"),
                    LengthExtra: At("lidLengthExtra"), WidthExtra: At("lidWidthExtra"), RimDepth: At("rimDepth"), RimGap: values.TryGetValue("gap", out var gap) ? gap : null)
                : new LidChoice(CutForLidCommand.Slide, choices.GetValueOrDefault("catch") == CutForLidCommand.Arms, At("lidThickness"), At("lipThickness"), At("grooveDepth"),
                    LengthExtra: At("lidLengthExtra"), WidthExtra: At("lidWidthExtra"), LipRise: values.TryGetValue("lipRise", out var rise) ? rise : null),
        };

        var lid = rows.Values.FirstOrDefault(row => row.Kind == LidKind && cuts[row.FeatureId] == cut.FeatureId
            && places.ContainsKey(End(rows, row.FeatureId)));
        if (lid is null)
            return plan;
        var live = End(rows, lid.FeatureId);
        var joint = joints.FirstOrDefault(row => JointKinds.Of(row.Kind, @fixed: false, pivot: hinge, slider: !hinge, planar: false, ball: false, turningSlide: false) && row.ChildBodyId == live);
        var pin = hinge && joint is not null && Chain(rows, joint.ParentBodyId) is [{ Kind: PartSizes.Cylinder }] ? joint.ParentBodyId : (Guid?)null;
        HashSet<Guid> closing = [lid.FeatureId, live, cut.FeatureId, hollow.FeatureId, box.FeatureId, body];
        var fits = session.Query<FitsInfo>(new GetFitsQuery()).GetAwaiter().GetResult().Result?.Fits ?? [];
        bool Ours(Design.Contracts.Fits.FitRecord fit)
        {
            Guid?[] faces = [fit.FaceA.FeatureId, fit.FaceB.FeatureId, fit.OppositeA?.FeatureId, fit.OppositeB?.FeatureId];
            var named = faces.OfType<Guid>().ToList();
            return named.Any(id => id == pin) || (named.Any(id => id == lid.FeatureId || id == live) && named.All(closing.Contains));
        }

        return plan with
        {
            LidMade = lid.FeatureId,
            Lid = live,
            LidPlacement = places[live],
            Joint = joint,
            Pin = pin,
            Loaded = joint?.Limits?.Upper is { Cos: var cos, Sin: var sin } && hinge ? plan.Loaded with { Opening = Math.Round((Math.Atan2(sin, cos) * 180 / Math.PI) + (sin < 0 ? 360 : 0), 6) } : plan.Loaded,
            Fits = [.. fits.Where(fit => Ours(fit.Fit)).Select(fit => fit.Fit.Id)],
            Held = [.. joints.Where(row => row.ChildBodyId == live || (pin is not null && (row.ChildBodyId == pin || row.ParentBodyId == pin))).Select(row => row.Id)],
        };
    }

    // A new box that is open at its top, with its given sizes inside.
    public static LidPlan OfBox(Guid box, HollowBodyCommand hollow, double x, double y, double z) => new()
    {
        Body = hollow.CommandId,
        Box = box,
        Hollow = hollow.CommandId,
        RimStep = hollow.CommandId,
        Inside = [x, y, z],
        Outside = [x + (2 * hollow.Thickness), y + (2 * hollow.Thickness), z + hollow.Thickness],
        Rim = z / 2,
        Wall = hollow.Thickness,
        Along = y > x ? 1 : 0,
    };

    internal static Dictionary<Guid, FeatureInfo> Rows(DocumentSession session)
        => session.Query<FeaturesInfo>(new GetFeaturesQuery()).GetAwaiter().GetResult().Result?.Features.ToDictionary(row => row.FeatureId) ?? [];

    // The steps of a part, from its last one to the first.
    internal static List<FeatureInfo> Chain(Dictionary<Guid, FeatureInfo> rows, Guid body)
    {
        var chain = new List<FeatureInfo>();
        for (var id = body; rows.TryGetValue(id, out var row) && !chain.Contains(row); id = row.Inputs[0])
        {
            chain.Add(row);
            if (row.Inputs.Count == 0 || row.Kind == LidKind)
                break;
        }

        return chain;
    }

    // The live body that a step became.
    internal static Guid End(Dictionary<Guid, FeatureInfo> rows, Guid step)
    {
        for (var i = 0; i < rows.Count && rows.TryGetValue(step, out var row) && row.ConsumedBy is { } next; i++)
            step = next;
        return step;
    }

    private static BodyPlacement Moves(IReadOnlyList<FeatureInfo> steps, Dictionary<Guid, BodyPlacement?> moves)
    {
        var all = BodyPlacement.Identity;
        foreach (var step in steps.Reverse())
        {
            if (moves[step.FeatureId] is { } move)
                all = Placements.Compose(move, all);
        }

        return all;
    }
}
