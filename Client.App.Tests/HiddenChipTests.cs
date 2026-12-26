using System.Globalization;
using Client.App.Ui;
using Client.Vulkan;
using Design.Core.Commands;

namespace Client.App.Tests;

// Row B2.8 (TASK-0673, screens.md 2.2): a hidden part never goes away in silence. A line says it, and gives the way back.
[Collection(DearImGui.Collection)]
public sealed class HiddenChipTests
{
    public HiddenChipTests() => CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr");

    [Theory]
    [InlineData(1440, 900, false)]
    [InlineData(384, 823, true)]
    [InlineData(360, 640, true)]
    public Task A_Hidden_Part_Has_Its_Line_And_Its_Way_Back(int width, int height, bool phone) => Walk((uint)width, (uint)height, phone, null);

    [VulkanImageFact]
    public async Task The_Line_Has_Its_Picture()
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        await Walk(1440, 900, false, device);
        await Walk(384, 823, true, device);
    }

    private static async Task Walk(uint width, uint height, bool phone, GraphicsDevice? pictures)
    {
        using var screen = await FitScreen.Open(width, height, phone);
        var chip = screen.Ui.Pieces.HiddenChip;
        screen.Ui.Pieces.SpaceBar.Go(Space.Assemble);
        screen.Frame();
        Assert.Null(chip.Shown);
        screen.Show(screen.Lid, false);
        Assert.Equal("1 pièce cachée", chip.Shown);
        if (pictures is not null)
            screen.Picture(pictures, "hidden");
        screen.Show(screen.Button, false);
        Assert.Equal("2 pièces cachées", chip.Shown);
        var before = screen.Log().Count;
        screen.Press(HiddenChip.BackItem);
        await screen.Wait();
        Assert.Equal(before + 2, screen.Log().Count);
        Assert.All(screen.Log().TakeLast(2), command => Assert.True(command is SetBodyVisibilityCommand { Visible: true }, command.Name));
        screen.Show(screen.Lid, true);
        screen.Show(screen.Button, true);
        Assert.Null(chip.Shown);

        // One part alone: the line names it, and its button gives the others back.
        screen.Isolate(screen.Box);
        Assert.Contains("Boîte", chip.Shown, StringComparison.Ordinal);
        screen.Press(HiddenChip.BackItem);
        Assert.Null(screen.Ui.Commands.Focus);
        Assert.Null(chip.Shown);

        // Two taps on the same part, and two taps beside each part, give the others back too.
        foreach (var second in new Guid?[] { screen.Box, null })
        {
            screen.Isolate(screen.Box);
            Assert.Equal(screen.Box, screen.Ui.Commands.Focus);
            screen.Isolate(second);
            Assert.Null(screen.Ui.Commands.Focus);
        }
    }
}
