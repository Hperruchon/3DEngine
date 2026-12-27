using System.Globalization;
using Client.App.Ui;
using Client.Vulkan;
using Design.Contracts.Fits;
using Design.Core.Commands;

namespace Client.App.Tests;

// Annex 4, "Window" (row B1.6, TASK-0669): a person gives the function of a gap with touches, on the two devices. The lid of 62.87 is in a slot
// of 63.2, so the gap is 0.33 and "Glisser large" wants 0.14 to 0.52.
[Collection(DearImGui.Collection)]
public sealed class FunctionToolTests
{
    public static readonly TheoryData<uint, uint, bool> Sizes = new() { { 1440, 900, false }, { 384, 823, true } };

    public FunctionToolTests() => CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr");

    [Theory]
    [MemberData(nameof(Sizes))]
    public Task A_Person_Gives_The_Function_Of_A_Gap(uint width, uint height, bool phone) => Give(width, height, phone, null);

    private static async Task Give(uint width, uint height, bool phone, GraphicsDevice? pictures)
    {
        using var screen = await FitScreen.Open(width, height, phone);
        var number = 0;
        void Look(string state)
        {
            if (pictures is not null)
                screen.Picture(pictures, $"{++number}-{state}");
            foreach (var box in new[] { screen.Ui.Pieces.AnswerCard.Rectangle, screen.Ui.Pieces.FunctionTool.Rectangle, screen.Ui.Pieces.CheckList.Rectangle })
                Assert.True(box is not { } on || (on.X >= 0 && on.Y >= 0 && on.Z <= width && on.W <= height), $"{state}: {box} is outside the window.");
        }

        await screen.Wait();
        Look("start");
        screen.Press(CheckList.CountsItem);
        Look("list");
        screen.Press(CheckList.CountsItem);

        // The first face is on the side of the lid that comes out of the box, the second one is the side of the slot.
        screen.Select(screen.Lid);
        screen.Ask();
        Assert.Equal(screen.Lid, screen.Ui.Pieces.AnswerCard.Body);
        Look("first");
        Assert.True(screen.Tap(0.165, -47, 12));
        Assert.Null(screen.Line.Text);
        Assert.Single(screen.Ui.Pieces.FunctionTool.Drawn);
        screen.Look(50, 35);
        Assert.True(screen.Tap(0, -20, 18));
        Assert.Null(screen.Line.Text);
        Look("choose");
        var count = screen.Log().Count;
        screen.Choose("Glisser large");
        await screen.Wait();
        var given = Assert.IsType<AddFitCommand>(screen.Log()[^1]);
        Assert.Equal((count + 1, FitRecord.SlideWide), (screen.Log().Count, given.Function));

        // The finger and the mouse give the command that an agent writes: the side of the lid on its last line, and the side of the box on its sixth.
        var (lines, solids) = (screen.Log().OfType<AddSketchLineCommand>().ToList(), screen.Log().OfType<ExtrudeCommand>().ToList());
        Assert.Equal(new AddFitCommand { CommandId = given.CommandId, Function = "slide-wide", Faces = $"face:{solids[1].CommandId}:side:{lines[11].CommandId},face:{solids[0].CommandId}:side:{lines[5].CommandId}" }, given);

        // The app found the opposite faces, and it shows their widths before it uses them.
        Look("opposite");
        Assert.Equal(["Utiliser ces deux faces", "Toucher les deux autres faces", "Fermer"], screen.Ui.Pieces.FunctionTool.Choices);
        Assert.Null(screen.Records()[0].OppositeA);
        screen.Choose("Utiliser");
        await screen.Wait();
        Assert.IsType<SetFitCommand>(screen.Log()[^1]);
        Assert.NotNull(screen.Records()[0].OppositeA);
        Assert.NotNull(screen.Records()[0].OppositeB);
        Assert.Null(screen.Ui.Pieces.FunctionTool.Rectangle);
        Assert.Equal(screen.Lid, screen.Ui.Pieces.AnswerCard.Body);
        Look("good");
        Assert.Contains("4 bon", screen.Ui.Pieces.CheckList.Shown);

        // The contacts, all at one time, and one step of Undo.
        screen.Press(CheckList.CountsItem);
        Look("lines");
        screen.Press(CheckList.Item(0));
        Look("contacts");
        count = screen.Log().Count;
        screen.Choose("Poser");
        await screen.Wait();
        var rests = screen.Log().Skip(count).Cast<AddFitCommand>().ToList();
        Assert.True(rests.Count > 1);
        Assert.All(rests, rest => Assert.Equal(FitRecord.Rest, rest.Function));
        Assert.Single(rests.Select(rest => rest.GroupId).Distinct());
        Assert.NotNull(rests[0].GroupId);
        Assert.Equal([$"{rests.Count + 4} bon", "0 refusé", "0 pas vérifié"], screen.Ui.Pieces.CheckList.Shown);
        Assert.True(screen.Ui.Pieces.CheckList.Green);
        screen.Select(null);
        Look("all-good");
        await screen.Send(new UndoCommand());
        Assert.Single(screen.Records());
    }

    // The three lids of the example of annex 4. The word and the numbers of the card are the ones of the check.
    [Theory]
    [InlineData(62.87, "Bon. La pièce glisse librement.", "Jeu 0,33 mm. Il faut 0,14 à 0,52 mm.", false)]
    [InlineData(63.10, "Refusé. Trop serré de 0,04 mm.", "Jeu 0,10 mm. Il faut 0,14 à 0,52 mm.", true)]
    [InlineData(62.60, "Refusé. Trop large de 0,08 mm.", "Jeu 0,60 mm. Il faut 0,14 à 0,52 mm.", true)]
    public async Task The_Card_Says_What_The_Gap_Gives(double lid, string sentence, string numbers, bool fails)
    {
        using var screen = await Chosen(lid, "Glisser large");
        screen.Choose("Utiliser");
        await screen.Wait();
        screen.Press(CheckList.CountsItem);
        Assert.Equal($"Glisser large, Couvercle et Boîte. {sentence} {numbers}{(fails ? "" : " Pas compté : la course.")}", screen.Ui.Pieces.CheckList.Texts.Single(text => text.StartsWith("Glisser", StringComparison.Ordinal)));
        Assert.Equal(fails, screen.Ui.Pieces.CheckList.Shown.Contains("1 refusé"));
        Assert.False(screen.Ui.Pieces.CheckList.Green);
    }

    private static void Faces(FitScreen screen)
    {
        screen.Look(-50, 35);
        screen.Select(screen.Lid);
        screen.Ask();
        Assert.True(screen.Tap(0.165, -47, 12));
        screen.Look(50, 35);
        Assert.True(screen.Tap(0, -20, 18));
        Assert.Null(screen.Line.Text);
    }

    private static async Task<FitScreen> Chosen(double lid, string choice)
    {
        var screen = await FitScreen.Open(1440, 900, false, lid, button: false);
        Faces(screen);
        screen.Choose(choice);
        await screen.Wait();
        return screen;
    }
}
