using System.Numerics;
using ImGuiNET;
using ThreeDEngine.Core.Numeric;

namespace ThreeDEngine.Desktop.Ui;

// ADR-0202 (phase R27, TASK-0503): the turn and the snap of a body that no joint holds. "Turn" opens a pad of an angle in degrees
// about the axis of the Document nearest to the direction of the view, which the host gives before each frame (ShowViewAxis).
// "Snap" shows when a face of the body is selected, and arms the next tap for the face of the other body.
internal sealed unsafe partial class DesktopUi
{
    // Item 3: the tool of the ring that snaps the selected body by its selected face.
    public const string SnapLabel = "Snap";

    private int _viewAxis = 2;

    // Item 2: the index of the axis of the Document nearest to the direction of the view (BodyTurn.ViewAxis), for the pad "Turn".
    internal void ShowViewAxis(int axis) => _viewAxis = axis is >= 0 and <= 2 ? axis : 2;

    // Items 1 and 3: true for a body that the turn and the snap can place: not a mesh, as for "Move", and no joint holds it
    // (Held).
    private bool Places(LiveBody body) => body.Kind != Engine.Core.Commands.ImportStlCommandHandler.MeshKind && !Held(body);

    // Item 2: the title of the pad, as "Turn about z".
    internal string BodyTurnTitle => $"{TurnLabel} about {BodyTurn.AxisNames[_viewAxis]}";

    // Item 2: the pad of the angle of a turn of the body, which starts at 0. The axis is the axis of the view when the pad opens.
    private void OpenBodyTurnPad(LiveBody body)
    {
        var axis = _viewAxis;
        OpenPad(new NumericPad(BodyTurnTitle, DegreeUnit, new PadField("angle", "0")), values => new TurnBodyAction(body.Id, axis, values[0]),
            scope: PadScope.Body);
    }

    // Item 3: the icon of "Snap": two plates that close on each other, with an arrow to each.
    private static bool SnapIcon(ImDrawListPtr list, string label, Vector2 c, uint ink, float h, float w)
    {
        if (label != SnapLabel)
            return false;
        list.AddLine(c + new Vector2(-h, -h * 0.15f), c + new Vector2(h, -h * 0.15f), ink, w);
        list.AddLine(c + new Vector2(-h, h * 0.15f), c + new Vector2(h, h * 0.15f), ink, w);
        foreach (var d in new[] { -1f, 1f })
        {
            var tip = c + new Vector2(0f, d * h * 0.3f);
            var tail = c + new Vector2(0f, d * h);
            list.AddLine(tail, tip, ink, w);
            list.AddLine(tip, tip + new Vector2(-h * 0.35f, d * h * 0.35f), ink, w);
            list.AddLine(tip, tip + new Vector2(h * 0.35f, d * h * 0.35f), ink, w);
        }

        return true;
    }
}
