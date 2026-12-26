using Design.Contracts;
using Design.Core.ShapeSteps;

namespace Design.Core;

// ADR-0192 (phase K25, TASK-0478): the live bodies in the order of the log, the place in Document.Log of the command that
// made each one (ADR-0192 item 1). Document.Bodies gives the values of a .NET Dictionary, whose order changes when a command
// removes a record and the next record takes its free place, so each answer that lists the bodies takes this order.
public static class LogOrder
{
    // Each live body in the order of the command that made it. The identifier of a body is the identifier of its command
    // (ADR-0012 §4), and the log holds each command once.
    public static IReadOnlyList<BodyRecord> Bodies(IDocumentView document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var live = document.Bodies.ToDictionary(body => body.Handle.Id);
        var bodies = new List<BodyRecord>(live.Count);
        foreach (var entry in document.Log)
        {
            if (live.Remove(entry.Command.CommandId, out var body))
                bodies.Add(body);
        }

        // No body has another handle today; such a body still comes, after the others, in the order of its identifier.
        bodies.AddRange(live.Values.OrderBy(body => body.Handle.Id));
        return bodies;
    }

    // Row B5.3 (TASK-0685): the number of each body that a step makes from no other body, in the order of the log from 1. A part with no name
    // shows this number. A step that is undone and a part that is removed keep their number, so no other part takes it.
    public static IReadOnlyDictionary<Guid, int> PartNumbers(IDocumentView document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var numbers = new Dictionary<Guid, int>();
        foreach (var entry in document.Log)
        {
            if (ShapeStepList.Of(entry.Command) is not { Operands.Count: 0 } step)
                continue;
            foreach (var body in step.Copies.Prepend(entry.Command.CommandId))
                numbers.TryAdd(body, numbers.Count + 1);
        }

        return numbers;
    }
}
