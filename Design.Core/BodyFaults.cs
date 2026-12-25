using Design.Contracts;

namespace Design.Core;

// ADR-0401 item 1 (P0.501, TASK-0807): the two kinds of fault of a body. A rebuild that failed gives a body its own fault: nobody knows its
// present solid. A step that makes a body from such a body gives the new body W-GEOM-OPERAND-FAULTED: its triangles are older than the
// design. The owned kernel builds the solid of the new body from the log, or it says that it cannot.
public static class BodyFaults
{
    // The fault of the body itself. A command and the owned kernel ask for this one, so a project that holds a step on the new body still opens.
    public static BodyFault? OwnFault(this BodyRecord body)
    {
        ArgumentNullException.ThrowIfNull(body);
        return Own(body.Fault);
    }

    // The same for a client, which knows the fault of a body and not its record.
    public static BodyFault? Own(BodyFault? fault) => fault?.Code == DiagnosticCodes.GeomOperandFaulted ? null : fault;

    // The fault that a step gives to the body that it makes from this one, or null.
    public static BodyFault? Kept(BodyRecord body)
    {
        ArgumentNullException.ThrowIfNull(body);
        return body.OwnFault() is { } own
            ? new BodyFault(DiagnosticCodes.GeomOperandFaulted, $"A step made this body from the body '{body.Handle.Id}', which had a fault, so its triangles are older than the design. {own.Message}")
            : body.Fault;
    }
}
