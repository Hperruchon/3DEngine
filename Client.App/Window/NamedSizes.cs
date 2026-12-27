using System.Globalization;
using System.Numerics;
using Design.Core.Queries;
using Design.Values;

namespace Client.App.Ui;

// B17.15 (TASK-1746): the page « Cotes »: the named sizes, what follows them, and what a change does before it is done.
internal sealed class NamedSizes(WindowTexts texts)
{
    public const string NameItem = "Size name", KindItem = "Size kind", FormulaItem = "Size formula", RecomputeItem = "Size recompute", PartItem = "Size part", RemoveItem = "Size remove", DetachItem = "Size detach";

    public enum Verb { Recompute, Set, Link, Add, Detach, Remove }

    // What the person asks. Recompute, Set and Link can change parts, so they go through the page Change.
    public readonly record struct Work(Verb Verb, Guid? Size = null, string? Name = null, string? Formula = null, Guid? Target = null, string? Field = null, bool Length = false);

    // A number of a step or of a sketch that can follow a formula. Body is the part that shows it, if a part does.
    public sealed record Value(Guid Target, string Field, SizeKind Kind, double Now, Guid? Body, string Part, string Step);

    public sealed record Facts(NamedSizesInfo Info, IReadOnlyList<Value> Values);

    public sealed record Change(Value? Value, string Field, double Old, double New);

    // What the copy of the project gave. Moved are all the parts that differ, Faults are the parts that do not build any more.
    public sealed record Plan(string? Refusal, IReadOnlyList<Change> Changes, IReadOnlyList<(Guid Id, string Part)> Moved, IReadOnlyList<(Guid? Id, string Part)> Faults);

    private enum Page { List, Size, New, Links, Link, Remove, Change }

    private readonly Stack<Page> _back = new();
    private Page _page;
    private Guid? _size, _selected;
    private (Guid Target, string Field)? _link;
    private string _name = "", _formula = "";
    private bool _number, _jump;
    private string? _note, _waits;
    private Work _work;
    private Plan? _plan;

    public ToolLines Column { get; } = new(texts, "Sizes");

    public bool Open { get; private set; }

    public Facts? Known { get; private set; }

    public ToolLines.Sheet? Shown { get; private set; }

    // The work that the copy must try, while its page is open.
    public Work? Asked => Open && _page == Page.Change ? _work : null;

    public static string SizeItem(string name) => $"Size {name}";

    public static string ValueItem(string field) => $"Size value {field}";

    public void Toggle()
    {
        if (Open)
            Close();
        else
            Start(Page.List);
    }

    public void Close()
    {
        Open = false;
        Column.Close();
    }

    // The values of the selected part. Linked: a number was refused because its value follows a formula, so its page opens when it is the only one.
    public void OpenPart(bool linked)
    {
        Start(Page.Links);
        _jump = linked;
    }

    public void Show(Facts facts) => Known = facts;

    public void ShowPlan(string? waits, Plan? plan) => (_waits, _plan) = (waits, plan);

    // The answer of the project. A refusal stays on the page with what the person typed.
    public void Sent(string? refusal)
    {
        if (refusal is not null)
            _note = refusal;
        else
            Start(Page.List);
    }

    public void Back()
    {
        if (_back.Count == 0)
            Close();
        else
            (_page, _note) = (_back.Pop(), null);
    }

    // True when a value of the scene follows a formula.
    public bool Follows(EdgeValues.Value value) => Known is { } known && known.Info.Links.Any(link => value.Constraint is { } constraint
        ? link.TargetId == constraint
        : link.TargetId == value.Body && link.Field == value.Label switch
        {
            "Width" => "sizeX",
            "Depth" => "sizeY",
            "Height" => link.Field is "sizeZ" or "height" or "distance" ? link.Field : "",
            "Radius" => "radius",
            "Length" or "Distance" => "distance",
            _ => "",
        });

