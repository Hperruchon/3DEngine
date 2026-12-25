using System.Numerics;
using ImGuiNET;
using Client.Core.Numeric;
using Client.Core.Sketching;

namespace Client.App.Ui;

// ADR-0081 (the redesign, slice b2, TASK-0253): the tool ring of the "mix" direction of the designer brief. While a body
// is selected, its tools are the segments of a ring: on a landscape display to the right of the body, around the centre
// of its box on the screen; on a portrait display, as the phone, in the lower right corner, under the thumb. The ring
// holds the tools that exist today and need no text: Move, Distance for an extrude, Hide or Show, and Sketch on the
// selected face. The band of the ring is a part of the panels for a tap; the inside of the ring is the scene. While a sketch
// is active, the ring holds the tools of the sketch, Constrain and Finish (ADR-0086, ADR-0087), and the second ring of the
// constraints that fit the selection; finding V138 of the codebase review of 2026-11-07 (c) (TASK-0282) added this sentence.
internal sealed unsafe partial class WindowUi
{
    // The depth of a segment, from the inner to the outer radius (size-ring-band of the design system).
    public const float RingBand = 68f;

    // The angle of one segment, in radians, and the gap between two segments.
    internal const float RingSegment = 0.42f;
    private const float RingGap = 0.04f;

    // ADR-0119 item 2 (phase R18e, TASK-0346): the largest span of the segments of a landscape ring: the span of four segments,
    // about 105 degrees, so the top segment ends before Accept of a proposal at 305 degrees and the bottom one above the history
    // arc.
    internal const float RingSpan = (4 * RingSegment) + (3 * RingGap);

    // One segment of the ring: its label, its angles from the positive x axis of the screen (y down), and its action.
    internal sealed record RingSegmentLayout(string Label, float From, float To);

    // The place and the size of the ring for a display: its centre, its inner radius, the angle of its first segment, and
    // the angle of one segment. ADR-0113 item 5 (phase R32b, TASK-0469): Moved is true for a landscape ring that moved away from
    // the windows, whose labels side by side get smaller (ADR-0132 item 2).
    internal sealed record RingLayout(Vector2 Centre, float Inner, float Start, float Direction, float Segment = RingSegment, bool Moved = false)
    {
        public float Outer => Inner + RingBand;

        // The segments, in order, from the start in the direction of the layout.
        public IReadOnlyList<RingSegmentLayout> Segments(IReadOnlyList<string> labels)
        {
            var list = new List<RingSegmentLayout>();
            for (var i = 0; i < labels.Count; i++)
            {
                var a = Start + (Direction * i * (Segment + RingGap));
                var b = a + (Direction * Segment);
                list.Add(new RingSegmentLayout(labels[i], Math.Min(a, b), Math.Max(a, b)));
            }

            return list;
        }

        // The segment under a point of the window, or null.
        public string? At(IReadOnlyList<string> labels, Vector2 point)
        {
            var d = point - Centre;
            var r = d.Length();
            if (r < Inner || r > Outer)
                return null;
            var angle = MathF.Atan2(d.Y, d.X);
            foreach (var segment in Segments(labels))
            {
                foreach (var turn in new[] { -MathF.Tau, 0f, MathF.Tau })
                {
                    if (angle + turn >= segment.From && angle + turn <= segment.To)
                        return segment.Label;
                }
            }

            return null;
        }

        // The middle of a segment, where its label goes.
        public Vector2 Middle(RingSegmentLayout segment)
        {
            var angle = (segment.From + segment.To) / 2f;
            var radius = (Inner + Outer) / 2f;
            return Centre + (new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius);
        }
    }

    // The layout for a display and the centre of the selected body on the screen. Landscape: the ring is around the body,
    // with an inner radius of a third of the height (size-ring-inner: 240 pixels at 720, 375 at 1080), and its segments
    // start above the right side and go down. Portrait: the thumb ring, in the lower right corner, with its segments from
    // the left up to the top.
    // Findings V121 and V122 of the codebase review of 2026-11-07 (TASK-0264): the portrait segments fit between the left
    // and the top for each count, narrower when they must be (four give 0.36 radians, 54 pixels at the inner radius); until
    // TASK-0264 the fourth one went past the top and out of the display. The corner is 16 pixels inside the safe area
    // (left, top, right and bottom), so the navigation bar of the phone does not cover Move.
    // Finding V136 of the codebase review of 2026-11-07 (c) (TASK-0281): the portrait corner is 8 pixels above the top of the
    // anchors (anchorsTop), so no segment is under Frame; until TASK-0281 the first segment, Line or Move, was under it at 390
    // by 844.
    internal static RingLayout Layout(Vector2 display, Vector2 centre, int count, float body = 0f, Vector4 inset = default, float anchorsTop = float.MaxValue, float least = ValueSize)
    {
        var span = (count * RingSegment) + ((count - 1) * RingGap);
        if (Portrait(display))
        {
            var segment = Math.Min(RingSegment, ((MathF.PI / 2f) - ((count - 1) * RingGap)) / Math.Max(count, 1));
            // ADR-0086 item 3 (TASK-0275): the inner radius grows when a narrow segment would be less than 46 pixels at it
            // (44 and a margin of 2), as the five tools of a sketch need (0.28 radians).
            var portraitInner = Math.Max(150f, (least + 2f) / segment);
            return new RingLayout(new Vector2(display.X - 16f - inset.Z, Math.Min(display.Y - 16f - inset.W, anchorsTop - 8f)), portraitInner, MathF.PI, 1f, segment);
        }

        // The ring is outside the body on the screen: at least the half of the diagonal of its box, and 24 pixels more.
        // ADR-0113 item 5 (phase R19, TASK-0336): the inner radius is at most the half of the height between the top of the
        // display and 8 pixels above the anchors, less the band and 16 pixels, and at least 100, as the ring of a sketch
        // (V134). A ring that fits keeps its radius. Until TASK-0336 the ring was at least 160 at each height, and at 640 by
        // 360 the status line covered Hide and "Sketch on face" went below the display.
        var height = Math.Min(display.Y - inset.W, anchorsTop - 8f) - inset.Y;
        var inner = Math.Clamp(Math.Max(display.Y / 3f, body + 24f), 160f, 375f);
        inner = Math.Min(inner, Math.Max(100f, (height / 2f) - RingBand - 16f));
        var reach = inner + RingBand + 16f;
        var clamped = new Vector2(Math.Clamp(centre.X, reach, Math.Max(reach, display.X - reach)), Math.Clamp(centre.Y, reach, Math.Max(reach, display.Y - reach)));
        // ADR-0119 item 2 (phase R18e, TASK-0346): the segments of a landscape ring span at most RingSpan; more than four segments
        // are narrower, and each keeps at least 46 pixels at the inner radius.
        var landscapeSegment = Math.Min(RingSegment, Math.Max((RingSpan - ((count - 1) * RingGap)) / Math.Max(count, 1), (least + 2f) / inner));
        var landscapeSpan = (count * landscapeSegment) + ((count - 1) * RingGap);
        return new RingLayout(clamped, inner, -landscapeSpan / 2f, 1f, landscapeSegment);
    }

