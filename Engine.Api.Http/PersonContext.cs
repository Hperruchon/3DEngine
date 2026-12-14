using Engine.Contracts.Sketch;

namespace Engine.Api.Http;

// ADR-0242 item 1 (phase P23, TASK-0555): the context of the person, which a client of the person sends its host at each change
// of its selection. The host keeps the last message only, puts a copy on the event stream, and gives it at GET /context. The
// message never enters the Document, a command or the log, as a proposal does not. The selection stays a state of
// the client: the message is a copy that the client sends.
//
// - Selection is the path of the selection: a body, and a face and an edge of it, with the identifiers of the Document; null
//   when nothing is selected.
// - Focus is the body of the focus of the window, or null.
// - Hidden holds the hidden bodies.
// - View is the direction from the eye to the target, a vector of length 1 in the Document, or null.
// - Tool is the name of the active tool, or null.
// - Proposal is the identifier of the proposal that the client shows, or null.
public sealed record ContextMessage(
    SelectionPath? Selection,
    Guid? Focus,
    IReadOnlyList<Guid>? Hidden,
    ContextVector? View,
    string? Tool,
    Guid? Proposal);

// ADR-0242 items 1 and 3: a body, and a face and an edge of it, or null. A face is the reference of GetFaces and GetFaceAt; an
// edge is the pair of the faces that meet at it, as GetFaces gives it. The path of the selection and a target of a proposal have
// this form.
public sealed record SelectionPath(Guid BodyId, DatumReference? Face, EdgeFaces? Edge);

// ADR-0242 item 1: the two faces of an edge, in the order of GetFaces or in the other order.
public sealed record EdgeFaces(DatumReference First, DatumReference Second);

// ADR-0242 item 1: a direction in the Document.
public sealed record ContextVector(double X, double Y, double Z);

// ADR-0242 item 2: the frame of the context on the event stream. It has no sequence number, as a heartbeat has none, because the
// log does not hold it.
internal sealed record ContextFrame(string Kind, ContextMessage Context)
{
    public const string FrameKind = "context";

    public static ContextFrame Of(ContextMessage context) => new(FrameKind, context);
}

// ADR-0242 item 1: the checks of a context message. A client of the person and an agent can send one (PUT /context), so the
// host checks the form only: it does not read the Document, because a message is a copy of the state of the client at its send.
public static class PersonContext
{
    // The most hidden bodies, and the longest name of a tool.
    public const int MostHidden = 1024;
    public const int MostTool = 64;

    // The refusal of a message, or null when the host keeps it.
    public static string? Refusal(ContextMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        if (message.Selection is { } selection && PathRefusal(selection) is { } path)
            return $"selection: {path}";
        if (message.Focus == Guid.Empty)
            return "focus: the empty identifier names no body.";
        if (message.Hidden is { } hidden)
        {
            if (hidden.Count > MostHidden)
                return $"hidden: the list has {hidden.Count} bodies; the limit is {MostHidden}.";
            if (hidden.Contains(Guid.Empty))
                return "hidden: the empty identifier names no body.";
        }

        if (message.View is { } view)
        {
            var length = (view.X * view.X) + (view.Y * view.Y) + (view.Z * view.Z);
            if (!double.IsFinite(length) || Math.Abs(length - 1) > 1e-6)
                return "view: the direction is a vector of length 1.";
        }

        if (message.Tool is { } tool && (tool.Length is 0 or > MostTool || tool.Any(char.IsControl)))
            return $"tool: the name has 1 to {MostTool} characters and no control character.";
        if (message.Proposal == Guid.Empty)
            return "proposal: the empty identifier names no proposal.";
        return null;
    }

    // The refusal of the form of a path, or null. ADR-0242 item 3: a target of a proposal has the same checks of its form.
    public static string? PathRefusal(SelectionPath path)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (path.BodyId == Guid.Empty)
            return "bodyId: the empty identifier names no body.";
        if (path.Face is { } face && ReferenceRefusal(face) is { } faceRefusal)
            return $"face: {faceRefusal}";
        if (path.Edge is { } edge)
        {
            if (ReferenceRefusal(edge.First) is { } first)
                return $"edge.first: {first}";
            if (ReferenceRefusal(edge.Second) is { } second)
                return $"edge.second: {second}";
            if (edge.First == edge.Second)
                return "edge: an edge is between two different faces.";
        }

        return null;
    }

    private static string? ReferenceRefusal(DatumReference? reference)
        => reference is null ? "the reference is missing."
            : reference.FeatureId == Guid.Empty ? "the empty featureId names no feature."
            : string.IsNullOrEmpty(reference.Element) ? "the element is missing."
            : null;
}
