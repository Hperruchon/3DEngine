using System.Globalization;
using System.Numerics;
using ImGuiNET;

namespace Client.App.Ui;

// Row S3.8 (TASK-1687, screens.md 2.2): the bar of the space « Animer »: play, the time with one mark for each order, the speed, and « Ordres ». To play moves the drawing
// only, and at the end each part is back at its place.
internal sealed class PlayBar(WindowTexts texts)
{
    public const string RunItem = "Play run", RailItem = "Play rail", SpeedItem = "Play speed", OrdersItem = "Play orders";

    public const float Height = 64f;

    // The step of an arrow on the rail, in seconds.
    private const double Step = 0.1;

    private static readonly (double Rate, string Text)[] Speeds = [(1, "1"), (0.5, "1/2"), (0.25, "1/4"), (0.1, "1/10")];

    private MotionCourse? _course;
    private bool _any, _calculated, _rail, _orders, _asked;
    private int _speed;

    // The time of the drawing, in seconds. Zero is the project as it is.
    public double Time { get; private set; }

    public Vector4? Box { get; private set; }

    // « Actifs : sol, 1 condition », over the bar while the column « Programmer » is closed.
    public string? Active { get; set; }

    public float Over(bool column) => column || Active is null ? 0f : 26f;

    public bool Playing { get; private set; }

    private bool May => _course is { End: > 0, Refused.Count: 0 } && _any;

    public bool Covers(double x, double y) => Box is { } box && Theme.Within(box, x, y);

    public void Hide() => (Box, _rail) = (null, false);

    public void Rewind() => (Time, Playing) = (0, false);

    // « Voir » of the card of the motion: the drawing stands at this instant.
    public void Go(double time) => (Time, Playing) = (Math.Clamp(time, 0, _course?.End ?? 0), false);

    // Another motion starts at its start.
    // Calculated is true for the motion of the calculation, and false for the one that the orders ask.
    public void Show(MotionCourse? course, bool any, bool calculated = false)
    {
        if (!ReferenceEquals(course, _course))
            Rewind();
        (_course, _any, _calculated) = (course, any, calculated);
    }

    public void Run()
    {
        Playing = May && !Playing;
        _asked |= Playing;
    }

    // True one time after a press that starts the motion.
    public bool TakeAsked()
    {
        var asked = _asked;
        _asked = false;
        return asked;
    }

    // True one time after a press on « Ordres ».
    public bool TakeOrders()
    {
        var orders = _orders;
        _orders = false;
        return orders;
    }

