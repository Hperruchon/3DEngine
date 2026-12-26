using System.Numerics;
using Client.Core.Numeric;
using Design.Contracts.Making;
using Design.Contracts.Mechanics;
using Design.Contracts.Sketch;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Values;

namespace Client.App.Ui;

// Row S7.13 (TASK-1688, sol-chocs-marche.md section 4): « Équilibre » with the floor and the shape that touches it. The tool sends the commands and shows the word of
// CheckStance. It calculates nothing.
internal sealed class FloorTool(WindowTexts texts)
{
    public const string FloorItem = "Balance floor", HeightItem = "Balance height", SlopeItem = "Balance slope", DownItem = "Balance down", SurfaceItem = "Balance surface", RemoveItem = "Balance remove",
        GripItem = "Balance grip", BounceItem = "Balance bounce";

    public static readonly string[] Surfaces = [FloorRecord.UnknownSurface, "pla", "petg", "steel"];

    private static readonly (int X, int Y, string Text)[] Ways = [(1, 0, "+X"), (0, 1, "+Y"), (-1, 0, "−X"), (0, -1, "−Y")];

    private Page _page;
    private Guid? _touch;
    private int _way;

    public enum Page { Balance, Floor, Touch, Surface }

    // Body is the part whose machine the answer is about. Running is true while the answer is that of an older project.
    public sealed record State(bool Running, bool Stopped, Guid? Body, FloorRecord? Floor, IReadOnlyList<FloorContactInfo> Contacts, IReadOnlyList<ContactShapeEntry> Shapes, CalculationAnswer? Answer,
        StanceMarksInfo? Marks, IReadOnlyList<LiveBody> Bodies);

    public static string BodyItem(Guid body) => $"Balance body {body}";

    public static string KindItem(string kind) => $"Balance kind {kind}";

    public static string SurfaceChoice(string surface) => $"Balance surface {surface}";

    public ToolLines Column { get; } = new(texts, "Balance");

    public bool Open { get; private set; }

    public State Shown { get; private set; } = new(true, false, null, null, [], [], null, null, []);

    public void Toggle()
    {
        if (Open)
            Close();
        else
            (Open, _page) = (true, Page.Balance);
    }

    public void Close()
    {
        Column.Close();
        Open = false;
    }

    public void Show(State state)
    {
        Shown = state;
        if (!state.Running && (_page == Page.Floor && state.Floor is null || _touch is { } body && Contact(body) is null))
            (_page, _touch) = (Page.Balance, null);
    }

    // One step back, then the tool closes.
    public void Back()
    {
        if (_page == Page.Balance)
            Close();
        else if (_page == Page.Surface)
            _page = _touch is null ? Page.Floor : Page.Touch;
        else
            (_page, _touch) = (Page.Balance, null);
    }

    public void Draw(BarsState bars, float head, float under, Action<NumericPad, Func<double[], WindowAction>> ask, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        var rows = _page switch
        {
            Page.Floor => Floor(ask, actions),
            Page.Touch => Touch(ask, actions),
            Page.Surface => Surfaces.Select(surface => new ToolLines.Row(SurfaceChoice(surface), SurfaceName(surface), Right: surface == NowSurface() ? texts.Get("drive.now") : null, Run: () => Use(surface, actions))),
            _ => Balance(),
        };
        var title = _page switch
        {
            Page.Floor => texts.Get("floor.floor"),
            Page.Touch => NameOf(_touch!.Value),
            Page.Surface => texts.Get("floor.surface"),
            _ => texts.Get("tool.balance"),
        };
        if (Column.Draw(new(_page.ToString(), title, _page == Page.Balance ? null : Back, [.. rows], _page == Page.Balance ? Main(actions) : null), bars, head, under, items))
            Close();
    }

    private string NameOf(Guid body) => FitCard.NameOf(body, Shown.Bodies, texts);

    private FloorContactInfo? Contact(Guid body) => Shown.Contacts.FirstOrDefault(contact => contact.BodyId == body);

    private ContactShapeRecord? ShapeOf(Guid body) => Shown.Shapes.FirstOrDefault(entry => entry.BodyId == body)?.Shape;

    private StanceRound? RoundOf(Guid body) => Shown.Marks?.Rounds.FirstOrDefault(round => round.BodyId == body);

    private string SurfaceName(string? surface) => texts.Get(surface switch { "pla" => "floor.surface.pla", "petg" => "floor.surface.petg", "steel" => "floor.surface.steel", _ => "floor.surface.unknown" });

    private string? NowSurface() => _touch is { } body ? Contact(body)?.Surface ?? FloorRecord.UnknownSurface : Shown.Floor?.Surface;

