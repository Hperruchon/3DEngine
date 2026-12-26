using System.Numerics;
using Client.Core.Models;
using Design.Core.Commands;
using Design.Core.Queries;
using ImGuiNET;

namespace Client.App.Ui;

// Row B6.4 (TASK-0689): the ribs of the choice over the view, before « Créer ». They are lines of the client (ADR-0007): only the sides that
// the eye sees.
internal sealed class RepeatTool
{
    private const float Width = 1.5f;

    // Above this count of ribs, only their tops, their floors or one side of each hole draw.
    private const int MostWhole = 100;

    private IReadOnlyList<(Vector2 A, Vector2 B)> _lines = [];

    // The number of lines of the last frame, for a test.
    internal int Drawn { get; private set; }

    public void Show(RepeatTrial? trial, Camera camera, double width, double height)
    {
        if (trial is not { Ribs.Count: > 0 })
        {
            _lines = [];
            return;
        }

        _lines = [.. trial.Ribs.Where(face => (trial.Copies <= MostWhole || RepeatTrial.IsTop(face) || (trial.Shape == RepeatShapeCommand.Hole && face.Reference.Element.EndsWith("/side-a", StringComparison.Ordinal))) && FaceOverlay.Seen(face, camera)).SelectMany(face => FaceOverlay.Of(face.Outline, camera, width, height))];
    }

    public void Draw()
    {
        var list = ImGui.GetBackgroundDrawList();
        foreach (var (a, b) in _lines)
            Theme.Cased(list, a, b, Theme.Accent, Width);
        Drawn = _lines.Count;
    }
}
