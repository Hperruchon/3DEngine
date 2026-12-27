using Client.App.Ui;
using Design.Core.Commands;
using static Client.App.Tests.LidCardTests;

namespace Client.App.Tests;

// Row B5.13 (TASK-0696): « Emboîté » on the card of the lid.
[Collection(DearImGui.Collection)]
public sealed class RimCardTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_Lid_That_Is_Put_On_Is_Made_And_Comes_Off_Straight_Up(bool phone) => TestLanguage.In("fr", () =>
    {
        using var screen = new StartScreen(phone);
        HollowBox(screen);
        screen.Do(new LidAction(screen.Actions.Selection!.Value));
        Settle(screen);
        Tap(screen, "Emboîté");
        AssertCard(screen);
        Assert.Equal(["Glissière", "Emboîté", "Clip", "Charnière", "Longueur\n104,8 mm", "Largeur\n64,8 mm", "Épaisseur\n2,4 mm", "Rebord dans la boîte\n5 mm", "Jeu du rebord\n0,35 mm", "Libre", "Tenu par un cran", "Créer"], Labels(screen));
        Assert.StartsWith("Le rebord entre de 5 mm, la boîte monte d’autant et le dedans ne change pas. Pour entrer facilement, le jeu va de 0,17 à 0,52 mm.", string.Join('\n', screen.Ui.Pieces.FunctionTool.Lines));

        Make(screen);
        AssertCard(screen);
        var plan = Plan(screen);
        Assert.Equal((CutForLidCommand.Rim, 5d, null), (plan.Loaded!.Kind, plan.Loaded.RimDepth, plan.Loaded.RimGap));
        Assert.StartsWith("Entrer facilement, Couvercle et Pièce 1. Bon. La pièce se pose à la main. Jeu 0,345 mm.", Fit(screen));

        var closed = screen.Placement(plan.Lid!.Value);
        Tap(screen, "Ouvrir le couvercle");
        var open = screen.Placement(plan.Lid.Value);
        Assert.Equal((0, 0, 25), (Math.Round(open.Dx - closed.Dx, 6), Math.Round(open.Dy - closed.Dy, 6), Math.Round(open.Dz - closed.Dz, 6)));
        Tap(screen, "Fermer le couvercle");

        // The catch of this lid is a word with no size (ADR-0864), and a gap of 0 is refused.
        Tap(screen, "Tenu par un cran");
        Assert.Contains("Sa force : pas vérifié.", Fit(screen));
        Number(screen, LidField.Gap, "0");
        Assert.Equal(0, Plan(screen).Loaded!.RimGap);
        Assert.Contains("Refusé. Trop serré de 0,17 mm. Jeu 0,00 mm.", Fit(screen));
    });

    // The first value that is not possible has its sentence, and the lid that slides can become the lid that is put on, and back.
    [Fact]
    public void A_Lid_Changes_Its_Kind_And_Refuses_What_Is_Not_Possible() => TestLanguage.In("fr", () =>
    {
        using var screen = new StartScreen(false);
        HollowBox(screen);
        screen.Do(new LidAction(screen.Actions.Selection!.Value));
        Make(screen);
        foreach (var kind in new[] { CutForLidCommand.Rim, CutForLidCommand.Clip, CutForLidCommand.Slide })
        {
            screen.Do(new LidChoiceAction(Plan(screen).As(Plan(screen).Loaded!, kind)));
            screen.SettleLid();
            Assert.Null(screen.Line.Text);
            Assert.Equal(kind, Plan(screen).Loaded!.Kind);
        }

        var plan = Plan(screen);
        var rim = plan.Loaded! with { Kind = CutForLidCommand.Rim };
        foreach (var (field, value, sentence) in new[]
        {
            (LidField.Length, 100, "Longueur du couvercle : de 100,36 à 164,8 mm, pour couvrir une ouverture de 100 mm."),
            (LidField.RimDepth, 31, "Le rebord dans la boîte va de 0,4 à 30 mm."),
            (LidField.Gap, 2, "Le jeu du rebord va de 0 à 1,5 mm."),
        })
            Assert.Equal(sentence, plan.Fault(plan.With(rim, field, value), field));
    });
}
