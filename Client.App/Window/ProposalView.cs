using System.Numerics;
using Design.Core.Preview;
using ImGuiNET;

namespace Client.App.Ui;

// Row B2.13 (TASK-0680; screens.md 2.4): what a waiting proposal changes, before and after, on the parts. The scene draws the new
// shapes in amber (ProposalPreview); this piece holds the view that the person chose. PreviewTexts gives the words.
internal sealed class ProposalView(WindowTexts texts)
{
    public static string GoesItem(Guid body) => $"Preview:goes:{body}";

    private PreviewMode _mode = PreviewMode.Both;
    private Guid? _seen;
    private IReadOnlyList<(Guid Body, Vector2 At)> _going = [];

    // The preview that the host calculated last, or null.
    public PreviewCard? Card { get; private set; }

    // True while the card of the proposal shows. The scene shows both states when the switch is not there.
    public bool Open { get; set; }

    public PreviewMode Mode
    {
        get => Open ? _mode : PreviewMode.Both;
        set => _mode = value;
    }

    // Another proposal starts with both states.
    public void Show(PreviewCard? card)
    {
        Card = card;
        if (card is not null && card.Proposal != _seen)
            (_seen, _mode) = (card.Proposal, PreviewMode.Both);
    }

    // The place of each part that goes, on the screen.
    public void ShowGoing(IReadOnlyList<(Guid Body, Vector2 At)>? going) => _going = going ?? [];

    // The word « part » over each part that goes, clear of the cards.
    public void DrawGoing(IReadOnlyList<Vector4> obstacles, IDictionary<string, Vector4> items)
    {
        if (Card is not { Bodies.Removed: { Count: > 0 } removed } || Mode != PreviewMode.Both)
            return;
        var list = ImGui.GetBackgroundDrawList();
        var word = texts.Get("preview.goes");
        ImGui.PushFont(Theme.LabelFont);
        var size = ImGui.CalcTextSize(word);
        foreach (var (body, at) in _going.Where(going => removed.Any(record => record.Handle.Id == going.Body)))
        {
            var corner = new Vector2(at.X - (size.X / 2f), at.Y - 6f - size.Y);
            corner.Y = Theme.FreeHeight(corner, size, obstacles);
            list.AddRectFilled(corner - new Vector2(6f, 2f), corner + size + new Vector2(6f, 2f), Theme.Plate(0.8f), 6f);
            list.AddText(corner, Theme.Amber, word);
            items[GoesItem(body)] = new Vector4(corner.X, corner.Y, corner.X + size.X, corner.Y + size.Y);
        }

        ImGui.PopFont();
    }
}
