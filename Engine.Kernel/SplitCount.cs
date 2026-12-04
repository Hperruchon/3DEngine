namespace Engine.Kernel;

// ADR-0206 item 3 (phase K24, TASK-0493): the most splits that one boolean of the pair check may do, and the splits that it did.
public sealed class SplitCount(long most)
{
    public long Most { get; } = most;

    public long Used { get; internal set; }
}

// ADR-0206 item 3: a boolean with a limit passed the most splits of its SplitCount, and its walk stopped.
public sealed class SplitLimitException : Exception
{
    public SplitLimitException()
        : base("The boolean passed the most splits that its count gives.")
    {
    }

    public SplitLimitException(string message)
        : base(message)
    {
    }

    public SplitLimitException(string message, Exception inner)
        : base(message, inner)
    {
    }
}
