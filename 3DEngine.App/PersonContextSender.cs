using Engine.Contracts.Sketch;
using ThreeDEngine.Core.Models;

namespace ThreeDEngine.Desktop;

// ADR-0243 item 1 (phase R39, TASK-0556): the context of the person as the window sends it to its host. The
// selection stays a state of the client (ADR-0007); this is a copy of it, with no read of the session.
// - Body, Face and Edge are the path of the selection, as BodyActions holds it.
// - Focus is the body of the focus, or null.
// - Hidden holds the bodies that the window does not draw, in the order of the live bodies.
// - View is the direction from the eye to the target in the Document, of length 1, or null.
// - Tool is the name of the armed tool (ToolOf), or null.
// - Proposal is the proposal that the card shows, or null.
internal sealed record PersonContextCard(
    Guid? Body,
    DatumReference? Face,
    (DatumReference First, DatumReference Second)? Edge,
    Guid? Focus,
    IReadOnlyList<Guid> Hidden,
    (double X, double Y, double Z)? View,
    string? Tool,
    Guid? Proposal)
{
    // True when each member other than the view is the same. The list of the hidden bodies compares by its items.
    public bool SameState(PersonContextCard other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Body == other.Body && Face == other.Face && Edge == other.Edge && Focus == other.Focus && Tool == other.Tool
            && Proposal == other.Proposal && Hidden.SequenceEqual(other.Hidden);
    }
}

// ADR-0243 item 1: the rule of the send (the owner, 2026-12-15, "On each change"). The window sends the context when the selection,
// the focus, the hidden bodies, the tool or the shown proposal changes, with the view of that frame, and when the view stops at a
// new direction at the end of an orbit. It never sends once for each frame of an orbit: a view that changed since the last frame
// is a view that moves. The first frame sends the first context.
internal sealed class PersonContextSender
{
    // The difference of a component of the view under which two views are the same.
    public const double SameView = 1e-6;

    private (double X, double Y, double Z)? _lastFrameView;

    // The last context that the window sent, or null before the first.
    public PersonContextCard? Last { get; private set; }

    // The context to send in this frame, or null when nothing changed. The caller sends the result.
    public PersonContextCard? Next(PersonContextCard now)
    {
        ArgumentNullException.ThrowIfNull(now);
        var moving = Last is not null && !Same(_lastFrameView, now.View);
        _lastFrameView = now.View;
        if (Last is { } last && last.SameState(now) && (moving || Same(last.View, now.View)))
            return null;
        Last = now;
        return now;
    }

    public static bool Same((double X, double Y, double Z)? a, (double X, double Y, double Z)? b)
        => (a, b) switch
        {
            (null, null) => true,
            ({ } p, { } q) => Math.Abs(p.X - q.X) <= SameView && Math.Abs(p.Y - q.Y) <= SameView && Math.Abs(p.Z - q.Z) <= SameView,
            _ => false,
        };

    // The context of this frame: the path of the selection and the focus of BodyActions, the live bodies that the window does not
    // draw, the view of the camera, the armed tool and the proposal that the card shows (the first card), or none.
    public static PersonContextCard CardOf(BodyActions actions, IReadOnlyList<LiveBody> live, Camera camera, string? tool, IReadOnlyList<Ui.ProposalCard>? cards)
    {
        ArgumentNullException.ThrowIfNull(actions);
        ArgumentNullException.ThrowIfNull(live);
        return new PersonContextCard(actions.Selection, actions.Face, actions.Edge, actions.Focus,
            [.. live.Where(body => !body.Visible).Select(body => body.Id)], ViewOf(camera), tool, cards is [{ } shown, ..] ? shown.Id : null);
    }

    // The forward direction of the camera in the Document, of length 1, or null when it is not finite. The camera works in the
    // frame of the Document (Camera.Axes), so no turn is necessary.
    public static (double X, double Y, double Z)? ViewOf(Camera camera)
    {
        ArgumentNullException.ThrowIfNull(camera);
        var (x, y, z) = camera.Axes().Forward;
        var length = Math.Sqrt((x * x) + (y * y) + (z * z));
        return double.IsFinite(length) && length > 0 ? (x / length, y / length, z / length) : null;
    }

    // The names of the armed tools.
    public const string SnapTool = "Snap";
    public const string FixHereTool = "Fix here";
    public const string JointTool = "Joint";
    public const string FaceOnFaceTool = "Face on face";
    public const string NewSketchTool = "New sketch";
    public const string SketchTool = "Sketch";

    // The name of the armed tool, the first that holds in this order, or null: an arm waits for a tap, so it comes before the
    // active sketch.
    public static string? ToolOf(bool snap, bool joint, bool fixHere, bool faceOnFace, bool newSketch, bool sketch)
        => snap ? SnapTool
            : fixHere ? FixHereTool
            : joint ? JointTool
            : faceOnFace ? FaceOnFaceTool
            : newSketch ? NewSketchTool
            : sketch ? SketchTool
            : null;
}
