using System.Globalization;
using System.Numerics;
using Client.App.Ui;
using Client.Core.Input;
using Design.Contracts;

namespace Client.App.Tests;

// `docs/design/screens.md` 2.2 (row B2.7, TASK-0672): Back, the name of the file and its state, "Annuler" and "Rétablir".
[Collection(DearImGui.Collection)]
public sealed class TopBarTests
{
    private const string Long = "Un support de lampe avec un nom beaucoup trop long pour la barre du haut d'un petit téléphone.3de";

    public TopBarTests() => CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr");

    // The state says first what does not hold, then what is not known. It has no word for a good design.
    [Fact]
    public void The_State_Says_What_Does_Not_Hold_And_What_Is_Not_Known()
    {
        using var ui = new AppWindow(Document.Millimetre);
        Assert.Equal("Pas encore enregistré", State(new SessionStatus(1, false, 0)));
        Assert.Equal("Refusé (1) · Pas encore enregistré", State(new SessionStatus(1, false, 2)));
        Assert.StartsWith("Pas vérifié (1)", State(new SessionStatus(1, true, null)));
        Assert.Empty(State(new SessionStatus(1, true, 0)));

        // A check that runs gives no word of a result, and « bon » comes only when each line is good.
        ui.Pieces.CheckList.Show(new(true, true, [new(CheckList.Sign.Good, "a", null)]));
        Assert.Equal("Contrôles en cours", State(new SessionStatus(1, true, 0, false)));
        Assert.StartsWith("Bon", State(new SessionStatus(1, true, 0)));
        Assert.StartsWith("Pas vérifié (1)", State(new SessionStatus(1, true, null)));
        ui.Pieces.CheckList.Show(new(false, true, [new(CheckList.Sign.Good, "a", null)]));
        Assert.Equal("Contrôles en cours", State(new SessionStatus(1, true, 0)));

        string State(SessionStatus status)
        {
            ui.ShowStatus(status);
            Step(ui, new Vector2(1440, 900));
            return ui.Pieces.TopBar.Shown.State;
        }
    }

    private static void Step(AppWindow ui, Vector2 display, params InputSample[] samples)
    {
        ui.Route(samples);
        ui.Frame(1f / 60f, display, Vector2.One, [new LiveBody(new Guid(1, 0, 0, new byte[8]), "Box", "Planche", true)], null, new DocumentLine(Long, null));
    }
}
