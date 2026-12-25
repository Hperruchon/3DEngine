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

    // The lines of the outlines of the parts that go one into the other (ADR-0309 item 5).
    private const float CollisionWidth = 2f;

    private IReadOnlyList<(Vector2 A, Vector2 B)> _collisions = [];

    // The number of lines of collisions that the last frame drew, for a test.
    internal int CollisionLinesDrawn { get; private set; }

    public void ShowCollisions(IReadOnlyList<(Vector2 A, Vector2 B)>? lines) => _collisions = lines ?? [];

    public void ShowScrews(IReadOnlyList<(Vector2 A, Vector2 B)>? lines) => _screwLines = lines ?? [];

    // The ink of a screw is the ink of the marks of the constraints: the accent.
    public void Draw(bool shown)
    {
        ScrewLinesDrawn = 0;
        var list = ImGui.GetBackgroundDrawList();
        // A collision is an answer and not a mark, so the switch does not hide it.
        foreach (var (a, b) in _collisions)
            Theme.Cased(list, a, b, Theme.Refused, CollisionWidth);
        CollisionLinesDrawn = _collisions.Count;
        if (!shown)
            return;
        foreach (var (a, b) in _screwLines)
            Theme.Cased(list, a, b, Theme.Accent, ScrewWidth);
        ScrewLinesDrawn = _screwLines.Count;
    }
}
