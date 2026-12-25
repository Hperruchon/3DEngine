using System.Globalization;
using System.Numerics;
using ImGuiNET;

namespace Client.App.Ui;

// ADR-0246 item 8 (phase P25, TASK-0559), a piece of the window since row B2.8 (TASK-0673): the question before a part goes that other
// things use. It names each thing that loses its part. A part that nothing uses goes at once and has no question.
internal sealed class RemoveCard(WindowTexts texts)
{
    // The most lines on the card; more give "and n more".
    public const int MostLines = 8;

    // The name of the command that removes the selected part.
    public const string Label = "tool.remove";

    public const string CardItem = "Remove:card", RemoveItem = "Remove:card:remove", WithJointsItem = "Remove:card:joints", CancelItem = "Remove:card:cancel";

    private const float Width = 380f;

    // The rows of the things that lost their part, for the list of the parts (item 9).
    public IReadOnlyList<UnresolvedRow> Unresolved { get; private set; } = [];

    // The question that shows, or null. Joints is true when the joints of the part can go with it.
    public (Guid Body, IReadOnlyList<string> Lines, bool Joints)? Shown { get; private set; }

    public static string LineItem(int index) => $"{CardItem} {index}";

    public void Ask(Guid body, IReadOnlyList<string> lines, bool joints) => Shown = (body, lines, joints);

    public void ShowUnresolved(IReadOnlyList<UnresolvedRow>? rows) => Unresolved = rows ?? [];

    // The card at the bottom of a phone and at the right of a wide display, over the bars. Selected is the selected body, or null when another
    // answer has the place: the question then goes away. It gives the rectangle of the card, or null.
    public Vector4? Draw(LiveBody? selected, Vector2 display, Vector4 inset, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        if (Shown is not { } shown || selected is null || selected.Id != shown.Body)
        {
            Shown = null;
            return null;
        }

        var phone = Theme.Small(display);
        var padding = ImGui.GetStyle().WindowPadding.X;
        var width = Math.Min(Width, display.X - inset.X - inset.Z - 16f);
        ImGui.SetNextWindowPos(phone ? new Vector2(display.X / 2f, display.Y - inset.W - 8f) : new Vector2(display.X - inset.Z - 16f, display.Y - inset.W - 16f), ImGuiCond.Always, phone ? new Vector2(0.5f, 1f) : Vector2.One);
        ImGui.SetNextWindowSizeConstraints(new Vector2(width, 0f), new Vector2(width, display.Y - inset.Y - inset.W - 16f));
        ImGui.SetNextWindowBgAlpha(1f);
        ImGui.PushStyleColor(ImGuiCol.Border, Theme.Accent);
        Vector4? box = null;
        if (ImGui.Begin("##RemoveCard", ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.AlwaysAutoResize))
        {
            ImGui.PushTextWrapPos(width - padding);
            ImGui.TextUnformatted(string.Format(CultureInfo.CurrentUICulture, texts.Get("remove.question"), selected.Name ?? $"{selected.ShownKind} {selected.ShownId.ToString()[..8]}"));
            ImGui.PushStyleColor(ImGuiCol.Text, Theme.Quiet);
            ImGui.TextUnformatted(texts.Get("remove.lost"));
            ImGui.PopStyleColor();
            var most = shown.Lines.Count > MostLines ? MostLines : shown.Lines.Count;
            for (var i = 0; i < most; i++)
            {
                ImGui.TextUnformatted(shown.Lines[i]);
                items[LineItem(i)] = Last();
            }

            if (shown.Lines.Count > most)
                ImGui.TextUnformatted(string.Format(CultureInfo.CurrentUICulture, texts.Get("gaps.more"), shown.Lines.Count - most));
            ImGui.PopTextWrapPos();
            ImGui.Spacing();
            var size = new Vector2(width - (2f * padding), phone ? Theme.Finger : Theme.Pointer);
            bool Taken(string item, string text)
            {
                var taken = ImGui.Button($"{texts.Get(text)}##{item}", size);
                items[item] = Last();
                return taken;
            }

            var removes = Taken(RemoveItem, "remove.remove");
            var joints = shown.Joints && Taken(WithJointsItem, "remove.with-joints");
            if (removes || joints)
                actions.Add(new ConfirmRemoveAction(shown.Body, joints));
            if (Taken(CancelItem, "remove.cancel") || removes || joints)
                Shown = null;
            var (corner, extent) = (ImGui.GetWindowPos(), ImGui.GetWindowSize());
            items[CardItem] = new Vector4(corner.X, corner.Y, corner.X + extent.X, corner.Y + extent.Y);
            box = items[CardItem];
        }

        ImGui.End();
        ImGui.PopStyleColor();
        return box;
    }

    private static Vector4 Last()
    {
        var (low, high) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        return new Vector4(low.X, low.Y, high.X, high.Y);
    }
}
