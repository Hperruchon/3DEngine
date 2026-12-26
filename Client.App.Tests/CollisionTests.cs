using System.Globalization;
using Client.App.Ui;
using Client.Core.Input;
using Client.Vulkan;
using Design.Core.Commands;

namespace Client.App.Tests;

// Row B2.8 (TASK-0673, ADR-0309 item 5, screens.md 2.2): two parts that go one into the other. The app warns and never blocks. A person
// says that it is on purpose, and can take that back. Both are one step of « Annuler ».
[Collection(DearImGui.Collection)]
public sealed class CollisionTests
{
    public CollisionTests() => CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr");

    [Theory]
    [InlineData(1440, 900, false)]
    [InlineData(384, 823, true)]
    public Task A_Person_Keeps_A_Collision_And_Takes_It_Back(int width, int height, bool phone) => Walk((uint)width, (uint)height, phone, null);

    [VulkanImageFact]
    public async Task The_Collision_Has_Its_Picture()
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        await Walk(1440, 900, false, device);
        await Walk(384, 823, true, device);
    }

    private static async Task Walk(uint width, uint height, bool phone, GraphicsDevice? pictures)
    {
        // The lid is 0.8 mm too wide for the slot, so it goes into the two sides of the box.
        using var screen = await FitScreen.Open(width, height, phone, lid: 64, button: false, wall: null);
        await screen.Wait();
        var pieces = screen.Ui.Pieces;
        Assert.Equal(new[] { screen.Box, screen.Lid }.Order(), screen.Fits.Collided(screen.Bodies).Select(target => target.BodyId).Order());
        int Refused() => pieces.CheckList.Summary is { Word: SummaryWord.Refused } summary ? summary.Count : 0;
        var refused = Refused();
        Assert.True(refused > 0);
        Assert.Contains("Refusé", OpenRow("Collisions"), StringComparison.Ordinal);
        if (pictures is not null)
            screen.Picture(pictures, "collision");
        var before = screen.Log().Count;
        screen.PressCard(AnswerCard.DoesButton);
        await screen.Wait();
        Assert.IsType<AddIntendedContactCommand>(Assert.Single(screen.Log().Skip(before)));

        // The pair is not good now: it is not verified, it stays in the list, and it has no red outline.
        Assert.Equal(refused - 1, Refused());
        Assert.Empty(screen.Fits.Collided(screen.Bodies));
        screen.Escape();
        var kept = OpenRow("Emboîtement voulu");
        Assert.DoesNotContain("Bon", kept, StringComparison.Ordinal);
        if (pictures is not null)
            screen.Picture(pictures, "collision-kept");
        Assert.Contains("Pas vérifié", kept, StringComparison.Ordinal);
        screen.PressCard(AnswerCard.DoesButton);
        await screen.Wait();
        Assert.IsType<RemoveIntendedContactCommand>(Assert.Single(screen.Log().Skip(before + 1)));
        Assert.Equal(refused, Refused());

        string OpenRow(string start)
        {
            if (!pieces.CheckList.Open)
                screen.Press(CheckList.CountsItem);
            var texts = pieces.CheckList.Texts.ToList();
            var index = texts.FindIndex(row => row.Contains(start, StringComparison.Ordinal));
            Assert.True(index >= 0, $"No row {start} in {string.Join(" | ", texts)}");
            screen.Press(CheckList.Item(index));
            for (var i = 0; i < 4; i++)
                screen.Frame();
            return texts[index];
        }
    }

    // The choices of the bar, of the ring and of the contact stay on the device. They start off, and a wrong file gives the start.
    [Fact]
    public void The_Device_Keeps_The_Choices()
    {
        var file = Path.Combine(Path.GetTempPath(), $"b28-{Guid.NewGuid():N}.json");
        try
        {
            Assert.Equal(default, new DeviceSettings(file).WindowChoices);
            new DeviceSettings(file).WindowChoices = new(true, false, true);
            Assert.Equal(new WindowChoices(true, false, true), new DeviceSettings(file).WindowChoices);
            new DeviceSettings(file).WindowChoices = new(false, true, false);
            Assert.Equal(new WindowChoices(false, true, false), new DeviceSettings(file).WindowChoices);
            File.WriteAllText(file, "{\"choices\":{\"ringOnly\":\"yes\"}}");
            Assert.Equal(default, new DeviceSettings(file).WindowChoices);
        }
        finally
        {
            File.Delete(file);
        }
    }

    // « Arrêter au contact » starts off, and « Outils : anneau seul » takes the tools of the ring out of the bar.
    [Fact]
    public async Task The_Two_Choices_Change_The_Window()
    {
        using var screen = await FitScreen.Open(1440, 900, false);
        var pieces = screen.Ui.Pieces;
        pieces.SpaceBar.Go(Space.Assemble);
        screen.Select(screen.Lid);
        Assert.False(pieces.StopAtContact);
        screen.Press(SpaceBar.MoreItem);
        // The list is longer than its panel, so the wheel moves it to the line.
        var at = screen.Ui.ItemRectangle(SpaceBar.LineItem(4))!.Value;
        screen.Frame(new PointerSample(DeviceKind.Mouse, 1, 0, at.X + 20f, at.Y + 10f, 0, PointerButtons.None, KeyModifiers.None, PointerPhase.Move, 1), new WheelSample(-20, 1));
        for (var i = 0; i < 20; i++)
            screen.Frame();
        screen.Press(SpaceBar.LineItem(pieces.SpaceBar.Listed.ToList().IndexOf("Arrêter au contact")));
        Assert.True(pieces.StopAtContact);
        Assert.NotNull(screen.Ui.ItemRectangle(SpaceBar.ToolItem("joint")));
        screen.Press(ViewControls.SettingsItem);
        screen.Press(ViewControls.LineItem("ring-only"));
        screen.Frame();
        Assert.True(pieces.SpaceBar.RingOnly && pieces.StopAtContact);
        Assert.Null(screen.Ui.ItemRectangle(SpaceBar.ToolItem("joint")));
        pieces.ToolRing.Open(700, 450);
        screen.Frame();
        Assert.Contains("joint", pieces.ToolRing.Tools);
    }
}
