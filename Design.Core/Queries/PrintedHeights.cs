using Design.Kernel;
using Design.Making;
using Design.Values;

namespace Design.Core.Queries;

// ADR-0816 items 2 and 4 (row B7.3, TASK-1644): a gap along the direction in which the layers go up, for the two parts of one line of CheckMaking. LayeredGap
// has the calculation. This class gives it the heights of the four faces over the plates, and the thicknesses that the two processes have.
internal sealed class PrintedHeights
{
    // The thicknesses that the program of a home printer proposes, in mm.
    internal static readonly double[] Thicknesses = [0.08, 0.12, 0.16, 0.20, 0.24, 0.28];

    private readonly double _total;
    private readonly FitRange _range;
    private readonly (PartError? Inside, PartError? Outside) _errors;
    private readonly Side _inside, _outside;
    private readonly List<Guid> _open = [];

    // Faces are the two faces of the gap that this part has. IsLayered is true when the layers of the part go along the gap.
    internal sealed record Side(MadePart Part, IReadOnlyList<FlatGap.Face> Faces, KernelSolid Solid, bool IsLayered)
    {
        // For a gap under slopes: true when the part is printed with its floor under its slopes.
        public bool IsUpright { get; init; }
    }

    public PrintedHeights(double total, FitRange range, (PartError? Inside, PartError? Outside) errors, Side inside, Side outside, List<MissingValue> missing)
    {
        (_total, _range, _errors, _inside, _outside) = (total, range, errors, inside, outside);
        var states = new List<ValueState>();
        foreach (var side in Layered)
        {
            if (side.Part.Layers(missing) is { } layers)
                states.Add(layers.State);
            else if (!side.Part.Has("layer"))
                _open.Add(side.Part.BodyId);
        }

        State = states.Count == Layered.Count() ? states.Min() : ValueState.Unknown;
        Gap = State == ValueState.Unknown ? null : With(null);
    }

    // Null when a thickness or an error is missing, or when no sure face is on the plate.
    public LayeredGap? Gap { get; }

    // The weakest state of the thicknesses.
    public ValueState State { get; }

    public IReadOnlyList<PlateFace> Plates => [.. Layered.Select(side => side.Part.Plate).OfType<PlateFace>()];

    private IEnumerable<Side> Layered => new[] { _inside, _outside }.Where(side => side.IsLayered);

    private bool HasPlates => Layered.All(side => side.Part.Plate is { Reason: null });

    // Plain is the word of the same gap with no layers, and nothing is missing.
    public (Verdict Word, string? Reason) Word(string drawnVerdict, Verdict plain)
        => HasPlates ? Word(Gap!, State, drawnVerdict, plain) : (Verdict.NotVerified, MakingReason.NoPlateFace);

    // The answer for each usual thickness. A part with a thickness keeps it when the other one has none.
    public IReadOnlyList<LayerChoice> Choices(string drawnVerdict, Verdict plain)
    {
        var choices = new List<LayerChoice>();
        foreach (var thickness in Thicknesses)
        {
            if (With(thickness) is not { } gap)
                return [];
            var state = Layered.Min(side => side.Part.Layers([], Changes(side) ? thickness : null)!.Value.State);
            choices.Add(new LayerChoice(thickness, gap.Gaps, new MadeRange(gap.Worst.Low!.Value, gap.Worst.High!.Value), Verdicts.Token(Word(gap, state, drawnVerdict, plain).Word)));
        }

        return choices;
    }

    private static (Verdict Word, string? Reason) Word(LayeredGap gap, ValueState state, string drawnVerdict, Verdict plain)
    {
        var guessed = gap.Best.State == ValueState.Supposed || gap.Worst.State == ValueState.Supposed;
        var (word, reason) = CheckMakingQueryHandler.Word(gap.Word(), guessed, drawnVerdict);
        if ((plain == Verdict.Good && word is Verdict.Depends or Verdict.Refused) || gap.HasNoLayer)
            reason = MakingReason.LayersDecide;
        return PartChecks.Trusted(word, reason, state);
    }

    private bool Changes(Side side) => _open.Count == 0 || _open.Contains(side.Part.BodyId);

    // Layer takes the place of the thickness that is missing, or of each one when none is missing. Null is the thickness of each process.
    private LayeredGap? With(double? layer)
    {
        if (!HasPlates || _errors is not ({ } inside, { } outside) || SizeOf(_inside, layer) is not { } slot || SizeOf(_outside, layer) is not { } tongue)
            return null;
        return new LayeredGap(_total, _range, (inside, outside), slot, tongue);
    }

    private LayeredSize? SizeOf(Side side, double? layer)
    {
        LayerHeight? layers = null;
        if (side.IsLayered)
        {
            if (side.Part.Layers([], layer is not null && Changes(side) ? layer : null) is not { } read)
                return null;
            layers = read.Height;
        }

        // A part that keeps its drawn size needs no plate: only the length between its two faces counts.
        var up = side.IsLayered ? -side.Part.Down!.Value : side.Faces[0].Normal;
        var plate = side.Solid.Polygons.Min(polygon => polygon.Vertices.Min(point => FlatGap.Point.Of(point).Dot(up)));
        var heights = side.Faces.Select(face => face.Pieces.SelectMany(piece => piece).Select(point => point.Dot(up) - plate).ToList())
            .Select(face => (Low: face.Min(), High: face.Max())).OrderBy(face => face.Low).ToList();
        return new LayeredSize(heights[0], heights[^1], layers);
    }
}
