using System.Numerics;
using Design.Core.Commands;
using ImGuiNET;

namespace Client.App.Ui;

// ADR-0199 (phase R23, TASK-0497), a piece of the window since row B2.8 (TASK-0673): the joint of the selected body on the scene. The host
// gives the joint that holds the selected body, the picture of the turn handle and the note of the travel before each frame. A body that a
// joint holds has no free move, because a Translate consumes the body and leaves the joint (R-0083); the child of a pivot turns.
internal sealed class JointControls
{
    // The name of the command that turns the selected body, and the unit of its pad.
    public const string TurnLabel = "tool.turn";
    public const string SlideLabel = "tool.slide", LimitsLabel = "tool.joint-limits", SlideLimitsLabel = "tool.slide-limits";
    public const string DegreeUnit = "°";

    // Item 3: the items of the handle on the screen, for a test. ADR-0240 item 4: the value of a move by hand.
    public const string TurnKnobItem = "Turn:knob", TurnContactItem = "Turn:contact", TurnNoteItem = "Turn:note", MoveValueItem = "Move:value";

    // Item 6: the colour of the part of the travel after the first contact, and of the knob after it (#ff6b6b), as ImGui packs a
    // colour. The free part has the colour of the state "correct" (Theme.Correct).
    private const uint ContactColour = 0xFF6B6BFF;

    // The joint of the selected body for this frame, or null for a body that no joint holds.
    public JointShown? Joint { get; private set; }

    public void Show(JointShown? joint) => Joint = joint;

    // Item 1: true when a joint holds the body.
    public bool Held(Guid body) => Joint?.Body == body;

    // Item 2: true when the body is the child of a pivot that holds it. Row S11.3: a turning slide and a ball turn too.
    public bool Turns(Guid body) => Held(body) && JointKinds.Of(Joint!.Kind, @fixed: false, pivot: true, slider: false, planar: false, ball: true, turningSlide: true);

    // The handle and the value of a move, on the background list: over the scene and under each window.
    // Row B2.12: a text of the joint goes above or below the labels of the sizes, never over them (screens.md 2.2, rule 3).
    public void Draw(IDictionary<string, Vector4> items, IReadOnlyList<Vector4> labels)
    {
        TurnPicture(items, labels);
        MovePicture(items, labels);
    }

    // The place of a text: its own place, or the nearest place above or below that is off each label.
    private static Vector2 Off(Vector2 at, Vector2 size, IReadOnlyList<Vector4> labels)
    {
        bool On(float y) => labels.Any(label => at.X - 4f < label.Z && at.X + size.X + 4f > label.X && y - 2f < label.W && y + size.Y + 2f > label.Y);
        var places = labels.SelectMany(label => new[] { label.Y - size.Y - 4f, label.W + 4f }).Where(y => !On(y)).OrderBy(y => Math.Abs(y - at.Y)).ToList();
        return On(at.Y) && places.Count > 0 ? at with { Y = places[0] } : at;
    }

