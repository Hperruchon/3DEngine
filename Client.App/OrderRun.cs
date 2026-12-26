using Design.Contracts;
using Client.App.Ui;

namespace Client.App;

// Row B2.9 (TASK-0676, screens.md 2.4): a clear order of the person, with no assistant. One part and one size: the window sends one command
// that exists, so one undo takes it back. More than one part or size: nothing changes, and the field asks « Laquelle ? ».
internal sealed class OrderRun(ISessionHost host, BodyActions actions, SketchActions sketchActions, SessionSketches sketches, StepTexts steps, CommandField field, Action endOthers, Action<string> tell)
{
    private const int MostChoices = 8;

    private sealed record Choice(PartSize Size, SizeWord Word, double Next, string Name, bool Shared);

    // The choices of « Laquelle ? », the last change of a size (the value before it, and the value after it), and the log that they saw.
    private IReadOnlyList<Choice> _choices = [];
    private (Choice Done, double Before)? _last;
    private int? _log;

    public void Run(string text, IReadOnlyList<LiveBody> live)
    {
        ArgumentNullException.ThrowIfNull(live);
        Forget();
        var readings = ClearOrder.Readings(text);
        if (readings.Count == 0)
        {
            Say(WindowTexts.Say("field.no-assistant"));
            return;
        }

        var found = readings.Select(reading => (Reading: reading, Bodies: Named(reading, live))).ToList();
        if (readings is [{ Part.Length: 0, Box: { } made }] && actions.Selection is null)
        {
            Make(made);
            return;
        }

        var bodies = new List<LiveBody>();
        foreach (var body in live)
        {
            if (found.Any(pair => pair.Bodies.Contains(body)))
                bodies.Add(body);
        }

        if (bodies.Count == 0)
        {
            Say(readings.Any(reading => reading.Part.Length == 0) ? WindowTexts.Say("order.touch") : WindowTexts.Say("order.no-part"));
            return;
        }

        if (found.Where(pair => pair.Bodies.Count > 0).ToList() is [{ Reading.Box: { } three, Bodies.Count: 1 }])
        {
            Resize(bodies[0], three, live);
            return;
        }

        var choices = new List<Choice>();
        var sure = bodies.Count == 1;
        foreach (var body in bodies)
        {
            var sizes = PartSizes.Of(host.Session, body.Id);
            foreach (var (reading, _) in found.Where(pair => pair.Reading.Box is null && pair.Bodies.Contains(body)))
            {
                sure &= !reading.Unsure;
                var fitting = sizes.Where(size => size.Fits(reading.Size)).ToList();
                if (fitting.Count == 0)
                    (fitting, sure) = ([.. sizes], false);
                foreach (var (size, word) in fitting.SelectMany(size => WordsOf(size, reading)))
                {
                    if (choices.Any(choice => choice.Size.Same(size) && choice.Next == reading.Next(Shown(size, word)) && choice.Word == word))
                        continue;
                    var others = OthersOf(size, live);
                    choices.Add(new Choice(size, word, reading.Next(Shown(size, word)), string.Join(", ", others.Prepend(body).Select(shared => shared.Label)), others.Count > 0));
                    // « Largeur » is the width of the whole part. A word that says no single size needs a part whose sizes are all known.
                    sure &= reading.From is not null || reading.Size is SizeWord.Thickness or SizeWord.Any or SizeWord.Length ? size.Known : size.Sure;
                }
            }
        }

        // A sketch can hold the same value two times, but a text that a part cannot follow has no choice.
        var names = string.Join(", ", bodies.Select(body => body.Label));
        if (choices.Count == 0)
        {
            var from = readings.Select(reading => reading.From).FirstOrDefault(value => value is not null);
            Say(from is { } wanted ? WindowTexts.Say("order.none-is", names, Text(wanted)) : WindowTexts.Say("order.no-size", names));
            return;
        }

        var possible = choices.Where(choice => double.IsFinite(choice.Next) && choice.Next > 0).ToList();
        var changing = possible.Where(choice => choice.Next != Shown(choice.Size, choice.Word)).ToList();
        if (changing.Count == 0)
            Say(WindowTexts.Say(possible.Count == 0 ? "order.impossible" : "order.already"));
        else if (sure && choices.Count == 1 && !choices[0].Shared && !choices[0].Size.Linked)
            Do(choices[0], Shown(choices[0].Size, choices[0].Word));
        else if (changing.Count > MostChoices)
            Say(WindowTexts.Say("order.too-many"));
        else
            Ask(changing);
    }

