using System.Numerics;
using ImGuiNET;

namespace ThreeDEngine.Desktop.Ui;

// ADR-0246 items 8 and 9 (phase P25, TASK-0559, the answers of the owner of 2026-12-15): the removal of a body in the window. "Remove"
// on the ring and in the command line removes a body with no dependant at once. For a body with dependants the host opens the card
// of the removal: the name of the body, the dependants that become unresolved, and "Remove", "Remove with its joints" and
// "Cancel". The card is where the status card is, and it closes when the selection changes. The structure view lists each
// unresolved dependant under the bodies, with "Remove" on a dependant that a command removes.
internal sealed unsafe partial class DesktopUi
{
    public const string RemoveBodyLabel = "Remove";
    public const string RemoveWithJointsLabel = "Remove with its joints";
    public const string CancelRemoveLabel = "Cancel";
    public const string RemoveCardItem = "Remove:card";
    public const string BecomeUnresolvedText = "These become unresolved:";
    public const string UnresolvedTitle = "Unresolved";

    // Item 8: the most lines of dependants on the card; more give "and n more".
    public const int RemoveCardLines = 8;

    internal static string RemoveCardLineItem(int index) => $"Remove:card {index}";

    internal static string RemoveCardButtonItem(string label) => $"Remove:card:{label}";

    internal static string UnresolvedRowItem(int index) => $"Unresolved {index}";

    internal static string UnresolvedRemoveItem(int index) => $"Unresolved:remove {index}";

    private (Guid Body, IReadOnlyList<string> Lines, bool Joints)? _removeCard;
    private IReadOnlyList<UnresolvedRow> _unresolved = [];

    // Item 8: the card of the removal that shows, or null.
    internal (Guid Body, IReadOnlyList<string> Lines, bool Joints)? RemoveCard => _removeCard;

    // Item 8: the host opens the card with the words of each dependant, and true when a joint goes with "Remove with its joints".
    // The status card is in the same place, so it closes.
    internal void ShowRemoveCard(Guid body, IReadOnlyList<string> lines, bool joints)
    {
        _removeCard = (body, lines, joints);
        _statusBody = null;
    }

    internal void CloseRemoveCard() => _removeCard = null;

    // Item 9: the unresolved dependants of the Document, for the rows of the structure view.
    internal void ShowUnresolved(IReadOnlyList<UnresolvedRow>? rows) => _unresolved = rows ?? [];

    // Item 8: the card, in the place of the status card. Each button gives its action and closes the card.
    private void RemoveCardWindow(Vector2 displaySize, Guid? selection, IReadOnlyList<LiveBody> bodies)
    {
        if (_removeCard is not { } card || selection != card.Body || bodies.FirstOrDefault(body => body.Id == card.Body) is not { } live)
        {
            _removeCard = null;
            return;
        }

        var title = $"{RemoveBodyLabel} {live.Name ?? $"{live.ShownKind} {live.ShownId.ToString()[..8]}"}?";
        var lines = card.Lines.Take(RemoveCardLines).ToList();
        if (card.Lines.Count > RemoveCardLines)
            lines.Add($"and {card.Lines.Count - RemoveCardLines} more");
        var style = ImGui.GetStyle();
        var room = displaySize.X - 32f - _inset.X - _inset.Z - (2f * style.WindowPadding.X);
        var buttons = ButtonWidth(RemoveBodyLabel) + (card.Joints ? ButtonWidth(RemoveWithJointsLabel) : 0f) + ButtonWidth(CancelRemoveLabel) + (2f * style.ItemSpacing.X);
        var width = Math.Min(lines.Select(line => ImGui.CalcTextSize(line).X).Append(ImGui.CalcTextSize(title).X).Append(ImGui.CalcTextSize(BecomeUnresolvedText).X).Append(buttons).Max(), room);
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
        if (ImGui.Begin("##RemoveCard", FixedFlags & ~ImGuiWindowFlags.NoBackground))
        {
            ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + width);
            ImGui.TextUnformatted(title);
            ImGui.PushStyleColor(ImGuiCol.Text, ImGui.GetStyle().Colors[(int)ImGuiCol.TextDisabled]);
            ImGui.TextUnformatted(BecomeUnresolvedText);
            ImGui.PopStyleColor();
            for (var i = 0; i < lines.Count; i++)
            {
                ImGui.TextUnformatted(lines[i]);
                Item(RemoveCardLineItem(i));
            }

            ImGui.PopTextWrapPos();
            ImGui.Spacing();
            if (ImGui.Button($"{RemoveBodyLabel}##removeCard"))
                Confirm(card.Body, false);
            Item(RemoveCardButtonItem(RemoveBodyLabel));
            if (card.Joints)
            {
                SameLineIfFits(ButtonWidth(RemoveWithJointsLabel));
                if (ImGui.Button($"{RemoveWithJointsLabel}##removeCard"))
                    Confirm(card.Body, true);
                Item(RemoveCardButtonItem(RemoveWithJointsLabel));
            }

            SameLineIfFits(ButtonWidth(CancelRemoveLabel));
            if (ImGui.Button($"{CancelRemoveLabel}##removeCard"))
                _removeCard = null;
            Item(RemoveCardButtonItem(CancelRemoveLabel));
            AddWindowRectangle();
            _items[RemoveCardItem] = _fixed[^1];
        }

        ImGui.End();
    }

    private void Confirm(Guid body, bool withJoints)
    {
        _actions.Add(new ConfirmRemoveAction(body, withJoints));
        _removeCard = null;
    }

    // Item 9: the unresolved dependants under the rows of the bodies, each in the colour of a failed state, with "Remove" when a
    // command removes it. A datum and a sketch have no button: they keep their last place.
    private void UnresolvedRows()
    {
        if (_unresolved.Count == 0)
            return;
        ImGui.Spacing();
        ImGui.PushStyleColor(ImGuiCol.Text, ImGui.GetStyle().Colors[(int)ImGuiCol.TextDisabled]);
        ImGui.TextUnformatted(UnresolvedTitle);
        ImGui.PopStyleColor();
        Item(UnresolvedTitle);
        // The text of a row is cut with "..." so that the button stays on its line, at the right of the column.
        var button = ButtonWidth(RemoveBodyLabel);
        for (var i = 0; i < _unresolved.Count; i++)
        {
            var row = _unresolved[i];
            var right = ImGui.GetCursorPosX() + ImGui.GetContentRegionAvail().X;
            var room = row.Removable ? ImGui.GetContentRegionAvail().X - button - ImGui.GetStyle().ItemSpacing.X : ImGui.GetContentRegionAvail().X;
            if (row.Removable)
                ImGui.AlignTextToFramePadding();
            ImGui.PushStyleColor(ImGuiCol.Text, FailedColour);
            ImGui.TextUnformatted(Fit(row.Text, Math.Max(room, 48f)));
            ImGui.PopStyleColor();
            Item(UnresolvedRowItem(i));
            if (!row.Removable)
                continue;
            ImGui.SameLine(right - button);
            if (ImGui.Button($"{RemoveBodyLabel}##unresolved{i}"))
                _actions.Add(new RemoveDependantAction(row.Entry));
            Item(UnresolvedRemoveItem(i));
        }
    }
}
