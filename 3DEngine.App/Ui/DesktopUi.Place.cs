using System.Numerics;
using Engine.Contracts.Joints;
using ImGuiNET;
using ThreeDEngine.Core.Numeric;

namespace ThreeDEngine.Desktop.Ui;

// ADR-0202 (phase R27, TASK-0503): the turn and the snap of a body that no joint holds. "Turn" opens a pad of an angle in degrees
// about the axis of the Document nearest to the direction of the view, which the host gives before each frame (ShowViewAxis).
// "Snap" shows when a face of the body is selected, and arms the next tap for the face of the other body.
// ADR-0212 (phase R36, TASK-0520): a mesh body that no joint holds gets "Turn", "Snap" with no selected face, and "Joint", which arms
// six taps on two rims; after them the host gives the child (ShowJointChoice), and its ring shows the three kinds of a joint.
// ADR-0228 item 4 (phase P11c1, TASK-0540): each body that no joint holds gets "Joint", and the kinds of a joint as placed are the
// same three labels.
internal sealed unsafe partial class DesktopUi
{
    // Item 3: the tool of the ring that snaps the selected body by its selected face.
    public const string SnapLabel = "Snap";

    // ADR-0212 item 5: the tool of the ring that arms the six taps of a joint, and the three kinds of its choice.
    public const string JointLabel = "Joint";
    public const string FixedLabel = "Fixed";
    public const string PivotLabel = "Pivot";
    public const string SliderLabel = "Slider";

    // ADR-0233 item 1 (phase R38c, TASK-0545): the two shortcuts of a joint on the ring of a body that no joint holds.
    public const string FixHereLabel = "Fix here";
    public const string FaceOnFaceLabel = "Face on face";

    // ADR-0212 item 5: the label of each kind of the choice and the kind of the joint that it sends.
    public static readonly IReadOnlyList<(string Label, string Kind)> JointKinds =
        [(FixedLabel, JointRecord.Fixed), (PivotLabel, JointRecord.Pivot), (SliderLabel, JointRecord.Slider)];

    private int _viewAxis = 2;
    private Guid? _jointChoice;

    // Item 2: the index of the axis of the Document nearest to the direction of the view (BodyTurn.ViewAxis), for the pad "Turn".
    internal void ShowViewAxis(int axis) => _viewAxis = axis is >= 0 and <= 2 ? axis : 2;

    // ADR-0212 item 5: the child of a joint arm after its sixth tap, or null; its ring and the command line show the three kinds.
    internal void ShowJointChoice(Guid? child) => _jointChoice = child;

    // Items 1 and 3: true for a body that the turn and the snap can place: no joint holds it (Held). ADR-0212 item 1: a mesh body
    // too; until TASK-0520 a mesh body had no turn and no snap.
    private bool Places(LiveBody body) => !Held(body);

    // ADR-0212 item 1: a mesh body takes no move (E-MESH-UNSUPPORTED), takes "Snap" with no selected face, and takes "Joint".
    private static bool Mesh(LiveBody body) => body.Kind == Engine.Core.Commands.ImportStlCommandHandler.MeshKind;

    // ADR-0212 item 5: true when the ring and the command line of the body show the three kinds of the joint in place of its tools.
    private bool ChoosesJoint(LiveBody body) => _jointChoice == body.Id;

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

    // ADR-0212 item 5: the icons of "Joint" (two rings on one pin), "Pivot" (a circle with an arc around it) and "Slider" (a rail
    // with a block and an arrow). "Fixed" has no icon (RingIconLabels).
    private static bool JointIcon(ImDrawListPtr list, string label, Vector2 c, uint ink, float h, float w)
    {
        switch (label)
        {
            case JointLabel:
                list.AddCircle(c + new Vector2(-h * 0.45f, 0f), h * 0.5f, ink, 0, w);
                list.AddCircle(c + new Vector2(h * 0.45f, 0f), h * 0.5f, ink, 0, w);
                list.AddLine(c - new Vector2(h, 0f), c + new Vector2(h, 0f), ink, w);
                return true;
            case PivotLabel:
                list.AddCircle(c, h * 0.3f, ink, 0, w);
                list.PathArcTo(c, h, MathF.PI * 0.75f, MathF.PI * 2.25f);
                list.PathStroke(ink, ImDrawFlags.None, w);
                return true;
            case SliderLabel:
                list.AddLine(c + new Vector2(-h, h * 0.5f), c + new Vector2(h, h * 0.5f), ink, w);
                list.AddRect(c + new Vector2(-h * 0.4f, -h * 0.3f), c + new Vector2(h * 0.2f, h * 0.3f), ink, 0f, ImDrawFlags.None, w);
                list.AddLine(c + new Vector2(h * 0.4f, -h * 0.6f), c + new Vector2(h, -h * 0.6f), ink, w);
                list.AddLine(c + new Vector2(h, -h * 0.6f), c + new Vector2(h * 0.7f, -h * 0.85f), ink, w);
                return true;
            default:
                return false;
        }
    }
}