    public void Choose(int index)
    {
        if (index < 0 || index >= _choices.Count)
            return;
        var choice = _choices[index];
        var stale = _log is null || _log != steps.LogCount || Now(choice.Size) is not { } now || now.Value != choice.Size.Value;
        Forget();
        if (stale)
            Say(WindowTexts.Say("order.changed"));
        else
            Do(choice, Shown(choice.Size, choice.Word));
    }

    // « Un peu moins » gives a part of 0.5 of the change, and « Un peu plus » a part of 1.5, from the value before it.
    public void Again(double part)
    {
        if (_last is not { } last)
            return;
        var stale = _log is null || _log != steps.LogCount || Now(last.Done.Size) is not { } now || Shown(now, last.Done.Word) != last.Done.Next;
        Forget();
        var exact = last.Before + (part * (last.Done.Next - last.Before));
        var next = Math.Round(exact, 3) is var round && round > 0 && round != last.Done.Next && round != last.Before ? round : exact;
        if (stale)
            Say(WindowTexts.Say("order.changed"));
        else if (!(next > 0))
            Say(WindowTexts.Say("order.impossible"));
        else
            Do(last.Done with { Next = next }, last.Before);
    }

    // The line of a change, and the question, go away when the design changes after them.
    public void Refresh()
    {
        if ((_last is null && _choices.Count == 0) || (field.Answer is not null && _log == steps.LogCount))
            return;
        field.Answer = null;
        Forget();
    }

    // The parts that a reading means. A name of exactly these words wins over a name that holds them.
    private IReadOnlyList<LiveBody> Named(OrderReading reading, IReadOnlyList<LiveBody> live)
    {
        if (reading.Part.Length == 0)
        {
            var shown = live.Where(body => body.Visible).ToList();
            return live.FirstOrDefault(body => body.Id == actions.Selection) is { } inHand ? [inHand] : shown.Count == 1 ? shown : [];
        }

        var words = ClearOrder.Words(reading.Part);
        for (var skip = 0; skip < words.Count; skip++)
        {
            var part = words.Skip(skip).ToList();
            var holding = live.Where(body => NamesOf(body).Any(name => Holds(name, part))).ToList();
            var exact = holding.Where(body => NamesOf(body).Any(name => name.Count == part.Count && Holds(name, part))).ToList();
            if (holding.Count > 0)
                return exact.Count > 0 ? exact : holding;
            if (words[skip] is not ("le" or "la" or "les" or "l" or "du" or "de" or "des" or "d" or "the" or "of" or "a" or "an" or "my" or "mon" or "ma"))
                break;
        }

        return [];
    }

    private static bool Holds(IReadOnlyList<string> name, List<string> part)
        => part.Count > 0 && Enumerable.Range(0, Math.Max(0, name.Count - part.Count + 1)).Any(start => name.Skip(start).Take(part.Count).SequenceEqual(part));

    // A part with no name answers to its number and to its kind.
    private static IReadOnlyList<string>[] NamesOf(LiveBody body)
        => body.Name is { } name ? [ClearOrder.Words(name)] : [ClearOrder.Words(body.Label), ClearOrder.Words(HistorySteps.KindText(body.ShownKind))];

    // The size as the order says it, with the diameter of a round size when the order names it or gives its value.
    private static IEnumerable<(PartSize Size, SizeWord Word)> WordsOf(PartSize size, OrderReading reading)
    {
        SizeWord[] words = !size.Round ? [size.Word] : reading.Size == SizeWord.Diameter ? [SizeWord.Diameter]
            : reading.Size == SizeWord.Any && reading.From is not null ? [SizeWord.Radius, SizeWord.Diameter] : [SizeWord.Radius];
        return words.Where(word => reading.From is not { } from || EdgeValues.Exact(Shown(size, word)) == EdgeValues.Exact(from)).Select(word => (size, word));
    }

