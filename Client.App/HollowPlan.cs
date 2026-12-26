using System.Diagnostics.CodeAnalysis;
using Client.App.Ui;
using Client.Core.Models;
using Client.Core.Picking;
using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Queries;

namespace Client.App;

// A number of the card « Vider ». Length is also the diameter of a cylinder.
internal enum HollowField
{
    Length,
    Width,
    Height,
    Wall,
}

// Row B4.4 (TASK-0690): what the person chose for a hollow. X, Y and Z are the sizes of the first body, and 0 when it has none to give: they are
// the inside sizes when Keep is "inside", and the outside sizes when it is "outside" (ADR-0607).
internal sealed record HollowChoice(double Wall, string Open, string Keep, double X, double Y, double Z)
{
    public bool IsInside => Keep == HollowBodyCommand.Inside;

    public IReadOnlyList<string> Sides => Open.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    public double Size(HollowField field) => field switch { HollowField.Length => X, HollowField.Width => Y, HollowField.Height => Z, _ => Wall };

    public double Inside(HollowField field) => field == HollowField.Wall ? Wall : Math.Round(Size(field) - (IsInside ? 0 : Walls(field)), 9);

    public double Outside(HollowField field) => Math.Round(Size(field) + (IsInside ? Walls(field) : 0), 9);

    // An inside size typed by hand sets « du dedans » (screens.md, 4). Null for a number that the field does not take.
    public HollowChoice? With(HollowField field, double value, bool round)
    {
        if (!double.IsFinite(value) || value < 0.001)
            return null;
        if (field == HollowField.Wall)
            return this with { Wall = value };
        var inside = this with { Keep = HollowBodyCommand.Inside, X = Inside(HollowField.Length), Y = Inside(HollowField.Width), Z = Inside(HollowField.Height) };
        return field switch
        {
            HollowField.Length => inside with { X = value, Y = round ? value : inside.Y },
            HollowField.Width => inside with { Y = value },
            _ => inside with { Z = value },
        };
    }

    // A closed side opens, and an open one closes. The last open side stays.
    public HollowChoice Turn(string side)
        => !Sides.Contains(side) ? this with { Open = $"{Open}|{side}" } : Sides.Count == 1 ? this : this with { Open = string.Join('|', Sides.Where(open => open != side)) };

    // The walls across a direction: one for each side that is closed.
    private double Walls(HollowField field) => Wall * (2 - Sides.Count(side => side[1] == "xyz"[(int)field]));
}

// The part in the hand, its first body, and its hollow, or null for a new one.
internal sealed record HollowPlace(Guid Body, Guid? Hollow, Guid First, string Kind)
{
    public bool Sized => Kind is PartSizes.Box or PartSizes.Cylinder;

    public bool IsRound => Kind == PartSizes.Cylinder;

    // Null for a part with no first body.
    public static (HollowPlace Place, HollowChoice Choice)? Of(DocumentSession session, Guid body)
    {
        ArgumentNullException.ThrowIfNull(session);
        var rows = LidPlan.Rows(session);
        var chain = LidPlan.Chain(rows, body);
        if (chain.Count == 0)
            return null;
        var (first, hollow) = (chain[^1], chain.FirstOrDefault(IsHollow));
        double Value(string name) => first.Values?.GetValueOrDefault(name) ?? 0;
        var (x, y, z) = first.Kind switch
        {
            PartSizes.Box => (Value("sizeX"), Value("sizeY"), Value("sizeZ")),
            PartSizes.Cylinder => (2 * Value("radius"), 2 * Value("radius"), Value("height")),
            _ => (0, 0, 0),
        };
        return (new HollowPlace(body, hollow?.FeatureId, first.FeatureId, first.Kind),
            new HollowChoice(hollow?.Values?["thickness"] ?? 2, hollow?.Choices?["openFaces"] ?? "+z", hollow?.Choices?["keep"] ?? HollowBodyCommand.Outside, x, y, z));
    }

    public static bool IsHollow(FeatureInfo? step) => step?.Kind == LidPlan.HollowKind;

    // The commands of the choice, as one group: the new size of the first body, then the hollow, then the lid that follows its box. A new hollow gets
    // the id made.
    public IReadOnlyList<Command> Commands(DocumentSession session, HollowChoice choice, HollowChoice start, Guid made)
    {
        ArgumentNullException.ThrowIfNull(choice);
        ArgumentNullException.ThrowIfNull(start);
        var group = Guid.NewGuid();
        var commands = new List<Command>();
        if ((choice.X, choice.Y, choice.Z) != (start.X, start.Y, start.Z))
        {
            commands.Add(IsRound ? new SetCylinderSizeCommand { GroupId = group, CylinderId = First, Radius = choice.X / 2, Height = choice.Z }
                : new SetBoxSizeCommand { GroupId = group, BoxId = First, SizeX = choice.X, SizeY = choice.Y, SizeZ = choice.Z });
        }

        if (Hollow is not { } hollow)
            commands.Add(new HollowBodyCommand { CommandId = made, GroupId = group, BodyId = Body, Thickness = choice.Wall, OpenFaces = choice.Open, Keep = choice.Keep });
        else if ((choice.Wall, choice.Open, choice.Keep) != (start.Wall, start.Open, start.Keep))
            commands.Add(new SetHollowCommand { GroupId = group, HollowId = hollow, Thickness = choice.Wall, OpenFaces = choice.Open, Keep = choice.Keep });
        return commands.Count == 0 ? commands : [.. commands, .. LidPlan.Read(session, Body)?.Follow(group) ?? []];
    }

