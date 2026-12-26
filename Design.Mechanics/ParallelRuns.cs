using System.Runtime.ExceptionServices;

namespace Design.Mechanics;

// The one place of the calculation that uses more than one processor (ADR-0811). Each run is serial and has its number, from 0. Its result goes to the place of its
// number, so the order in which the runs end changes nothing. The caller adds the results in the order of the numbers, after the last run.
public static class ParallelRuns
{
    // workers  how many runs go at the same time. It changes the time, and no result.
    // run      reads what all the runs share and writes to nothing of it. It draws no random number from a common row, and it makes its own SolidStep: that one keeps
    //          the names of the parts of its last fault. A run that somebody stops comes out as a stop, as in serial code.
    public static T[] Of<T>(int count, int workers, Func<int, T> run)
    {
        if (count < 0 || workers < 1)
            throw new ArgumentException("There are 0 runs or more, and 1 worker or more.");
        var results = new T[count];
        try
        {
            Parallel.For(0, count, new ParallelOptions { MaxDegreeOfParallelism = workers }, number => results[number] = run(number));
        }
        catch (AggregateException all) when (all.InnerExceptions.All(one => one is OperationCanceledException))
        {
            ExceptionDispatchInfo.Throw(all.InnerExceptions[0]);
        }

        return results;
    }
}
