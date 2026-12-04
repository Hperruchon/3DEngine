using Engine.Contracts;

namespace Engine.Core.Commands;

// ADR-0194 item 4 (phase P11b, TASK-0489, the answer Q6 A): places a child body by two connectors one time, as a fixed joint
// places it, and records no joint. Each side names a face (FeatureId, Element and an optional ItemId) or a datum (DatumId), as for
// AddJoint. The log holds the command; the placement is its result, as for a joint.
// ADR-0209 item 2 (phase K26, TASK-0515): a side on a mesh body gives Mesh and the nine numbers X1 to Z3, as for AddJoint.
public sealed record PlaceByConnectorsCommand : Command
{
    public override string Name => "PlaceByConnectors";
    public override int SchemaVersion => 1;

    public required Guid ParentBodyId { get; init; }
    public Guid? ParentFeatureId { get; init; }
    public string? ParentElement { get; init; }
    public Guid? ParentItemId { get; init; }
    public Guid? ParentDatumId { get; init; }
    public string? ParentMesh { get; init; }
    public double? ParentX1 { get; init; }
    public double? ParentY1 { get; init; }
    public double? ParentZ1 { get; init; }
    public double? ParentX2 { get; init; }
    public double? ParentY2 { get; init; }
    public double? ParentZ2 { get; init; }
    public double? ParentX3 { get; init; }
    public double? ParentY3 { get; init; }
    public double? ParentZ3 { get; init; }
    public required Guid ChildBodyId { get; init; }
    public Guid? ChildFeatureId { get; init; }
    public string? ChildElement { get; init; }
    public Guid? ChildItemId { get; init; }
    public Guid? ChildDatumId { get; init; }
    public string? ChildMesh { get; init; }
    public double? ChildX1 { get; init; }
    public double? ChildY1 { get; init; }
    public double? ChildZ1 { get; init; }
    public double? ChildX2 { get; init; }
    public double? ChildY2 { get; init; }
    public double? ChildZ2 { get; init; }
    public double? ChildX3 { get; init; }
    public double? ChildY3 { get; init; }
    public double? ChildZ3 { get; init; }
}
