using System.Numerics;
using Design.Contracts.Joints;
using ImGuiNET;
using Client.Core.Numeric;

namespace Client.App.Ui;

// ADR-0199 (phase R23, TASK-0497): the joint of the selected body in the window. The host gives the joint that holds the selected
// body, the picture of the turn handle and the note of the travel before each frame (ShowJoint). On the ring of a body that a joint
// holds, "Move" does not show, because a Translate consumes the body and leaves the joint (R-0083); the child of a pivot
// gets "Turn", which shows the angle and opens the pad of the angle in degrees.
internal sealed unsafe partial class WindowUi
{
    // Item 2: the tool of the ring of the child of a pivot, and the unit of its pad.
    public const string TurnLabel = "Turn";
    public const string DegreeUnit = "°";

    // Item 3: the items of the handle on the screen, for a test.
    public const string TurnKnobItem = "Turn:knob";
    public const string TurnContactItem = "Turn:contact";
    public const string TurnNoteItem = "Turn:note";

    // ADR-0240 item 4 (phase R38b1, TASK-0553): the label of the value of a move drag of the joint gizmo, for a test.
    public const string MoveValueItem = "Move:value";

    // Item 6: the colour of the part of the travel after the first contact, and of the knob after it (#ff6b6b), as ImGui packs a
    // colour. The free part has the colour of the state "correct" (Theme.Correct).
    internal const uint ContactColour = 0xFF6B6BFF;

    private JointShown? _joint;

    // Items 1 to 6: the joint of the selected body that the host gave for this frame, or null.
    internal JointShown? Joint => _joint;

    // Items 1 to 6: the host gives the joint that holds the selected body, with the picture of the handle and the note, before each
    // frame; null for a body that no joint holds.
    internal void ShowJoint(JointShown? joint) => _joint = joint;

    // Item 1: true when a joint holds the body, so the ring and the command line give it no move.
    private bool Held(LiveBody body) => _joint is { } joint && joint.Body == body.Id;

    // Item 2: true when the body is the child of a pivot that holds it.
    private bool Turns(LiveBody body) => _joint is { Kind: JointRecord.Pivot } joint && joint.Body == body.Id;

    // Item 2: the pad of the angle, which starts with the angle now. Its apply gives the cosine and the sine of the angle, exact
    // for a whole number of quarter turns (TurnHandle.FromDegrees); the engine refuses a value outside the limits with E-JOINT-LIMIT,
    // and the pad keeps the text with the reason.
    internal void OpenTurnPad(JointShown joint)
    {
        var degrees = Math.Round(TurnHandle.Degrees(joint.Value), 2, MidpointRounding.AwayFromZero);
        OpenPad(new NumericPad(TurnLabel, DegreeUnit, new PadField("angle", SketchText.Number(degrees + 0.0))), values =>
        {
            var value = TurnHandle.FromDegrees(values[0])!;
            return new SetJointValueAction(joint.JointId, value.Cos, value.Sin);
        }, scope: PadScope.Body);
    }

    // Item 2: the text of the segment "Turn": the angle now, or the angle of the drag.
    private string? JointText(string label) => label == TurnLabel && _joint is { } joint ? TurnHandle.Text(joint.Value) : null;

    // Items 3 and 6: the handle on the background list, over the scene and under each window: the circle of the whole turn, the arc
    // of the limits, its free part and its part after the first contact, the knob at the value, the mark of the contact, and the
    // note of the travel under the circle.
    private void TurnPicture()
    {
        if (_joint is not { Picture: { } picture } joint)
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
            _items[TurnContactItem] = new Vector4(contact.X - 6f, contact.Y - 6f, contact.X + 6f, contact.Y + 6f);
        }

        var knob = picture.KnobBlocked ? ContactColour : Theme.Accent;
        list.AddCircleFilled(picture.Knob, TurnHandle.KnobPoints + Theme.CasingWidth, Theme.Casing);
        list.AddCircleFilled(picture.Knob, TurnHandle.KnobPoints, knob);
        _items[TurnKnobItem] = new Vector4(picture.Knob.X - TurnHandle.KnobPoints, picture.Knob.Y - TurnHandle.KnobPoints, picture.Knob.X + TurnHandle.KnobPoints, picture.Knob.Y + TurnHandle.KnobPoints);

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
            _items[TurnNoteItem] = new Vector4(at.X, at.Y, at.X + size.X, at.Y + size.Y);
        }
    }

    // ADR-0240 item 4 (phase R38b1, TASK-0553): during a move drag of the joint gizmo, the value of the joint in the unit of the
    // Document shows beside the origin of the gizmo, as the angle shows beside the knob.
    private void MovePicture()
    {
        if (_joint is not { MoveText: { } text, MoveAt: { } origin })
            return;
        var list = ImGui.GetBackgroundDrawList();
        var at = origin + new Vector2(12f, 12f);
        var size = ImGui.CalcTextSize(text);
        list.AddRectFilled(at - new Vector2(4f, 2f), at + size + new Vector2(4f, 2f), ImGui.GetColorU32(Theme.Plate(0.85f)), 4f);
        list.AddText(at, ImGui.GetColorU32(ImGui.GetStyle().Colors[(int)ImGuiCol.Text]), text);
        _items[MoveValueItem] = new Vector4(at.X, at.Y, at.X + size.X, at.Y + size.Y);
    }

    // Item 2: true when each font of the atlas has its own glyph for the character, for the test of the sign of degrees and of the
    // language files.
    internal bool HasGlyph(char character)
    {
        ImGui.SetCurrentContext(_context);
        var fonts = ImGui.GetIO().Fonts.Fonts;
        return Enumerable.Range(0, fonts.Size).All(font => fonts[font].FindGlyphNoFallback(character).NativePtr != null);
    }

    private static void Stroke(ImDrawListPtr list, IReadOnlyList<Vector2> points, uint colour, float width)
    {
        for (var i = 0; i + 1 < points.Count; i++)
            list.AddLine(points[i], points[i + 1], colour, width);
    }

    // Item 2: the icon of "Turn": an arc of three quarters with the head of an arrow at its end.
    private static bool TurnIcon(ImDrawListPtr list, string label, Vector2 c, uint ink, float h, float w)
    {
        if (label != TurnLabel)
            return false;
        list.PathArcTo(c, h, MathF.PI * 0.75f, MathF.PI * 2.25f);
        list.PathStroke(ink, ImDrawFlags.None, w);
        var tip = c + (new Vector2(MathF.Cos(MathF.PI * 2.25f), MathF.Sin(MathF.PI * 2.25f)) * h);
        list.AddLine(tip, tip + new Vector2(-4f, 0f), ink, w);
        list.AddLine(tip, tip + new Vector2(0f, -4f), ink, w);
        return true;
    }
}

// ADR-0199 items 1 to 6 (phase R23, TASK-0497): the joint that holds the selected body, as the host gives it to the window: the body,
// the joint, its kind, its value now (the value of the drag during a drag), the picture of the turn handle or null, the state and the
// note of the travel, and true during a drag of the handle. ADR-0240 item 4 (phase R38b1, TASK-0553): during a move drag of the joint
// gizmo, the text of the value and the pixel of the origin of the gizmo.
internal sealed record JointShown(
    Guid Body,
    Guid JointId,
    string Kind,
    JointValue Value,
    TurnHandle.Picture? Picture = null,
    TurnHandle.Travel Travel = TurnHandle.Travel.None,
    string? Note = null,
    bool Dragging = false,
    string? MoveText = null,
    Vector2? MoveAt = null);