    private static double Shown(PartSize size, SizeWord word) => Math.Abs(size.Value) * (word == SizeWord.Diameter ? 2 : 1);

    // The other live parts that are made from the same step or the same sketch, as a copy, so the size changes them too.
    private List<LiveBody> OthersOf(PartSize size, IReadOnlyList<LiveBody> live)
    {
        return [.. live.Where(body => body.Id != size.Body && PartSizes.MadeFrom(host.Session, body.Id).Contains(size.Sketch ?? size.Feature))];
    }

    private PartSize? Now(PartSize size) => PartSizes.Of(host.Session, size.Body).FirstOrDefault(size.Same);

    private static string Text(double value) => WindowTexts.Number(value.ToString("0.######", System.Globalization.CultureInfo.InvariantCulture));

    private static string LineOf(Choice choice, double before)
    {
        return WindowTexts.Say("order.done", choice.Name, WindowTexts.Say(choice.Word switch
        {
            SizeWord.Width => "value.width",
            SizeWord.Depth => "value.depth",
            SizeWord.Height => "value.height",
            SizeWord.Thickness => "value.thickness",
            SizeWord.Radius => "value.radius",
            SizeWord.Diameter => "value.diameter",
            _ => "value.length",
        }).ToLower(System.Globalization.CultureInfo.CurrentUICulture), Text(before), Text(choice.Next));
    }

    private void Ask(List<Choice> choices)
    {
        var lines = choices.Select(choice => LineOf(choice, Shown(choice.Size, choice.Word))).ToList();
        // Two sizes with one text get the name of their value in the sketch, or a number.
        var names = choices.Select((choice, index) => lines.Count(line => line == lines[index]) == 1 ? lines[index]
            : $"{lines[index]} ({(choice.Size.Constraint is { } value && sketches.Live.FirstOrDefault(sketch => sketch.SketchId == choice.Size.Sketch) is { } sketch ? SketchText.Labels(sketch)[value] : index + 1)})");
        (_choices, _log) = (choices, steps.LogCount);
        field.Answer = new FieldAnswer(WindowTexts.Say(choices.Any(choice => choice.Shared) ? "order.others" : choices.Any(choice => choice.Size.Linked) ? "order.linked" : "order.which"), [.. names]);
    }

    // One command, and the line with « Un peu moins », « Un peu plus » and « Annuler ». Before is the value before the first of a chain of changes.
    private void Do(Choice choice, double before)
    {
        var size = choice.Size;
        var line = LineOf(choice, Shown(Now(size) ?? size, choice.Word));
        var value = choice.Next / (choice.Word == SizeWord.Diameter ? 2 : 1) * (size.Value < 0 ? -1 : 1);
        if (Refused(command => Send(size, value, command)))
            return;
        var after = Now(size);
        var built = after is not null && Math.Abs(after.Value - value) <= 1e-9 * Math.Abs(value) && Built(size.Body);
        _last = (choice with { Size = after ?? size with { Value = value } }, before);
        // The width of a step of the part, and no more of the whole part: the line says so.
        var whole = !size.Sure || size.Round || after is { Sure: true };
        field.Answer = new FieldAnswer(!built ? WindowTexts.Say("order.broken", line) : whole ? line : WindowTexts.Say("order.not-whole", line), [], Again: true);
    }

