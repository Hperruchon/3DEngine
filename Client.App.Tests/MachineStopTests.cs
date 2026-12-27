using System.Numerics;
using Client.App.Ui;
using Client.Vulkan;
using static Client.App.Tests.OrdersToolTests;

namespace Client.App.Tests;

// Row S3.12 (TASK-1713): the owner opens the project of the page docs/fr/arret-machines-1.md, and the card alone tells him why the carriage is late.
[Collection(DearImGui.Collection)]
public sealed class MachineStopTests
{
    private static readonly string Late = Path.Combine(HomeStateCollectionTests.RepositoryRoot(), "docs", "fr", "exemples", "chariot-en-retard.3de");

    [Theory]
    [InlineData(1440u, 900u, false)]
    [InlineData(384u, 823u, true)]
    public void The_Card_Tells_Why_The_Carriage_Is_Late(uint width, uint height, bool phone) => TestLanguage.In("fr", () => Run(width, height, phone, null));

    [VulkanImageFact]
    public void The_Page_Has_Its_Pictures() => TestLanguage.In("fr", () =>
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        Run(1440, 900, false, device);
        Run(384, 823, true, device);
    });

    private static void Run(uint width, uint height, bool phone, GraphicsDevice? device)
    {
        // The window saves each change in the file, so the test opens a copy.
        var copy = Path.Combine(Path.GetTempPath(), $"S3.12-{Guid.NewGuid():N}.3de");
        File.Copy(Late, copy);
        try
        {
            using var screen = new StartScreen(phone, copy);
            Follow(screen, width, height, device);
        }
        finally
        {
            File.Delete(copy);
            if (Directory.Exists(copy + "-results"))
            {
                Directory.Delete(copy + "-results", recursive: true);
            }
        }
    }

    private static void Follow(StartScreen screen, uint width, uint height, GraphicsDevice? device)
    {
        screen.Size(width, height);
        screen.Press(SpaceBar.SpaceItem(Space.Animate));
        Settle(screen);
        screen.Do(new FrameAction());
        Settle(screen);
        Press(screen, PlayBar.RunItem);
        screen.SettleMotion();
        if (!screen.Ui.Pieces.AnswerCard.ItemRectangles.ContainsKey(AnswerCard.FootItem(0)))
            Tap(AnswerCard.FoldButton);
        Look("retard");
        Assert.StartsWith("Refusé. Le moteur de Chariot ne suit pas son ordre. Dès 0,", screen.Motion.Card!.Sentence);
        Tap(AnswerCard.FootItem(0));
        Tap(AnswerCard.FootItem(1));
        Look("corriger");
        Assert.Equal("Bouger plus lentement; Changer le moteur de Chariot", string.Join("; ", screen.Motion.Card!.Offers.Select(offer => offer.Title)));
        Tap(AnswerCard.OfferItem(0));
        Look("bon");
        Assert.StartsWith("Bon.", screen.Motion.Card!.Sentence);

        void Tap(string item)
        {
            var box = screen.Ui.Pieces.AnswerCard.ItemRectangles[item];
            screen.Tap(new Vector2(box.X + box.Z, box.Y + box.W) / 2f);
            screen.SettleMotion();
        }

        void Look(string state)
        {
            if (device is not null)
                screen.Picture(device, $"machine-{state}");
        }
    }
}
