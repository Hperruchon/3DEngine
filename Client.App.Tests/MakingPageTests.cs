using Client.App.Ui;
using Client.Vulkan;
using Design.Contracts.Requirements;
using Design.Core.Commands;

namespace Client.App.Tests;

// Row B7.7 (TASK-0687, sheet 7.11): the page « Fabriquer » with a box and its lid, with the mouse on the PC and by touch on the phone.
[Collection(DearImGui.Collection)]
public sealed class MakingPageTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_Page_Says_Each_State_Of_A_Part_And_Gives_The_Files(bool phone) => TestLanguage.In("fr", () =>
    {
        using var screen = new StartScreen(phone);
        screen.Frames(3);
        screen.Press(StartSheet.LidItem);
        screen.Press(SpaceBar.SpaceItem(Space.Make));
        screen.Ui.Pieces.PartsList.Open = true;
        Settle(screen);

        // No process: no part has a good word, and the card asks for the choice.
        Assert.Equal([("Boîte", null, "Pas vérifié"), ("Couvercle", null, "Pas vérifié")], Parts(screen));
        var (box, lid) = (screen.Live[0].Id, screen.Live[1].Id);
        Why(screen, box);
        Assert.StartsWith("Choisis comment tu fabriques", screen.Card!.Sentence, StringComparison.Ordinal);

        // The choice brings the sheet of the library one time. One choice is one step.
        Choose(screen, box, MakingPage.ProcessItem, "measured-print");
        Choose(screen, lid, MakingPage.ProcessItem, "measured-print");
        Choose(screen, lid, MakingPage.MaterialItem, "pla-basic");
        Assert.Equal(2, screen.Log().OfType<AddDataSheetCommand>().Count());
        screen.Do(new UndoAction());
        Settle(screen);
        Assert.Equal(["Impression avec ta mesure", "Impression avec ta mesure"], Parts(screen).Select(part => part.Process));
        Assert.Null(screen.Page.Parts[1].Material);

        // This sheet has no measure yet, so the word names what is missing and is not good.
        Why(screen, lid);
        Assert.Equal("Pas vérifié. Calculé, pas mesuré.", screen.Card!.Sentence);
        Assert.Contains(screen.Card.Rows, row => row.Text.Contains("Il manque", StringComparison.Ordinal));

        Choose(screen, box, MakingPage.ProcessItem, "desktop-print");
        Choose(screen, lid, MakingPage.ProcessItem, "bought");
        Assert.Equal("Acheté", Parts(screen)[1].Process);

        // The files: the folder comes from the dialog, and a new size makes them old.
        Open(screen);
        screen.Press(MakingPage.FilesItem);
        Until(screen, () => screen.NextFiles() is var _ && screen.Dialogs.Contains(DialogPurpose.ExportMake));
        var folder = Directory.CreateTempSubdirectory("b77").FullName;
        Assert.Null(screen.Chosen(phone ? Path.Combine(folder, "Boîte.zip") : folder, DialogPurpose.ExportMake).Refusal);
        Assert.NotEmpty(Directory.GetFiles(folder));
        Directory.Delete(folder, recursive: true);
        screen.Do(new SetBoxSizeAction(LidPlan.Read(screen.Session, box)!.Box, 140, 80, 45));
        Until(screen, () => screen.Page.Parts[0].Stale);
        Settle(screen);
    });

    private static List<(string, string? Process, string?)> Parts(StartScreen screen) => [.. screen.Page.Parts.Select(part => (part.Name, part.Process, part.Word))];

    // The page of a phone goes when the card opens.
    private static void Open(StartScreen screen)
    {
        screen.Ui.Pieces.AnswerCard.Close();
        screen.Ui.Pieces.PartsList.Open = true;
        screen.Frames(3);
    }

    private static void Why(StartScreen screen, Guid part)
    {
        Line(screen, part);
        if (screen.Card is null)
            BoxOneByHandTests.Reach(screen, MakingPage.WhyItem);
        Settle(screen);
    }

    private static void Line(StartScreen screen, Guid part)
    {
        Open(screen);
        BoxOneByHandTests.Reach(screen, MakingPage.LineItem(part));
        Settle(screen);
    }

    private static void Choose(StartScreen screen, Guid part, string item, string key)
    {
        Line(screen, part);
        BoxOneByHandTests.Reach(screen, item);
        if (item == MakingPage.MaterialItem)
            MaterialsToolTests.Give(screen, key);
        else
            BoxOneByHandTests.Reach(screen, MakingPage.ChoiceItem(key));
        Assert.Null(screen.Line.Text);
        Settle(screen);
    }

    // The queries run off the thread of the frame.
    private static void Settle(StartScreen screen)
    {
        screen.Frames(2);
        Until(screen, () => screen.Page is { Running: false, Processes.Count: > 0 });
    }

    private static void Until(StartScreen screen, Func<bool> done)
    {
        for (var i = 0; i < 4000 && !done(); i++)
        {
            Thread.Sleep(5);
            screen.Frame();
        }

        Assert.True(done());
        screen.Frames(2);
    }
}