    private IEnumerable<ToolLines.Row> Balance()
    {
        if (Shown.Floor is not { } floor)
        {
            yield return new(null, texts.Get(Shown.Body is null ? "floor.no-part" : Shown.Running ? "making.running" : "floor.none"), Whole: true);
            yield break;
        }

        if (Shown.Running || Shown.Stopped || Shown.Answer is not { } answer)
            yield return new(null, texts.Get(Shown.Running ? "making.running" : "wiring.stopped"), Whole: true);
        else
        {
            yield return new(null, texts.Get("wiring.answer"), Word: answer.Lines[0].Verdict);
            if (FloorWords.Margin(answer) is { } margin)
                yield return new(null, texts.Get("floor.margin"), Right: $"{DriveWords.Number(margin)} {DriveWords.Unit("mm")}");
            foreach (var (word, text) in FloorWords.Reasons(answer, NameOf))
                yield return new(null, text, Word: word, Whole: true);
        }

        yield return new(FloorItem, texts.Get("floor.floor"), SurfaceName(floor.Surface), $"{DriveWords.Number(floor.Height)} {DriveWords.Unit("mm")} · {DriveWords.Number(Slope(floor))}°", Run: () => _page = Page.Floor);
        foreach (var body in (Shown.Marks?.Places ?? []).Select(place => place.BodyId).Distinct().Where(body => Contact(body) is not null))
            yield return new(BodyItem(body), NameOf(body), SurfaceName(Contact(body)!.Surface), ShapeOf(body) is { } shape ? KindName(shape.Kind) : null, Run: () => (_page, _touch) = (Page.Touch, body));
    }

    // The one button that can change the word.
    private (string, Action)? Main(ICollection<WindowAction> actions)
    {
        if (Shown.Running || Shown.Body is null)
            return null;
        if (Shown.Floor is not { } floor)
            return Shown.Marks?.LowestHeight is { } low ? (texts.Get("floor.add"), () => actions.Add(new SetFloorAction(new(low, 0, 0, 1, FloorRecord.UnknownSurface)))) : null;
        return Shown.Answer is not { } answer ? null : FloorWords.Way(answer) switch
        {
            (FloorWords.Help.PutUnder, _, _) when Shown.Marks?.LowestHeight is { } height => (texts.Get("floor.put-under"), () => actions.Add(new SetFloorAction(floor with { Height = height }))),
            (FloorWords.Help.Shape, { } body, _) when Contact(body) is not null => (texts.Get("floor.say-shape"), () => (_page, _touch) = (Page.Touch, body)),
            (FloorWords.Help.Material, { } body, _) => (texts.Get("catch.choose"), () => actions.Add(new ChooseCatchMaterialAction(body))),
            (FloorWords.Help.Grip, _, { } need) when answer.Lines[0].Verdict != Verdict.Refused && Grips() is { Count: > 0 } bodies => (texts.Get("floor.grips"), () => actions.Add(new GripAction(bodies, "friction", need, null, null))),
            _ => null,
        };
    }

    // The surfaces that touch the floor. With one that nobody knows, there is no sheet to write to.
    private IReadOnlyList<string> Grips()
    {
        var surfaces = (Shown.Marks?.Places ?? []).Where(place => place.Touches).Select(place => Contact(place.BodyId)?.Surface).Distinct().ToList();
        return surfaces.Any(surface => surface is null or FloorRecord.UnknownSurface) ? [] : [.. surfaces.OfType<string>()];
    }

    private IEnumerable<ToolLines.Row> Floor(Action<NumericPad, Func<double[], WindowAction>> ask, ICollection<WindowAction> actions)
    {
        var floor = Shown.Floor!;
        var slope = Slope(floor);
        if (slope > 0)
            _way = Array.FindIndex(Ways, way => way.X * floor.NormalX + way.Y * floor.NormalY > 0.7 * Math.Sqrt(floor.NormalX * floor.NormalX + floor.NormalY * floor.NormalY)) is >= 0 and var found ? found : _way;
        yield return Number(HeightItem, "floor.height", DriveWords.Unit("mm"), floor.Height, value => new SetFloorAction(floor with { Height = value }));
        yield return Number(SlopeItem, "floor.slope", "°", slope, value => new SetFloorAction(Leaning(floor, value, _way)));
        if (slope > 0)
            yield return new(DownItem, texts.Get("floor.down"), Right: Ways[_way].Text, Run: () => actions.Add(new SetFloorAction(Leaning(floor, slope, (_way + 1) % Ways.Length))));
        yield return new(SurfaceItem, texts.Get("floor.surface"), Right: SurfaceName(floor.Surface), Run: () => _page = Page.Surface);
        yield return new(RemoveItem, texts.Get("step.remove-floor"), Run: () => actions.Add(new RemoveFloorAction()));

        ToolLines.Row Number(string item, string name, string unit, double now, Func<double, WindowAction> make) => new(item, texts.Get(name), Right: $"{DriveWords.Number(now)} {unit}",
            Run: () => ask(new NumericPad(texts.Get(name), unit, new PadField(texts.Get(name), SketchText.Number(now))), values => make(values[0])));
    }

