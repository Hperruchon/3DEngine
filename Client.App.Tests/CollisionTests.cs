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
}
