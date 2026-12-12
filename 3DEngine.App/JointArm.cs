using Engine.Contracts;
using Engine.Contracts.Sketch;
using ThreeDEngine.Core.Input;
using ThreeDEngine.Core.Picking;

namespace ThreeDEngine.Desktop;

// ADR-0212 items 5 and 6 (phase R36, TASK-0520): the arm of the tool "Joint", a state of the client (ADR-0007), as SnapArm is.
// "Joint" arms six taps of the mode Scene: three on the rim of a hole of the selected mesh body, the child, then three on the rim
// of a hole of one other mesh body, the parent. Each tap goes into the frame of its body at the time of the tap. After the sixth
// tap the ring and the command line show the kinds, and a choice sends one AddJoint (BodyActions.AddJoint). The key Escape, a
// tap of the scene after the sixth tap and each refused tap end the arm, and each end sends nothing.
// ADR-0228 item 4 (phase P11c1, TASK-0540): "Joint" arms each body that no joint holds, native or mesh. A first tap on one other body
// makes a joint as placed: a face of a native parent, or three taps on the rim of a hole of a mesh parent, gives the parent
// connector, and the choice of the kind sends one AddJoint with the option asPlaced; nothing moves. A first tap on the selected mesh
// body keeps the six taps of R36.
// ADR-0233 item 2 (phase R38c, TASK-0545): "Fix here" arms a joint as placed whose kind is "fixed" already: the parent connector
// sends the joint at once, with no choice of the kind.
internal sealed class JointArm
{
    public const int Taps = 3;
    public const string ChooseMessage = "Choose the kind of the joint: Fixed, Pivot or Slider.";
    public const string NotChildMessage = "The joint stopped: tap the rim of a hole of the selected body.";
    public const string NotParentMessage = "The joint stopped: tap the rim of a hole of one other mesh body.";
    public const string StoppedMessage = "The joint stopped.";

    // ADR-0228 item 4: the messages of a joint as placed.
    public const string AsPlacedMessage = "Tap a face of the other body. The joint keeps this body where it is.";
    public const string MeshFirstMessage = "Tap point 1 of 3 on the rim of a hole of this body, or tap the other body to keep this body where it is.";
    public const string ChooseAsPlacedMessage = "Choose the kind of the joint: Fixed, Pivot or Slider. This body stays where it is.";
    public const string NotFaceMessage = "The joint stopped: tap a face of one other body.";

    // ADR-0233 item 2: the message of "Fix here".
    public const string FixHereMessage = "Tap a face of the other body. This body stays where it is, fixed to it.";

    // ADR-0233 item 2: the kind that "Fix here" set, or null when the choice of the kind comes after the parent connector.
    public string? Kind { get; private set; }

    private readonly List<MeshTapPoint> _child = [];
    private readonly List<MeshTapPoint> _parent = [];

    // The selected mesh body when the arm started, or null when no arm is active.
    public Guid? Child { get; private set; }

    // The other mesh body of the first tap of the parent, or null before that tap.
    public Guid? Parent { get; private set; }

    // ADR-0228 item 4: true when the first tap was on one other body, so the joint keeps the child where it is.
    public bool AsPlaced { get; private set; }

    // ADR-0228 item 4: the face of a native parent of a joint as placed, or null.
    public DatumReference? ParentFace { get; private set; }

    private bool _mesh;

    // True after the sixth tap, or after the parent connector of a joint as placed: the arm waits for the choice of the kind.
    public bool Ready => _parent.Count == Taps || ParentFace is not null;

    // The message of the next tap: point n of 3 on this body, then on the other body.
    public static string ChildMessage(int point) => $"Tap point {point} of {Taps} on the rim of a hole of this body.";

    public static string ParentMessage(int point) => $"Tap point {point} of {Taps} on the rim of a hole of the other body.";

    // Item 5: arms the six taps for the selected mesh body. ADR-0228 item 4: and a joint as placed for each body; a native body
    // takes only the joint as placed.
    public string Arm(Guid body, bool mesh = true)
    {
        End();
        Child = body;
        _mesh = mesh;
        return mesh ? MeshFirstMessage : AsPlacedMessage;
    }

