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
