namespace Design.Making;

// ADR-0827 items 1 and 2 (row B7.9, TASK-1660; docs/design/sheets/nervures-fabrication.md, section 7.10): the error of a size that a person made a few times
// and measured. The limits hold 95 percent of the parts of this maker with a confidence of 95 percent, and the error of the calliper is outside them.
public sealed class MeasuredSizes
{
    public const int Fewest = 5;
    public const int Most = 20;

    // The error of a simple calliper, in mm. It is a choice with no source, so a person can give his own.
    public const double Calliper = 0.03;

    // The size of the measuring piece, in mm.
    public const double Piece = 10;

    // Up to this size a short measured part tells the error, in mm. A longer part also shrinks along its length.
    public const double ShortUpTo = 50;

    // The factor of the spread for a number of parts. A number between two lines takes the line above it, which has the larger factor.
    private static readonly (int Count, double Factor)[] Factors = [(5, 5.094), (6, 4.423), (7, 4.013), (8, 3.736), (9, 3.535), (10, 3.382), (12, 3.163), (15, 2.955), (20, 2.752)];

    // Each length is in mm. Fewer than five measures give no limits.
    public MeasuredSizes(double drawn, IReadOnlyList<double> measures, double calliper = Calliper)
    {
        ArgumentNullException.ThrowIfNull(measures);
        if (measures.Count > Most || measures.Append(drawn).Append(calliper).Any(length => !double.IsFinite(length) || length <= 0))
            throw new ArgumentException($"A measured size has at most {Most} lengths, and each one is above 0.", nameof(measures));
        Count = measures.Count;
        if (Count < Fewest)
            return;
        var errors = measures.Select(length => length - drawn).ToList();
        var mean = errors.Sum() / Count;
        var spread = Math.Sqrt(errors.Sum(error => (error - mean) * (error - mean)) / (Count - 1));
        var factor = Factors.Last(line => line.Count <= Count).Factor;
        var width = (factor * spread) + calliper;
        Limits = new Found(mean, spread, factor, mean - width, mean + width);
    }

    public int Count { get; }

    // How many parts to make before the next answer: up to five for a first one, and then five more until the last line of the factors.
    public int More => Count < Fewest ? Fewest - Count : Math.Min(Fewest, Most - Count);

    // Null with fewer than five measures.
    public Found? Limits { get; }

    // Low and High are how much a made size is below or above its drawn size, in mm.
    public sealed record Found(double Mean, double Spread, double Factor, double Low, double High);
}