    private string? Send(PartSize size, double value, Guid command)
    {
        if (size.Constraint is { } constraint)
        {
            if (StepTexts.ValueText(sketches.Live, constraint, [value]) is { } text)
                steps.Expect(command, text);
            return sketchActions.SetValueOf(size.Sketch!.Value, constraint, value, command);
        }

        if (size.Field == PartSizes.Distance)
        {
            steps.Expect(command, StepTexts.DistanceText(value));
            return actions.SetDistance(size.Feature, value, command);
        }

        if (actions.Size(size.Feature) is not { } now)
            return WindowTexts.Say("order.changed");
        double At(string field) => field == size.Field ? value : now.Values[field];
        if (now.Kind == PartSizes.Cylinder)
        {
            steps.Expect(command, StepTexts.CylinderSizeText(At("radius"), At("height")));
            return actions.SetCylinderSize(size.Feature, At("radius"), At("height"), command);
        }

        if (now.Kind == PartSizes.Cone)
        {
            steps.Expect(command, StepTexts.CylinderSizeText(At("radius"), At("height")));
            return actions.SetConeSize(size.Feature, At("radius"), At("height"), command);
        }

        if (now.Kind == PartSizes.Sphere)
        {
            steps.Expect(command, StepTexts.SphereSizeText(At("radius")));
            return actions.SetSphereSize(size.Feature, At("radius"), command);
        }

        steps.Expect(command, StepTexts.BoxSizeText(At("sizeX"), At("sizeY"), At("sizeZ")));
        return actions.SetBoxSize(size.Feature, At("sizeX"), At("sizeY"), At("sizeZ"), command);
    }

    private void Make((double X, double Y, double Z) box)
    {
        if (box.X <= 0 || box.Y <= 0 || box.Z <= 0)
            Say(WindowTexts.Say("order.impossible"));
        else if (!Refused(_ => actions.CreateBox(box.X, box.Y, box.Z)))
            Say(WindowTexts.Say("order.box", Text(box.X), Text(box.Y), Text(box.Z)));
    }

    // Three sizes are the width, the depth and the height of a part that is a plain box.
    private void Resize(LiveBody body, (double X, double Y, double Z) box, IReadOnlyList<LiveBody> live)
    {
        var sizes = PartSizes.Of(host.Session, body.Id);
        if (SideOf(sizes, SizeWord.Width) is not { } width || SideOf(sizes, SizeWord.Depth) is not { } depth || SideOf(sizes, SizeWord.Height) is not { } height || !actions.MovesOf(body.Id, width.Feature))
        {
            Say(WindowTexts.Say("order.not-box", body.Label));
            return;
        }

        if (OthersOf(width, live) is { Count: > 0 } others)
        {
            Say(WindowTexts.Say("order.shared", body.Label, string.Join(", ", others.Select(other => other.Label))));
            return;
        }

        if (box.X <= 0 || box.Y <= 0 || box.Z <= 0)
        {
            Say(WindowTexts.Say("order.impossible"));
            return;
        }

        if (box == (width.Value, depth.Value, height.Value))
        {
            Say(WindowTexts.Say("order.already"));
            return;
        }

        double At(string field) => width.Field == field ? box.X : depth.Field == field ? box.Y : box.Z;
        static string Three(double x, double y, double z) => WindowTexts.Say("order.three", Text(x), Text(y), Text(z));
        var refused = Refused(command =>
        {
            steps.Expect(command, StepTexts.BoxSizeText(At("sizeX"), At("sizeY"), At("sizeZ")));
            return actions.SetBoxSize(width.Feature, At("sizeX"), At("sizeY"), At("sizeZ"), command);
        });
        if (!refused)
        {
            var line = WindowTexts.Say("order.box-size", body.Label, Three(width.Value, depth.Value, height.Value), Three(box.X, box.Y, box.Z));
            Say(Built(body.Id) ? line : WindowTexts.Say("order.broken", line));
        }
    }

    private static PartSize? SideOf(IReadOnlyList<PartSize> sizes, SizeWord word)
    {
        foreach (var size in sizes)
        {
            if (size.Word == word && size.Field.StartsWith("size", StringComparison.Ordinal))
                return size;
        }

        return null;
    }

    // A rebuild that fails gives the part a fault, and never refuses the command.
    private bool Built(Guid body)
        => host.Session.Read((document, _) => document.Bodies.FirstOrDefault(one => one.Handle.Id == body) is { Fault: null }).GetAwaiter().GetResult();

    // The line of the window says why a command was refused, as for each other command.
    private bool Refused(Func<Guid, string?> send)
    {
        endOthers();
        var rejection = send(Guid.NewGuid());
        steps.Forget();
        _log = steps.LogCount;
        if (rejection is null)
            return false;
        field.Answer = null;
        tell(rejection);
        return true;
    }

    private void Forget() => (_choices, _last) = ([], null);

    private void Say(string text) => field.Answer = new FieldAnswer(text, []);
}
