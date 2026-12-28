using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Joints;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0194 item 4 (phase P11b, TASK-0489): the command that places a child by two connectors one time. The order of the checks:
// the two bodies, the tree, the two connectors. The child takes the placement of a fixed joint at the place of the parent now, and
// each body under the child through a tight joint follows it in the same step, as for a PlaceBody.
public sealed class PlaceByConnectorsCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "PlaceByConnectors";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["parentBodyId"] = new("guid", Required: true),
            ["parentFeatureId"] = new("guid"),
            ["parentElement"] = new("string"),
            ["parentItemId"] = new("guid"),
            ["parentDatumId"] = new("guid"),
            ["parentMesh"] = new("string"),
            ["parentX1"] = new("number", Unit: UnitKinds.Length),
            ["parentY1"] = new("number", Unit: UnitKinds.Length),
            ["parentZ1"] = new("number", Unit: UnitKinds.Length),
            ["parentX2"] = new("number", Unit: UnitKinds.Length),
            ["parentY2"] = new("number", Unit: UnitKinds.Length),
            ["parentZ2"] = new("number", Unit: UnitKinds.Length),
            ["parentX3"] = new("number", Unit: UnitKinds.Length),
            ["parentY3"] = new("number", Unit: UnitKinds.Length),
            ["parentZ3"] = new("number", Unit: UnitKinds.Length),
            ["childBodyId"] = new("guid", Required: true),
            ["childFeatureId"] = new("guid"),
            ["childElement"] = new("string"),
            ["childItemId"] = new("guid"),
            ["childDatumId"] = new("guid"),
            ["childMesh"] = new("string"),
            ["childX1"] = new("number", Unit: UnitKinds.Length),
            ["childY1"] = new("number", Unit: UnitKinds.Length),
            ["childZ1"] = new("number", Unit: UnitKinds.Length),
            ["childX2"] = new("number", Unit: UnitKinds.Length),
            ["childY2"] = new("number", Unit: UnitKinds.Length),
            ["childZ2"] = new("number", Unit: UnitKinds.Length),
            ["childX3"] = new("number", Unit: UnitKinds.Length),
            ["childY3"] = new("number", Unit: UnitKinds.Length),
            ["childZ3"] = new("number", Unit: UnitKinds.Length),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyId"] = new("guid"),
        };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var place = (PlaceByConnectorsCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["parentBodyId"] = place.ParentBodyId,
            ["parentFeatureId"] = place.ParentFeatureId,
            ["parentElement"] = place.ParentElement,
            ["parentItemId"] = place.ParentItemId,
            ["parentDatumId"] = place.ParentDatumId,
            ["parentMesh"] = place.ParentMesh,
            ["parentX1"] = place.ParentX1,
            ["parentY1"] = place.ParentY1,
            ["parentZ1"] = place.ParentZ1,
            ["parentX2"] = place.ParentX2,
            ["parentY2"] = place.ParentY2,
            ["parentZ2"] = place.ParentZ2,
            ["parentX3"] = place.ParentX3,
            ["parentY3"] = place.ParentY3,
            ["parentZ3"] = place.ParentZ3,
            ["childBodyId"] = place.ChildBodyId,
            ["childFeatureId"] = place.ChildFeatureId,
            ["childElement"] = place.ChildElement,
            ["childItemId"] = place.ChildItemId,
            ["childDatumId"] = place.ChildDatumId,
            ["childMesh"] = place.ChildMesh,
            ["childX1"] = place.ChildX1,
            ["childY1"] = place.ChildY1,
            ["childZ1"] = place.ChildZ1,
            ["childX2"] = place.ChildX2,
            ["childY2"] = place.ChildY2,
            ["childZ2"] = place.ChildZ2,
            ["childX3"] = place.ChildX3,
            ["childY3"] = place.ChildY3,
            ["childZ3"] = place.ChildZ3,
        };
    }

    public Command Create(CommandInput input) => new PlaceByConnectorsCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        ParentBodyId = (Guid)input.Parameters["parentBodyId"]!,
        ParentFeatureId = input.Parameters.GetValueOrDefault("parentFeatureId") as Guid?,
        ParentElement = input.Parameters.GetValueOrDefault("parentElement") as string,
        ParentItemId = input.Parameters.GetValueOrDefault("parentItemId") as Guid?,
        ParentDatumId = input.Parameters.GetValueOrDefault("parentDatumId") as Guid?,
        ParentMesh = input.Parameters.GetValueOrDefault("parentMesh") as string,
        ParentX1 = input.Parameters.GetValueOrDefault("parentX1") as double?,
        ParentY1 = input.Parameters.GetValueOrDefault("parentY1") as double?,
        ParentZ1 = input.Parameters.GetValueOrDefault("parentZ1") as double?,
        ParentX2 = input.Parameters.GetValueOrDefault("parentX2") as double?,
        ParentY2 = input.Parameters.GetValueOrDefault("parentY2") as double?,
        ParentZ2 = input.Parameters.GetValueOrDefault("parentZ2") as double?,
        ParentX3 = input.Parameters.GetValueOrDefault("parentX3") as double?,
        ParentY3 = input.Parameters.GetValueOrDefault("parentY3") as double?,
        ParentZ3 = input.Parameters.GetValueOrDefault("parentZ3") as double?,
        ChildBodyId = (Guid)input.Parameters["childBodyId"]!,
        ChildFeatureId = input.Parameters.GetValueOrDefault("childFeatureId") as Guid?,
        ChildElement = input.Parameters.GetValueOrDefault("childElement") as string,
        ChildItemId = input.Parameters.GetValueOrDefault("childItemId") as Guid?,
        ChildDatumId = input.Parameters.GetValueOrDefault("childDatumId") as Guid?,
        ChildMesh = input.Parameters.GetValueOrDefault("childMesh") as string,
        ChildX1 = input.Parameters.GetValueOrDefault("childX1") as double?,
        ChildY1 = input.Parameters.GetValueOrDefault("childY1") as double?,
        ChildZ1 = input.Parameters.GetValueOrDefault("childZ1") as double?,
        ChildX2 = input.Parameters.GetValueOrDefault("childX2") as double?,
        ChildY2 = input.Parameters.GetValueOrDefault("childY2") as double?,
        ChildZ2 = input.Parameters.GetValueOrDefault("childZ2") as double?,
        ChildX3 = input.Parameters.GetValueOrDefault("childX3") as double?,
        ChildY3 = input.Parameters.GetValueOrDefault("childY3") as double?,
        ChildZ3 = input.Parameters.GetValueOrDefault("childZ3") as double?,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var place = (PlaceByConnectorsCommand)command;

        var parent = document.Bodies.FirstOrDefault(body => body.Handle.Id == place.ParentBodyId);
        if (parent is null)
            return JointResults.Refused(DiagnosticCodes.GeomBodyNotFound, $"No body with id '{place.ParentBodyId}' exists in the Document.");
        var child = document.Bodies.FirstOrDefault(body => body.Handle.Id == place.ChildBodyId);
        if (child is null)
            return JointResults.Refused(DiagnosticCodes.GeomBodyNotFound, $"No body with id '{place.ChildBodyId}' exists in the Document.");
        if (parent.Handle.Id == child.Handle.Id)
            return Task.FromResult(JointResults.Invalid("PlaceByConnectors places one body on another, and the parent and the child are the same body (ADR-0194 item 4)."));

        // A tight joint gives the placement of its child, and the child of the command moves each body under it through a tight
        // joint, so the parent must not be under the child.
        if (JointTree.HolderOf(document, child.Handle.Id) is { } held)
            return JointResults.Refused(DiagnosticCodes.JointPlaced, $"The body '{child.Handle.Id}' is the child of the tight joint '{held.Id}', and the joint gives its placement (ADR-0194 item 4).");
        if (JointTree.IsAncestor([.. document.Joints.Where(joint => joint.State == JointRecord.Tight)], child.Handle.Id, parent.Handle.Id))
            return JointResults.Refused(DiagnosticCodes.JointLoop, $"The body '{parent.Handle.Id}' is under the body '{child.Handle.Id}' through tight joints, so a move of the child moves the parent too (ADR-0194 item 4).");

        var (parentConnector, parentRefusal) = JointResults.Connector(document, parent, "parent", place.ParentFeatureId, place.ParentElement, place.ParentItemId, place.ParentDatumId,
            new MeshPoints(place.ParentMesh, [place.ParentX1, place.ParentY1, place.ParentZ1, place.ParentX2, place.ParentY2, place.ParentZ2, place.ParentX3, place.ParentY3, place.ParentZ3]), sphere: false);
        if (parentRefusal is not null)
            return Task.FromResult(parentRefusal);
        var (childConnector, childRefusal) = JointResults.Connector(document, child, "child", place.ChildFeatureId, place.ChildElement, place.ChildItemId, place.ChildDatumId,
            new MeshPoints(place.ChildMesh, [place.ChildX1, place.ChildY1, place.ChildZ1, place.ChildX2, place.ChildY2, place.ChildZ2, place.ChildX3, place.ChildY3, place.ChildZ3]), sphere: false);
        if (childRefusal is not null)
            return Task.FromResult(childRefusal);

        // The placement of a fixed joint that the Document does not hold.
        var snap = new JointRecord(place.CommandId, JointRecord.Fixed, parent.Handle.Id, parentConnector!, child.Handle.Id, childConnector!, JointValue.None, null);
        var outputs = new Outputs(new Dictionary<string, object?> { ["bodyId"] = child.Handle.Id });
        return Task.FromResult(CommandHandlerResult.Success(outputs, changedBodies: JointResults.Moved(document, document.Joints, snap)));
    }
}
