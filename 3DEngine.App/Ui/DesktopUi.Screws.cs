using System.Numerics;
using ImGuiNET;

namespace ThreeDEngine.Desktop.Ui;

// ADR-0257 (row R51, TASK-0573): the lines of the screws over the view. The switch "Constraints" shows and hides them with the
// marks of the constraints, because both are marks of the assembly.
internal sealed partial class DesktopUi
{
    private IReadOnlyList<(Vector2 A, Vector2 B)> _screwLines = [];

    // The number of lines of screws that the last frame drew, for a test.
    internal int ScrewLinesDrawn { get; private set; }

    // The ink of a screw: the ink of the marks of the constraints.
    internal const uint ScrewColour = ConstraintColour;
    private const float ScrewWidth = 1.5f;

    public void ShowScrews(IReadOnlyList<(Vector2 A, Vector2 B)>? lines) => _screwLines = lines ?? [];

    private void ScrewPicture()
    {
        ScrewLinesDrawn = 0;
        if (!_constraintMarks)
            return;
        var list = ImGui.GetBackgroundDrawList();
        foreach (var (a, b) in _screwLines)
            Cased(list, a, b, ScrewColour, ScrewWidth);
        ScrewLinesDrawn = _screwLines.Count;
    }
}
