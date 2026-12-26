using System.Globalization;
using System.Numerics;
using Client.Core.Models;
using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Core.Queries;
using ImGuiNET;

namespace Client.App.Ui;

// Row B2.17 (TASK-0684, screens.md 2.2, "Repère"): the three axes in the corner of the scene, the place of the touched thing, and the
// origin that the person chooses. The origin is a choice of the view: it is in no command and in no project.
internal sealed class FrameAxes(WindowTexts texts)
{
    public const string NumbersItem = "Axes numbers", ProjectItem = "Axes origin project", FaceItem = "Axes origin face", ShowItem = "Axes origin show";

    // The face that holds the origin, by its name in the project, so the origin follows the face.
    private sealed record ViewOrigin(Guid Body, DatumReference Face);

    // The scene of one frame, as the axes read it. Part is the box of the part in hand on the window. Faces gives the faces of a body at its present place.
    public sealed record Scene(
        Camera Camera, Vector2 Display, string Unit, IReadOnlyList<LiveBody> Bodies, double Size,
        Func<Guid, FacesInfo?> Faces, Func<Guid, BodyPlacement> PlacementOf,
        Guid? Selection = null, FaceEntry? Face = null, IReadOnlyList<FaceSegment>? Edge = null, DatumPoint? Middle = null, Vector4? Part = null);

    private const float Gap = 4f, Edge = 10f;

    // The pale colours of the corner, and the strong ones of the origin in the scene.
    private static readonly (string Name, uint Pale, uint Strong, FlatView First, FlatView Second)[] Axes =
    [
        ("X", 0xFF9AA2F0, 0xFF3C48E0, FlatView.Right, FlatView.Left),
        ("Y", 0xFF9BD7A8, 0xFF55A42F, FlatView.Back, FlatView.Front),
        ("Z", 0xFFFFB88F, 0xFFEA742F, FlatView.Top, FlatView.Bottom),
    ];

    private Scene? _scene;
    private AxesPlace _place = AxesPlace.Project;
    private ViewOrigin? _origin;
    private bool _shown, _fresh;

    public static string AxisItem(string name) => $"Axes {name}";

    public bool MenuOpen { get; private set; }

    // The place of the axes on the window, and of the numbers, or null when they do not show.
    public Vector4? Box { get; private set; }

    public Vector4? Numbers { get; private set; }

    // The two lines beside the axes: the numbers, or null with nothing in hand, and their origin.
    public (string? Place, string From) Said { get; private set; } = (null, string.Empty);

    // The place of the touched thing from the origin, or null with nothing in hand.
    public (double X, double Y, double Z)? Reading { get; private set; }

    public bool Covers(double x, double y) => MenuOpen || (Box is { } box && Theme.Within(box, x, y)) || (Numbers is { } numbers && Theme.Within(numbers, x, y));

    public void Close() => MenuOpen = false;

    public void Hide() => (Box, Numbers, MenuOpen) = (null, null, false);

    // The scene of the frame. The origin leaves with its face, and the origin of the project comes back with its words.
    public void Follow(Scene? scene)
    {
        _scene = scene;
        if (scene is null)
            return;
        var face = _origin is { } origin ? scene.Faces(origin.Body)?.Faces.FirstOrDefault(entry => entry.Reference == origin.Face) : null;
        var on = face is null ? null : AxesPlace.On(face, scene.PlacementOf(_origin!.Body));
        if (on is null)
            _origin = null;
        _place = on ?? AxesPlace.Project;

        var lines = scene.Edge ?? scene.Face?.Outline;
        var thing = lines is { Count: > 0 } && scene.Selection is { } selected
            ? scene.Edge is null && scene.Face is { } touched && AxesPlace.On(touched, scene.PlacementOf(selected)) is { } flat
                ? flat.At : AxesPlace.Middle(lines, AxesPlace.Turned(scene.PlacementOf(selected)))
            : scene.Middle;
        Reading = thing is { } point ? _place.Read(point) : null;
        var name = _origin is { } held ? scene.Bodies.FirstOrDefault(body => body.Id == held.Body)?.Label ?? texts.Get("body.unnamed") : null;
        Said = Reading is { } at
            ? ($"X {Number(at.X)}   Y {Number(at.Y)}   Z {Number(at.Z)} {scene.Unit}", name is null ? texts.Get("axes.from-project") : WindowTexts.Say("axes.from", name))
            : (null, name is null ? texts.Get("axes.project") : WindowTexts.Say("axes.on", name));
    }

