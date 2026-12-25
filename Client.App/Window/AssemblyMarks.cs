using System.Numerics;
using ImGuiNET;

namespace Client.App.Ui;

// ADR-0257 (row R51, TASK-0573): the lines of the screws over the view. The switch "Constraints" shows and hides them with the
// marks of the constraints, because both are marks of the assembly.
// ADR-0802 item 7 (row P0.289, TASK-1604): the first piece of the new window.
internal sealed class AssemblyMarks
{
    private const float ScrewWidth = 1.5f;

    private IReadOnlyList<(Vector2 A, Vector2 B)> _screwLines = [];

    // The number of lines of screws that the last frame drew, for a test.
    internal int ScrewLinesDrawn { get; private set; }

    public void ShowScrews(IReadOnlyList<(Vector2 A, Vector2 B)>? lines) => _screwLines = lines ?? [];

    // The ink of a screw is the ink of the marks of the constraints.
    public void Draw(bool shown)
    {
        ScrewLinesDrawn = 0;
        if (!shown)
            return;
        var list = ImGui.GetBackgroundDrawList();
        foreach (var (a, b) in _screwLines)
            WindowUi.Cased(list, a, b, WindowUi.ConstraintColour, ScrewWidth);
        ScrewLinesDrawn = _screwLines.Count;
    }
}
