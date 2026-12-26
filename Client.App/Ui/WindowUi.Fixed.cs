using System.Numerics;
using ImGuiNET;

namespace Client.App.Ui;

// The rectangles of the fixed windows, and the state of the session. The bars of the window are pieces since row B2.7 (TASK-0672).
internal sealed unsafe partial class WindowUi
{
    private const ImGuiWindowFlags FixedFlags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoMove
        | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoBackground
        | ImGuiWindowFlags.NoFocusOnAppearing;

    // The top of the row of the anchors in this frame, which the portrait ring stays above (V136). ADR-0093 (TASK-0304): the
    // top bar is a fixed window too, so the ring reads this field and not the lowest top of the fixed windows.
    private float _anchorsTop = float.MaxValue;

    // ADR-0127 items 1 to 3: the state of the session that the host gives for each frame.
    private SessionStatus _status = new(null, null);

    public void ShowStatus(SessionStatus status) => _status = status;

    private void AddWindowRectangle()
    {
        var (position, size) = (ImGui.GetWindowPos(), ImGui.GetWindowSize());
        _fixed.Add(new Vector4(position.X, position.Y, position.X + size.X, position.Y + size.Y));
    }
}
