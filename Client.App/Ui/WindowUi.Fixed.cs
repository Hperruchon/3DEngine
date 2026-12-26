using System.Numerics;
using ImGuiNET;

namespace Client.App.Ui;

// The rectangles of the fixed windows, and the state of the session. The bars of the window are pieces since row B2.7 (TASK-0672).
internal sealed unsafe partial class WindowUi
{
    // size-anchor of the design system: the round fixed controls, 48 pixels, at least the 44 of ADR-0027 item 6.
    public const float AnchorSize = 48f;

    private const ImGuiWindowFlags FixedFlags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoMove
        | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoBackground
        | ImGuiWindowFlags.NoFocusOnAppearing;

    // The top of the row of the anchors in this frame, which the portrait ring stays above (V136). ADR-0093 (TASK-0304): the
    // top bar is a fixed window too, so the ring reads this field and not the lowest top of the fixed windows.
    private float _anchorsTop = float.MaxValue;

    // ADR-0093 item 1: the item of the top bar, and the height that it takes above the panel.
    public const string TitleItem = "Title";

    // ADR-0127 items 1 to 3: the state of the session that the host gives for each frame.
    private SessionStatus _status = new(null, null);

    public void ShowStatus(SessionStatus status) => _status = status;

    private void AddWindowRectangle()
    {
        var (position, size) = (ImGui.GetWindowPos(), ImGui.GetWindowSize());
        _fixed.Add(new Vector4(position.X, position.Y, position.X + size.X, position.Y + size.Y));
    }
}
