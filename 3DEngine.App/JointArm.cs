using Engine.Contracts;
using ThreeDEngine.Core.Input;
using ThreeDEngine.Core.Picking;

namespace ThreeDEngine.Desktop;

// ADR-0212 items 5 and 6 (phase R36, TASK-0520): the arm of the tool "Joint", a state of the client (ADR-0007), as SnapArm is.
// "Joint" arms six taps of the mode Scene: three on the rim of a hole of the selected mesh body, the child, then three on the rim
// of a hole of one other mesh body, the parent. Each tap goes into the frame of its body at the time of the tap. After the sixth
// tap the ring and the command line show the kinds, and a choice sends one AddJoint (BodyActions.AddJoint). The key Escape, a
// tap of the scene after the sixth tap and each refused tap end the arm, and each end sends nothing.
internal sealed class JointArm
{
    public const int Taps = 3;
    public const string ChooseMessage = "Choose the kind of the joint: Fixed, Pivot or Slider.";
    public const string NotChildMessage = "The joint stopped: tap the rim of a hole of the selected body.";
    public const string NotParentMessage = "The joint stopped: tap the rim of a hole of one other mesh body.";
    public const string StoppedMessage = "The joint stopped.";

    private readonly List<MeshTapPoint> _child = [];
    private readonly List<MeshTapPoint> _parent = [];

    // The selected mesh body when the arm started, or null when no arm is active.
    public Guid? Child { get; private set; }

    // The other mesh body of the first tap of the parent, or null before that tap.
    public Guid? Parent { get; private set; }

    // True after the sixth tap: the arm waits for the choice of the kind.
    public bool Ready => _parent.Count == Taps;

    // The message of the next tap: point n of 3 on this body, then on the other body.
    public static string ChildMessage(int point) => $"Tap point {point} of {Taps} on the rim of a hole of this body.";

    public static string ParentMessage(int point) => $"Tap point {point} of {Taps} on the rim of a hole of the other body.";

    // Item 5: arms the six taps for the selected mesh body.
    public string Arm(Guid body)
    {
        End();
        Child = body;
        return ChildMessage(1);
    }

    public void End()
    {
        Child = null;
        Parent = null;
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
    // refused tap ends the arm.
    public string Tap(PickHit? hit, bool mesh, BodyPlacement placement, (double X, double Y, double Z) eye)
    {
        if (Child is not { } child)
            return StoppedMessage;
        if (Ready)
            return Stop(StoppedMessage);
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

    // Item 5: the two rims of the joint after the sixth tap, with the points in the order of item 6, or null before it. The arm
    // ends.
    public (Guid Child, MeshConnector ChildRim, Guid Parent, MeshConnector ParentRim)? Send()
    {
        if (!Ready || Child is not { } child || Parent is not { } parent)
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
