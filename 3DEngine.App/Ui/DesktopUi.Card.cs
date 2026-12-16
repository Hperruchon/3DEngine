using System.Numerics;
using ImGuiNET;

namespace ThreeDEngine.Desktop.Ui;

// ADR-0240 item 5 (phase R38b1, TASK-0553, the answer of the owner of 2026-12-14): the card "Status" of a body that a joint holds.
// "Status" on the ring and in the command line opens it, and a second tap closes it. The host gives its lines for each frame
// (ConstraintCard). On a landscape display the card is above the status line at the right, as the list of the hidden bodies. On a
// portrait display the ring of the thumb is at the bottom, so the card is under the path line, where the list of the hidden bodies
// opens from the path line. It closes when the selection changes or no joint holds the body.
internal sealed unsafe partial class DesktopUi
{
    // Item 5: the tool of the ring and of the command line, and the items of the card, for a test.
    public const string BodyStatusLabel = "Status";
    public const string StatusCardItem = "Status:card";

    internal static string StatusCardLineItem(int index) => $"Status:card {index}";

    private Guid? _statusBody;
    private IReadOnlyList<ConstraintCard.Line>? _statusLines;

    // Item 5: the body whose card is open, or null. The host reads it and gives the lines of the card.
    internal Guid? StatusBody => _statusBody;

    // Item 5: the lines of the card for this frame, or null.
    internal void ShowStatusCard(IReadOnlyList<ConstraintCard.Line>? lines) => _statusLines = lines;

    // Item 5: a tap on "Status" opens the card of the body, and a second tap closes it.
    // ADR-0246 item 8 (phase P25, TASK-0559): the card of a removal is in the same place, so it closes.
    private void ToggleStatus(LiveBody body)
    {
        _statusBody = _statusBody == body.Id ? null : body.Id;
        _removeCard = null;
    }

    // Item 5: the card, with the name of the body first. A line of a constraint that fails has the colour of a contact. A long line
    // wraps inside the display.
    private void StatusCard(Vector2 displaySize, Guid? selection, IReadOnlyList<LiveBody> bodies)
    {
        if (_statusBody is not { } shown || selection != shown || bodies.FirstOrDefault(body => body.Id == shown) is not { } live || !Held(live))
        {
            _statusBody = null;
            return;
        }

        if (_statusLines is not { Count: > 0 } lines)
            return;
        var title = $"{BodyStatusLabel} of {live.Name ?? $"{live.ShownKind} {live.ShownId.ToString()[..8]}"}";
        var style = ImGui.GetStyle();
        var room = displaySize.X - 32f - _inset.X - _inset.Z - (2f * style.WindowPadding.X);
        var width = Math.Min(lines.Select(line => ImGui.CalcTextSize(line.Text).X).Append(ImGui.CalcTextSize(title).X).Max(), room);
        if (Portrait(displaySize))
        {
            var top = _items.TryGetValue(PathItem, out var path) ? path.W + 4f : 16f + _inset.Y + TopBarHeight;
            ImGui.SetNextWindowPos(new Vector2(16f + _inset.X, top), ImGuiCond.Always);
        }
        else
        {
            var bottom = (_anchorsTop == float.MaxValue ? displaySize.Y - 16f - _inset.W : _anchorsTop) - 8f;
            ImGui.SetNextWindowPos(new Vector2(displaySize.X - 16f - _inset.Z, bottom), ImGuiCond.Always, new Vector2(1f, 1f));
        }
        ImGui.SetNextWindowSize(new Vector2(width + (2f * style.WindowPadding.X), 0f), ImGuiCond.Always);
        if (ImGui.Begin("##StatusCard", FixedFlags & ~ImGuiWindowFlags.NoBackground))
        {
            ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + width);
            ImGui.TextUnformatted(title);
            for (var i = 0; i < lines.Count; i++)
            {
                if (lines[i].Fails)
                    ImGui.PushStyleColor(ImGuiCol.Text, ContactColour);
                ImGui.TextUnformatted(lines[i].Text);
                if (lines[i].Fails)
                    ImGui.PopStyleColor();
                Item(StatusCardLineItem(i));
            }

            ImGui.PopTextWrapPos();
            AddWindowRectangle();
            _items[StatusCardItem] = _fixed[^1];
        }

        ImGui.End();
    }
}