    // ADR-0086 item 1 (TASK-0275): the ring of an active sketch on a landscape display. Its centre is the centre of the sketch
    // on the screen, and its inner radius is 24 pixels more than the half of the diagonal of the sketch, at least 100.
    // Finding V134 of the codebase review of 2026-11-07 (c) (TASK-0280): the inner radius is at most the half of the display
    // less the band and 16 pixels, so the band fits the height; until TASK-0280 a large sketch put Finish below the display.
    // ADR-0097 item 4 (the redesign, slice n, TASK-0308): the rows of the sketch are at the left, so the segments go down on
    // the right side, as the ring of a body and the render. The centre moves left only as far as the band needs to stay 16
    // pixels inside the display, and never left of the right edge of the rows, so no segment is under them. Until TASK-0308
    // the window of the sketch was at the right and the segments went down on the left side.
    // ADR-0172 item 3 (TASK-0418): the ring stays inside the display when the rows of the sketch leave it no room at their
    // right, and the rows then end left of it (ActiveSketchRows). Its first tool starts under a line "above", the bottom of
    // the command line on a landscape display. Until TASK-0418 the ring went past the right edge at 600 by 560, and its
    // first tool was under the command line at 640 by 360.
    internal static RingLayout SketchLayout(Vector2 display, Vector2 centre, int count, float sketch, float rowsRight, float above = 0f, float least = ValueSize)
    {
        var span = (count * RingSegment) + ((count - 1) * RingGap);
        // ADR-0120 item 2 (phase R18f, TASK-0347): the rule of the span of a body ring (ADR-0119 item 2), so the tools of a sketch
        // end before Accept of a proposal. A sketch needs each of its tools, so the inner radius grows until a narrowed segment is
        // at least 46 pixels at it, as a portrait ring does (ADR-0086 item 3), up to the half of the display.
        var target = (RingSpan - ((count - 1) * RingGap)) / Math.Max(count, 1);
        var inner = Math.Min(Math.Max(Math.Max(100f, sketch + 24f), target < RingSegment ? (least + 2f) / target : 0f), Math.Max(100f, (display.Y / 2f) - 16f - RingBand));
        var reach = inner + RingBand + 16f;
        var x = Math.Max(Math.Min(centre.X, display.X - reach), Math.Min(rowsRight, display.X - reach));
        var y = Math.Clamp(centre.Y, reach, Math.Max(reach, display.Y - reach));
        var segment = Math.Min(RingSegment, Math.Max(target, (least + 2f) / inner));
        var narrowed = (count * segment) + ((count - 1) * RingGap);
        var start = -narrowed / 2f;
        var outer = inner + RingBand;
        if (above > 0f && y - outer < above)
            start = Math.Max(start, -MathF.Asin(Math.Clamp((y - above) / outer, -1f, 1f)));
        return new RingLayout(new Vector2(x, y), inner, start, 1f, segment);
    }

    // Finding V135 of the codebase review of 2026-11-07 (c) (TASK-0281): a release over a window belongs to the window. While an
    // item of a window is active, ImGui counts the window as not hovered unless the flag says so, so until TASK-0281 the ring,
    // the rows and the chips took a release over a row of a window too, and one tap gave two actions.
    private static bool OverWindowAtRelease()
        => ImGui.IsWindowHovered(ImGuiHoveredFlags.AnyWindow | ImGuiHoveredFlags.AllowWhenBlockedByActiveItem);

    public static string RingItem(string label) => $"Ring:{label}";

    // ADR-0261 (row R50, TASK-0577): the ring that turns. The turn is the index in the whole list of the tools of the first segment.
    // The key does not start with "Ring", so the plates of the dimensions do not keep away from the dots (WindowUi.Overlay).
    public const string RingMoreItem = "Turn:more";
    private int _ringTurn;
    private string _ringTurnKey = string.Empty;
    private bool _ringTurnable;
    private List<string> _ringFull = [];

    // True when the ring of this frame has fewer segments than tools, so it turns.
    internal bool RingTurnable => _ringTurnable;

    // Each tool of a ring that turns, in its order; empty for another ring.
    internal IReadOnlyList<string> RingTools => _ringFull;

    // The count of the turns of the ring, for a test.
    internal int RingTurns { get; private set; }

    // ADR-0261 item 2: the whole count of segments from a press to a release on the band of the ring, along the direction of the
    // segments, or 0 when the release is off the band or less than half a segment away.
    internal static int TurnSteps(RingLayout ring, Vector2 press, Vector2 release)
    {
        var r = (release - ring.Centre).Length();
        if (r < ring.Inner - 24f || r > ring.Outer + 24f)
            return 0;
        var (a, b) = (press - ring.Centre, release - ring.Centre);
        var turn = MathF.Atan2(b.Y, b.X) - MathF.Atan2(a.Y, a.X);
        if (turn > MathF.PI)
            turn -= MathF.Tau;
        if (turn < -MathF.PI)
            turn += MathF.Tau;
        return (int)MathF.Round(ring.Direction * turn / (ring.Segment + RingGap));
    }

    // The rectangle of the text of the label of a segment.
    public static string RingTextItem(string label) => $"RingText:{label}";

    private RingLayout? _ring;
    private IReadOnlyList<string> _ringLabels = [];

    // ADR-0116 item 1 (phase R20a, TASK-0341): the target of a tap of each segment of a body ring of this frame, the box of its
    // icon and its label grown to at least 44 by 44 pixels; null for a ring of a sketch, whose whole band takes a tap.
    private Dictionary<string, Vector4>? _ringTargets;

    // ADR-0116 item 1: the margin of the box of the icon and the label of a segment, at each side.
    internal const float RingTargetMargin = 4f;

    // ADR-0116 item 2 (phase R20a, TASK-0341): the alpha of the ring and of the history arc while an orbit, a pan or a zoom runs.
    internal const float GestureFade = 0.2f;

    // ADR-0116 item 2: true while the host turns, pans or zooms the view (GestureFadeTimer); the host sets it before each frame.
    public bool CameraGesture { get; set; }

    // ADR-0116 item 2: the alpha of the style when the ring and the history arc of this frame were drawn, for a test.
    internal float RingAlphaOfFrame { get; private set; } = 1f;

    internal float HistoryAlphaOfFrame { get; private set; } = 1f;

    // ADR-0116 item 2: the fade of a gesture, over the dim of a waiting proposal; true when the caller must pop it.
    private bool FadeForGesture()
    {
        if (!CameraGesture)
            return false;
        ImGui.PushStyleVar(ImGuiStyleVar.Alpha, GestureFade);
        return true;
    }

    // ADR-0119 item 2 (phase R18e, TASK-0346): the layout and the labels of the ring of this frame, for a test.
    internal RingLayout? RingLayoutOfFrame => _ring;

    internal IReadOnlyList<string> RingLabels => _ringLabels;

    // ADR-0122 item 2 (phase R20b, TASK-0348): the segments of this frame that have the colour of an active control.
    private readonly HashSet<string> _ringInUse = [];

    internal bool RingInUse(string label) => _ringInUse.Contains(label);

    // ADR-0116 item 1: the target of a tap of a segment of this frame, for a test; null on a ring of a sketch.
    // Finding V186 (TASK-0373): the tools of this frame that hide under an end of the arc of a proposal.
    private HashSet<string> _hiddenTools = [];

    // ADR-0172 item 1 (TASK-0418): the target of each tool of a body ring of the last frame, also of a tool that a proposal
    // hides, so the column of the rows does not change when a tool hides.
    private List<Vector4> _ringBoxes = [];

    internal IReadOnlySet<string> HiddenTools => _hiddenTools;