    private IEnumerable<ToolLines.Row> Touch(Action<NumericPad, Func<double[], WindowAction>> ask, ICollection<WindowAction> actions)
    {
        var (body, contact) = (_touch!.Value, Contact(_touch.Value)!);
        var (shape, round) = (ShapeOf(body), RoundOf(body));
        yield return Kind(new(body, ContactShapeRecord.Faces, null, null, null, null, shape?.Surface, null));
        if (round is { } size)
        {
            var centre = new DatumPoint(size.Centre.X, size.Centre.Y, size.Centre.Z);
            yield return Kind(new(body, ContactShapeRecord.Ball, centre, null, size.Radius, null, shape?.Surface, null));
            yield return Kind(new(body, ContactShapeRecord.Wheel, centre, new(size.Axis.X, size.Axis.Y, size.Axis.Z), size.Radius, size.Width, shape?.Surface, null));
        }

        // A surface goes with a shape that a person gave. Without one, a tap on a surface would also say that the faces are really flat.
        yield return new(shape is null ? null : SurfaceItem, texts.Get("floor.surface"), Right: SurfaceName(contact.Surface), Run: () => _page = Page.Surface);
        yield return Range(GripItem, "friction", "floor.friction", contact.Start, true);
        yield return Range(BounceItem, "bounce", "floor.bounce", contact.Bounce, false);

        ToolLines.Row Kind(ContactShapeRecord made)
            => new(KindItem(made.Kind), KindName(made.Kind), made.Radius is { } radius ? FitCard.With(texts.Get("floor.radius"), DriveWords.Number(radius)) : null,
                Right: shape?.Kind == made.Kind ? texts.Get("drive.now") : null, Run: () => actions.Add(new TouchAction(made)));

        ToolLines.Row Range(string item, string key, string name, ContactRange now, bool middle)
        {
            var isKnown = now.State != "unknown";
            var may = contact.Surface is not null and not FloorRecord.UnknownSurface;
            return new(may ? item : null, texts.Get(name), Right: isKnown ? $"{DriveWords.Number(now.Low)} – {DriveWords.Number(now.High)}" : texts.Get(may ? "drive.no-value" : "floor.surface.unknown"), Run: () =>
            {
                PadField Field(string text, double? value) => new(texts.Get(text), isKnown && value is { } number ? SketchText.Number(number) : string.Empty);
                PadField[] fields = middle ? [Field("floor.low", now.Low), Field("floor.middle", now.Value), Field("floor.high", now.High)] : [Field("floor.low", now.Low), Field("floor.high", now.High)];
                var pad = new NumericPad(texts.Get(name), string.Empty, fields);
                // An empty field gives 0, and no number is no value.
                ask(pad, values =>
                {
                    double? At(int index) => string.IsNullOrWhiteSpace(pad.Fields[index].Text) ? null : values[index];
                    return new GripAction([contact.Surface!], key, At(0), middle ? At(1) : null, At(fields.Length - 1));
                });
            });
        }
    }

    private string KindName(string kind) => texts.Get(kind switch { ContactShapeRecord.Ball => "floor.ball", ContactShapeRecord.Wheel => "floor.wheel", _ => "floor.faces" });

    private void Use(string surface, ICollection<WindowAction> actions)
    {
        actions.Add(_touch is { } body ? new TouchAction(ShapeOf(body)! with { BodyId = body, Surface = surface }) : new SetFloorAction(Shown.Floor! with { Surface = surface }));
        Back();
    }

    // The angle is for the person only. The command records a direction.
    private static double Slope(FloorRecord floor) => Math.Round(Math.Atan2(Math.Sqrt(floor.NormalX * floor.NormalX + floor.NormalY * floor.NormalY), floor.NormalZ) * 180 / Math.PI, 2);

    private static FloorRecord Leaning(FloorRecord floor, double degrees, int way)
    {
        var (sine, cosine) = Math.SinCos(degrees * Math.PI / 180);
        return floor with { NormalX = Ways[way].X * sine, NormalY = Ways[way].Y * sine, NormalZ = cosine };
    }
}
