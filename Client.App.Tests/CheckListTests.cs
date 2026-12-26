using System.Globalization;
using Client.App.Ui;
using Design.Core.Commands;

namespace Client.App.Tests;

// Annex 4, "Window" (row B1.6, TASK-0669): the three counts, and the words that never say more than the check of the gaps says.
[Collection(DearImGui.Collection)]
public sealed class CheckListTests
{
    public CheckListTests() => CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr");

    // The good count is green only when the check ended, has a line, and has nothing refused and nothing not verified.
    [Theory]
    [InlineData(true, true, "g", true)]
    [InlineData(true, true, "ggg", true)]
    [InlineData(true, true, "gr", false)]
    [InlineData(true, true, "gn", false)]
    [InlineData(true, true, "", false)]
    [InlineData(true, false, "g", false)]
    [InlineData(false, true, "g", false)]
    public void Green_Is_Only_For_A_Check_With_Nothing_But_Good(bool current, bool whole, string signs, bool green)
        => Assert.Equal(green, new CheckList.State(current, whole, [.. signs.Select(sign => new CheckList.Row(sign switch { 'g' => CheckList.Sign.Good, 'r' => CheckList.Sign.Refused, _ => CheckList.Sign.NotVerified }, "x", null))]).Green);

    // After a change no count of the older document shows, also when the new check did not start.
    [Fact]
    public async Task No_Count_Of_An_Older_Document_Shows()
    {
        using var screen = await FitScreen.Open(1440, 900, false, button: false);
        await screen.Wait();
        Assert.Equal(["2 bon", "0 refusé", "1 pas vérifié"], screen.Ui.Pieces.CheckList.Shown);
        var computed = screen.Fits.Computed;
        screen.Frame();
        Assert.Equal(computed, screen.Fits.Computed);
        await screen.Send(new RemoveBodyCommand { BodyId = screen.Lid });
        screen.Frame();
        Assert.Equal(["… bon", "… refusé", "… pas vérifié"], screen.Ui.Pieces.CheckList.Shown);
        Assert.False(screen.Ui.Pieces.CheckList.Green);
        await screen.Wait();
        Assert.Equal(computed + 1, screen.Fits.Computed);
    }

    // Row B2.9 (TASK-0676, V260): « Bilan » says good only when each check ran on the present design and each line is good.
    [Theory]
    [InlineData(true, true, "gg", 0, true, SummaryWord.Good, 2)]
    [InlineData(true, true, "gg", 1, true, SummaryWord.Refused, 1)]
    [InlineData(true, true, "gg", 2, true, SummaryWord.Refused, 1)]
    [InlineData(true, true, "gg", null, true, SummaryWord.NotVerified, 1)]
    [InlineData(true, true, "gg", 0, false, SummaryWord.Running, 0)]
    [InlineData(false, true, "", 0, true, SummaryWord.Running, 0)]
    [InlineData(false, true, "", 1, true, SummaryWord.Refused, 1)]
    [InlineData(true, false, "gg", 0, true, SummaryWord.NotVerified, 0)]
    [InlineData(true, true, "gn", 0, true, SummaryWord.NotVerified, 1)]
    [InlineData(true, true, "nr", 0, true, SummaryWord.Refused, 1)]
    [InlineData(true, true, "", 0, true, SummaryWord.NotVerified, 0)]
    internal void The_Summary_Never_Says_More_Than_The_Checks(bool current, bool whole, string signs, int? overlaps, bool overlapsCurrent, SummaryWord word, int count)
    {
        var list = new CheckList(WindowTexts.Of(CultureInfo.CurrentUICulture));
        list.Show(new(current, whole, [.. signs.Select(sign => Line(sign))]));
        list.ShowOthers([], new SessionStatus(1, null, overlaps, overlapsCurrent));
        Assert.Equal(new ChecksSummary(word, count), list.Summary);
    }

    // A part that failed and an open answer are lines too, and an empty design has no word.
    [Fact]
    public void A_Failed_Part_And_An_Open_Answer_Count()
    {
        var list = new CheckList(WindowTexts.Of(CultureInfo.CurrentUICulture));
        list.ShowOthers([], new SessionStatus(0, null));
        Assert.Null(list.Summary);
        list.Show(new(true, true, [Line('g')]));
        list.ShowOthers([new LiveBody(Guid.NewGuid(), WindowUi.BoxKind, "Socle", true)], new SessionStatus(1, null));
        Assert.Equal(new ChecksSummary(SummaryWord.Good, 1), list.Summary);
        list.Asked = Line('n');
        Assert.Equal(new ChecksSummary(SummaryWord.NotVerified, 1), list.Summary);
        list.ShowOthers([new LiveBody(Guid.NewGuid(), WindowUi.BoxKind, "Socle", true) { Fault = new("E-X", "x") }], new SessionStatus(1, null));
        Assert.Equal(new ChecksSummary(SummaryWord.Refused, 1), list.Summary);
    }

    private static CheckList.Row Line(char sign) => new(sign switch { 'g' => CheckList.Sign.Good, 'r' => CheckList.Sign.Refused, _ => CheckList.Sign.NotVerified }, "x", null);

    // The lines close when a question starts, and a touch on a good line opens its answer on its body.
    [Fact]
    public async Task A_Touch_On_A_Line_Opens_Its_Answer()
    {
        using var screen = await FitScreen.Open(384, 823, true);
        await screen.Wait();
        screen.Press(CheckList.CountsItem);
        screen.Press(CheckList.Item(0));
        Assert.Equal(2, screen.Ui.Pieces.FunctionTool.Lines.Count);
        Assert.Equal(2, screen.Ui.Pieces.FunctionTool.Drawn.Count);
        screen.Choose("Poser");
        await screen.Wait();
        Assert.True(screen.Ui.Pieces.CheckList.Green);
        Assert.Null(screen.Ui.Pieces.FunctionTool.Rectangle);
        Assert.Null(screen.Ui.ItemRectangle(CheckList.Item(0)));

        screen.Press(CheckList.CountsItem);
        screen.Press(CheckList.Item(0));
        Assert.NotNull(screen.Selection);
        Assert.Equal(screen.Selection, screen.Ui.Pieces.AnswerCard.Body);
    }
}