    // Items 3 and 6: the circle of the whole turn, the arc of the limits, its free part and its part after the first contact, the knob at
    // the value, the mark of the contact, and the note of the travel under the circle.
    private void TurnPicture(IDictionary<string, Vector4> items, IReadOnlyList<Vector4> labels)
    {
        if (Joint is not { Picture: { } picture } joint)
            return;
        var list = ImGui.GetBackgroundDrawList();
        var quiet = ImGui.GetColorU32(ImGui.GetStyle().Colors[(int)ImGuiCol.Border]);
        Stroke(list, picture.Circle, quiet, 1.5f);
        Stroke(list, picture.Range, ImGui.GetColorU32(ImGui.GetStyle().Colors[(int)ImGuiCol.Text]), 3f);
        Stroke(list, picture.Free, Theme.Correct, 4f);
        Stroke(list, picture.Blocked, ContactColour, 4f);
        // Row S11.3: the axis of a ball and the circle of its largest lean, which is white when the part touches it.
        Stroke(list, picture.Cone, picture.AtLimit ? 0xFFFFFFFF : quiet, picture.AtLimit ? 4f : 2f);
        if (picture.Centre is { } centre)
            list.AddLine(centre, picture.Pivot, Theme.Accent, 2f);
        list.AddLine(picture.Pivot, picture.Knob, Theme.Accent, 1.5f);
        list.AddCircleFilled(picture.Pivot, 3f, Theme.Accent);

        if (picture.Contact is { } contact)
        {
            list.AddCircleFilled(contact, 6f, Theme.Casing);
            list.AddCircle(contact, 6f, ContactColour, 0, 2.5f);
            items[TurnContactItem] = new Vector4(contact.X - 6f, contact.Y - 6f, contact.X + 6f, contact.Y + 6f);
        }

        var knob = picture.KnobBlocked ? ContactColour : Theme.Accent;
        list.AddCircleFilled(picture.Knob, TurnHandle.KnobPoints + Theme.CasingWidth, Theme.Casing);
        list.AddCircleFilled(picture.Knob, TurnHandle.KnobPoints, knob);
        items[TurnKnobItem] = new Vector4(picture.Knob.X - TurnHandle.KnobPoints, picture.Knob.Y - TurnHandle.KnobPoints, picture.Knob.X + TurnHandle.KnobPoints, picture.Knob.Y + TurnHandle.KnobPoints);

        // Item 4: during a drag the angle shows beside the knob.
        if (joint is { Dragging: true, Picture.Centre: null })
        {
            var text = TurnHandle.Text(joint.Value);
            var at = picture.Knob + new Vector2(TurnHandle.KnobPoints + 6f, -ImGui.GetTextLineHeight() / 2f);
            var size = ImGui.CalcTextSize(text);
            at = Off(at, size, labels);
            list.AddRectFilled(at - new Vector2(4f, 2f), at + size + new Vector2(4f, 2f), ImGui.GetColorU32(Theme.Plate(0.85f)), 4f);
            list.AddText(at, ImGui.GetColorU32(ImGui.GetStyle().Colors[(int)ImGuiCol.Text]), text);
        }

        if (joint.Note is { } note)
        {
            var size = ImGui.CalcTextSize(note);
            var bottom = picture.Circle.Count > 0 ? picture.Circle.Max(point => point.Y) : picture.Pivot.Y;
            var at = new Vector2(picture.Pivot.X - (size.X / 2f), bottom + 10f);

            // Row S11.3: a screen that is too narrow for the line shows one value on each line. The text of a ball
            // stands above its circles and not on its part.
            var screen = ImGui.GetIO().DisplaySize.X;
            if (size.X + 16f > screen)
            {
                note = note.Replace(TurnHandle.NoteBreak, "\n", StringComparison.Ordinal);
                size = ImGui.CalcTextSize(note);
            }

            if (picture.Centre is not null)
                at = new Vector2(picture.Pivot.X - (size.X / 2f), picture.Circle.Concat(picture.Cone).Append(picture.Pivot).Min(point => point.Y) - size.Y - 14f);
            at = Off(at, size, labels);
            at.X = Math.Clamp(at.X, 8f, Math.Max(8f, screen - size.X - 8f));
            list.AddRectFilled(at - new Vector2(4f, 2f), at + size + new Vector2(4f, 2f), ImGui.GetColorU32(Theme.Plate(0.85f)), 4f);
            list.AddText(at, joint.Travel == TurnHandle.Travel.Contact ? ContactColour : ImGui.GetColorU32(ImGui.GetStyle().Colors[(int)ImGuiCol.Text]), note);
            items[TurnNoteItem] = new Vector4(at.X, at.Y, at.X + size.X, at.Y + size.Y);
        }
    }

    // ADR-0240 item 4 (phase R38b1, TASK-0553): during a move drag of the joint gizmo, the value of the joint in the unit of the
    // Document shows beside the origin of the gizmo, as the angle shows beside the knob.
    private void MovePicture(IDictionary<string, Vector4> items, IReadOnlyList<Vector4> labels)
    {
        if (Joint is not { MoveText: { } text, MoveAt: { } origin })
            return;
        var list = ImGui.GetBackgroundDrawList();
        var at = origin + new Vector2(12f, 12f);
        var size = ImGui.CalcTextSize(text);
        at = Off(at, size, labels);
        list.AddRectFilled(at - new Vector2(4f, 2f), at + size + new Vector2(4f, 2f), ImGui.GetColorU32(Theme.Plate(0.85f)), 4f);
        list.AddText(at, ImGui.GetColorU32(ImGui.GetStyle().Colors[(int)ImGuiCol.Text]), text);
        items[MoveValueItem] = new Vector4(at.X, at.Y, at.X + size.X, at.Y + size.Y);
    }

    private static void Stroke(ImDrawListPtr list, IReadOnlyList<Vector2> points, uint colour, float width)
    {
        for (var i = 0; i + 1 < points.Count; i++)
            list.AddLine(points[i], points[i + 1], colour, width);
    }
}
