using System.Runtime.ExceptionServices;

namespace Design.Core.Features;

// ADR-0822 (R-0106, TASK-1653): a walk from a body back to its first step calls itself one time for each step, and each step then works on the answer of
// the step before it. A long chain filled the stack, and .NET stopped the program. This walk continues on the stack of a new thread after each
// 32 steps, and the thread that waits must hold no lock that a step takes. So the memory of the computer is the only limit, and each answer stays the same.
internal static class DeepWalk
{
    // The steps on one stack. The other steps are on the stacks of the threads that wait.
    private const int Most = 32;

    private const int StackSize = 2 * 1024 * 1024;

    [ThreadStatic]
    private static int depth;

    // The answer of the walk for one step. The lambda is static, so a step makes no object for it.
    public static T Step<TInput, T>(TInput input, Func<TInput, T> walk)
    {
        if (depth >= Most)
            return OnNewStack(input, walk);
        depth++;
        try
        {
            return walk(input);
        }
        finally
        {
            depth--;
        }
    }

    private static T OnNewStack<TInput, T>(TInput input, Func<TInput, T> walk)
    {
        var answer = default(T)!;
        ExceptionDispatchInfo? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                answer = Step(input, walk);
            }
            catch (Exception ex)
            {
                error = ExceptionDispatchInfo.Capture(ex);
            }
        }, StackSize)
        { IsBackground = true };
        thread.Start();
        thread.Join();
        error?.Throw();
        return answer;
    }
}