    // ADR-0233 item 2: "Fix here" arms a joint as placed of the kind "fixed" for each body, native or mesh. The first tap must be
    // on one other body.
    public string ArmFixHere(Guid body)
    {
        End();
        Child = body;
        Kind = Engine.Contracts.Joints.JointRecord.Fixed;
        return FixHereMessage;
    }

    public void End()
    {
        Child = null;
        Kind = null;
        Parent = null;
        AsPlaced = false;
        ParentFace = null;
        _mesh = false;
        _child.Clear();
        _parent.Clear();
    }

    // True when the arm takes the intent: a tap to select gives the tap, and the key Escape gives null and ends the arm.
    public bool Take(Intent intent, out SelectIntent? tap)
    {
        ArgumentNullException.ThrowIfNull(intent);
        tap = null;
        if (Child is null)
            return false;
        switch (intent)
        {
            case SelectIntent select:
                tap = select;
                return true;
            case CancelIntent { ByKey: true }:
                End();
                return true;
            default:
                return false;
        }
    }

    // Item 5: one tap of the scene: the hit under the tap or null, true when the hit body is a mesh body, the placement of the
    // hit body now, and the direction to the eye (the ray of the tap reversed). It gives the message of the line of the document. A
    // refused tap ends the arm. ADR-0228 item 4: face is the face under a hit on a native body, or null.
    public string Tap(PickHit? hit, bool mesh, BodyPlacement placement, (double X, double Y, double Z) eye, DatumReference? face = null)
    {
        if (Child is not { } child)
            return StoppedMessage;
        if (Ready)
            return Stop(StoppedMessage);
        if (AsPlaced)
        {
            if (hit is not { } rim || rim.Id != Parent)
                return Stop(NotParentMessage);
            _parent.Add(MeshTap.Of(rim, placement, eye));
            return Ready ? ChooseAsPlacedMessage : ParentMessage(_parent.Count + 1);
        }

        if (_child.Count == 0 && hit is { } first && first.Id != child)
        {
            AsPlaced = true;
            Parent = first.Id;
            if (mesh)
            {
                _parent.Add(MeshTap.Of(first, placement, eye));
                return ParentMessage(2);
            }

            if (face is null)
                return Stop(NotFaceMessage);
            ParentFace = face;
            return ChooseAsPlacedMessage;
        }

        if (!_mesh)
            return Stop(NotFaceMessage);
        if (_child.Count < Taps)
        {
            if (hit is not { } on || on.Id != child)
                return Stop(NotChildMessage);
            _child.Add(MeshTap.Of(on, placement, eye));
            return _child.Count < Taps ? ChildMessage(_child.Count + 1) : ParentMessage(1);
        }

        if (hit is not { } other || other.Id == child || !mesh || (Parent is { } parent && parent != other.Id))
            return Stop(NotParentMessage);
        Parent = other.Id;
        _parent.Add(MeshTap.Of(other, placement, eye));
        return Ready ? ChooseMessage : ParentMessage(_parent.Count + 1);
    }

    // ADR-0228 item 4: the parent connector of a joint as placed, a face or a rim, or null before it. The arm ends.
    public (Guid Child, Guid Parent, DatumReference? ParentFace, MeshConnector? ParentRim)? SendAsPlaced()
    {
        if (!Ready || !AsPlaced || Child is not { } child || Parent is not { } parent)
        {
            End();
            return null;
        }

        var joint = (child, parent, ParentFace, ParentFace is null ? MeshTap.Rim(_parent[0], _parent[1], _parent[2]) : null);
        End();
        return joint;
    }

    // Item 5: the two rims of the joint after the sixth tap, with the points in the order of item 6, or null before it. The arm
    // ends.
    public (Guid Child, MeshConnector ChildRim, Guid Parent, MeshConnector ParentRim)? Send()
    {
        if (!Ready || AsPlaced || Child is not { } child || Parent is not { } parent)
        {
            End();
            return null;
        }

        var joint = (child, MeshTap.Rim(_child[0], _child[1], _child[2]), parent, MeshTap.Rim(_parent[0], _parent[1], _parent[2]));
        End();
        return joint;
    }

    private string Stop(string message)
    {
        End();
        return message;
    }
}
