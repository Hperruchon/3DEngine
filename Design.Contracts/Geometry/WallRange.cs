using Design.Contracts.Sketch;

namespace Design.Contracts.Geometry;

// ADR-0302 item 1 (row B4.3, TASK-0663): one flat wall of a body: its thickness in mm, the two ends of a segment through the material at
// its place, and the name of the face at each end.
public sealed record FlatWall(double Thickness, DatumPoint PointA, DatumPoint PointB, DatumReference FaceA, DatumReference FaceB);

// The answer of GetWallRange: the thinnest and the thickest flat wall of one body. With Complete true, null says that the body has no flat
// wall. With Complete false, a limit of the work stopped a search: null is then not known, and a thinner or a thicker wall can exist.
public sealed record WallRangeInfo(Guid BodyId, FlatWall? Thinnest, FlatWall? Thickest, bool Complete);
