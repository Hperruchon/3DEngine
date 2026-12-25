using System.Numerics;
using Client.App.Ui;
using Client.Core.Input;
using Design.Contracts;

namespace Client.App.Tests;

/// <summary>The keys that open the command field (ADR-0309 item 3).</summary>
[Collection(DearImGui.Collection)]
public class FieldKeysTests
{
    [Theory]
    [InlineData(InputKey.K, KeyModifiers.Control, false, true)]
    [InlineData(InputKey.K, KeyModifiers.None, true, false)]
    [InlineData(InputKey.Space, KeyModifiers.None, true, true)]
    [InlineData(InputKey.Space, KeyModifiers.None, false, false)]
    [InlineData(InputKey.Digit1, KeyModifiers.None, true, true)]
    [InlineData(InputKey.Digit1, KeyModifiers.Control, true, false)]
    public void Space_A_Digit_And_Control_K_Ask_For_The_Field(InputKey key, KeyModifiers modifiers, bool scene, bool asks)
        => Assert.Equal(asks, new FieldKeys().Asks([new KeySample(key, true, modifiers, 0)], scene, waits: false));

    // No letter is lost between the key that opens the field and the frame in which the field has the keys.
    [Fact]
    public void What_The_Person_Types_First_Is_In_The_Field()
    {
        var display = new Vector2(1440, 900);
        using var ui = new WindowUi(string.Empty, Document.Millimetre);
        Frame();
        Frame(new KeySample(InputKey.Space, true, KeyModifiers.None, 0), new TextSample(" ", 0), new TextSample("sho", 0));
        Assert.Null(ui.ItemRectangle(WindowUi.CommandListItem(WindowUi.ShowAllLabel)));
        for (var frame = 0; frame < 4; frame++)
            Frame();
        Assert.NotNull(ui.ItemRectangle(WindowUi.CommandListItem(WindowUi.ShowAllLabel)));

        void Frame(params InputSample[] samples)
        {
            ui.Route(samples);
            ui.Frame(1f / 60f, display, Vector2.One, [], null, null);
        }
    }
}
