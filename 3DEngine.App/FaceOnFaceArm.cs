using Engine.Contracts;
using Engine.Contracts.Sketch;
using ThreeDEngine.Core.Input;
using ThreeDEngine.Core.Picking;

namespace ThreeDEngine.Desktop;

// ADR-0233 item 3 (phase R38c, TASK-0545): the arm of the tool "Face on face", a state of the client (ADR-0007), as JointArm is.
// "Face on face" arms two taps of the mode Scene: a face of the selected body, then a face of one other body. A face of a native
// body is the face that GetFaceAt names; a side of a mesh body is the connector of the tap (MeshTap.Frame), as "Snap" takes it.
// After the second tap the host sends one AddJoint of the kind "planar" (BodyActions.AddFaceOnFace): the body moves onto the face
// and keeps its place along it. The key Escape and each refused tap end the arm, and each end sends nothing.
internal sealed class FaceOnFaceArm
{
    public const string ArmedMessage = "Tap a face of this body.";
    public const string ParentMessage = "Tap a face of the other body. This body moves onto it.";
    public const string NotChildMessage = "Face on face stopped: tap a face of the selected body.";
    public const string NotParentMessage = "Face on face stopped: tap a face of one other body.";
    public const string UnnamedFaceMessage = "Face on face stopped: this part of the body has no face name.";

    // The selected body when the arm started, or null when no arm is active.
    public Guid? Child { get; private set; }

    // The face of the child: a named face of a native body or the connector of a tap on a mesh body; null before the first tap.
    public (DatumReference? Face, MeshConnector? Mesh)? ChildFace { get; private set; }

    // The other body and its face after the second tap, or null.
    public (Guid Body, DatumReference? Face, MeshConnector? Mesh)? ParentFace { get; private set; }

    public bool Ready => ParentFace is not null;

    public string Arm(Guid body)
    {
        End();
        Child = body;
        return ArmedMessage;
    }

    public void End()
    {
        Child = null;
        ChildFace = null;
        ParentFace = null;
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

    // One tap of the scene: the hit under the tap or null, true when the hit body is a mesh body, the placement of the hit body
    // now, and the named face under a hit on a native body or null. It gives the message of the line of the document. A refused
    // tap ends the arm.
    public string Tap(PickHit? hit, bool mesh, BodyPlacement placement, DatumReference? face)
    {
        if (Child is not { } child || Ready)
            return Stop(NotParentMessage);
        if (ChildFace is null)
        {
            if (hit is not { } on || on.Id != child)
                return Stop(NotChildMessage);
            if (!mesh && face is null)
                return Stop(UnnamedFaceMessage);
            ChildFace = mesh ? (null, MeshTap.Frame(on, placement)) : (face, null);
            return ParentMessage;
        }

        if (hit is not { } other || other.Id == child)
            return Stop(NotParentMessage);
        if (!mesh && face is null)
            return Stop(UnnamedFaceMessage);
        ParentFace = mesh ? (other.Id, null, MeshTap.Frame(other, placement)) : (other.Id, face, null);
        return ParentMessage;
    }

    // The two faces of the joint after the second tap, or null before it. The arm ends.
    public (Guid Child, DatumReference? ChildFace, MeshConnector? ChildMesh, Guid Parent, DatumReference? ParentFace, MeshConnector? ParentMesh)? Send()
    {
        if (Child is not { } child || ChildFace is not { } childFace || ParentFace is not { } parentFace)
        {
            End();
            return null;
        }

        End();
        return (child, childFace.Face, childFace.Mesh, parentFace.Body, parentFace.Face, parentFace.Mesh);
    }

    private string Stop(string message)
    {
        End();
        return message;
    }
}