    internal Vector4? RingTarget(string label) => _ringTargets is { } targets && targets.TryGetValue(label, out var target) ? target : null;

    // True when the point is on a segment of the ring of this frame that takes a tap there.
    private bool OverRing(double x, double y) => RingTapAt(new Vector2((float)x, (float)y)) is not null;

    // ADR-0116 item 1 (phase R20a, TASK-0341): the segment that takes a tap at a point: on a body ring only on the target of its
    // icon and its label, inside the segment; the rest of the band is the scene. Until TASK-0341 the whole band took a tap, and
    // a click on a body under it opened a tool of the selected body (problem 1 of the UX test of 2026-11-10).
    private string? RingTapAt(Vector2 point)
    {
        if (_ring is not { } ring || ring.At(_ringLabels, point) is not { } label)
            return null;
        if (_ringTargets is null)
            return label;
        return _ringTargets.TryGetValue(label, out var target)
            && point.X >= target.X && point.X < target.Z && point.Y >= target.Y && point.Y < target.W ? label : null;
    }

    // ADR-0116 item 1: the box of a face of a segment, grown by the margin and then to at least 44 by 44 pixels about its centre.
    internal static Vector4 TargetOf(Vector2 min, Vector2 max, float least = ValueSize)
    {
        var (a, b) = (min - new Vector2(RingTargetMargin), max + new Vector2(RingTargetMargin));
        var centre = (a + b) / 2f;
        var half = Vector2.Max((b - a) / 2f, new Vector2(least / 2f));
        return new Vector4(centre.X - half.X, centre.Y - half.Y, centre.X + half.X, centre.Y + half.Y);
    }

    // ADR-0116 item 1: the target of a tap of a segment of a ring of a body or of the part, from the face of the segment: the box
    // of its label and of its icon, grown by TargetOf.
    private Vector4 TargetOfFace(RingLayout ring, RingSegmentLayout segment, (Vector2 Place, Vector2? Icon, bool Plate) face, Vector2 displaySize, IReadOnlyList<string> labels)
    {
        var box = FaceBox(ring, segment, face, displaySize, labels);
        return TargetOf(new Vector2(box.X, box.Y), new Vector2(box.Z, box.W), TargetSize);
    }

    // The box of the label and of the icon of a segment.
    private Vector4 FaceBox(RingLayout ring, RingSegmentLayout segment, (Vector2 Place, Vector2? Icon, bool Plate) face, Vector2 displaySize, IReadOnlyList<string> labels)
    {
        var text = RingTextSize(ring, segment, displaySize, labels).Text;
        var (min, max) = (face.Place, face.Place + text);
        if (face.Icon is { } icon)
            (min, max) = (Vector2.Min(min, icon - new Vector2(IconHalf)), Vector2.Max(max, icon + new Vector2(IconHalf)));
        return new Vector4(min.X, min.Y, max.X, max.Y);
    }

    // ADR-0113 item 5: the most steps of 0.01 radians that the span of a ring turns to move away from the windows, a quarter turn.
    internal const int AwayTurnSteps = 157;

    // ADR-0113 item 5 (phase R32b, TASK-0469; the answer Q4 A of the owner of 2026-11-25, register entry R-0076): when the target
    // of a tool of the landscape ring of the part meets a window of the top left of this frame (a window above and left of the
    // centre), the ring moves away from the windows. Each segment keeps its angle, and the inner radius keeps its value. The span
    // turns down from its start in steps of 0.01 radians. At each step the centre moves up or down as little as it can, so that
    // each target is under the bottom of each window above the centre and over the top of each window below it. The first step
    // where no target meets a window, each target is in the display and no two faces meet gives the place; with no such step
    // the ring keeps the place of Layout. A ring whose targets meet no window of the top left keeps its place. On the moved ring
    // the labels side by side get smaller (ADR-0132 item 2, the answer A of the owner of 2026-11-26). Until TASK-0469, at 640 by
    // 360 "New" of the ring of the part with six segments was under the windows of the top left, and the last tool of a ring of
    // five or six segments was on the status line.
    // TASK-0510 (phase P0.207, register entry R-0079): when a target of a tool meets a window below the centre, as the status
    // line, and none of the top left, the ring first tries the place of Layout with no turn: the centre moves up or down as
    // little as it can, and the labels keep their size. Until TASK-0510 only a window of the top left moved the ring, so at 844
    // by 390 the target of "Show hidden" of a ring of five or six met the status line by 2 to 17 pixels.
    private RingLayout AwayFromWindows(RingLayout ring, IReadOnlyList<string> labels, Vector2 displaySize)
    {
        var windows = _panels.Concat(_fixed).ToList();
        List<(Vector4 Face, Vector4 Target)> Boxes(RingLayout trial) => RingBoxes(trial, labels, displaySize);
        bool Free(RingLayout trial)
        {
            var boxes = Boxes(trial);
            return boxes.All(box => box.Target.X >= 0f && box.Target.Y >= 0f && box.Target.Z <= displaySize.X && box.Target.W <= displaySize.Y
                    && !windows.Any(window => Meets(window, box.Target)))
                && boxes.Select((box, i) => boxes.Skip(i + 1).All(other => !Meets(box.Face, other.Face))).All(apart => apart);
        }

        var topLeft = windows.Where(window => window.W < ring.Centre.Y && window.X < ring.Centre.X).ToList();
        var turnFirst = Boxes(ring).Any(box => topLeft.Any(window => Meets(window, box.Target)));
        if (!turnFirst && !Boxes(ring).Any(box => windows.Any(window => Meets(window, box.Target))))
            return ring;
        for (var step = turnFirst ? 1 : 0; step <= AwayTurnSteps; step++)
        {
            var turned = ring with { Start = ring.Start + (step * 0.01f), Moved = step > 0 };
            var targets = Boxes(turned).Select(box => box.Target).ToList();
            // TASK-0510: each target keeps under the windows above the centre and over the windows below it that share its columns,
            // and in the display. Until TASK-0510 each window above or below the centre counted for each target.
            var (low, high) = (_inset.Y - targets.Min(target => target.Y), displaySize.Y - _inset.W - targets.Max(target => target.W));
            foreach (var target in targets)
            {
                foreach (var window in windows.Where(window => window.X < target.Z && target.X < window.Z))
                {
                    if (window.W < ring.Centre.Y)
                        low = Math.Max(low, window.W - target.Y);
                    else if (window.Y > ring.Centre.Y)
                        high = Math.Min(high, window.Y - target.W);
                }
            }

            if (low > high)
                continue;
            var moved = turned with { Centre = turned.Centre + new Vector2(0f, Math.Clamp(0f, low, high)) };
            if (Free(moved))
                return moved;
        }

        return ring;
    }

    // TASK-0510: the turn of a landscape ring of a body away from the windows, with no move of its centre.
    private RingLayout TurnedFromWindows(RingLayout ring, IReadOnlyList<string> labels, Vector2 displaySize)
    {
        var windows = _panels.Concat(_fixed).ToList();
        bool Free(RingLayout trial)
        {
            var boxes = RingBoxes(trial, labels, displaySize);
            return boxes.All(box => box.Target.X >= 0f && box.Target.Y >= 0f && box.Target.Z <= displaySize.X && box.Target.W <= displaySize.Y
                    && !windows.Any(window => Meets(window, box.Target)))
                && boxes.Select((box, i) => boxes.Skip(i + 1).All(other => !Meets(box.Face, other.Face))).All(apart => apart);
        }

        if (Free(ring))
            return ring;
        for (var step = 1; step <= AwayTurnSteps; step++)
        {
            var turned = ring with { Start = ring.Start + (step * 0.01f) };
            if (Free(turned))
                return turned;
        }

        return ring;
    }

