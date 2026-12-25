using System.Numerics;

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

    // Annex 4, "Window" (row B1.6, TASK-0669): the function of a gap, and the counts of the check of the gaps.
    public FunctionTool FunctionTool { get; } = new();

    public CheckList CheckList { get; } = new(texts);

    // Free is the part of the display that no control covers, or null for a display with no scene. The list goes under a panel that is in it.
    public void DrawFits(bool scene, Vector4? free, IReadOnlyList<Vector4> panels, Vector2 display, Vector4 inset, float least, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        var bottom = display.Y - inset.W - 8f;
        if (free is { } room)
        {
            foreach (var panel in panels.Where(panel => panel.X < room.Z && panel.Z > room.X).OrderBy(panel => panel.Y).Where(panel => panel.Y < room.Y + CheckList.LeastHeight && panel.W > room.Y))
                room.Y = panel.W + 8f;
            free = room.Y + CheckList.LeastHeight < bottom ? room : null;
        }

        CheckList.Draw(scene ? free : null, bottom, least, actions, items);
        FunctionTool.Draw(scene, display, inset, least, actions, items);
    }
}
