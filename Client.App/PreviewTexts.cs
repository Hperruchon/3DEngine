using System.Globalization;
using Client.App.Ui;
using Design.Contracts.Joints;
using Design.Core.Commands;
using Design.Core.Preview;

namespace Client.App;

// One line of the changes of a proposal. Amber is what the assistant changes, and Quiet is a word that only helps to read.
internal sealed record PreviewLine(string Item, string Text, bool Amber = false, bool Quiet = false);

// Row B2.13 (TASK-0680; screens.md 2.4): what a waiting proposal changes, before and after, in words.
internal static class PreviewTexts
{
    // The most rows of one kind; more give "and n more".
    public const int Rows = 4;

    public const string NeverItem = "Preview:never", ChangedItem = "Preview:changed";

    // What an accept does beyond the change that was asked: the new faults, the parts that go, and the pairs that no calculation answered.
    // A preview that is old, refused or stopped gives no count.
    internal static (int Faults, int Going, int Lost, int NotChecked) Consequence(PreviewCard card)
        => (card.Checks.Count(pair => pair.After?.Check?.Fault == true && pair.Before?.Check?.Fault != true), card.Bodies?.Removed.Count ?? 0,
            card.Dependants.Count, card.Checks.Count(pair => pair.After?.State == PairStates.Limit));

    // The amber line over « Accepter ». A result that is not known says so. Null only when the calculation is complete and finds nothing.
    public static string? Warning(PreviewCard? card, int commands)
    {
        if (card is null)
            return WindowTexts.Say("proposal.no-result");
        if (!card.Current)
            return WindowTexts.Say("proposal.updating");
        if (card.Error is { } error)
            return WindowTexts.Say("proposal.no-preview", ReasonTexts.Of(error, error));
        if (card.FailedIndex is { } failed)
            return WindowTexts.Say("proposal.stops", failed + 1, commands, ReasonTexts.Of(card.FailedCode, card.FailedCode));
        var (faults, going, lost, notChecked) = Consequence(card);
        var shown = new List<string>();
        if (faults > 0)
            shown.Add(Count(faults, "proposal.faults.one", "proposal.faults.many"));
        if (going > 0)
            shown.Add(Count(going, "proposal.going.one", "proposal.going.many"));
        if (lost > 0)
            shown.Add(Count(lost, "proposal.lost.one", "proposal.lost.many"));
        if (notChecked > 0)
            shown.Add(Count(notChecked, "proposal.unchecked.one", "proposal.unchecked.many"));
        return shown.Count == 0 ? null : string.Join(" · ", shown);
    }

    private static string Count(int count, string one, string many) => count == 1 ? WindowTexts.Say(one) : WindowTexts.Say(many, count);

    // The lines under « Détails ».
    public static IReadOnlyList<PreviewLine> LinesOf(PreviewCard card, IReadOnlyList<LiveBody> bodies, string unit)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(bodies);
        var lines = new List<PreviewLine>();
        if (card.Held is not null)
            lines.Add(new(ChangedItem, WindowTexts.Say("proposal.changed"), Amber: true));
        // The warning over the buttons gives the reason: no result is known.
        if (card.Error is not null)
            return lines;

        string Name(Guid id) => card.BodyName(id) ?? (bodies.FirstOrDefault(body => body.Id == id) is { } live ? live.Label : id.ToString()[..8]);

        void List<T>(string item, IReadOnlyList<T> values, Action<T, int> add)
        {
            for (var i = 0; i < values.Count && i < Rows; i++)
                add(values[i], i);
            if (values.Count > Rows)
                lines.Add(new($"{item}:more", WindowTexts.Say("gaps.more", values.Count - Rows), Quiet: true));
        }

        if (card.Measures.Count == 0)
            lines.Add(new("Preview:measure:none", WindowTexts.Say("preview.none"), Quiet: true));
        List("Preview:measure", card.Measures, (measure, index) =>
        {
            var after = Volume(measure.After);
            lines.Add(measure.Before is null
                ? new($"Preview:measure:{index}", WindowTexts.Say("preview.new", Name(measure.BodyId), after), Amber: true)
                : new($"Preview:measure:{index}", WindowTexts.Say("preview.volume", Name(measure.BodyId), Change(Volume(measure.Before), after)), Amber: Volume(measure.Before) != after));
            if (measure.After.Box is { } box)
            {
                var before = measure.Before?.Box is { } old ? Size(old) : Size(box);
                lines.Add(new($"Preview:size:{index}", WindowTexts.Say("preview.size", Change(before, Size(box))), Amber: before != Size(box)));
            }
        });
        if (card.Measures.Count > 0)
            lines.Add(new("Preview:unit", WindowTexts.Say("preview.unit", unit), Quiet: true));

        if (card.Dependants.Count > 0)
            lines.Add(new("Preview:unresolved", WindowTexts.Say("remove.lost"), Quiet: true));
        List("Preview:unresolved", card.Dependants, (dependant, index) => lines.Add(new($"Preview:unresolved:{index}", DependantTexts.Of(dependant), Amber: true)));