    public void Draw(BarsState bars, float head, float under, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        _selected = bars.Selection;
        Jump();
        (string Name, Action Run)? main = null;
        List<ToolLines.Row> rows = Known is null ? [new(null, texts.Get("making.running"), Whole: true)] : [.. _page switch
        {
            Page.Size => OfSize(actions),
            Page.New => New(),
            Page.Links => Links(),
            Page.Link => OfLink(actions),
            Page.Remove => [new(null, Used(Size) == 1 ? WindowTexts.Say("sizes.used-one", Size!.Name) : WindowTexts.Say("sizes.used", Size?.Name ?? "", Used(Size)), Whole: true)],
            Page.Change => Changes(actions),
            _ => List(),
        }];
        if (_note is { } note)
            rows.Insert(0, new(null, note, Marked: true, Whole: true));
        if (Known is not null)
            main = _page switch
            {
                Page.List => (texts.Get("sizes.new"), () => Go(Page.New, "", "")),
                Page.New => (texts.Get("sizes.add"), () => Send(actions, new(Verb.Add, Name: _name.Trim(), Formula: Typed, Length: !_number))),
                Page.Size when Size is { } size => (texts.Get("sizes.see"), () => Try(new(Verb.Set, size.Id, _name.Trim(), Typed))),
                Page.Link when _link is { } link => (texts.Get("sizes.see"), () => Try(new(Verb.Link, Formula: Typed, Target: link.Target, Field: link.Field))),
                Page.Remove when Size is { } size => (texts.Get("sizes.keep"), () => Send(actions, new(Verb.Remove, size.Id))),
                Page.Change when _waits is null && _plan is { Refusal: null } => (texts.Get("sizes.apply"), () => Send(actions, _work)),
                _ => null,
            };
        var title = _page switch
        {
            Page.New => texts.Get("sizes.new"),
            Page.Size or Page.Remove => Size?.Name ?? texts.Get("tool.sizes"),
            Page.Links => texts.Get("sizes.of-part"),
            Page.Link => Linked is { } value ? TextOf(value) : texts.Get("sizes.of-part"),
            Page.Change => texts.Get("sizes.see"),
            _ => texts.Get("tool.sizes"),
        };
        Shown = new($"{_page} {_size} {_link}", title, _back.Count == 0 ? null : Back, rows, main);
        if (Column.Draw(Shown, bars, head, under, items))
            Close();
    }

    private NamedSizeEntry? Size => Known?.Info.Sizes.FirstOrDefault(size => size.Id == _size);

    private Value? Linked => _link is { } link ? ValueAt(link.Target, link.Field) : null;

    private Value? ValueAt(Guid target, string field) => Known?.Values.FirstOrDefault(value => value.Target == target && value.Field == field);

    private SizeLinkEntry? LinkOf(Guid target, string field) => Known?.Info.Links.FirstOrDefault(link => link.TargetId == target && link.Field == field);

    private static int Used(NamedSizeEntry? size) => size?.Users.Count ?? 0;

    // The engine reads a point and the comma between two arguments.
    private static bool Comma => CultureInfo.CurrentUICulture.NumberFormat.NumberDecimalSeparator == ",";

    private string Typed => Comma ? _formula.Trim().Replace(',', '.').Replace(';', ',') : _formula.Trim();

    private static string Written(string formula) => Comma ? formula.Replace(',', ';').Replace('.', ',') : formula;

    private static string Number(double value, bool length) => WindowTexts.Number(value.ToString("0.###", CultureInfo.InvariantCulture)) is var text && length ? WindowTexts.Say("sizes.mm", text) : text;

    private static string Sizes(int count) => count == 1 ? WindowTexts.Say("sizes.one-size") : WindowTexts.Say("sizes.sizes", count);

    private void Start(Page page)
    {
        _back.Clear();
        (Open, _page, _note, _jump) = (true, page, null, false);
    }

    private void Go(Page page, string? name = null, string? formula = null)
    {
        _back.Push(_page);
        (_page, _note, _name, _formula) = (page, null, name ?? _name, formula ?? _formula);
    }

    private void GoLink(Value value)
    {
        _link = (value.Target, value.Field);
        Go(Page.Link, formula: Written(LinkOf(value.Target, value.Field)?.Formula ?? ""));
    }

    private void Try(Work work)
    {
        (_work, _waits, _plan) = (work, texts.Get("making.running"), null);
        Go(Page.Change);
    }

    private static void Send(ICollection<WindowAction> actions, Work work) => actions.Add(new NamedSizeAction(work));

