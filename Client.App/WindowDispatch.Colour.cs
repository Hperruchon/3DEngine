using System.Numerics;
using Client.App.Ui;
using Design.Core.Commands;
using Design.Core.Queries;

namespace Client.App;

// Row B18.3: the card « Couleur » and the view « Couleurs ».
internal sealed partial class WindowDispatch
{
    private ((object Session, long Version) Key, IReadOnlyList<LookEntry> Looks)? _looks;

    // The card of the last frame, and the one that the parts already left.
    private Vector4? _colourLast, _colourLeft;

    private ColourCard ColourCard => _ui.Pieces.ColourCard;

    // Each frame: the view follows the parts, and the card the part in the hand.
    public void ShowColours(long version)
    {
        _ui.Pieces.PartPalette.Follow(_scene.LiveBodies.Select(body => body.Id));
        ClearOfColour();
        if (!ColourCard.Open)
            return;
        if (_scene.LiveBodies.Count == 0 || _ui.Commands.SketchActive)
        {
            ColourCard.Open = false;
            return;
        }

        var key = ((object)_host.Session, version);
        if (_looks is not { } read || read.Key != key)
            _looks = (key, _host.Session.Query<LooksInfo>(new GetLooksQuery()).GetAwaiter().GetResult().Result?.Looks ?? []);
        ColourCard.Show(_scene.LiveBodies.FirstOrDefault(live => live.Id == Selection) is { } body && LookOf(body.Id) is { } look && Alike(look) is var alike
            ? new(body.Label, look, alike.Count, alike.All(other => (other.From, other.Colour, other.Texture) == (look.From, look.Colour, look.Texture)), body.Fault is not null)
            : null);
    }

    // On a small display the card would hide the parts: they go to the free part when it opens, when it grows and when it closes.
    private void ClearOfColour()
    {
        var (card, before) = (ColourCard.Rectangle, _colourLast);
        _colourLast = card;
        if (card != before || (card is null ? _colourLeft is null : card.Value.Y > (_colourLeft?.Y ?? float.MaxValue) - 8f) || !ColourCard.Crowds)
            return;
        _colourLeft = card;
        FrameBodies();
    }

    private LookEntry? LookOf(Guid body) => _looks?.Looks.FirstOrDefault(look => look.BodyId == body);

    // The other parts of the same source, with the source.
    private List<LookEntry> Alike(LookEntry look)
        => [.. _looks!.Value.Looks.Where(other => other.BodyId != look.BodyId && (other.Source ?? other.BodyId) == (look.Source ?? look.BodyId))];

    private void OpenColour()
    {
        EndArms();
        _ui.Pieces.NumberPad.End(null);
        CameraLight.Open = false;
        ColourCard.Open = true;
    }

    // No colour: the part goes back to the colour of its material.
    private void ChooseColour(string? colour)
    {
        if (Selection is not { } body)
            return;
        var view = _ui.Pieces.PartPalette.Shown;
        _ui.Pieces.PartPalette.Shown = false;
        _line.Text = SendLooks([body], colour, null) ?? (view ? WindowTexts.Say("colour.view-off") : null);
    }

    private void CopyColour()
    {
        if (Selection is not { } body || LookOf(body) is not { } look)
            return;
        var alike = Alike(look);
        _line.Text = SendLooks([.. alike.Select(other => other.BodyId)], look.Colour, look.Texture) ?? WindowTexts.Say("colour.copied", alike.Count + 1);
    }

    // One undo for all the parts. Null when it applied.
    private string? SendLooks(IReadOnlyList<Guid> bodies, string? colour, string? texture)
    {
        var group = Guid.NewGuid();
        return SendLid([.. bodies.Select(body => new SetBodyLookCommand { CommandId = Guid.NewGuid(), GroupId = group, BodyId = body, Colour = colour, Texture = texture })], "step.set-body-look");
    }
}
