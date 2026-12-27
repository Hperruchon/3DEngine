using System.Globalization;
using System.Numerics;
using Client.App.Ui;
using Client.Vulkan;
using Design.Contracts;
using Design.Contracts.Requirements;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Queries;

namespace Client.App.Tests;

// ADR-0307 (row B2.4, TASK-0671): the walls in the list of the checks, the card of a wall and its marks, on the two devices.
[Collection(DearImGui.Collection)]
public sealed class WallChecksTests
{
    public WallChecksTests() => CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr");

    private const string Good = "Parois, Couvercle. Bon. Chaque paroi est assez épaisse. Paroi la plus mince\u00a0: 4,00 mm. Il faut au moins 1,20 mm. Source de la limite\u00a0: " + FitScreen.Source;
    private const string Thin = "Parois, Boîte. Refusé. Trop mince de 0,20 mm. Paroi la plus mince\u00a0: 1,00 mm. Il faut au moins 1,20 mm. Source de la limite\u00a0: " + FitScreen.Source;

    [Theory]
    [InlineData(1440, 900, false)]
    [InlineData(384, 823, true)]
    public Task A_Thin_Wall_Shows_Its_Place_Its_Limit_And_Its_Source(uint width, uint height, bool phone) => Look(width, height, phone, null);

    [VulkanImageFact]
    public async Task A_Thin_Wall_Has_Its_Picture()
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        await Look(1440, 900, false, device);
        await Look(384, 823, true, device);
    }

    private static async Task Look(uint width, uint height, bool phone, GraphicsDevice? pictures)
    {
        using var screen = await FitScreen.Open(width, height, phone, button: false, functions: true, side: 1);
        await screen.Wait();
        Assert.Equal(["3 bon", "1 refusé", "0 pas vérifié"], screen.Ui.Pieces.CheckList.Shown);
        Assert.False(screen.Ui.Pieces.CheckList.Green);
        screen.Press(CheckList.CountsItem);
        Assert.Equal(Thin, screen.Ui.Pieces.CheckList.Texts[0]);
        Assert.Contains(Good, screen.Ui.Pieces.CheckList.Texts);
        Assert.True(screen.Ui.Pieces.CheckList.Spare >= 0f, $"A text of the list is cut by {-screen.Ui.Pieces.CheckList.Spare} pixels.");
        if (pictures is not null)
            screen.Picture(pictures, "wall-list");
        screen.Press(CheckList.Item(0));
        Assert.Equal(screen.Box, screen.Selection);
        Assert.Equal(screen.Box, screen.Ui.Pieces.AnswerCard.Body);
        // The left side of the box goes from x = -1 to x = 0. The two marks are its two faces, one in front of the other.
        var wall = (await screen.Query<WallsAndGapsInfo>(new CheckWallsAndGapsQuery { BodyIds = $"{screen.Box}" })).Walls.Single();
        var marks = screen.Fits.Marks.OrderBy(mark => mark.At.X).ToList();
        Assert.Equal(2, marks.Count);
        foreach (var (mark, point, x) in marks.Zip(new[] { wall.PointA!, wall.PointB! }.OrderBy(point => point.X), [-1.0, 0.0]))
        {
            Assert.True(mark.Fails);
            Assert.True(Math.Abs(mark.At.X - point.X) + Math.Abs(mark.At.Y - point.Y) + Math.Abs(mark.At.Z - point.Z) < 0.01, $"{mark} is not {point}.");
            Assert.InRange(mark.At.X, x - 0.01, x + 0.01);
            Assert.InRange(mark.At.Y, -40.0, 0.0);
            Assert.InRange(mark.At.Z, 0.0, 20.0);
        }

        Assert.InRange(Math.Abs(marks[0].At.Y - marks[1].At.Y) + Math.Abs(marks[0].At.Z - marks[1].At.Z), 0.0, 0.01);
        // The camera goes to the free part of the screen after the card comes.
        screen.Frame();
        screen.Frame();
        // The place on the screen, by a pinhole that uses no matrix of the window.
        foreach (var (drawn, mark) in screen.Ui.Pieces.FunctionTool.Drawn.OrderBy(drawn => drawn.At.X).Zip(marks.OrderBy(mark => Pinhole(screen, width, height, mark.At).X)))
            Assert.True(Vector2.Distance(drawn.At, Pinhole(screen, width, height, mark.At)) < 0.5f && drawn.Fails, $"{drawn} is not the place of {mark} at {Pinhole(screen, width, height, mark.At)}.");
        if (pictures is not null)
            screen.Picture(pictures, "wall-card");
    }

    private static Vector2 Pinhole(FitScreen screen, uint width, uint height, (double X, double Y, double Z) at)
    {
        var camera = screen.Camera;
        var (eye, (right, up, forward)) = (camera.Eye(), camera.Axes());
        double Along((double X, double Y, double Z) axis) => ((at.X - eye.X) * axis.X) + ((at.Y - eye.Y) * axis.Y) + ((at.Z - eye.Z) * axis.Z);
        var scale = height / 2.0 / Math.Tan(camera.FieldOfViewDegrees * Math.PI / 360.0) / Along(forward);
        return new Vector2((float)((width / 2.0 * (1 + camera.Shift.X)) + (Along(right) * scale)), (float)((height / 2.0 * (1 - camera.Shift.Y)) - (Along(up) * scale)));
    }

    // No limit, a limit that is a guess, and a part with no wall answer are never good.
    [Theory]
    [InlineData(null, null, "Pas vérifié. Personne n’a donné l’épaisseur minimum. Paroi la plus mince\u00a0: 4,00 mm.")]
    [InlineData(1.2, RequirementRecord.Estimated, "Pas vérifié. L’épaisseur minimum n’est pas confirmée. Paroi la plus mince\u00a0: 4,00 mm. Il faut au moins 1,20 mm. La limite n’a pas de source.")]
    [InlineData(4.5, RequirementRecord.Estimated, "Refusé. Trop mince de 0,50 mm. Paroi la plus mince\u00a0: 4,00 mm. Il faut au moins 4,50 mm. La limite n’a pas de source.")]
    public async Task A_Limit_That_Nobody_Confirmed_Is_Never_Good(double? limit, string? status, string words)
    {
        using var screen = await FitScreen.Open(1440, 900, false, button: false, functions: true, wall: null);
        if (limit is { } least)
            await screen.Send(new AddRequirementCommand { Text = "Paroi", Value = least, Unit = "mm", Status = status!, Measure = RequirementRecord.Wall });
        await screen.Wait();
        Assert.False(screen.Ui.Pieces.CheckList.Green);
        screen.Press(CheckList.CountsItem);
        Assert.Contains($"Parois, Couvercle. {words}", screen.Ui.Pieces.CheckList.Texts);
    }

    // P0.547: the smallest gap that « Fabriquer » asked has its line, with the size that decides.
    [Theory]
    [InlineData(0.05, true, false, "Jeu minimum. Pas vérifié.")]
    [InlineData(1.9, false, false, "Jeu minimum. Bon.")]
    [InlineData(1.9, false, false, "Jeu minimum. Pas vérifié.", RequirementRecord.Estimated)]
    [InlineData(5, false, false, "Jeu minimum. Refusé. Mesuré 2,00 mm, il faut 5,00 mm au moins.")]
    [InlineData(5, false, true, "Jeu minimum. Refusé. Mesuré 2,00 mm, il faut 5,00 mm au moins.")]
    public async Task The_Smallest_Gap_Has_Its_Line(double least, bool touches, bool bought, string words, string status = RequirementRecord.Measured)
    {
        using var screen = await FitScreen.Open(1440, 900, false, button: false, functions: true);
        if (!touches)
        {
            await screen.Remove(screen.Lid);
            var block = await screen.Block("Bloc", 10, 10, 10, 75.2, 0, 0);
            if (bought)
                await screen.Send(new SetBodyRoleCommand { BodyId = block, Role = BodyRecord.Context });
        }

        await screen.Send(new AddRequirementCommand { Text = WindowTexts.Say("making.field-gap"), Value = least, Unit = "mm", Status = status });
        await screen.Wait();
        screen.Press(CheckList.CountsItem);
        Assert.Equal(words, screen.Ui.Pieces.CheckList.Texts.Single(text => text.StartsWith("Jeu minimum", StringComparison.Ordinal)));
    }

    // One part alone has the list. After a new limit no older word shows, and the walls start again.
    [Fact]
    public async Task A_New_Limit_Starts_The_Walls_Again()
    {
        using var screen = await FitScreen.Open(1440, 900, false, button: false, functions: true);
        await screen.Wait();
        Assert.True(screen.Ui.Pieces.CheckList.Green);
        var walls = screen.Fits.Walls.Computed;
        screen.Frame();
        Assert.Equal(walls, screen.Fits.Walls.Computed);
        await screen.Send(new AddRequirementCommand { Text = "Paroi", Value = 6, Unit = "mm", Status = RequirementRecord.Measured, Measure = RequirementRecord.Wall });
        screen.Frame();
        Assert.False(screen.Ui.Pieces.CheckList.Green);
        Assert.Equal(["… bon", "… refusé", "… pas vérifié"], screen.Ui.Pieces.CheckList.Shown);
        // The gaps can end before the walls: no count shows until the two end.
        for (var i = 0; i < 4000 && !screen.Fits.Walls.Ended; i++)
        {
            Assert.StartsWith("…", screen.Ui.Pieces.CheckList.Shown[0], StringComparison.Ordinal);
            await Task.Delay(2);
            screen.Frame();
        }

        await screen.Wait();
        Assert.Equal(walls + 1, screen.Fits.Walls.Computed);
        // The two limits hold for each part, and the refused one shows.
        Assert.Equal(["2 bon", "2 refusé", "0 pas vérifié"], screen.Ui.Pieces.CheckList.Shown);
    }

    [Fact]
    public async Task One_Part_Alone_Has_The_List_And_Its_Card()
    {
        using var screen = await FitScreen.Open(1440, 900, false, button: false);
        await screen.Remove(screen.Lid);
        await screen.Wait();
        Assert.Equal(["1 bon", "0 refusé", "0 pas vérifié"], screen.Ui.Pieces.CheckList.Shown);
        Assert.True(screen.Ui.Pieces.CheckList.Green);
        screen.Do(new OpenWallAction(screen.Box));
        Assert.All(screen.Fits.Marks, mark => Assert.False(mark.Fails));
        Assert.Equal(2, screen.Fits.Marks.Count);
        // A part that has no line opens no card.
        screen.Do(new OpenWallAction(screen.Lid));
        Assert.Equal(screen.Box, screen.Selection);
    }

    // The text of a card is not smaller than 16 pixels.
    [Fact]
    public void The_Card_Has_A_Text_That_A_Person_Reads() => Assert.True(AnswerCard.TextSize >= 16f);
}
