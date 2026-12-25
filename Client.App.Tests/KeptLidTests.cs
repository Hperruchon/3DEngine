using System.Globalization;
using Client.App.Ui;
using Client.Vulkan;

namespace Client.App.Tests;

// Rows B1.7 (TASK-0670) and B2.4 (TASK-0671: the walls, whose limit the third lid does not have), the end of the milestone M1: the three lids that the scenarios keep (LidCase), and the words that the person reads, on the two devices.
[Collection(DearImGui.Collection)]
public sealed class KeptLidTests
{
    public KeptLidTests() => CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr");

    private static readonly (string Name, double Width, bool Functions, string[] Counts, string[] Lines)[] Lids =
    [
        ("good", 62.87, true, ["4 bon", "0 refusé", "0 pas vérifié"], [
            "Glisser large, Couvercle et Boîte. Bon. La pièce glisse librement. Jeu 0,33 mm. Il faut 0,14 à 0,52 mm. Pas compté : la course.",
            "Poser, Couvercle et Boîte. Bon. Les deux faces se touchent.",
            "Parois, Boîte. Bon. Chaque paroi est assez épaisse. Paroi la plus mince\u00a0: 5,00 mm. Il faut au moins 1,20 mm. Source de la limite\u00a0: réglage PLA du 25 décembre",
            "Parois, Couvercle. Bon. Chaque paroi est assez épaisse. Paroi la plus mince\u00a0: 4,00 mm. Il faut au moins 1,20 mm. Source de la limite\u00a0: réglage PLA du 25 décembre",
        ]),
        ("rubs", 63.10, true, ["3 bon", "1 refusé", "0 pas vérifié"], [
            "Glisser large, Couvercle et Boîte. Refusé. Trop serré de 0,04 mm. Jeu 0,10 mm. Il faut 0,14 à 0,52 mm.",
            "Poser, Couvercle et Boîte. Bon. Les deux faces se touchent.",
            "Parois, Boîte. Bon. Chaque paroi est assez épaisse. Paroi la plus mince\u00a0: 5,00 mm. Il faut au moins 1,20 mm. Source de la limite\u00a0: réglage PLA du 25 décembre",
            "Parois, Couvercle. Bon. Chaque paroi est assez épaisse. Paroi la plus mince\u00a0: 4,00 mm. Il faut au moins 1,20 mm. Source de la limite\u00a0: réglage PLA du 25 décembre",
        ]),
        ("no-function", 62.87, false, ["0 bon", "0 refusé", "3 pas vérifié"], [
            "1 contact sans fonction. Touchez pour le voir.",
            "Parois, Boîte. Pas vérifié. Personne n’a donné l’épaisseur minimum. Paroi la plus mince\u00a0: 5,00 mm.",
            "Parois, Couvercle. Pas vérifié. Personne n’a donné l’épaisseur minimum. Paroi la plus mince\u00a0: 4,00 mm.",
        ]),
    ];

    public static TheoryData<uint, uint, bool, int> Cases
    {
        get
        {
            var cases = new TheoryData<uint, uint, bool, int>();
            for (var lid = 0; lid < Lids.Length; lid++)
            {
                cases.Add(1440, 900, false, lid);
                cases.Add(384, 823, true, lid);
            }

            return cases;
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public Task The_Window_Says_The_Word_Of_The_Kept_Lid(uint width, uint height, bool phone, int lid) => Look(width, height, phone, lid, null);

    [VulkanImageFact]
    public async Task Each_Kept_Lid_Has_Its_Picture()
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        for (var lid = 0; lid < Lids.Length; lid++)
        {
            await Look(1440, 900, false, lid, device);
            await Look(384, 823, true, lid, device);
        }
    }

    // The counts first, then the list of the lines, then the touch on the first line.
    private static async Task Look(uint width, uint height, bool phone, int lid, GraphicsDevice? pictures)
    {
        var (name, lidWidth, functions, counts, lines) = Lids[lid];
        using var screen = await FitScreen.Open(width, height, phone, lidWidth, button: false, functions: functions, wall: functions ? 1.2 : null);
        await screen.Wait();
        Assert.Equal(counts, screen.Ui.Pieces.CheckList.Shown);
        // Only the good lid is green: a lid that rubs and a pair with no function never are.
        Assert.Equal(name == "good", screen.Ui.Pieces.CheckList.Green);

        screen.Press(CheckList.CountsItem);
        Assert.Equal(lines, screen.Ui.Pieces.CheckList.Texts);
        if (pictures is not null)
            screen.Picture(pictures, $"lid-{name}-list");
        screen.Press(CheckList.Item(0));
        // The card of the answer hides neither the counts nor the line under them.
        Assert.Equal(functions, screen.Ui.Pieces.AnswerCard.Rectangle is not null);
        var head = screen.Ui.Pieces.CheckList.Head!.Value;
        foreach (var box in new[] { screen.Ui.Pieces.AnswerCard.Rectangle, screen.Ui.Pieces.FunctionTool.Rectangle })
            Assert.False(box is { } card && card.X < head.Z && head.X < card.Z && card.Y < head.W && head.Y < card.W, $"The card {box} hides {head}.");
        // The touch selects the part, and the counts then move. The card of the lid that rubs has room beside the part, so it does not dock.
        if (name == "rubs")
            Assert.Equal(AnswerPlace.Near, screen.Ui.Pieces.AnswerCard.Place);
        if (pictures is not null)
            screen.Picture(pictures, $"lid-{name}-touch");
    }
}
