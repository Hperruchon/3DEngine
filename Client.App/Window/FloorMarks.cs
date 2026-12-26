using System.Numerics;
using Client.Core.Models;
using Design.Contracts.Mechanics;
using Design.Core.Queries;
using Design.Values;
using ImGuiNET;

namespace Client.App.Ui;

// Row S7.13 (TASK-1688, sol-chocs-marche.md section 4): the floor and the marks of the machine over the view, while « Équilibre » is open. A disc holds, a disc with an arrow
// slides, a ring is in the air, the thin line goes around the feet, and the cross is below the mass centre.
internal sealed class FloorMarks
{
    private const float Foot = 6f;

    private readonly List<(Vector2 A, Vector2 B)> _edge = [], _outline = [], _arrows = [];
    private readonly List<(Vector2 At, bool Touches)> _feet = [];
    private (Vector2 At, bool Inside)? _centre;

    // The marks of the last frame, for a test.
    internal (int Edge, int Outline, int Feet, int Arrows, bool? Inside) Drawn { get; private set; }

    public void Show(FloorRecord? floor, StanceMarksInfo? marks, bool slides, Camera camera, double width, double height)
    {
        _edge.Clear();
        _outline.Clear();
        _arrows.Clear();
        _feet.Clear();
        _centre = null;
        Drawn = default;
        if (floor is null || marks is not { Places.Count: > 0 })
            return;
        var up = new Vector3((float)floor.NormalX, (float)floor.NormalY, (float)floor.NormalZ);
        var side = Vector3.Normalize(Vector3.Cross(MathF.Abs(up.X) < 0.5f ? Vector3.UnitX : Vector3.UnitY, up));
        var ahead = Vector3.Cross(up, side);
        var points = marks.Places.Select(place => Of(place.At)).Concat(marks.Centre is { } low ? [Of(low)] : []).Select(point => point - up * (Vector3.Dot(up, point) - Vector3.Dot(up, OnFloor(up, floor.Height)))).ToList();
        var middle = points.Aggregate((a, b) => a + b) / points.Count;
        var reach = points.Max(point => (point - middle).Length()) * 1.6f + 20f;
        var corners = new[] { (1, 1), (-1, 1), (-1, -1), (1, -1) }.Select(corner => middle + side * reach * corner.Item1 + ahead * reach * corner.Item2).ToList();
        Loop(corners, _edge);
        Loop([.. marks.Outline.Select(Of)], _outline);
        // Down the slope: the side of gravity in the plane of the floor.
        var down = up * up.Z - Vector3.UnitZ;
        foreach (var place in marks.Places)
        {
            if (Pixel(Of(place.At)) is not { } at)
                continue;
            _feet.Add((at, place.Touches));
            if (slides && place.Touches && down.Length() > 1e-4f && Pixel(Of(place.At) + Vector3.Normalize(down) * reach * 0.2f) is { } end && Vector2.Distance(at, end) > 4f)
            {
                var way = Vector2.Normalize(end - at);
                var tip = at + way * 26f;
                var across = new Vector2(-way.Y, way.X) * 5f;
                _arrows.AddRange([(at, tip), (tip, tip - way * 8f + across), (tip, tip - way * 8f - across)]);
            }
        }

        if (marks.Centre is { } centre && Pixel(Of(centre)) is { } cross)
            _centre = (cross, marks.IsInside);
        Drawn = (_edge.Count, _outline.Count, _feet.Count, _arrows.Count / 3, _centre?.Inside);

        void Loop(IReadOnlyList<Vector3> corner, List<(Vector2, Vector2)> lines)
        {
            for (var i = 0; i < corner.Count; i++)
                if (Line(corner[i], corner[(i + 1) % corner.Count]) is { } line)
                    lines.Add(line);
        }

        (Vector2 A, Vector2 B)? Line(Vector3 a, Vector3 b) => SketchOverlay.Segment(camera, width, height, (a.X, a.Y, a.Z), (b.X, b.Y, b.Z));

        Vector2? Pixel(Vector3 at) => Line(at, at + up * 0.01f)?.A;
    }

    public void Draw()
    {
        var list = ImGui.GetBackgroundDrawList();
        // A corner behind the eye gives an open line, and then the surface has no fill.
        if (_edge.Count == 4 && Enumerable.Range(0, 4).All(i => Vector2.Distance(_edge[i].B, _edge[(i + 1) % 4].A) < 1f))
            list.AddQuadFilled(_edge[0].A, _edge[1].A, _edge[2].A, _edge[3].A, 0x30FFFFFF);
        foreach (var (a, b) in _edge)
            list.AddLine(a, b, 0xA0FFFFFF, 1.5f);
        foreach (var (a, b) in _outline)
            Theme.Cased(list, a, b, Theme.Accent, 1f);
        foreach (var (at, touches) in _feet)
        {
            list.AddCircleFilled(at, Foot + 1.5f, Theme.Bar | 0xFF000000);
            if (touches)
                list.AddCircleFilled(at, Foot, Theme.Accent);
            else
                list.AddCircle(at, Foot - 1f, Theme.Accent, 0, 2f);
        }

        foreach (var (a, b) in _arrows)
            Theme.Cased(list, a, b, Theme.Accent, 2f);
        if (_centre is { } centre)
        {
            var colour = centre.Inside ? Theme.BarText : Theme.BarRed;
            Theme.Cased(list, centre.At - new Vector2(9f, 0f), centre.At + new Vector2(9f, 0f), colour, 2f);
            Theme.Cased(list, centre.At - new Vector2(0f, 9f), centre.At + new Vector2(0f, 9f), colour, 2f);
        }
    }

    private static Vector3 Of(MarkPoint point) => new((float)point.X, (float)point.Y, (float)point.Z);

    // The height is the one of the floor on the vertical axis of the project.
    private static Vector3 OnFloor(Vector3 up, double height) => new(0f, 0f, (float)height);
}
