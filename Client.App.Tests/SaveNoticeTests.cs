using Client.App.Ui;

namespace Client.App.Tests;

// Row P0.502 (TASK-0665, ADR-0205 item 3): the notice on a file stays until the person closes it, over the document and over the start screen.
[Collection(DearImGui.Collection)]
public sealed class SaveNoticeTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_Notice_Stays_Until_The_Person_Answers(bool home)
    {
        using var ui = KeptWorkTests.Window("en");
        if (home)
            ui.Pieces.StartSheet.Show([], projects: true);
        var notice = ui.Pieces.SaveNotice;
        var failed = new FileNotice("Not saved", "The save failed.", SaveAs: true);
        notice.Show(failed);
        KeptWorkTests.Step(ui);
        KeptWorkTests.Step(ui);

        var save = ui.ItemRectangles[SaveNotice.SaveAsButton];
        Assert.True(ui.OverPanel(save.X + 1, save.Y + 1));
        KeptWorkTests.Tap(ui, save);
        Assert.Equal([new CloseNoticeAction(failed), new SaveAsAction()], ui.TakeActions());
        KeptWorkTests.Tap(ui, ui.ItemRectangles[SaveNotice.CloseButton]);
        Assert.Equal([new CloseNoticeAction(failed)], ui.TakeActions());

        notice.Show(new FileNotice("Not saved", "Another part.", SaveAs: false));
        KeptWorkTests.Step(ui);
        KeptWorkTests.Step(ui);
        Assert.False(ui.ItemRectangles.ContainsKey(SaveNotice.SaveAsButton));
        notice.Show(null);
        KeptWorkTests.Step(ui);
        Assert.False(ui.ItemRectangles.ContainsKey(SaveNotice.CloseButton));
    }
}
