namespace Client.App.Ui;

// ADR-0802 item 2 (row P0.289, TASK-1604): the frame of the new window holds each piece. A piece never uses another piece.
internal sealed class WindowFrame
{
    public AssemblyMarks AssemblyMarks { get; } = new();
}