    private void Jump()
    {
        if (!_jump || Known is not { Values.Count: > 0 } known)
            return;
        _jump = false;
        if (known.Values.Where(value => value.Body == _selected && LinkOf(value.Target, value.Field) is not null).ToList() is [var only])
            GoLink(only);
    }

    private IEnumerable<ToolLines.Row> List()
    {
        var info = Known!.Info;
        if (info.Links.Count(link => link.Present is not null && !link.Follows) is > 0 and var late)
            yield return new(RecomputeItem, late == 1 ? texts.Get("sizes.late-one") : WindowTexts.Say("sizes.late", late), Right: texts.Get("sizes.recompute"), Marked: true, Run: () => Try(new(Verb.Recompute)));
        if (info.Links.Count(link => link.Present is null) is > 0 and var lost)
            yield return new(null, WindowTexts.Say("sizes.lost", lost), Whole: true);
        if (info.Sizes.Count == 0)
            yield return new(null, texts.Get("sizes.none"), Whole: true);
        foreach (var size in info.Sizes)
        {
            var used = Used(size) switch { 0 => texts.Get("sizes.unused"), 1 => texts.Get("sizes.use"), var many => WindowTexts.Say("sizes.uses", many) };
            yield return new(SizeItem(size.Name), size.Name, $"{Written(size.Formula)} · {used}", Shows(size), Run: () =>
            {
                _size = size.Id;
                Go(Page.Size, size.Name, Written(size.Formula));
            });
        }

        yield return _selected is null ? new(null, texts.Get("sizes.pick-part"), Whole: true) : new(PartItem, texts.Get("sizes.of-part"), Run: () => Go(Page.Links));
    }

    private static string Shows(NamedSizeEntry size) => size.Value is { } value ? Number(value, size.Kind == "length") : HollowTrial.Reason(size.Code ?? "");

    private IEnumerable<ToolLines.Row> New()
    {
        yield return Name();
        yield return new(KindItem, texts.Get("sizes.kind"), Right: texts.Get(_number ? "sizes.number" : "sizes.length"), Run: () => _number = !_number);
        yield return Formula();
    }

    private ToolLines.Row Name() => new(NameItem, texts.Get("sizes.name"), Right: _name, Write: written => _name = written, Hint: texts.Get("sizes.name-hint"));

    private ToolLines.Row Formula() => new(FormulaItem, texts.Get("sizes.formula"), Right: _formula, Write: written => _formula = written, Hint: texts.Get("sizes.formula-hint"));

    private IEnumerable<ToolLines.Row> OfSize(ICollection<WindowAction> actions)
    {
        if (Size is not { } size)
        {
            yield return new(null, texts.Get("sizes.gone"), Whole: true);
            yield break;
        }

        yield return new(null, texts.Get("sizes.now"), Right: Shows(size));
        yield return Name();
        yield return Formula();
        foreach (var user in size.Users)
        {
            // A user is a link, or another named size.
            if (Known!.Info.Links.FirstOrDefault(link => $"{link.Field} of {link.TargetId}" == user) is not { } link)
                yield return new(null, user, Right: texts.Get("sizes.formula"));
            else if (ValueAt(link.TargetId, link.Field) is { } value)
                yield return new(ValueItem(value.Field), TextOf(value), value.Step, Number(value.Now, value.Kind == SizeKind.Length), Run: () =>
                {
                    if (value.Body is { } body)
                        actions.Add(new SelectBodyAction(body));
                    GoLink(value);
                });
        }

        yield return new(RemoveItem, texts.Get("sizes.remove"), Run: () =>
        {
            if (size.Users.Count == 0)
                Send(actions, new(Verb.Remove, size.Id));
            else
                Go(Page.Remove);
        });
    }

    private IEnumerable<ToolLines.Row> Links()
    {
        var values = Known!.Values.Where(value => value.Body is not null && value.Body == _selected).ToList();
        if (values.Count == 0)
            yield return new(null, texts.Get(_selected is null ? "sizes.pick-part" : "sizes.no-value"), Whole: true);
        foreach (var value in values)
        {
            var link = LinkOf(value.Target, value.Field);
            yield return new(ValueItem(value.Field), texts.Get(FieldKey(value.Field)), link is null ? value.Step : $"{value.Step} · {Written(link.Formula)}",
                Number(value.Now, value.Kind == SizeKind.Length), Marked: link is { Follows: false }, Run: () => GoLink(value));
        }
    }

