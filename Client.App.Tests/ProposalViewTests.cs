using System.Globalization;
using Client.App.Ui;

namespace Client.App.Tests;

// Row B2.13 (TASK-0680; screens.md 2.4): the view of a proposal, before, after or both.
public sealed class ProposalViewTests
{
    private static PreviewCard Card(Guid proposal) => new(proposal, 0, true, null, null, null, null, [], [], [], [], 0);

    [Fact]
    public void Another_Proposal_Starts_With_Both_States()
    {
        var view = new ProposalView(WindowTexts.Of(new CultureInfo("fr"))) { Open = true };
        var first = Card(Guid.NewGuid());
        view.Show(first);
        view.Mode = PreviewMode.Before;

        // The same proposal keeps the view of the person after a new calculation.
        view.Show(first with { });
        Assert.Equal(PreviewMode.Before, view.Mode);

        view.Show(Card(Guid.NewGuid()));
        Assert.Equal(PreviewMode.Both, view.Mode);
    }

    // The switch is on the card. With the card folded, nobody can see that only one state shows, so the scene shows both.
    [Fact]
    public void A_Folded_Card_Shows_Both_States()
    {
        var view = new ProposalView(WindowTexts.Of(new CultureInfo("fr"))) { Open = true };
        view.Show(Card(Guid.NewGuid()));
        view.Mode = PreviewMode.After;
        view.Open = false;
        Assert.Equal(PreviewMode.Both, view.Mode);

        view.Open = true;
        Assert.Equal(PreviewMode.After, view.Mode);
    }
}
