using Design.Contracts;

namespace Design.Core.Analysis;

// The long part of a calculation cannot give an answer on this device, and another device can. The run fails with this error and writes no file, so the result that is kept stays.
internal sealed class CalculationRefused(ErrorDetail error) : Exception(error.Message)
{
    public ErrorDetail Error { get; } = error;
}
