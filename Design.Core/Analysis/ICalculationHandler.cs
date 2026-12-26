using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core.Persistence;

namespace Design.Core.Analysis;

// ADR-0605 item 1 (row B2.2, TASK-1206): the handler of a query that has a long form. CalculationRunner runs it.
//
// Begin runs in the serial section of the session, as the first part of ISplitQueryHandler (ADR-0276): it copies what the calculation
// needs, and gives each number that the calculation reads to CalculationInputs. The work runs later on another thread and reads only
// that copy: no Document and no backend.
public interface ICalculationHandler
{
    CalculationStart Begin(Query query, Document document, IGeometryBackend backend, CancellationToken ct);
}

// The answer of Begin: a plan, or the reason why the calculation cannot start. The session writes the version of the Document.
public sealed record CalculationStart(CalculationPlan? Plan, ErrorDetail? Refusal)
{
    public long Version { get; init; }
}

// KeepAs is the name of the file in the store of results, or null for a result that no file keeps (ADR-0605 item 5).
public sealed record CalculationPlan(CalculationInputs Inputs, string? KeepAs, Func<CalculationProgress, CancellationToken, CalculationAnswer> Work)
{
    // The code that NotSaved of the run starts with, or null for a calculation that has no code of its own.
    public string? NotSavedCode { get; init; }
}

// What the work tells while it runs: the percent, and the part of the answer that is complete. The call throws when a client stopped
// the run, so a work that reports often also stops fast.
public delegate void CalculationProgress(double percent, CalculationAnswer? partial = null);

// Gives the start of a calculation for the design of this moment: the session of the person, or the fork of an agent.
public delegate Task<CalculationStart> CalculationSource(Query query, CancellationToken ct);
