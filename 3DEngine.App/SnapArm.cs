using Engine.Contracts;
using Engine.Contracts.Sketch;
using ThreeDEngine.Core.Input;

namespace ThreeDEngine.Desktop;

// ADR-0202 items 3 and 4 (phase R27, TASK-0503): the arm of "Snap", a state of the client (ADR-0007), as FaceArm is. "Snap" arms
// it with the selected body, its selected face and its placement now. The next tap to select in the mode Scene takes it: a tap
// on a face of another body sends one PlaceByConnectors, with that face for the parent and the armed face for the child. The key
// Escape ends the arm and sends nothing.
internal sealed class SnapArm
{
    public const string ArmedMessage = "Tap a face of the other body.";
    public const string NoFaceMessage = "Select a face of the body first.";
    public const string SameBodyMessage = "Tap a face of another body.";
    public const string UnnamedFaceMessage = "This part of the body has no face name. Tap a different face.";
    public const string ChangedMessage = "The snap stopped: the body changed.";

    // The body, its face and its placement when the arm started, or null.
    public (Guid Body, DatumReference Face, BodyPlacement Placement)? Armed { get; private set; }

    // Item 3: arms the snap of the selected body by its selected face, and gives the message of the line of the document.
    public string Arm(Guid? body, DatumReference? face, BodyPlacement placement)
    {
        Armed = body is { } child && face is { } connector ? (child, connector, placement) : null;
        return Armed is null ? NoFaceMessage : ArmedMessage;
    }

    public void End() => Armed = null;

    // True when the arm takes the intent: a tap to select gives the tap, and the key Escape gives null. The arm then ends.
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
                Armed = null;
                return true;
            default:
                return false;
        }
    }

    // Item 4: the outcome of a tap, before the command. An agent or an undo can change the armed body between the arm and the
    // tap: a body that is not live, that is not the selection, whose selected face changed or whose placement changed sends
    // nothing. A tap on no body or on the armed body sends nothing too. Null when the tap can send the command.
    public static string? Refusal((Guid Body, DatumReference Face, BodyPlacement Placement) armed, Guid? selection, DatumReference? face,
        BodyPlacement? placement, Guid? tapped)
    {
        if (selection != armed.Body || face != armed.Face || placement != armed.Placement)
            return ChangedMessage;
        return tapped is { } other && other != armed.Body ? null : SameBodyMessage;
    }
}
