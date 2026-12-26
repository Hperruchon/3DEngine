using System.Globalization;
using System.Numerics;
using Client.Core.Numeric;
using Design.Core.Queries;
using Design.Values;
using ImGuiNET;

namespace Client.App.Ui;

// Row S6.4 (TASK-1694, EL-20): a wire that goes through a joint. The words come from CheckWireMotionQuery (S6.3), and this page only shows them and plays the travel.
internal sealed partial class WiringTool
{
    public const string FaultItem = "Wiring travel fault", FreeLengthItem = "Wiring travel length", TravelItem = "Wiring travel play", RestItem = "Wiring travel rest";

    private const double OneWay = 4;

    private double _travelled;

    // The place of the travel that the scene shows: the section that starts at the point First of the path, and the angle of its joint. Null: each part is at its place in the project.
    public sealed record Pose(Guid Path, int First, double Angle, bool Runs);

    public Pose? Travel { get; private set; }

    // The length that the person typed for a path. The project does not keep it. Each change gives a new object, and the check starts again.
    public IReadOnlyDictionary<Guid, double> FreeLengths { get; private set; } = new Dictionary<Guid, double>();

    // The lower stop of a joint and its travel, in degrees, or null when the joint has no known travel.
    public Func<Guid, (double Lower, double Sweep)?> TravelOf { get; set; } = _ => null;

    // The part of the wire that is refused at the angle of the scene, in pixels.
    public IReadOnlyList<(Vector2 A, Vector2 B)> FaultLine { get; set; } = [];

    public IReadOnlyList<WireMotionSection> SectionsOf(Guid path) => Shown.Motions.GetValueOrDefault(path)?.Sections ?? [];

    // The machine goes back to its place.
    public void Rest() => (Travel, _travelled, FaultLine) = (null, 0, []);

    private IEnumerable<Row> TravelRows(Wire wire, WirePathInfo path, Action<NumericPad, Action<double[]>> local)
    {
        var sections = SectionsOf(path.WirePathId);
        foreach (var (reason, i) in wire.Reasons.Where(reason => reason.OnPath).Select((reason, i) => (reason, i)))
        {
            Action? show = reason.At is { } at && sections.Any(section => section.FirstPoint == at.First) ? () => Travel = new(path.WirePathId, at.First, at.Angle, false) : null;
            yield return new(show is null ? null : $"{FaultItem} {i}", reason.Text, Word: reason.Word, Whole: true, Run: show);
        }

        if (sections.Count == 0)
            yield break;
        // The check takes one length, so a wire with two sections that move keeps its drawn lengths.
        if (sections is [{ FreeLength: { } free }])
        {
            yield return new(FreeLengthItem, texts.Get("wiring.motion.length"), FreeLengths.ContainsKey(path.WirePathId) ? null : texts.Get("wiring.motion.drawn"), FitCard.With(texts.Get("wiring.mm"), Said(free)),
                Run: () => local(new NumericPad(texts.Get("wiring.motion.length"), "mm", new PadField(texts.Get("wiring.motion.length"), string.Empty)), values =>
                {
                    if (values[0] > 0)
                        FreeLengths = new Dictionary<Guid, double>(FreeLengths) { [path.WirePathId] = values[0] };
                }));
        }

        foreach (var section in sections)
        {
            if (section.JointId is not { } joint || TravelOf(joint) is not { } way)
                continue;
            var here = Travel is { } pose && pose.Path == path.WirePathId && pose.First == section.FirstPoint ? Travel : null;
            if (here is { Runs: true })
            {
                _travelled = (_travelled + ImGui.GetIO().DeltaTime) % (2 * OneWay);
                Travel = here with { Angle = way.Lower + (way.Sweep * (1 - Math.Abs(1 - (_travelled / OneWay)))) };
            }

            yield return new($"{TravelItem} {section.FirstPoint}", texts.Get(here is { Runs: true } ? "wiring.motion.stop" : "wiring.motion.play"), Marked: true,
                Right: here is null ? null : FitCard.With(texts.Get("wiring.motion.angle"), Said(Travel!.Angle)), Run: () =>
                {
                    _travelled = here is null ? 0 : (here.Angle - way.Lower) / way.Sweep * OneWay;
                    Travel = here is { Runs: true } ? here with { Runs = false } : new(path.WirePathId, section.FirstPoint, here?.Angle ?? way.Lower, true);
                });
            if (here is not null)
                yield return new(RestItem, texts.Get("wiring.motion.rest"), Run: Rest);
        }

        yield return new(null, texts.Get("wiring.motion.life"), Whole: true);
    }

    private static string Said(double value) => WindowTexts.Number(Math.Round(value, 1).ToString(CultureInfo.InvariantCulture));
}
