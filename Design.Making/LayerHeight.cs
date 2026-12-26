using Design.Values;

namespace Design.Making;

// ADR-0816 item 1 (row B7.3, TASK-1644; docs/design/sheets/nervures-fabrication.md, section 7.5): the height that a surface gets when each layer has the same
// thickness. The first layer has its own. A height goes to the nearest layer, and the lowest point of the part has the height 0.
public sealed class LayerHeight
{
    // The numbers are decimal, so the middle of a layer is exactly in the middle.
    private const decimal Nothing = (decimal)FitTable.OnLimit;

    private LayerHeight(decimal first, decimal layer) => (First, Layer) = (first, layer);

    // In mm.
    public decimal First { get; }

    public decimal Layer { get; }

    // Null for a thickness that no printer has.
    public static LayerHeight? Of(double first, double layer)
        => first is >= 0.001 and <= 1000 && layer is >= 0.001 and <= 1000 ? new((decimal)first, (decimal)layer) : null;

    // Each printed height that a surface between the two heights can get, the lowest first. In the middle of a layer the program that prepares the print can
    // take the one or the other, so there are two.
    public IReadOnlyList<decimal> Printed(double low, double high)
    {
        var (from, to) = (LayerOf((decimal)low - Nothing), LayerOf((decimal)high + Nothing));
        var heights = new List<decimal>();
        for (var layer = from; layer <= to; layer++)
            heights.Add(HeightOf(layer));
        return heights;
    }

    // The volume of a part in mm3 when each point of its surface goes to its printed height. Pieces are its whole surface, and down goes to the plate.
    public LowHigh Volume(IReadOnlyList<SurfacePiece> pieces, (double X, double Y, double Z) down)
    {
        ArgumentNullException.ThrowIfNull(pieces);
        double Along((double X, double Y, double Z) at) => (at.X * down.X) + (at.Y * down.Y) + (at.Z * down.Z);
        var plate = pieces.Max(piece => piece.Points.Max(Along));
        var (low, high) = (0.0, 0.0);
        foreach (var piece in pieces)
        {
            var seen = -Along(piece.Normal) * SurfaceInAir.Area(piece.Points);
            if (Math.Abs(seen) <= FitTable.OnLimit)
                continue;
            var heights = Printed(plate - piece.Points.Max(Along), plate - piece.Points.Min(Along));
            var (a, b) = (seen * (double)heights[0], seen * (double)heights[^1]);
            (low, high) = (low + Math.Min(a, b), high + Math.Max(a, b));
        }

        return new LowHigh(low, null, high, ValueState.Standard);
    }

    // The layer 0 is the first one, and -1 is the plate.
    internal decimal HeightOf(decimal layer) => layer < 0 ? 0 : First + (Layer * layer);

    private decimal LayerOf(decimal height) => height >= First ? Math.Floor(((height - First) / Layer) + 0.5m) : 2 * height >= First ? 0 : -1;
}
