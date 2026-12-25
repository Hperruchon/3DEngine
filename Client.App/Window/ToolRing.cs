using System.Numerics;
using ImGuiNET;

namespace Client.App.Ui;

// Row B2.8 (TASK-0673, ADR-0309 items 1 and 2, screens.md 2.2): the tools that act on the touched thing, around the finger. A tool has one
// direction. The person touches a tool, or slides toward it and lets go. The look is the one of docs/design/mock-up.
internal sealed class ToolRing
{
    // The disc, its clear centre, the distance of a tool from the centre and the size of a tool.
    public const float Radius = 118f;
    private const float Clear = 37f;
    private const float Reach = 84f;
    private const uint Disc = 0xF2311D0F;
    public static readonly Vector2 Size = new(60f, 58f);

    // A slide chooses after this distance, and only near a direction.
    private const float Slide = 32f;
    private const float Near = 0.6f;

    // The finger that opened the ring, where it is now, and the centre of the disc, which stays on the display.
    private Vector2 _start, _aim, _centre;
    private bool _open, _ended;

    public bool Shown => _open;

    // For a test: the keys of the tools as they drew last, and the one that the slide aims at.
    public IReadOnlyList<string> Tools { get; private set; } = [];

    public string? Aimed { get; private set; }

    public static string ToolItem(string key) => $"Ring {key}";

    public void Open(double x, double y)
    {
        (_start, _open, _ended) = (new Vector2((float)x, (float)y), true, false);
        (_aim, _centre) = (_start, _start);
    }

    public void Aim(double x, double y) => _aim = new Vector2((float)x, (float)y);

    // The finger leaves. The next frame takes the tool of the direction, or keeps the ring open after no slide.
    public void End(double x, double y)
    {
        Aim(x, y);
        _ended = _open;
    }

    public void Close()
    {
        (_open, _ended, Aimed, Tools) = (false, false, null, []);
    }

    public bool Covers(double x, double y) => _open && Vector2.Distance(_centre, new Vector2((float)x, (float)y)) <= Radius;

    // The tools of a frame with their boxes, the disc in the display, and the tool that a slide takes. Low is the height of the bars at the bottom.
    public (IReadOnlyList<(SpaceTool Tool, Vector2 At)> Ring, SpaceTool? Taken) Place(Vector2 display, float low, IEnumerable<SpaceTool> tools)
    {
        if (!_open)
            return ([], null);
        // A tool that waits is not in the ring: there is nothing to do with it on this thing.
        var ring = tools.Where(tool => tool is { Ring: not null, Run: not null }).DistinctBy(tool => tool.Ring).ToList();
        if (ring.Count == 0)
        {
            Close();
            return ([], null);
        }

        _centre = new Vector2(Between(_start.X, Radius, display.X - Radius), Between(_start.Y, Radius + 52f, display.Y - low - Radius));
        var aimed = AimedOf(ring);
        (Tools, Aimed) = ([.. ring.Select(tool => tool.Key)], aimed?.Key);
        var taken = _ended ? aimed : null;
        _ended = false;
        if (taken is not null)
            Close();
        return ([.. ring.Select(tool => (tool, _centre + (Direction(tool.Ring!.Value) * Reach) - (Size / 2f)))], taken);
    }

    // The ring of a frame, over the scene and the bars. The result is the tool that the person takes.
    public SpaceTool? Draw(Vector2 display, float low, IEnumerable<SpaceTool> tools, IDictionary<string, Vector4> items)
    {
        var (ring, taken) = Place(display, low, tools);
        if (ring.Count == 0 || taken is not null)
            return taken;

        Theme.BeginBar("###Ring", _centre - new Vector2(Radius, Radius), new Vector2(2f * Radius, 2f * Radius), Radius, 0, front: true);
        var list = ImGui.GetWindowDrawList();
        list.AddCircle(_centre, (Radius + Clear) / 2f, Disc, 64, Radius - Clear);
        ImGui.PushFont(Theme.LabelFont);
        foreach (var (tool, at) in ring)
        {
            var middle = at + (Size / 2f);
            if (Theme.Press(ToolItem(tool.Key), at, Size, items, 12f))
                taken = tool;
            var here = tool.Key == Aimed || ImGui.IsItemHovered();
            if (here)
                list.AddRectFilled(at, at + Size, Theme.Accent, 12f);
            var colour = here ? Theme.OnAccent : Theme.BarText;
            Theme.Icon(list, tool.Icon, middle - new Vector2(0f, 9f), 22f, colour);
            var name = Theme.Fit(tool.Name, Size.X);
            list.AddText(new Vector2(MathF.Round(middle.X - (ImGui.CalcTextSize(name).X / 2f)), at.Y + 36f), colour, name);
        }

        ImGui.PopFont();
        ImGui.End();
        if (taken is not null)
            Close();
        return taken;
    }

    private SpaceTool? AimedOf(List<SpaceTool> ring)
    {
        var way = _aim - _start;
        if (way.Length() <= Slide)
            return null;
        var best = ring.MaxBy(tool => Vector2.Dot(Direction(tool.Ring!.Value), way))!;
        return Vector2.Dot(Direction(best.Ring!.Value), way) > Near * way.Length() ? best : null;
    }

    private static Vector2 Direction(int eighth)
    {
        const float Half = 0.70710678f;
        return eighth switch
        {
            0 => new(0f, -1f),
            1 => new(Half, -Half),
            2 => new(1f, 0f),
            3 => new(Half, Half),
            4 => new(0f, 1f),
            5 => new(-Half, Half),
            6 => new(-1f, 0f),
            _ => new(-Half, -Half),
        };
    }

    // A display with less room than the disc has the disc in its middle.
    private static float Between(float value, float least, float most) => most < least ? (least + most) / 2f : Math.Clamp(value, least, most);
}
