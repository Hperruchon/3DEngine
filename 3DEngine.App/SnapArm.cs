using Engine.Contracts;
using Engine.Contracts.Sketch;
using ThreeDEngine.Core.Input;

namespace ThreeDEngine.Desktop;

// ADR-0202 items 3 and 4 (phase R27, TASK-0503): the arm of "Snap", a state of the client (ADR-0007), as FaceArm is. "Snap" arms
// it with the selected body, its selected face and its placement now. The next tap to select in the mode Scene takes it: a tap
// on a face of another body sends one PlaceByConnectors, with that face for the parent and the armed face for the child. The key
// Escape ends the arm and sends nothing.
// ADR-0212 item 4 (phase R36, TASK-0520): a mesh body has no face, so "Snap" arms it with no face, and the first tap is on the body
// itself: its connector (MeshTap.Frame) takes the place of the face. The next tap is on the other body.
internal sealed class SnapArm
{
    public const string ArmedMessage = "Tap a face of the other body.";
    public const string NoFaceMessage = "Select a face of the body first.";
    public const string SameBodyMessage = "Tap a face of another body.";
    public const string UnnamedFaceMessage = "This part of the body has no face name. Tap a different face.";
    public const string ChangedMessage = "The snap stopped: the body changed.";

    // ADR-0212 item 4: the first message of the snap of a mesh body, and the message of a first tap that is not on it.
    public const string MeshChildMessage = "Tap the place of this body that meets the other body.";
    public const string NotChildMessage = "The snap stopped: tap the selected body first.";
    public const string NoBodyMessage = "Select the body first.";
    public const string MeshArmedMessage = "Tap the other body.";

    // The body, its face (null for a mesh body) and its placement when the arm started, or null.
    public (Guid Body, DatumReference? Face, BodyPlacement Placement)? Armed { get; private set; }

    // ADR-0212 item 4: the connector of the first tap on a mesh body, or null before that tap.
    public MeshConnector? ChildMesh { get; private set; }

    // ADR-0212 item 4: true while the arm of a mesh body waits for the tap on the body itself.
    public bool WaitsForChild => Armed is { Face: null } && ChildMesh is null;

    // Item 3: arms the snap of the selected body by its selected face, and gives the message of the line of the document.
    public string Arm(Guid? body, DatumReference? face, BodyPlacement placement)
    {
        ChildMesh = null;
        Armed = body is { } child && face is { } connector ? (child, connector, placement) : null;
        return Armed is null ? NoFaceMessage : ArmedMessage;
    }

    // ADR-0212 item 4: arms the snap of the selected mesh body, which has no face; the first tap is on the body.
    public string ArmMesh(Guid? body, BodyPlacement placement)
    {
        ChildMesh = null;
        Armed = body is { } child ? (child, null, placement) : null;
        return Armed is null ? NoBodyMessage : MeshChildMessage;
    }

    // ADR-0212 item 4: the connector of the tap on the mesh body; the arm waits for the tap on the other body, which can be a mesh
    // body with no face.
    public string TakeChild(MeshConnector connector)
    {
        ArgumentNullException.ThrowIfNull(connector);
        ChildMesh = connector;
        return MeshArmedMessage;
    }

    public void End()
    {
        Armed = null;
        ChildMesh = null;
    }

    // True when the arm takes the intent: a tap to select gives the tap, and the key Escape gives null and ends the arm.
    public bool Take(Intent intent, out SelectIntent? tap)
    {
        ArgumentNullException.ThrowIfNull(intent);
        tap = null;
        if (Armed is null)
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

    // Item 4: the outcome of a tap, before the command. An agent or an undo can change the armed body between the arm and the
    // tap: a body that is not live, that is not the selection, whose selected face changed or whose placement changed sends
    // nothing. A tap on no body or on the armed body sends nothing too. Null when the tap can send the command.
    public static string? Refusal((Guid Body, DatumReference? Face, BodyPlacement Placement) armed, Guid? selection, DatumReference? face,
        BodyPlacement? placement, Guid? tapped)
    {
        if (selection != armed.Body || face != armed.Face || placement != armed.Placement)
            return ChangedMessage;
        return tapped is { } other && other != armed.Body ? null : SameBodyMessage;
    }

    // ADR-0212 item 4: the outcome of the first tap of the snap of a mesh body: a change of the body sends nothing, as in Refusal,
    // and a tap that is not on the body ends the arm. Null when the tap gives the connector of the child.
    public static string? ChildRefusal((Guid Body, DatumReference? Face, BodyPlacement Placement) armed, Guid? selection, BodyPlacement? placement,
        Guid? tapped)
    {
        if (selection != armed.Body || placement != armed.Placement)
            return ChangedMessage;
        return tapped == armed.Body ? null : NotChildMessage;
    }
}