    // The box of the label and the icon of each segment of a landscape ring of a body or of the part, and the target of its tap.
    private List<(Vector4 Face, Vector4 Target)> RingBoxes(RingLayout ring, IReadOnlyList<string> labels, Vector2 displaySize)
        => [.. ring.Segments(labels).Select(segment =>
        {
            var face = FaceBox(ring, segment, SegmentFace(ring, segment, displaySize, false, labels), displaySize, labels);
            return (face, TargetOf(new Vector2(face.X, face.Y), new Vector2(face.Z, face.W), TargetSize));
        })];

    // ADR-0132 item 1 (phase R18l, TASK-0363): on the corner ring of a portrait display the segments near its top are side by
    // side, so a label is drawn smaller, down to RingTextMinimum of the size of the font, until it is no wider than the
    // horizontal distance to the middle of each neighbour that is at its height, and until its half fits between its middle and
    // the right edge of the display. Thus no label lies on another, and the clamp to the edge moves none. Until TASK-0363
    // "Dimensions" lay on "Focus". A landscape ring keeps the size of the font, except a ring that moved away from the windows
    // (ADR-0113 item 5, phase R32b, TASK-0469, the answer A of the owner of 2026-11-26): its segments under its centre are side
    // by side too, so its labels follow the same rule. A neighbour is at the height of a label there when their middles are
    // nearer than the height of the icon, the gap and the label, so that no label lies on the icon of its neighbour either.
    internal const float RingTextMinimum = 0.5f;

    private (Vector2 Text, float Size) RingTextSize(RingLayout ring, RingSegmentLayout segment, Vector2 displaySize, IReadOnlyList<string> labels)
    {
        var size = ImGui.GetFontSize();
        var text = ImGui.CalcTextSize(SegmentText(segment.Label));
        if ((!Portrait(displaySize) && !ring.Moved) || text.X <= 0f)
            return (text, size);
        var segments = ring.Segments(labels);
        var at = segments.ToList().FindIndex(other => other.Label == segment.Label);
        var middle = ring.Middle(segment);
        var room = 2f * (displaySize.X - _inset.Z - 4f - middle.X);
        var height = ring.Moved && RingIconLabels.Contains(segment.Label) ? (2f * IconHalf) + IconGap + text.Y : text.Y;
        foreach (var index in new[] { at - 1, at + 1 })
        {
            if (index < 0 || index >= segments.Count)
                continue;
            var other = ring.Middle(segments[index]);
            if (Math.Abs(other.Y - middle.Y) < height + 2f)
                room = Math.Min(room, Math.Abs(other.X - middle.X) - 4f);
        }

        var scale = Math.Clamp(room / text.X, RingTextMinimum, 1f);
        return (text * scale, size * scale);
    }

    // The place of the label of a segment, the centre of its icon or null, and true when the label has a plate (ADR-0087 item 5).
    private (Vector2 Place, Vector2? Icon, bool Plate) SegmentFace(RingLayout ring, RingSegmentLayout segment, Vector2 displaySize, bool sketchRing, IReadOnlyList<string> labels)
    {
        var middle = ring.Middle(segment);
        var text = RingTextSize(ring, segment, displaySize, labels).Text;
        // The review of Codex of v0.251 (TASK-0271): a label at the edge of a portrait display stays 4 pixels inside the
        // safe area; until TASK-0271 the label "Sketch on face" of the fourth segment went past the right edge.
        var place = middle - (text / 2f);
        place.X = Math.Clamp(place.X, 4f + _inset.X, Math.Max(4f + _inset.X, displaySize.X - _inset.Z - 4f - text.X));
        // ADR-0087 item 5 (TASK-0276): a label of a sketch ring wider than the band starts 6 pixels outside the inner edge,
        // so it covers less of the sketch; a plate of the colour of its segment keeps it readable over the lines. The first
        // form centred "Horizontal" over the points. ADR-0097 item 4 (TASK-0308): the ring is on the right of the sketch,
        // so the label goes out to the right and stays 4 pixels inside the display.
        // ADR-0097 item 4: a tool with an icon keeps its icon and its label in the middle of the segment.
        if (sketchRing && text.X > RingBand - 12f && !RingIconLabels.Contains(segment.Label))
        {
            var inner = ring.Centre.X + (MathF.Cos((segment.From + segment.To) / 2f) * ring.Inner);
            place.X = Math.Min(inner + 6f, displaySize.X - _inset.Z - 4f - text.X);
            return (place, null, true);
        }

        if (!RingIconLabels.Contains(segment.Label))
            return (place, null, false);
        var top = middle.Y - (((2f * IconHalf) + IconGap + text.Y) / 2f);
        place.Y = top + (2f * IconHalf) + IconGap;
        return (place, new Vector2(middle.X, top + IconHalf), false);
    }

    // ADR-0086 (the redesign, slice f, TASK-0275): the tools of the active sketch, in the order of the window of the sketch,
    // and the kind of each one; Finish ends the sketch.
    internal static readonly IReadOnlyList<(string Label, SketchToolKind? Kind)> SketchRingTools =
    [
        (LineToolLabel, SketchToolKind.Line),
        (SelectToolLabel, SketchToolKind.Select),
        (CircleToolLabel, SketchToolKind.Circle),
        (ArcToolLabel, SketchToolKind.Arc),
        (FinishLabel, null),
    ];

    // The tool of the active sketch in this frame, or null with no active sketch.
    private SketchToolKind? _sketchTool;

    // ADR-0087 (the redesign, slice g, TASK-0276): the segment that opens the second ring of the constraints that fit the
    // selection of the sketch, and the segment that goes back to the tools.
    public const string ConstrainLabel = "Constrain";
    public const string BackLabel = "Back";

    // The panel of the sketch of this frame; true while the second ring is open, and the selection that it belongs to.
    private SketchPanel? _sketchPanel;
    private bool _constrainOpen;
    private string _constrainKey = string.Empty;
    private List<(string Label, Action Press)> _fitting = [];

    // V134 (TASK-0280): the window of the sketch of the last frame, which the ring of this frame must not be under, and true
    // when the middle of each segment of the ring of this frame is on the display and under no window and no anchor. The
    // window of the sketch drops the buttons of the ring only then (ADR-0088 item 1).
    private Vector4? _sketchWindow;
    private bool _ringReachable;

