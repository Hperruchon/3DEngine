using Engine.Contracts.Sketch;

namespace Engine.Core.Proposing;

// ADR-0242 items 1 and 3: a body, and a face and an edge of it, or null. A face is the reference of GetFaces and GetFaceAt; an
// edge is the pair of the faces that meet at it, as GetFaces gives it. The path of the selection and a target of a proposal have
// this form. ADR-0251 item 1 (phase P29, TASK-0567): the records are in the session layer with the queue of the proposals.
public sealed record SelectionPath(Guid BodyId, DatumReference? Face, EdgeFaces? Edge);

// ADR-0242 item 1: the two faces of an edge, in the order of GetFaces or in the other order.
public sealed record EdgeFaces(DatumReference First, DatumReference Second);
