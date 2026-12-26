// A kept trial of a motion: its name, its motion and the key of its result (ADR-0854, S6.1, TASK-1700).

namespace Design.Contracts.Mechanics;

/// <summary>
/// A trial that the person kept. The numbers are not here: they are in the kept result with this key, beside the project. A trial
/// whose key has no kept result is out of date.
/// </summary>
/// <param name="Id">The identifier of the trial.</param>
/// <param name="Name">The name that the person reads.</param>
/// <param name="MotionId">The motion of the trial.</param>
/// <param name="ResultKey">The key of the result: the text that <c>CalculationResult.Inputs</c> holds.</param>
public sealed record MotionTrialRecord(Guid Id, string Name, Guid MotionId, string ResultKey) : IDesignRecord;