    // The ring of the selected body, or of the active sketch (ADR-0086), or of the part (ADR-0174), or none while a pad is open.
    private void Ring(Vector2 displaySize, IReadOnlyList<LiveBody> bodies, LiveBody? body, Vector2? centre, float size)
    {
        _ring = null;
        _ringLabels = [];
        _ringTargets = null;
        // Finding V214 of the codebase review of 2026-11-20 (TASK-0426): a frame with no ring leaves no boxes, so the rows of the
        // next frame do not keep away from a ring that is gone. Until TASK-0426 the boxes of the last ring stayed.
        _ringBoxes = [];
        _ringReachable = false;
        _ringInUse.Clear();
        RingAlphaOfFrame = ImGui.GetStyle().Alpha;
        // ADR-0174 item 1 (phase R31a, TASK-0419): with no selected body the ring holds the tools of the part, around the box of
        // the visible bodies on the screen that the host gives, else around the middle of the scene less the fixed controls.
        // Until TASK-0419 the ring showed only for a selected body or an active sketch.
        _partRing = PartRingShows(body);
        if (_partRing)
            centre ??= PartCentre(displaySize);
        if (centre is not { } at || _pad is not null || (body is null && !_sketchActive && !_partRing))
            return;

        var labels = new List<string>();
        var removes = false;
        if (_sketchActive)
        {
            // ADR-0086 items 1 and 2: while a sketch is active, the ring holds its tools in the place of the tools of a body.
            // ADR-0087 items 1 and 3: "Constrain" comes before Finish when a constraint fits the selection, and opens the
            // second ring of those constraints with "Back"; a change of the selection closes the second ring.
            _fitting = _sketchPanel?.Active is { } active ? FittingConstraints(active, _sketchPanel.Selection) : [];
            var key = string.Join(",", _sketchPanel?.Selection ?? []);
            if (key != _constrainKey)
                (_constrainOpen, _constrainKey) = (false, key);
            if (_constrainOpen && _fitting.Count > 0)
            {
                labels.AddRange(_fitting.Select(fit => fit.Label));
                labels.Add(BackLabel);
            }
            else
            {
                _constrainOpen = false;
                labels.AddRange(SketchRingTools.Where(tool => tool.Kind is not null).Select(tool => tool.Label));
                // ADR-0120 item 2 (phase R18f, TASK-0347): "Next point" while the tool Line is active, and "Extrude" before Finish.
                if (_sketchTool == SketchToolKind.Line)
                    labels.Add(NextPointLabel);
                if (_fitting.Count > 0)
                    labels.Add(ConstrainLabel);
                labels.Add(ExtrudeLabel);
                labels.Add(FinishLabel);
                labels.RemoveAll(label => Theme.Small(displaySize) && label != ConstrainLabel); // Row B2.7: the bar of a phone holds them.
            }
        }
        else if (_partRing)
        {
            labels.AddRange(SectionRingLabels());
        }
        // ADR-0212 item 5 (phase R36, TASK-0520): after the sixth tap of "Joint", the ring of the child shows the three kinds only.
        else if (body is not null && ChoosesJoint(body))
        {
            labels.AddRange(JointKinds.Select(kind => kind.Label));
        }
        else if (body is not null)
        {
            // ADR-0119 item 1 (phase R18e, TASK-0346): "Edit sketch" first, for a body that a sketch made, as the render.
            if (SketchStep is not null)
                labels.Add(EditSketchLabel);
            // Finding V130 of the codebase review of 2026-11-07 (b) (TASK-0271): a mesh body takes no move (ADR-0083 item 4).
            // ADR-0199 items 1 and 2 (phase R23, TASK-0497): a body that a joint holds takes no move, and the child of a pivot gets
            // "Turn" in its place.
            // ADR-0202 items 1 and 3 (phase R27, TASK-0503): a body that no joint holds gets "Turn" after "Move", and "Snap" when one of
            // its faces is selected.
            // ADR-0212 item 1 (phase R36, TASK-0520): a mesh body that no joint holds gets "Turn" with no "Move", "Snap" with no
            // selected face, and "Joint".
            if (Turns(body))
                labels.Add(TurnLabel);
            else if (Places(body) && Mesh(body))
                labels.Add(TurnLabel);
            else if (Places(body))
                labels.AddRange([MoveLabel, TurnLabel]);
            // ADR-0240 item 5 (phase R38b1, TASK-0553): "Status" on each body that a joint holds, after "Turn".
            if (Held(body))
                labels.Add(ConstraintCard.Label(_texts));
            if (Places(body) && (_face is not null || Mesh(body)))
                labels.Add(SnapLabel);
            // ADR-0228 item 4 (phase P11c1, TASK-0540): "Joint" on each body that no joint holds, native or mesh.
            if (Places(body))
                labels.Add(JointLabel);
            // ADR-0233 item 1 (phase R38c, TASK-0545): "Fix here" and "Face on face" after "Joint".
            if (Places(body))
                labels.AddRange([FixHereLabel, FaceOnFaceLabel]);
            if (body.Kind == "Extrude")
                labels.Add(SetDistanceLabel);
            // ADR-0245 item 7 (phase P12, TASK-0558): "Set size" when the selected face comes from a box or a cylinder, live or
            // consumed, so the collar of a knob is in reach after its Union.
            if (_face?.Primitive is not null)
                labels.Add(SetSizeLabel);
            labels.Add(body.Visible ? HideLabel : ShowLabel);
            // ADR-0246 item 8 (phase P25, TASK-0559): "Remove" comes after Hide when the ring is complete, below.
            removes = true;
            // ADR-0101 item 3 (phase R17b, TASK-0315): "Focus" after Hide.
            labels.Add(FocusLabel);
            // ADR-0122 item 1 (phase R20b, TASK-0348): "Dimensions" after Focus, so a person turns the dimensions on and off with
            // no visit to the panel. On a small ring it leaves after "Rename" and "Edit sketch" (ADR-0119 item 2).
            labels.AddRange(Mesh(body) ? [DimensionsLabel] : [DimensionsLabel, BendingTool.Label(_texts), FunctionTool.Label(_texts)]);
            // ADR-0119 item 1: "Rename" after them on a landscape display, where it opens the name field of the rows. ADR-0131
            // item 1 (phase R18k, TASK-0360): a portrait display has no "Rename" on the thumb ring; a tap on the first row of the
            // rows under the part opens the name field. Until TASK-0360 the panel kept the name field on a portrait display.
            if (!Portrait(displaySize))
                labels.Add(RenameLabel);
            if (_face is { CanSketch: true })
                labels.Add(SketchOnFaceButtonLabel);
        }

        // ADR-0261 item 1 (row R50, TASK-0577): each tool of the ring of the body, in its order, with "Remove" after Hide, before the
        // rules below take tools out of a small ring.
        List<string>? full = null; string[] first = _face is null ? [BendingTool.Label(_texts), FunctionTool.Label(_texts)] : [BendingTool.Label(_texts)]; // ADR-0306 item 8
        if (!_sketchActive && body is not null && !ChoosesJoint(body))
        {
            full = [.. labels];
            if (removes)
                full.Insert(full.FindIndex(label => label == HideLabel || label == ShowLabel) + 1, RemoveBodyLabel);
        }

        // ADR-0097 item 4 (the redesign, slice n, TASK-0308): on a landscape display the ring of a sketch is on the right of the
        // sketch, and right of the rows of the sketch of the last frame, which are at the left in the place of the panel.
        var sketchRing = _sketchActive && !Portrait(displaySize);

        // ADR-0119 item 2: on a landscape body ring that has no room for each tool in RingSpan, "Rename" and then "Edit sketch" leave
        // the ring; the first row of the rows renames the body, and the row "Made from" opens its sketch.
        // ADR-0122 item 1 (phase R20b, TASK-0348): then "Dimensions" leaves; the command line and the panel keep its toggle.
        // ADR-0202 item 1 (phase R27, TASK-0503): on each display, "Snap" and then the "Turn" of a body that no joint holds leave a
        // body ring that has no room for them, before each other tool: the ring with them must keep the inner radius of the ring
        // without them, and its segments must stay in RingSpan. So a small ring keeps the layout that it had before R27, and the
        // command line keeps the two tools.
        // ADR-0212 item 1 (phase R36, TASK-0520): "Joint" leaves first, before "Snap" and "Turn".
        // ADR-0233 item 1 (phase R38c, TASK-0545): "Face on face" and then "Fix here" leave before "Joint".
        if (!_sketchActive && body is not null && !ChoosesJoint(body))
        {
            string[] spares = Places(body) ? [.. first, FaceOnFaceLabel, FixHereLabel, JointLabel, SnapLabel, TurnLabel, FunctionTool.Label(_texts)] : [BendingTool.Label(_texts), FunctionTool.Label(_texts)];
            var without = Layout(displaySize, at, labels.Count(label => !spares.Contains(label)), size, _inset, _anchorsTop, TargetSize);
            foreach (var spare in spares)
            {
                var trial = Layout(displaySize, at, labels.Count, size, _inset, _anchorsTop, TargetSize);
                if (trial.Inner == without.Inner && (labels.Count * trial.Segment) + ((labels.Count - 1) * RingGap) <= RingSpan + 0.001f)
                    break;
                labels.Remove(spare);
            }
        }

        if (!_sketchActive && body is not null && !Portrait(displaySize))
        {
            foreach (var spare in (string[])[.. first, RenameLabel, EditSketchLabel, DimensionsLabel, FunctionTool.Label(_texts)])
            {
                var trial = Layout(displaySize, at, labels.Count, size, _inset, _anchorsTop, TargetSize);
                if ((labels.Count * trial.Segment) + ((labels.Count - 1) * RingGap) <= RingSpan + 0.001f)
                    break;
                labels.Remove(spare);
            }
        }

        // ADR-0246 item 8 (phase P25, TASK-0559, the answer of the owner of 2026-12-16): "Remove" goes after Hide on the ring that the
        // rules above made, when that ring with it keeps its inner radius and its segments stay in RingSpan. Else "Remove" takes the
        // place of "Dimensions", whose toggle the command line and the panel keep. With no "Dimensions" on the ring, the command
        // line keeps "Remove". So each ring keeps the count and the layout that it had before P25, or gets one segment more where
        // that segment has room. The roadmap row R50 makes a ring that turns, which gives room to each tool.
        if (removes && !_sketchActive)
        {
            var after = labels.FindIndex(label => label == HideLabel || label == ShowLabel) + 1;
            var now = Layout(displaySize, at, labels.Count, size, _inset, _anchorsTop, TargetSize);
            var trial = Layout(displaySize, at, labels.Count + 1, size, _inset, _anchorsTop, TargetSize);
            if (trial.Inner == now.Inner && ((labels.Count + 1) * trial.Segment) + (labels.Count * RingGap) <= RingSpan + 0.001f)
                labels.Insert(after, RemoveBodyLabel);
            else if (labels.Remove(BendingTool.Label(_texts)) || (_face is null && labels.Remove(FunctionTool.Label(_texts))) || labels.Remove(DimensionsLabel))
                labels.Insert(after, RemoveBodyLabel);
        }

        // ADR-0261 items 1 and 2: a ring that the rules above made smaller than the list of its tools turns. Its cycle is the tools
        // that the rules keep, in their order, then the tools that they take out, in their order, so with no turn the ring is the
        // ring of before R50. It keeps its count of segments, and shows the tools of the cycle from the turn on, around the end of
        // the cycle. A new cycle starts at no turn.
        _ringTurnable = full is not null && full.Except(labels).Any(label => Phone || !first.Contains(label)); // ADR-0803 item 10, ADR-0306 item 8
        if (full is not null)
        {
            full = [.. labels, .. full.Where(label => !labels.Contains(label))];
            var key = string.Join("|", full);
            if (key != _ringTurnKey)
                (_ringTurn, _ringTurnKey) = (0, key);
            if (_ringTurnable)
            {
                var count = labels.Count;
                labels = [.. Enumerable.Range(0, count).Select(i => full[(_ringTurn + i) % full.Count])];
            }
            else
            {
                _ringTurn = 0;
            }
        }

        _ringFull = _ringTurnable ? full! : [];
        var ring = sketchRing
            ? SketchLayout(displaySize - new Vector2(_inset.Z, _inset.W), at, labels.Count, size, _sketchWindow?.Z ?? 0f, Portrait(displaySize) ? 0f : 16f + _inset.Y + LeastControlHeight + 8f, TargetSize)
            : Layout(displaySize, at, labels.Count, size, _inset, _anchorsTop, TargetSize);
        // ADR-0113 item 5 (phase R32b, TASK-0469): the landscape ring of the part moves away from the windows of the top left.
        if (!_sketchActive && _partRing && !Portrait(displaySize))
            ring = AwayFromWindows(ring, labels, displaySize);
        // TASK-0510 (phase P0.207, register entry R-0079): a landscape ring of a body keeps its centre at the body, and its span
        // turns down from its start in steps of 0.01 radians until no target of a tool meets a window and each target is in the
        // display; its labels keep their size. With no such step it keeps the place of Layout. Until TASK-0510, at 640 by 360
        // with a selected face, the target of Move met the path line by 2 pixels and the command line by 11.
        else if (!_sketchActive && body is not null && !Portrait(displaySize))
            ring = TurnedFromWindows(ring, labels, displaySize);
        _ring = ring;
        _ringLabels = labels;
        // ADR-0116 item 1 (phase R20a, TASK-0341): the face of each segment, and on a body ring the target of its tap. A ring of a
        // sketch keeps its whole band as the target (ADR-0086).
        var faces = ring.Segments(labels).Select(segment => (Segment: segment, Face: SegmentFace(ring, segment, displaySize, sketchRing, labels))).ToList();
        _ringTargets = _sketchActive ? null : faces.ToDictionary(entry => entry.Segment.Label, entry => TargetOfFace(ring, entry.Segment, entry.Face, displaySize, labels));
        // Finding V186 of the codebase review of 2026-11-14 (d) (TASK-0373): while a proposal waits, a tool whose target lies on an
        // end of the arc of the last frame, or on its word, does not show and takes no tap; it shows again after the accept or
        // the reject. The arc takes the tap there first (finding V160), so the tool took no tap before either, and its picture
        // said that it did.
        // ADR-0172 item 1 (TASK-0418): the targets before the tools under a proposal leave, which the rows of the next frame read.
        _ringBoxes = _ringTargets is { } all ? [.. all.Values] : [];
        _hiddenTools = [];
        if (_ringTargets is { } reachable && _proposals.Count > 0)
        {
            // ADR-0152 item 3 (phase P0.157, TASK-0388): each rectangle of the proposal of the last frame, its ends, their
            // words, its caption and the plate of its lines, hides the tools under it. Until TASK-0388 the ends and their words
            // only, so the lines lay on a tool at 800 by 600 (R-0066).
            var ends = _lastProposalTargets.SelectMany(end => new[] { new Vector4(end.Centre.X - (ProposalButton / 2f), end.Centre.Y - (ProposalButton / 2f), end.Centre.X + (ProposalButton / 2f), end.Centre.Y + (ProposalButton / 2f)), end.Word })
                .Concat(_lastProposalCovers).ToList();
            foreach (var (label, target) in reachable.ToList())
            {
                if (ends.Any(end => Meets(end, target)))
                {
                    _hiddenTools.Add(label);
                    reachable.Remove(label);
                }
            }
        }

        // The review of Codex of v0.265 (TASK-0284): the windows of the last frame too, because the Images window and the
        // message come after the ring in the frame; until TASK-0284 a segment under the Images window counted as reachable.
        var covers = _panels.Concat(_lastPanels).Concat(_fixed).Concat(_sketchActive && _sketchWindow is { } window ? [window] : []).ToList();
        _ringReachable = ring.Segments(labels).Select(ring.Middle).All(middle =>
            middle.X >= 0f && middle.Y >= 0f && middle.X < displaySize.X && middle.Y < displaySize.Y
            && !covers.Any(cover => middle.X >= cover.X && middle.X < cover.Z && middle.Y >= cover.Y && middle.Y < cover.W));

        // The press and the release on one segment, with no window of the panels under the mouse, give its tool.
        // Finding V120 of the codebase review of 2026-11-07 (TASK-0264): a chip is drawn over the ring, so a release on a
        // chip is the tap of the chip only; the chips of the last frame are the chips that the person sees. Until
        // TASK-0264 one tap gave both tools.
        // Finding V160 of the codebase review of 2026-11-09 (b) (TASK-0331): Reject and Accept of a proposal take the tap before
        // the ring, at the press and at the release. Until TASK-0331 one tap on Accept also gave the tool of the ring under it.
        // ADR-0116 item 1: the press and the release are on the target of the segment.
        // Finding V169 of the codebase review of 2026-11-12 (TASK-0350): a release on any row of the rows (the first row, "Made
        // from", a value, the cut and the lines) is the tap of the rows only. Until TASK-0350 the ring skipped a value row only, so
        // one tap on "Made from" over a segment gave the tool of the ring, or two actions.
        var io = ImGui.GetIO();
        // ADR-0174 item 4 (TASK-0419): a release that closed the open file menu is the tap of the menu only.
        if (ImGui.IsMouseReleased(ImGuiMouseButton.Left) && !OverWindowAtRelease() && ChipAt(io.MousePos) is null && !OverRows(io.MousePos.X, io.MousePos.Y)
            && !OverLastProposal(io.MousePos) && !OverLastProposal(io.MouseClickedPos[0])
            && RingTapAt(io.MousePos) is { } released && RingTapAt(io.MouseClickedPos[0]) == released)
        {
            if (_sketchActive)
                UseSketchTool(released);
            else if (_partRing)
                UseSection(released);
            else if (body is not null)
                Use(released, body);
        }

        // ADR-0261 item 2: a press on a tool and a release on the band of the ring at least half a segment along it turn the ring by
        // the count of segments between them, the nearest whole number. The tools follow the pointer. A turn gives no tool.
        if (_ringTurnable && ImGui.IsMouseReleased(ImGuiMouseButton.Left) && !OverWindowAtRelease() && RingTapAt(io.MouseClickedPos[0]) is not null
            && TurnSteps(ring, io.MouseClickedPos[0], io.MousePos) is var turned and not 0)
        {
            var n = _ringFull.Count;
            _ringTurn = (((_ringTurn - (turned * (int)ring.Direction)) % n) + n) % n;
            RingTurns++;
        }

        var list = ImGui.GetBackgroundDrawList();
        var colours = ImGui.GetStyle().Colors;
        // ADR-0261 item 3: a ring that turns shows three dots 8 pixels inside its inner radius, at the end of its last segment, in the
        // ink of the labels. Past the end they would leave the display on the corner ring of a phone.
        _items.Remove(RingMoreItem);
        if (_ringTurnable && ring.Segments(labels) is { Count: > 0 } shownSegments)
        {
            var end = ring.Direction > 0 ? shownSegments.Max(segment => segment.To) : shownSegments.Min(segment => segment.From);
            var radius = ring.Inner - 8f;
            var dots = Enumerable.Range(1, 3).Select(i => ring.Centre + (new Vector2(MathF.Cos(end - (ring.Direction * i * 0.05f)), MathF.Sin(end - (ring.Direction * i * 0.05f))) * radius)).ToList();
            foreach (var dot in dots)
                list.AddCircleFilled(dot, 2.5f, ImGui.GetColorU32(colours[(int)ImGuiCol.Text]));
            _items[RingMoreItem] = new Vector4(dots.Min(dot => dot.X) - 3f, dots.Min(dot => dot.Y) - 3f, dots.Max(dot => dot.X) + 3f, dots.Max(dot => dot.Y) + 3f);
        }

        // ADR-0095 item 1 (TASK-0306): the guide of a landscape ring, under its segments.
        var landscape = !Portrait(displaySize);
        if (landscape)
            RingGuide(list, ring);
        foreach (var (segment, face) in faces)
        {
            if (_hiddenTools.Contains(segment.Label))
                continue;
            // ADR-0116 item 1: a segment shows the hover only where it takes a tap.
            var hovered = RingTapAt(io.MousePos) == segment.Label && !ImGui.IsWindowHovered(ImGuiHoveredFlags.AnyWindow);
            // ADR-0086 item 2: the tool in use has the colour of an active control.
            // ADR-0101 item 3 (phase R17b, TASK-0315): while a focus lasts, "Focus" has the colour of an active control too.
            var inUse = (_sketchActive && SketchRingTools.FirstOrDefault(tool => tool.Label == segment.Label).Kind is { } kind && kind == _sketchTool)
                || (!_sketchActive && segment.Label == FocusLabel && Focus is not null)
                // ADR-0122 item 2: while the dimensions are on, "Dimensions" has the colour of an active control too.
                || (!_sketchActive && segment.Label == DimensionsLabel && _dimensions)
                // ADR-0184 item 1 (phase R26, TASK-0447): "Section" while a section lasts, and "Flip" while its side is flipped.
                || SectionInUse(segment.Label);
            if (inUse)
                _ringInUse.Add(segment.Label);
            // ADR-0108 item 2 (phase R18a, TASK-0332): no fill at rest, and the light fill of the theme under the pointer and
            // for the tool in use. Until TASK-0332 each segment had a blue ground at alpha 0.35 (ADR-0095 item 2).
            var ground = ImGui.GetColorU32(colours[(int)(inUse ? ImGuiCol.ButtonActive : hovered ? ImGuiCol.ButtonHovered : ImGuiCol.Button)]);
            // A segment is not convex, so it is filled as a row of small quads.
            const int steps = 12;
            for (var i = 0; i < steps; i++)
            {
                var (a, b) = (segment.From + ((segment.To - segment.From) * i / steps), segment.From + ((segment.To - segment.From) * (i + 1) / steps));
                Vector2 Point(float angle, float radius) => ring.Centre + (new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius);
                list.AddQuadFilled(Point(a, ring.Inner), Point(a, ring.Outer), Point(b, ring.Outer), Point(b, ring.Inner), ground);
            }

            list.PathArcTo(ring.Centre, ring.Outer, segment.From, segment.To);
            list.PathArcTo(ring.Centre, ring.Inner, segment.To, segment.From);
            // ADR-0108 item 2: a thin outline; the tool in use has a wider outline in the accent, its clear mark with no fill.
            list.PathStroke(inUse ? ImGui.GetColorU32(Theme.Accent) : ImGui.GetColorU32(colours[(int)ImGuiCol.Border]), ImDrawFlags.Closed, inUse ? Theme.InUseWidth : 1.5f);

            var middle = ring.Middle(segment);
            // ADR-0095 item 3: the short label of the render, and a drawn icon above it. SegmentFace gives their places.
            // ADR-0184 items 2 and 3: "Plane" and "Offset" of a section show the plane and the offset.
            // ADR-0199 item 2 (phase R23, TASK-0497): "Turn" shows the angle of the pivot.
            var caption = JointText(segment.Label) ?? SegmentText(segment.Label);
            var (text, captionSize) = RingTextSize(ring, segment, displaySize, _ringLabels);
            var place = face.Place;
            var ink = ImGui.GetColorU32(colours[(int)ImGuiCol.Text]);
            // ADR-0108 item 2: the plate has the ground of the scene, because a segment has no fill at rest.
            // Finding V170 of the codebase review of 2026-11-12 (TASK-0350): the plate goes through GetColorU32, so it fades with
            // the ring (ADR-0116 item 2); until TASK-0350 it kept its alpha during a gesture.
            if (face.Plate)
                list.AddRectFilled(place - new Vector2(4f, 2f), place + text + new Vector2(4f, 2f), ImGui.GetColorU32(Theme.Plate(0.85f)), 4f);
            // ADR-0108 item 2: the icon is in the accent, as the render, with the alpha of the style, so it dims with the ring.
            else if (face.Icon is { } icon && RingIcon(list, segment.Label, icon, ImGui.GetColorU32(Theme.Accent)))
                _items[RingIconItem(segment.Label)] = new Vector4(icon.X - IconHalf, icon.Y - IconHalf, icon.X + IconHalf, icon.Y + IconHalf);

            list.AddText(ImGui.GetFont(), captionSize, place, ink, caption);
            _items[RingTextItem(segment.Label)] = new Vector4(place.X, place.Y, place.X + text.X, place.Y + text.Y);
            _items[RingItem(segment.Label)] = new Vector4(middle.X - 4f, middle.Y - 4f, middle.X + 4f, middle.Y + 4f);
        }

        // ADR-0095 item 4: the caption of a landscape body ring. ADR-0097 item 4 (TASK-0308): a sketch ring on the right has it
        // too, with the name of the sketch, as the render ("TOOLS FOR PLATE ON XY").
        if (landscape && !_sketchActive && body is not null)
            RingCaption(list, ring, body.Name ?? body.Kind, displaySize);
        // ADR-0174 item 1: "TOOLS FOR THE PART".
        else if (landscape && _partRing)
            RingCaption(list, ring, PartCaption, displaySize);
        else if (sketchRing && _sketchPanel?.Active is { } shown)
            RingCaption(list, ring, SketchTitle(shown), displaySize);
    }

