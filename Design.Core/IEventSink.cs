using Design.Contracts;

namespace Design.Core;

// Question Q4 of the codebase review of 2026-10-04 (finding E18, TASK-0140): Append must not throw for
// a record of the bus. The bus appends the events of a commit after the Document changed, so a throw
// leaves a gap in the sequence, and no code sends a reset for it. Design.Tests/EventSinkContractTests.cs
// holds each sink of the engine and of the surface to it.
public interface IEventSink : IEventLog
{
    Task Append(EventRecord record, CancellationToken ct = default);
}

// ADR-0279 item 2 (P0.251, TASK-0619; finding E19): the part of a sink that a reader can see. DocumentSession.Read gives it in
// place of the sink, so a reader cannot append an event.
public interface IEventLog
{
    IReadOnlyList<EventRecord> Snapshot();
    int Count { get; }
}