    // The side of a tap, or null. An open side has no face, so a tap through it gives it by the plane of its rim.
    public string? SideAt(DocumentSession session, PickHit hit, Camera camera)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(camera);
        var faces = session.Query<FacesInfo>(new GetFacesQuery { BodyId = Body }).GetAwaiter().GetResult().Result?.Faces ?? [];
        if (Hollow is not null && Of(session, Body) is { Choice: var now })
        {
            var (eye, forward) = (camera.Eye(), camera.Axes().Forward);
            var way = !camera.NoPerspective ? (X: eye.X - hit.Point.X, Y: eye.Y - hit.Point.Y, Z: eye.Z - hit.Point.Z) : (X: -forward.X, Y: -forward.Y, Z: -forward.Z);
            foreach (var rim in faces.Where(face => face.Normal is not null && now.Sides.Contains(face.Reference.Element)))
            {
                var n = rim.Normal!;
                var slope = (way.X * n.X) + (way.Y * n.Y) + (way.Z * n.Z);
                if (slope <= 0)
                    continue;
                var part = Math.Max(0, (((rim.Point.X - hit.Point.X) * n.X) + ((rim.Point.Y - hit.Point.Y) * n.Y) + ((rim.Point.Z - hit.Point.Z) * n.Z)) / slope);
                if (RepeatPlace.Covers(rim, (hit.Point.X + (part * way.X), hit.Point.Y + (part * way.Y), hit.Point.Z + (part * way.Z))))
                    return rim.Reference.Element;
            }
        }

        // GetFaceAt names no outside of a hollow that keeps the inside.
        return faces.FirstOrDefault(face => (face.Reference.FeatureId == First || face.Reference.FeatureId == Hollow) && face.Normal is { } n
            && (n.X * hit.Normal.X) + (n.Y * hit.Normal.Y) + (n.Z * hit.Normal.Z) > 0.999
            && Math.Abs(((face.Point.X - hit.Point.X) * n.X) + ((face.Point.Y - hit.Point.Y) * n.Y) + ((face.Point.Z - hit.Point.Z) * n.Z)) < 1e-3
            && RepeatPlace.Covers(face, (hit.Point.X, hit.Point.Y, hit.Point.Z)))?.Reference is { } flat ? Side(flat.Element) : null;
    }

    // A side that can be open, or null for another face.
    public string? Side(string element) => (Kind == PartSizes.Box ? AllSides : AllSides[4..]).Contains(element) ? element : null;

    private static readonly string[] AllSides = ["+x", "-x", "+y", "-y", "+z", "-z"];
}

// The answer of the engine to the choice, on a copy of the document. Code and Message are the refusal, or null. Fault is the code of a step that
// has no shape after the change. Rims says that a round is a sharp corner on the other side of the wall. Wall is the wall at the later rounds.
internal sealed record HollowTrial(string? Code, string? Fault, bool Rims, HollowWall? Wall, IReadOnlyList<FaceEntry> Faces)
{
    public bool Good => Code is null && Fault is null;

    [SuppressMessage("Reliability", "CA2007", Justification = "The work runs on a thread of the pool.")]
    public static async Task<HollowTrial> Run(DocumentSession copy, HollowPlace place, HollowChoice choice, HollowChoice start, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(place);
        var before = LidPlan.Rows(copy);
        var made = Guid.NewGuid();
        var commands = place.Commands(copy, choice, start, made);
        var results = commands.Count == 0 ? [] : (await copy.ApplyGroup(commands, null, ct)).Results;
        if (results.FirstOrDefault(result => result.Status != CommandStatus.Applied) is { } refused)
            return new HollowTrial(refused.Error?.Code ?? "", null, false, null, []);
        var rows = LidPlan.Rows(copy);
        var hollow = place.Hollow ?? made;
        var body = LidPlan.End(rows, hollow);
        var chain = LidPlan.Chain(rows, body);
        // A step that had a fault before counts only when it is a step of this part.
        if (rows.Values.FirstOrDefault(step => step.Fault is not null && (chain.Contains(step) || before.GetValueOrDefault(step.FeatureId)?.Fault is null)) is { } broken)
            return new HollowTrial(null, broken.Fault!.Code, false, null, []);
        var faces = await copy.Query<FacesInfo>(new GetFacesQuery { BodyId = body }, ct);
        return new HollowTrial(null, null, results.Any(result => result.Diagnostics.Any(one => one.Code == DiagnosticCodes.HollowSharpCorner)), await HollowWall.Of(copy, body, ct), faces.Result?.Faces ?? []);
    }

    // What the card says before « Créer ».
    public IReadOnlyList<string> Lines(HollowPlace place, HollowChoice choice, string unit)
    {
        ArgumentNullException.ThrowIfNull(place);
        ArgumentNullException.ThrowIfNull(choice);
        if (Code is not null)
            return [Reason(Code)];
        if (Fault is not null)
            return [WindowTexts.Say("hollow.fault", Reason(Fault))];
        List<string> lines = [];
        if (place.Sized)
            lines.Add(WindowTexts.Say("hollow.outside", Sizes(place, choice.Outside), unit));
        if (Wall is not null)
            lines.Add(Wall.Line(unit));
        if (Rims)
            lines.Add(Reason(DiagnosticCodes.HollowSharpCorner));
        lines.Add(WindowTexts.Say(choice.Sides.Count == 1 ? "hollow.side" : "hollow.sides", choice.Sides.Count));
        return lines;
    }

    public static string Reason(string code) => WindowTexts.Say(ReasonTexts.Key(code) ?? "reason.other", code);

    // Three sizes, or the diameter and the height of a cylinder.
    public static string Sizes(HollowPlace place, Func<HollowField, double> of)
    {
        var (length, height) = (LidPlan.Shown(of(HollowField.Length)), LidPlan.Shown(of(HollowField.Height)));
        return place.IsRound ? $"{length} × {height}" : $"{length} × {LidPlan.Shown(of(HollowField.Width))} × {height}";
    }
}
