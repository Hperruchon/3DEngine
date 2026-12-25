using System.Numerics;
using Design.Contracts.Joints;
using ImGuiNET;

namespace Client.App.Ui;

// ADR-0199 (phase R23, TASK-0497), a piece of the window since row B2.8 (TASK-0673): the joint of the selected body on the scene. The host
// gives the joint that holds the selected body, the picture of the turn handle and the note of the travel before each frame. A body that a
// joint holds has no free move, because a Translate consumes the body and leaves the joint (R-0083); the child of a pivot turns.
internal sealed class JointControls
{
    // The name of the command that turns the selected body, and the unit of its pad.
    public const string TurnLabel = "tool.turn";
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

    // Item 2: true when the body is the child of a pivot that holds it.
    public bool Turns(Guid body) => Held(body) && Joint!.Kind == JointRecord.Pivot;

    // The handle and the value of a move, on the background list: over the scene and under each window.
    public void Draw(IDictionary<string, Vector4> items)
    {
        TurnPicture(items);
        MovePicture(items);
    }

    // Items 3 and 6: the circle of the whole turn, the arc of the limits, its free part and its part after the first contact, the knob at
    // the value, the mark of the contact, and the note of the travel under the circle.
    private void TurnPicture(IDictionary<string, Vector4> items)
    {
        if (Joint is not { Picture: { } picture } joint)
            return;
        var list = ImGui.GetBackgroundDrawList();
        var quiet = ImGui.GetColorU32(ImGui.GetStyle().Colors[(int)ImGuiCol.Border]);
        Stroke(list, picture.Circle, quiet, 1.5f);
        Stroke(list, picture.Range, ImGui.GetColorU32(ImGui.GetStyle().Colors[(int)ImGuiCol.Text]), 3f);
        Stroke(list, picture.Free, Theme.Correct, 4f);
        Stroke(list, picture.Blocked, ContactColour, 4f);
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
        if (joint.Dragging)
        {
            var text = TurnHandle.Text(joint.Value);
            var at = picture.Knob + new Vector2(TurnHandle.KnobPoints + 6f, -ImGui.GetTextLineHeight() / 2f);
            var size = ImGui.CalcTextSize(text);
            list.AddRectFilled(at - new Vector2(4f, 2f), at + size + new Vector2(4f, 2f), ImGui.GetColorU32(Theme.Plate(0.85f)), 4f);
            list.AddText(at, ImGui.GetColorU32(ImGui.GetStyle().Colors[(int)ImGuiCol.Text]), text);
        }

        if (joint.Note is { } note)
        {
            var size = ImGui.CalcTextSize(note);
            var bottom = picture.Circle.Count > 0 ? picture.Circle.Max(point => point.Y) : picture.Pivot.Y;
            var at = new Vector2(picture.Pivot.X - (size.X / 2f), bottom + 10f);
            list.AddRectFilled(at - new Vector2(4f, 2f), at + size + new Vector2(4f, 2f), ImGui.GetColorU32(Theme.Plate(0.85f)), 4f);
            list.AddText(at, joint.Travel == TurnHandle.Travel.Contact ? ContactColour : ImGui.GetColorU32(ImGui.GetStyle().Colors[(int)ImGuiCol.Text]), note);
            items[TurnNoteItem] = new Vector4(at.X, at.Y, at.X + size.X, at.Y + size.Y);
        }
    }

    // ADR-0240 item 4 (phase R38b1, TASK-0553): during a move drag of the joint gizmo, the value of the joint in the unit of the
    // Document shows beside the origin of the gizmo, as the angle shows beside the knob.
    private void MovePicture(IDictionary<string, Vector4> items)
    {
        if (Joint is not { MoveText: { } text, MoveAt: { } origin })
            return;
        var list = ImGui.GetBackgroundDrawList();
        var at = origin + new Vector2(12f, 12f);
        var size = ImGui.CalcTextSize(text);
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
