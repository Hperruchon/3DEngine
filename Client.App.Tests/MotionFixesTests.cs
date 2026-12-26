using System.Numerics;
using Client.App.Ui;
using Client.Vulkan;
using Design.Core.Commands;
using static Client.App.Tests.OrdersToolTests;

namespace Client.App.Tests;

// Row S3.10 (TASK-1695): « Voir » goes to the instant that decides, and « Corriger » shows only the changes that give the word that they promise.
[Collection(DearImGui.Collection)]
public sealed class MotionFixesTests
{
    [Theory]
    [InlineData(1440u, 900u, false, true, "Bouger plus lentement; Changer le moteur de Roue")]
    [InlineData(360u, 640u, true, false, "Bouger plus lentement")]
    public void Each_Proposal_Gives_The_Word_That_It_Promises(uint width, uint height, bool phone, bool strong, string found) =>
        TestLanguage.In("fr", () => Run(width, height, phone, strong, found, null));

    [VulkanImageFact]
    public void The_Proposals_Have_Their_Pictures() => TestLanguage.In("fr", () =>
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        foreach (var (width, height, phone) in new[] { (360u, 640u, true), (384u, 823u, true), (1440u, 900u, false) })
            Run(width, height, phone, true, "Bouger plus lentement; Changer le moteur de Roue", device);
    });

    // The motor turns a part of one kilogram too fast. A stronger motor is in the project or not. No motor of the library passes, because its sheet is not complete.
    private static void Run(uint width, uint height, bool phone, bool strong, string found, GraphicsDevice? device)
    {
        using var screen = MotionCardTests.Machine(width, height, phone, out var wheel, out var orders);
        screen.Send(new SetBodyMassCommand { BodyId = wheel, Mass = "1000", MassLow = "1000", MassHigh = "1000", State = "measured", Source = "Written for the test." });
        screen.Send(orders with { Orders = orders.Orders.Replace("\"0.5\"", "\"0.06\"") });
        if (strong)
            screen.Send(new AddDataSheetCommand { Sheet = MotionCardTests.Sheet("strong", "Fort", "0.8", "0.6") });
        Press(screen, PlayBar.RunItem);
        screen.SettleMotion();
        // On a short phone the card starts folded.
        if (!screen.Ui.Pieces.AnswerCard.ItemRectangles.ContainsKey(AnswerCard.FootItem(0)))
            Tap(AnswerCard.FoldButton);
        Look("refused");
        var refused = screen.Motion.Card!;
        Assert.Equal("Voir Corriger", string.Join(' ', refused.Foot.Select(button => button.Label)));
        var steps = screen.Log().Count;
        Tap(AnswerCard.FootItem(0));
        Assert.InRange(screen.Ui.Pieces.PlayBar.Time, double.Epsilon, 0.06);
        Look("seen");
        Tap(AnswerCard.FootItem(1));
        Look("fixes");
        var offers = screen.Motion.Card!.Offers;
        Assert.Equal(found, string.Join("; ", offers.Select(offer => offer.Title)));
        Assert.Equal("Chaque proposition est recalculée, et elle passe.", screen.Motion.Card!.Sentence);
        Assert.Equal(steps, screen.Log().Count);
        // One step takes the change, and one undo takes it back. On a phone the second proposal is under the first: a person scrolls to it.
        Tap(AnswerCard.OfferItem(phone ? 0 : offers.Count - 1));
        Look("applied");
        Assert.StartsWith("Bon.", screen.Motion.Card!.Sentence);
        Assert.NotEqual(steps, screen.Log().Count);
        screen.Do(new UndoAction());
        Assert.StartsWith("Périmé.", screen.Motion.Card!.Sentence);
        Press(screen, PlayBar.RunItem);
        screen.SettleMotion();
        Assert.Equal(refused.Sentence, screen.Motion.Card!.Sentence);

        void Tap(string item)
        {
            var box = screen.Ui.Pieces.AnswerCard.ItemRectangles[item];
            Assert.True(box.X >= 0 && box.Y >= 0 && box.Z <= width && box.W <= height, $"{item}: {box} is outside the window.");
            screen.Tap(new Vector2(box.X + box.Z, box.Y + box.W) / 2f);
            screen.SettleMotion();
        }

        void Look(string state)
        {
            if (device is not null)
                screen.Picture(device, $"fixes-{state}");
        }
    }
}
