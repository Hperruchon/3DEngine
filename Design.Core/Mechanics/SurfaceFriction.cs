using Design.Contracts;
using Design.Contracts.Data;
using Design.Core.Commands;
using Design.Core.Data;
using Design.Values;

namespace Design.Core.Mechanics;

// ADR-0810 item 4 (row S7.5, TASK-1632; docs/design/sheets/sol-chocs-marche.md, section 5): the friction and the bounce between a body and the floor, from the data sheet of
// their two surfaces. The name of the pair is exact: with no sheet of this name, the numbers have the widest range and the state "unknown", and never those of a near pair.
internal static class SurfaceFriction
{
    // The slip starts, and the slip goes on. A friction with another condition, or with none, is for the two.
    private const string StartsWith = "start", SlidesWith = "slide";

    // 1.0 is above the highest value that was read for the foot of a robot, 0.97. The plan gives 0.9 for a bounce that nobody knows.
    private const double MostFriction = 1.0, MostBounce = 0.9;

    // The surface that each material of the library gives.
    private static readonly Dictionary<string, string> OfMaterial = new(StringComparer.Ordinal)
    {
        ["pla-basic"] = "pla",
        ["petg-basic"] = "petg",
        ["petg-hf"] = "petg",
        ["s235jr"] = "steel",
    };

    public static FloorContact Between(Document document, BodyRecord body, string floor)
    {
        var (shape, _, isCurrent) = ContactShapeResults.Of(document, body);
        var surface = shape?.Surface ?? (MakingResults.Of(document, body).Making?.MaterialId is { } id && DataSheetResults.Find(document, id) is { } material ? OfMaterial.GetValueOrDefault(material.Key) : null);
        var pair = surface is null or Contracts.Mechanics.FloorRecord.UnknownSurface ? null : string.CompareOrdinal(surface, floor) <= 0 ? $"{surface}+{floor}" : $"{floor}+{surface}";
        var sheet = Sheet(document, pair);
        var values = sheet is null ? [] : DataValues.InEffect(sheet);
        var friction = values.Where(value => value.Key == "friction").ToList();
        return new(body.Handle.Id, shape, isCurrent, surface, sheet is null ? null : pair,
            Range(friction.Where(value => !Has(value, SlidesWith)), MostFriction),
            Range(friction.Where(value => !Has(value, StartsWith)), MostFriction),
            Range(values.Where(value => value.Key == "bounce"), MostBounce));
    }

    // The conditions of the measures of a pair, such as a dry and smooth steel. The numbers are for them only.
    public static IReadOnlyList<string> Conditions(Document document, string? pair)
        => Sheet(document, pair) is { } sheet ? [.. DataValues.InEffect(sheet).Select(value => value.Condition).OfType<string>().Distinct()] : [];

    private static DataSheetRecord? Sheet(Document document, string? pair)
        => DataSheetResults.All(document).Where(item => item.Family == DataSheetRecord.SurfacePair && item.Key == pair).MaxBy(item => item.Version);

    private static bool Has(DataValue value, string start) => value.Condition?.StartsWith(start, StringComparison.OrdinalIgnoreCase) == true;

    // All the values together: the lowest side, the highest side and the lowest state. A side that nobody gave is the end of the widest range.
    private static LowHigh Range(IEnumerable<DataValue> values, double most)
    {
        var known = values.Select(value => DataValues.Numbers(value, "1")).ToList();
        return known.Count == 0
            ? new(0, null, most, ValueState.Unknown)
            : new(known.Min(value => value.Low ?? 0), known.Count == 1 ? known[0].Value : null, known.Max(value => value.High ?? Math.Max(most, value.Value ?? value.Low ?? 0)), known.Min(value => value.State));
    }
}

// One body and the floor. Pair is the name of the data sheet, or null with none. ShapeIsCurrent is false when the numbers of Shape were given for another shape of the body.
internal sealed record FloorContact(Guid BodyId, Contracts.Mechanics.ContactShapeRecord? Shape, bool ShapeIsCurrent, string? Surface, string? Pair, LowHigh Start, LowHigh Slide, LowHigh Bounce);