    // Under is the room under the bar. On is true while the list of the orders is open.
    public void Draw(Vector2 display, Vector4 safe, float under, bool on, IDictionary<string, Vector4> items)
    {
        var io = ImGui.GetIO();
        if (!May)
            Rewind();
        else if (Playing)
        {
            Time += io.DeltaTime * Speeds[_speed].Rate;
            if (Time >= _course!.End)
                Rewind();
        }

        var small = Theme.Small(display);
        var (height, side) = small ? (52f, Theme.Finger) : (Height, 56f);
        var width = MathF.Min(display.X - safe.X - safe.Z - (small ? 0f : 28f), small ? 560f : 720f);
        var at = new Vector2(MathF.Round(safe.X + ((display.X - safe.X - safe.Z - width) / 2f)), display.Y - safe.W - under - height);
        Box = Theme.BeginBar($"###Play{small}", at, new Vector2(width, height), 14f);
        ImGui.PushFont(Theme.BarFont);
        var list = ImGui.GetWindowDrawList();
        if (Over(on) > 0f)
        {
            var (text, over) = (Theme.Fit(Active!, width - 20f), ImGui.GetBackgroundDrawList());
            var size = ImGui.CalcTextSize(text);
            var spot = new Vector2(MathF.Round(at.X + ((width - size.X) / 2f)), at.Y - 24f);
            over.AddRectFilled(spot - new Vector2(8f, 0f), spot + new Vector2(size.X + 8f, 21f), Theme.Bar, 8f);
            over.AddText(spot + new Vector2(0f, (21f - size.Y) / 2f), Theme.BarText, text);
        }

        var (top, middle) = (at.Y + ((height - side) / 2f), at.Y + (height / 2f));
        var left = at.X + 4f;
        if (Theme.Round(RunItem, Playing ? "pause" : "animate", texts.Get(Playing ? "play.pause" : "play.run"), new Vector2(left, top), side, false, items, waits: !May))
            Run();
        left += side + 6f;
        var right = at.X + width - 4f - side;
        if (Theme.Round(OrdersItem, "rows", texts.Get("play.orders"), new Vector2(right, top), side, on, items))
            _orders = true;
        right -= side;
        if (Theme.Press(SpeedItem, new Vector2(right, top), new Vector2(side, side), items))
            _speed = (_speed + 1) % Speeds.Length;
        Middle(WindowTexts.Say("play.speed", Speeds[_speed].Text), right + (side / 2f), middle);
        var time = small ? 76f : 84f;
        right -= time;
        Middle(OrderWords.Amount(Time.ToString("0.0", CultureInfo.InvariantCulture), "s"), right + (time / 2f), middle - 9f);
        ImGui.PushFont(Theme.LabelFont);
        if (_any)
            Middle(Theme.Fit(texts.Get(_calculated ? "play.calculated" : _course?.Watching == true ? "play.watch" : "play.asked"), time), right + (time / 2f), middle + 10f, Theme.BarQuiet);
        if (!May)
        {
            // The place of the rail says what is missing.
            _rail = false;
            var note = _any && _course?.Refused.Count > 0 ? texts.Get("play.refused") : _any ? texts.Get("play.still") : texts.Get("space.animate-line");
            var high = ImGui.CalcTextSize(note, right - left - 4f).Y;
            list.AddText(ImGui.GetFont(), ImGui.GetFontSize(), new Vector2(left, middle - (high / 2f)), _any ? Theme.BarText : Theme.BarQuiet, note, right - left - 4f);
        }
        else
            Rail(new Vector2(left, top), new Vector2(right - left - 4f, side), list, items);
        ImGui.PopFont();
        ImGui.PopFont();
        ImGui.End();

        void Middle(string text, float x, float y, uint colour = Theme.BarText) => list.AddText(new Vector2(x, y) - (ImGui.CalcTextSize(text) / 2f), colour, text);
    }

    private void Rail(Vector2 at, Vector2 size, ImDrawListPtr list, IDictionary<string, Vector4> items)
    {
        var io = ImGui.GetIO();
        var (from, way, y) = (at.X + 8f, size.X - 16f, at.Y + (size.Y / 2f));
        Theme.Press(RailItem, at, size, items);
        if (ImGui.IsMouseClicked(ImGuiMouseButton.Left))
            _rail = ImGui.IsItemActive();
        if (ImGui.IsItemActive())
            (Time, Playing) = (Math.Clamp((io.MousePos.X - from) / way, 0f, 1f) * _course!.End, false);
        else if (_rail && !io.WantTextInput)
        {
            var step = (ImGui.IsKeyPressed(ImGuiKey.RightArrow) ? Step : 0) - (ImGui.IsKeyPressed(ImGuiKey.LeftArrow) ? Step : 0);
            if (step != 0)
                (Time, Playing) = (Math.Clamp(Time + step, 0, _course!.End), false);
        }

        list.AddLine(new Vector2(from, y), new Vector2(from + way, y), Theme.BarLine, 4f);
        var now = from + (float)(Time / _course!.End * way);
        list.AddLine(new Vector2(from, y), new Vector2(now, y), Theme.Accent, 4f);
        foreach (var mark in _course.Marks)
        {
            var x = from + (float)(mark.Time / _course.End * way);
            list.AddLine(new Vector2(x, y - 7f), new Vector2(x, y + 7f), Theme.BarText, 2f);
        }

        list.AddCircleFilled(new Vector2(now, y), 8f, Theme.Accent);
    }
}