    // ADR-0086 item 2: the tool of a segment of the ring of a sketch, as its button of the window of the sketch does.
    private void UseSketchTool(string label)
    {
        // ADR-0087 item 3: the second ring opens and closes, and a constraint does what its button of the window does.
        if (_constrainOpen)
        {
            if (label != BackLabel && _fitting.FirstOrDefault(fit => fit.Label == label).Press is { } press)
                press();
            _constrainOpen = false;
            return;
        }

        if (label == ConstrainLabel)
        {
            _constrainOpen = true;
            return;
        }

        // ADR-0120 item 2: the pad of the next point, and the pad of an extrude, as their buttons of the window did.
        if (label == NextPointLabel)
        {
            OpenNextPointPad(_sketchPanel?.ChainOpen ?? false);
            return;
        }

        if (label == ExtrudeLabel)
        {
            OpenExtrudePad();
            return;
        }

        if (SketchRingTools.FirstOrDefault(tool => tool.Label == label) is not ({ } _, var kind))
            return;
        _actions.Add(kind is { } tool ? new SketchToolAction(tool) : new FinishSketchAction());
    }

    // The tool of a segment, as its button of the panel does.
    private void Use(string label, LiveBody body)
    {
        // ADR-0199 item 2 (phase R23, TASK-0497): "Turn" opens the pad of the angle of the pivot.
        if (label == TurnLabel && Turns(body) && _joint is { } joint)
            OpenTurnPad(joint);
        // ADR-0202 items 2 and 3 (phase R27, TASK-0503): "Turn" of a body that no joint holds opens the pad of a turn about the axis
        // of the view, and "Snap" arms the next tap.
        else if (label == TurnLabel && Places(body))
            OpenBodyTurnPad(body);
        // ADR-0240 item 5 (phase R38b1, TASK-0553): "Status" opens the card of the body, and closes it.
        else if (label == ConstraintCard.Label(_texts) && Held(body)) Pieces.AnswerCard.Toggle(body.Id); else if (label == FunctionTool.Label(_texts)) _actions.Add(new StartFunctionAction(body.Id));
        else if (label == BendingTool.Label(_texts)) OpenPad(new NumericPad(label, _texts.Get("strength.newton"), new PadField(_texts.Get("strength.force"), SketchText.Number(Pieces.BendingTool.ForceN))), values => new AskBendingAction(body.Id, values[0]), scope: PadScope.Body);
        else if (label == SnapLabel && Places(body))
            _actions.Add(new SnapBodyAction(body.Id));
        // ADR-0212 item 5 (phase R36, TASK-0520): "Joint" arms the six taps, and a kind after them sends the joint.
        else if (label == JointLabel && Places(body))
            _actions.Add(new JointArmAction(body.Id));
        // ADR-0233 items 2 and 3 (phase R38c, TASK-0545): "Fix here" and "Face on face" arm their taps.
        else if (label == FixHereLabel && Places(body))
            _actions.Add(new FixHereAction(body.Id));
        else if (label == FaceOnFaceLabel && Places(body))
            _actions.Add(new FaceOnFaceAction(body.Id));
        else if (ChoosesJoint(body) && JointKinds.FirstOrDefault(kind => kind.Label == label) is { Kind: { } jointKind })
            _actions.Add(new JointKindAction(jointKind));
        else if (label == MoveLabel)
            OpenPad(new NumericPad(MoveLabel, _unit, new("dx", "0"), new("dy", "0"), new("dz", "0")), values => new MoveBodyAction(body.Id, values[0], values[1], values[2]), scope: PadScope.Body);
        else if (label == SetDistanceLabel)
            _actions.Add(new EditDistanceAction(body.Id));
        else if (label == SetSizeLabel && _face?.Primitive is { } primitive)
            _actions.Add(new EditSizeAction(primitive.Feature));
        else if (label == HideLabel || label == ShowLabel)
            _actions.Add(new SetVisibleAction(body.Id, !body.Visible));
        // ADR-0246 item 8: the host reads the dependants, and removes the body or opens the card.
        else if (label == RemoveBodyLabel)
            _actions.Add(new RemoveBodyAction(body.Id));
        else if (label == SketchOnFaceButtonLabel)
            _actions.Add(new SketchOnSelectedFaceAction());
        // ADR-0101 items 3 and 5: "Focus" starts a focus on the body, or ends it.
        else if (label == FocusLabel)
            _actions.Add(new FocusAction());
        // ADR-0119 item 1: "Edit sketch" opens the sketch that made the body, as the row "Made from" does; "Rename" opens the
        // name field of the rows, as a tap on the first row does.
        else if (label == EditSketchLabel && SketchStep is { } sketch)
            _actions.Add(new EditSketchAction(sketch.Id));
        else if (label == RenameLabel)
            StartRename(body);
        // ADR-0122 item 1: "Dimensions" turns the dimensions on or off, as the toggle of the panel does.
        else if (label == DimensionsLabel)
            _dimensions = !_dimensions;
    }
}
