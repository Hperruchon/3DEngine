namespace Client.App.Ui;

// ADR-0802 item 2 (row P0.289, TASK-1604): the frame of the new window holds each piece. A piece never uses another piece.
internal sealed class WindowFrame(WindowTexts texts)
{
    // The texts of the language of the person.
    public WindowTexts Texts { get; } = texts;

    public AssemblyMarks AssemblyMarks { get; } = new();

    public BendingTool BendingTool { get; } = new();

    // ADR-0601 (row B2.3, TASK-1202).
    public AnswerCard AnswerCard { get; } = new(texts);

    // Row P0.502 (TASK-0665).
    public KeptWork KeptWork { get; } = new(texts);

    public SaveNotice SaveNotice { get; } = new(texts);
}
