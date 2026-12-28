using System.Globalization;
using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.FreeForm;
using Design.Core.Queries;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

/// <summary>
/// A box or a cylinder that a FreeBase made free (ADR-0879). It is in no log: the log holds the first command and each edit, and this is their
/// sum. The properties have no setter, because a copy must never keep the skin of another form.
/// </summary>
internal sealed record FreedBase : Command
{
    private (FreeSkin? Skin, ErrorDetail? Fault)? _skin;

    [System.Diagnostics.CodeAnalysis.SetsRequiredMembers]
    public FreedBase(Command made, FreeFormRecord form)
    {
        (Base, Form) = (made, form);
        CommandId = made.CommandId;
    }

    public Command Base { get; }

    public FreeFormRecord Form { get; }

    public override string Name => Base.Name;

    public override int SchemaVersion => Base.SchemaVersion;

    /// <summary>The skin or the reason that there is none, calculated one time: the command checks it, then the rebuild uses it.</summary>
    public (FreeSkin? Skin, ErrorDetail? Fault) Skin(CancellationToken ct = default) => _skin ??= Form.Skin(Base, ct);
}

/// <summary>The step of a free form: its solid is the mesh of its skin. The kernel has no exact solid of it, so each exact answer gives a reason.</summary>
internal sealed class FreedStep(FreedBase free) : FirstStep(free)
{
    private const string NoExact = ExactSolid.FreeText;

    public override ExtrudeCommand? Profile => null;

    public override IReadOnlyDictionary<string, double>? Sizes => ShapeStepList.Of(free.Base)?.Sizes;

    public override Command? Resized(Command size) => Change(size).Free;

    /// <summary>The form after the edit, or the reason of a refusal. Both are null when the command does not edit a free form.</summary>
    public (Command? Free, ErrorDetail? Fault) Change(Command edit)
    {
        switch (edit)
        {
            case UnfreeBaseCommand:
                return (free.Base, null);
            case FreeBaseCommand:
                return (null, new(DiagnosticCodes.FreeUnsupported, "The base is already free. Make it exact again before you give it other cells."));
            case MoveCagePointsCommand move:
                return Moved(move);
            case SetCageCreaseCommand set:
                return Creased(set);
            case KeepMatterCommand keep:
                return Kept(keep);
            default:
                return (ShapeStepList.Of(free.Base)?.Resized(edit) is { } sized ? new FreedBase(sized, free.Form) : null, null);
        }
    }

    private (Command? Free, ErrorDetail? Fault) Moved(MoveCagePointsCommand move)
    {
        if (move.Mirror is not ("" or "x" or "y" or "xy"))
            return Invalid($"The mirror '{move.Mirror}' is not one of \"\", \"x\", \"y\" and \"xy\".");
        if (!double.IsFinite(move.Dx) || !double.IsFinite(move.Dy) || !double.IsFinite(move.Dz))
            return Invalid("A movement of a point is not a finite number.");
        var (grid, limit) = free.Form.Grid(free.Base);
        if (grid is null)
            return (null, limit);
        var points = new List<int>();
        foreach (var text in move.Points.Split(','))
        {
            if (Number(text) is not { } point)
                return Invalid($"'{text}' is not the number of a point.");
            if (point >= grid.Points.Count)
                return (null, new(DiagnosticCodes.CageItemNotFound, $"The cage has no point {point}: its points are 0 to {grid.Points.Count - 1}."));
            points.Add(point);
        }
        return (new FreedBase(free.Base, free.Form.Moved(grid, points, new(move.Dx, move.Dy, move.Dz), move.Mirror)), null);
    }

    private (Command? Free, ErrorDetail? Fault) Kept(KeepMatterCommand keep)
    {
        if (!double.IsFinite(keep.Thickness) || keep.Thickness < 0)
            return Invalid("The thickness of the kept matter is not 0 or a positive number.");
        var kept = free.Form.Kept;
        return (new FreedBase(free.Base, free.Form with { Kept = keep.Thickness == 0 ? kept.Remove(keep.StepId) : kept.SetItem(keep.StepId, keep.Thickness) }), null);
    }

    private (Command? Free, ErrorDetail? Fault) Creased(SetCageCreaseCommand set)
    {
        if (set.Crease is not (>= 0 and <= 4 or Cage.Sharp))
            return Invalid($"The crease {set.Crease} is not 0 to 4, and not {Cage.Sharp} (sharp).");
        var (grid, limit) = free.Form.Grid(free.Base);
        if (grid is null)
            return (null, limit);
        var known = grid.Edges.ToHashSet();
        var creases = free.Form.Creases;
        foreach (var text in set.Edges.Split(','))
        {
            var ends = text.Split(':');
            if (ends.Length != 2 || Number(ends[0]) is not { } from || Number(ends[1]) is not { } to)
                return Invalid($"'{text}' is not an edge: write the numbers of its two points, as 3:8.");
            var edge = StartGrid.Edge(from, to);
            if (!known.Contains(edge))
                return (null, new(DiagnosticCodes.CageItemNotFound, $"The cage has no edge between the points {from} and {to}."));
            creases = creases.SetItem(edge, (int)set.Crease);
        }
        return (new FreedBase(free.Base, free.Form with { Creases = creases }), null);
    }

    private static int? Number(string text)
        => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : null;

    private static (Command? Free, ErrorDetail? Fault) Invalid(string message) => (null, new(DiagnosticCodes.CageInvalid, message));

    public override (Guid Key, bool Changed, string? Failure) Rebuild(Regeneration.Solids run, Guid handle, Guid key)
        => free.Skin() is { Skin: { } skin }
            ? Again(run, handle, key, [.. skin.Points.SelectMany(point => new[] { point.X, point.Y, point.Z })], [.. skin.Triangles])
            : (handle, false, free.Skin().Fault!.Message);

    public override (KernelSolid? Solid, string? Reason) Solid(KernelWalk walk, Guid handle) => (null, NoExact);

    public override Dictionary<FaceTag, SideCurve> Curves(KernelWalk walk, Guid handle) => [];

    public override KernelProjection.Placement? Placed(FeatureGraph graph) => null;

    public override string? FaceForm(DatumReference reference) => NoExact;

    public override (DatumFrame? Frame, string? Reason) Face(
        DatumReference reference, Func<ExtrudeCommand, DatumResolver.ExtrudeState> state, Func<Guid, DatumFrame?> frameOf) => (null, NoExact);

    public override (Vector3R Origin, Vector3R U, Vector3R V, Vector3R Normal)? ExactFace(KernelWalk walk, DatumReference reference, DatumFrame face) => null;

    public override string? PointForm(DatumReference reference) => NoExact;

    public override (IReadOnlyList<DatumPoint>? Points, string? Reason) Points(
        DatumReference reference, Func<ExtrudeCommand, DatumResolver.ExtrudeState> state, Func<Guid, DatumFrame?> frameOf) => (null, NoExact);

    public override (double Volume, Vector3R Centre)? Mass(Document document) => null;

    public override (MeasureCurve.Sector? Arc, string? Reason) CurvedFace(Document document, FaceTag tag, bool arcs, KernelProjection.Placement placed)
        => (null, NoExact);

    public override CutMass.Tool? Tool(KernelProjection.Placement placed, Document document, FaceTag? tag, SideCurve? curve) => null;
}
