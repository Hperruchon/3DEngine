using Engine.Contracts;

namespace Engine.Core.Commands;

// ADR-0198 item 1 (phase K23, TASK-0496): a round hole in one body, as one step of the log. The hole starts on the plane
// face (FeatureId, Element, ItemId) of the body, as GetFaces and GetConnectors name a face, at the point (X, Y, Z) of the
// Document, and goes into the body along the inward normal of the face. A Depth gives a blind hole with a flat bottom; no
// Depth gives a hole through the body. The command consumes the body and makes a new body, as a Subtract does, whose handle
// is the identifier of the command (ADR-0012 item 4). The record holds the inputs only; the engine computes the tool at each
// apply, replay and rebuild (item 3).
public sealed record HoleCommand : Command
{
    public override string Name => "Hole";
    public override int SchemaVersion => 1;

    public required Guid BodyId { get; init; }
    public required Guid FeatureId { get; init; }
    public required string Element { get; init; }
    public Guid? ItemId { get; init; }
    public required double X { get; init; }
    public required double Y { get; init; }
    public required double Z { get; init; }
    public required double Diameter { get; init; }
    public double? Depth { get; init; }
}
