using System.Numerics;
using Design.Contracts.Sketch;
using Client.Core.Input;
using Client.Core.Sketching;
using Client.App;
using Client.App.Ui;

namespace Client.App.Tests;

// ADR-0098 (the redesign, slice o, TASK-0312): the command line, with no GPU. ADR-0098 names this file in enforced-by.
[Collection(DearImGui.Collection)]
public sealed class CommandLineTests
{
    private static readonly Vector2 Display = new(1440, 900);
    private static readonly LiveBody Extrude = new(Guid.NewGuid(), "Extrude", "Bracket", true);

    private static void Frame(AppWindow ui, Vector2 display, SketchPanel? sketch = null, params InputSample[] samples)
    {
        ui.Route(samples);
        ui.Frame(1f / 60f, display, Vector2.One, [Extrude], Extrude.Id, null, sketchPanel: sketch);
    }

    private static KeySample Key(InputKey key, KeyModifiers modifiers = KeyModifiers.None) => new(key, true, modifiers, 0);

    private static KeySample Up(InputKey key) => new(key, false, KeyModifiers.None, 0);

    // Types the text after Control and K, then each key with its release, one frame each.
    private static void Type(AppWindow ui, string text, SketchPanel? sketch = null, params InputKey[] keys)
    {
        Frame(ui, Display, sketch, Key(InputKey.K, KeyModifiers.Control));
        // The focus of ImGui takes the field in a frame after the request, and the field is active in the frame after that;
        // after a pad closes it takes one frame more. A person types after many frames.
        Frame(ui, Display, sketch);
        Frame(ui, Display, sketch);
        Frame(ui, Display, sketch);
        Frame(ui, Display, sketch, new TextSample(text, 0));
        Frame(ui, Display, sketch);
        foreach (var key in keys)
        {
            Frame(ui, Display, sketch, Key(key));
            Frame(ui, Display, sketch, Up(key));
        }

        Frame(ui, Display, sketch);
    }

    // Items 1 and 3: Control and K give the field the keys; a text lists the commands whose name holds it, and Enter runs the
    // first one, as its button does.
    [Fact]
    public void Control_K_Then_A_Text_And_Enter_Runs_The_First_Match()
    {
        using var ui = new AppWindow(Design.Contracts.Document.Millimetre);
        Frame(ui, Display);
        Frame(ui, Display);
        var field = ui.ItemRectangle(CommandField.Item) ?? throw new InvalidOperationException("No command line.");
        Assert.Equal((Display.X - 16f, 16f + TopBar.WideRoom), (field.Z, field.Y));

        Type(ui, "und", null, InputKey.Enter);

        Assert.Contains(ui.TakeActions(), action => action is UndoAction);
        Assert.Null(ui.ItemRectangle(CommandField.ListItem(WindowCommands.UndoLabel)));
    }
}