    // The origin over the part, with an arrow on each axis.
    public void DrawOrigin(ImDrawListPtr list)
    {
        if (!_shown || _scene is not { Size: > 0 } scene)
            return;
        var (at, reach) = (_place.At, scene.Size * 0.16);
        foreach (var (axis, colour) in new[] { (_place.X, Axes[0].Strong), (_place.Y, Axes[1].Strong), (_place.Z, Axes[2].Strong) })
        {
            var end = (at.X + (axis.X * reach), at.Y + (axis.Y * reach), at.Z + (axis.Z * reach));
            if (SketchOverlay.Segment(scene.Camera, scene.Display.X, scene.Display.Y, (at.X, at.Y, at.Z), end) is not { } seen)
                continue;
            var (from, to) = seen;
            Theme.Cased(list, from, to, colour, 3f);
            var along = to - from;
            if (along.Length() < 12f)
                continue;
            var step = Vector2.Normalize(along);
            var across = new Vector2(-step.Y, step.X) * 5f;
            list.AddTriangleFilled(to + (step * 8f), to + across, to - across, colour);
        }
    }

    // The room is the part of the window that no bar takes. The taken places are the sizes and the other plates of the frame.
    public void Draw(Vector4 room, IReadOnlyList<Vector4> taken, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        (Box, Numbers) = (null, null);
        if (_scene is not { } scene)
        {
            Close();
            return;
        }

        var small = Theme.Small(scene.Display);
        var side = small ? 80f : 92f;
        ImGui.PushFont(Theme.BarFont);
        var line = ImGui.GetTextLineHeight();
        var (first, second) = (Said.Place ?? Said.From, Said.Place is null ? null : Said.From);
        var most = MathF.Min(280f, room.Z - room.X - side - (2f * Edge) - Gap);
        (first, second) = (Theme.Fit(first, most - 16f), second is null ? null : Theme.Fit(second, most - 16f));
        var words = new Vector2(MathF.Max(ImGui.CalcTextSize(first).X, second is null ? 0f : ImGui.CalcTextSize(second).X) + 16f, small ? 52f : MathF.Max(44f, (2f * line) + 6f));
        ImGui.PopFont();

        var whole = Free(room, new(side + Gap + words.X, side), taken, false);
        // The numbers leave first. The axes alone go beside the part in hand when they can, because a letter over the part takes its press.
        var beside = whole is null && scene.Part is { } part ? Free(room, new(side, side), [.. taken, part], true) : whole;
        if ((beside ?? Free(room, new(side, side), taken, true)) is not { } at)
        {
            Close();
            return;
        }

        DrawAxes(scene, at, side, small, actions, items);
        if (whole is null)
        {
            Close();
            return;
        }

        var corner = new Vector2(at.X + side + Gap, at.Y + MathF.Round((side - words.Y) / 2f));
        Numbers = Theme.BeginBar("###AxesNumbers", corner, words, 9f, Theme.Plate(0.72f));
        var pressed = Theme.Press(NumbersItem, corner, words, items);
        ImGui.PushFont(Theme.BarFont);
        var list = ImGui.GetWindowDrawList();
        var top = corner.Y + ((words.Y - (second is null ? line : 2f * line)) / 2f);
        list.AddText(new Vector2(corner.X + 8f, top), Said.Place is null ? Theme.BarQuiet : Theme.BarText, first);
        if (second is not null)
            list.AddText(new Vector2(corner.X + 8f, top + line), Theme.BarQuiet, second);
        ImGui.PopFont();
        ImGui.End();
        if (pressed)
            (MenuOpen, _fresh) = (true, true);
        if (MenuOpen)
            Menu(scene, small, room, items);
    }

    private static string Number(double value) => WindowTexts.Number(value.ToString("0.#", CultureInfo.InvariantCulture));

    // The first free place: low at the left, a little higher over a plate, then high at the left. The axes alone take any free place,
    // for they stay.
    private static Vector2? Free(Vector4 room, Vector2 size, IReadOnlyList<Vector4> taken, bool any)
    {
        var (left, low, high) = (room.X + Edge, room.W - 6f - size.Y, room.Y + 8f);
        bool May(Vector2 at) => at.X + size.X <= room.Z && at.Y >= room.Y && at.Y + size.Y <= room.W
            && !taken.Any(box => box.X < at.X + size.X + Gap && box.Z > at.X - Gap && box.Y < at.Y + size.Y + Gap && box.W > at.Y - Gap);

        var places = Enumerable.Range(0, 30).Select(i => new Vector2(left, low - (4f * i)))
            .Concat(Enumerable.Range(0, 30).Select(i => new Vector2(left, high + (4f * i))));
        if (any)
            places = places.Concat(Enumerable.Range(0, Math.Max(0, (int)((room.Z - left - size.X) / 8f) + 1))
                .SelectMany(i => Enumerable.Range(0, Math.Max(0, (int)((low - room.Y) / 8f) + 1)).Select(j => new Vector2(left + (8f * i), low - (8f * j)))));
        return places.Where(May).Cast<Vector2?>().FirstOrDefault();
    }