    private IEnumerable<ToolLines.Row> OfLink(ICollection<WindowAction> actions)
    {
        if (_link is not { } at || Linked is not { } value)
        {
            yield return new(null, texts.Get("sizes.gone"), Whole: true);
            yield break;
        }

        yield return new(null, texts.Get("sizes.now"), Right: Number(value.Now, value.Kind == SizeKind.Length));
        if (LinkOf(at.Target, at.Field) is { } link)
        {
            yield return new(null, WindowTexts.Say("sizes.follows", Written(link.Formula)), Whole: true);
            foreach (var size in Known!.Info.Sizes.Where(size => size.Users.Contains($"{at.Field} of {at.Target}")))
                yield return new(SizeItem(size.Name), WindowTexts.Say("sizes.change", size.Name), Right: Shows(size), Run: () =>
                {
                    _size = size.Id;
                    Go(Page.Size, size.Name, Written(size.Formula));
                });
            yield return new(DetachItem, texts.Get("sizes.detach"), Run: () => Send(actions, new(Verb.Detach, Target: at.Target, Field: at.Field)));
            yield return Formula();
            yield break;
        }

        yield return Formula();
        foreach (var size in Known!.Info.Sizes)
            yield return new(SizeItem(size.Name), WindowTexts.Say("sizes.take", size.Name), Right: Shows(size), Run: () => _formula = size.Name);
    }

    private IEnumerable<ToolLines.Row> Changes(ICollection<WindowAction> actions)
    {
        if (_waits is not null || _plan is not { } plan)
            return [new(null, _waits ?? texts.Get("making.running"), Whole: true)];
        if (plan.Refusal is { } refusal)
            return [new(null, refusal, Marked: true, Whole: true)];
        var named = plan.Changes.Select(change => change.Value?.Body).ToHashSet();
        var parts = plan.Moved.Select(part => (Guid?)part.Id).Union(named.Where(id => id is not null)).Count();
        List<ToolLines.Row> rows = [new(null, plan.Changes.Count == 0 && parts == 0 ? texts.Get("sizes.nothing")
            : $"{Sizes(plan.Changes.Count)} {(parts == 1 ? texts.Get("sizes.one-part") : WindowTexts.Say("sizes.parts", parts))}", Whole: true)];
        foreach (var (id, part) in plan.Faults)
            rows.Add(new($"Size fault {part}", WindowTexts.Say("sizes.fault", part), WindowTexts.Say("sizes.fault-keeps"), Word: Verdict.NotVerified, Marked: true, Run: id is { } body ? () => actions.Add(new SelectBodyAction(body)) : null));
        foreach (var change in plan.Changes)
        {
            var length = change.Value?.Kind == SizeKind.Length;
            rows.Add(new(null, change.Value is { } value ? TextOf(value) : texts.Get(FieldKey(change.Field)), change.Value?.Step,
                WindowTexts.Say("sizes.from-to", Number(change.Old, false), Number(change.New, length))));
        }

        rows.AddRange(plan.Moved.Where(part => !named.Contains(part.Id)).Select(part => new ToolLines.Row(null, WindowTexts.Say("sizes.also", part.Part), Whole: true)));
        return rows;
    }

    private string TextOf(Value value) => $"{value.Part}, {texts.Get(FieldKey(value.Field)).ToLower(CultureInfo.CurrentUICulture)}";

    private static string FieldKey(string field) => field switch
    {
        "sizeX" or "width" => "value.width",
        "sizeY" or "depth" => "value.depth",
        "sizeZ" or "height" => "value.height",
        "distance" or "along" or "across" => "value.length",
        "radius" => "value.radius",
        "diameter" => "value.diameter",
        "thickness" => "value.thickness",
        "count" or "count2" or "copies" => "sizes.count",
        "pitch" or "pitch2" or "space" => "sizes.pitch",
        "clearance" => "sizes.clearance",
        "margin" or "marginLow" or "marginHigh" => "sizes.margin",
        _ => "value.value",
    };
}