        if (card.Limits.Count > 0)
            lines.Add(new("Preview:limits", WindowTexts.Say("preview.limits"), Quiet: true));
        List("Preview:limits", card.Limits, (change, index) => lines.Add(new($"Preview:limits:{index}", LimitText(change, Name(change.ChildBodyId), unit), Amber: true)));

        if (card.Sketches.Count > 0)
            lines.Add(new("Preview:solver", WindowTexts.Say("preview.solver"), Quiet: true));
        List("Preview:solver", card.Sketches, (sketch, index) =>
        {
            var name = card.SketchNames.TryGetValue(sketch.SketchId, out var known) ? known : WindowTexts.Say("preview.new-sketch");
            var after = sketch.After;
            var residual = after.State == SketchStates.Over && after.Residual is { } value ? WindowTexts.Say("preview.residual", Number(value)) : string.Empty;
            lines.Add(new($"Preview:solver:{index}", WindowTexts.Say("preview.sketch", name, Solved(after.State), after.Freedom) + residual, Amber: after.State == SketchStates.Over));
        });

        if (card.Checks.Count > 0)
            lines.Add(new("Preview:checks", WindowTexts.Say("preview.checks"), Quiet: true));
        List("Preview:checks", card.Checks, (pair, index) =>
        {
            var (before, after) = (pair.Before?.State ?? PairStates.Apart, pair.After?.State ?? PairStates.Apart);
            lines.Add(new($"Preview:check:{index}", WindowTexts.Say("preview.pair", Name(pair.BodyIdA), Name(pair.BodyIdB), Change(Pair(before), Pair(after))),
                Amber: after is PairStates.Overlapping or PairStates.Limit or PairStates.Refused));
        });

        if (card.ShapesLeftOut > 0)
            lines.Add(new("Preview:left-out", Count(card.ShapesLeftOut, "preview.large.one", "preview.large.many"), Quiet: true));
        return lines;
    }

    // A state that nobody knows gives its own word, never a good one.
    private static string Pair(string state) => state switch
    {
        PairStates.Apart => WindowTexts.Say("preview.pair.apart"),
        PairStates.Touching => WindowTexts.Say("preview.pair.touching"),
        PairStates.Overlapping => WindowTexts.Say("preview.pair.overlapping"),
        PairStates.Limit => WindowTexts.Say("preview.pair.limit"),
        PairStates.Refused => WindowTexts.Say("preview.pair.refused"),
        _ => state,
    };

    private static string Solved(string state) => state switch
    {
        SketchStates.Solved => WindowTexts.Say("preview.sketch.solved"),
        SketchStates.Under => WindowTexts.Say("preview.sketch.under"),
        SketchStates.Over => WindowTexts.Say("preview.sketch.over"),
        _ => state,
    };

    private static string Change(string before, string after) => before == after ? after : $"{before} {Theme.Arrow} {after}";

    private static string Volume(BodyMeasure measure) => measure.Mass is { } mass ? Number(mass.Volume) : WindowTexts.Say("preview.no-value");

    internal static string Size(Design.Contracts.Geometry.Aabb box) => $"{Plain(box.MaxX - box.MinX)} x {Plain(box.MaxY - box.MinY)} x {Plain(box.MaxZ - box.MinZ)}";

    private static string Plain(double value) => WindowTexts.Number(Math.Round(value, 2, MidpointRounding.AwayFromZero).ToString("0.##", CultureInfo.InvariantCulture));

    // A number of the preview: no decimal from 100, and a space between the thousands. The space never ends a line.
    internal static string Number(double value)
        => WindowTexts.Number(Math.Round(value, Math.Abs(value) >= 100 ? 0 : 2, MidpointRounding.AwayFromZero).ToString("#,0.##", CultureInfo.InvariantCulture).Replace(',', '\u00A0'));

    // The limits of a joint, before and after.
    internal static string LimitText(LimitChange change, string child, string unit)
    {
        ArgumentNullException.ThrowIfNull(change);
        string Range(JointLimits? limits)
        {
            if (limits is null)
                return WindowTexts.Say("preview.no-limits");
            var turn = limits.Free == JointLimits.FreeTurn ? null : WindowTexts.Say("preview.range", TurnHandle.Text(limits.Lower), TurnHandle.Text(limits.Upper));
            var travel = limits.Free == JointLimits.FreeTravel ? null : $"{WindowTexts.Say("preview.range", Number(limits.Lower.Distance), Number(limits.Upper.Distance))} {unit}";
            var lean = limits.TiltCos is { } cos ? WindowTexts.Say("preview.lean", $"{Number(Math.Acos(cos) * 180 / Math.PI)}\u00B0") : null;
            string?[] parts = JointKinds.Of<string?[]>(change.Kind, @fixed: [travel], pivot: [turn], slider: [travel], planar: [travel], ball: [lean, turn], turningSlide: [turn, travel]);
            return string.Join(", ", parts.OfType<string>());
        }

        return WindowTexts.Say("preview.limit", child, Change(Range(change.Before), Range(change.After)));
    }
}
