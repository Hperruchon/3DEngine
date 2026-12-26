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

    [Theory]
    [InlineData(1440, 900)]
    [InlineData(1024, 768)]
    [InlineData(384, 823)]
    [InlineData(360, 640)]
    [InlineData(823, 384)]
    public void A_Long_Name_Touches_No_Other_Control(int width, int height)
    {
        var display = new Vector2(width, height);
        using var ui = new WindowUi(string.Empty, Document.Millimetre);
        ui.ShowStatus(new SessionStatus(1, false, 2));
        for (var i = 0; i < 3; i++)
            Step(ui, display);
        Assert.EndsWith("…", ui.Pieces.TopBar.Shown.Name);
        var name = ui.ItemRectangle(TopBar.NameItem)!.Value;
        Assert.True(name.Z - name.X >= 90f, $"The name has {name.Z - name.X} only.");
        var others = BarHand.Items.Where(item => item != TopBar.NameItem).Select(item => (Item: item, Box: ui.ItemRectangle(item))).Where(other => other.Box is not null).ToList();
        Assert.True(others.Count >= 9);
        foreach (var (item, box) in others)
        {
            Assert.False(name.X < box!.Value.Z && name.Z > box.Value.X && name.Y < box.Value.W && name.W > box.Value.Y, $"The name {name} lies on {item} {box}.");
            Assert.True(box.Value.X >= 0f && box.Value.Z <= width && box.Value.W <= height, $"{item} {box} is out of the display.");
        }
    }

    // The state says first what does not hold, then what is not known. It has no word for a good design.
    [Fact]
    public void The_State_Says_What_Does_Not_Hold_And_What_Is_Not_Known()
    {
        using var ui = new WindowUi(string.Empty, Document.Millimetre);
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

    // The name opens the menu of the file, and Back, "Annuler" and "Rétablir" give their actions, with a finger too.
    [Theory]
    [InlineData(1440, 900, DeviceKind.Mouse)]
    [InlineData(384, 823, DeviceKind.Touch)]
    public void The_Controls_Give_Their_Actions(int width, int height, DeviceKind kind)
    {
        var display = new Vector2(width, height);
        using var ui = new WindowUi(string.Empty, Document.Millimetre);
        Step(ui, display);
        foreach (var (item, action) in new (string, WindowAction)[] { (TopBar.UndoItem, new UndoAction()), (TopBar.RedoItem, new RedoAction()), (TopBar.BackItem, new HomeAction()) })
        {
            BarHand.Press(ui, item, samples => Step(ui, display, samples), kind);
            Assert.Equal([action], ui.TakeActions());
        }

        BarHand.Press(ui, TopBar.NameItem, samples => Step(ui, display, samples), kind);
        Assert.True(ui.Pieces.TopBar.MenuOpen);
        BarHand.Press(ui, TopBar.LineItem("save-as"), samples => Step(ui, display, samples), kind);
        Assert.Equal([new SaveAsAction()], ui.TakeActions());
        Assert.False(ui.Pieces.TopBar.MenuOpen);
    }

    private static void Step(WindowUi ui, Vector2 display, params InputSample[] samples)
    {
        ui.Route(samples);
        ui.Frame(1f / 60f, display, Vector2.One, [new LiveBody(new Guid(1, 0, 0, new byte[8]), "Box", "Planche", true)], null, new DocumentLine(Long, null));
    }
}