    private void DrawAxes(Scene scene, Vector2 at, float side, bool small, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        Box = Theme.BeginBar("###Axes", at, new Vector2(side, side), 0f, 0);
        var (right, up, forward) = scene.Camera.Axes();
        (double X, double Y, double Z)[] world = [(1, 0, 0), (0, 1, 0), (0, 0, 1)];
        static double On((double X, double Y, double Z) a, (double X, double Y, double Z) b) => (a.X * b.X) + (a.Y * b.Y) + (a.Z * b.Z);
        var order = Enumerable.Range(0, 3).OrderBy(i => On(world[i], forward)).ToList();
        var centre = at + new Vector2(side / 2f, side / 2f);
        var (reach, finger) = (side * 0.345f, small ? 44f : 26f);
        Vector2 Letter(int i) => centre + (new Vector2((float)On(world[i], right), -(float)On(world[i], up)) * reach);
        // Where the squares of two letters meet, the letter with its middle nearest to the press takes it, then the letter in front.
        var pointer = ImGui.GetMousePos();
        foreach (var i in order.OrderBy(i => MathF.Round(Vector2.Distance(pointer, Letter(i)))))
        {
            // A letter of a phone takes a finger, and no more than the square of the axes.
            var from = Vector2.Max(at, Letter(i) - new Vector2(finger / 2f));
            var to = Vector2.Min(at + new Vector2(side), Letter(i) + new Vector2(finger / 2f));
            if (Theme.Press(AxisItem(Axes[i].Name), from, to - from, items, finger / 2f))
                actions.Add(new FlatViewAction(scene.Camera.Flat == Axes[i].First ? Axes[i].Second : Axes[i].First));
        }

        var list = ImGui.GetWindowDrawList();
        ImGui.PushFont(Theme.LabelFont);
        foreach (var i in Enumerable.Reverse(order))
        {
            var letter = Letter(i);
            list.AddLine(centre, letter, Axes[i].Pale, 2.5f);
            list.AddCircleFilled(letter, 11f, Axes[i].Pale);
            list.AddText(letter - (ImGui.CalcTextSize(Axes[i].Name) / 2f), Theme.OnAccent, Axes[i].Name);
        }

        ImGui.PopFont();
        ImGui.End();
    }

    private void Menu(Scene scene, bool small, Vector4 room, IDictionary<string, Vector4> items)
    {
        var fresh = _fresh;
        _fresh = false;
        var touched = scene.Selection is { } selected && scene.Face is { Normal: not null } face ? new ViewOrigin(selected, face.Reference) : null;
        List<Theme.MenuLine> lines = [new(ProjectItem, "place", texts.Get("axes.project"), _origin is null)];
        if (touched is not null)
            lines.Add(new(FaceItem, "plane", texts.Get("axes.on-face"), _origin == touched));
        lines.Add(new(ShowItem, "point", texts.Get("axes.show"), _shown));

        var least = small ? Theme.Finger : Theme.Pointer;
        var numbers = Numbers!.Value;
        var width = MathF.Min(320f, room.Z - room.X - (2f * Edge));
        var height = (lines.Count * least) + 12f;
        var left = MathF.Max(room.X + Edge, MathF.Min(numbers.X, room.Z - Edge - width));
        var top = numbers.Y - 6f - height >= room.Y ? numbers.Y - 6f - height : numbers.W + 6f;
        var chosen = Theme.Menu("###AxesMenu", new Vector2(left, top), width, scene.Display.Y - top - 8f, least, lines, scene.Display, fresh, items);
        if (chosen == -1)
            return;
        Close();
        if (chosen < 0)
            return;
        switch (lines[chosen].Item)
        {
            case ProjectItem:
                _origin = null;
                break;
            case FaceItem:
                (_origin, _shown) = (touched, true);
                break;
            default:
                _shown = !_shown;
                break;
        }
    }
}
