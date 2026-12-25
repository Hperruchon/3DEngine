using Client.Core.Input;
using ImGuiNET;

namespace Client.App.Ui;

// Row B2.8 (TASK-0673, ADR-0309 item 3): the keys that open the command field, and what the person typed before the field had the keys.
internal sealed class FieldKeys
{
    private string _typed = string.Empty;

    // Control and K always. Space and a digit while the scene has the keys. The text of these frames waits for the field.
    public bool Asks(IReadOnlyList<InputSample> samples, bool scene, bool waits)
    {
        var asks = samples.Any(sample => sample is KeySample { Down: true } key
            && ((key.Modifiers & KeyModifiers.Control) != 0 ? key.Key == InputKey.K : scene && key.Key is InputKey.Space or (>= InputKey.Digit0 and <= InputKey.Digit9)));
        if (asks || waits)
            _typed = (_typed + string.Concat(samples.OfType<TextSample>().Select(sample => sample.Text))).TrimStart();
        return asks;
    }

    // When the field has the keys, it takes the waiting text.
    public void Give(bool active)
    {
        if (!active || _typed.Length == 0)
            return;
        ImGui.GetIO().AddInputCharactersUTF8(_typed);
        Forget();
    }

    // The field left. The answer is always false: nothing waits.
    public bool Forget()
    {
        _typed = string.Empty;
        return false;
    }
}
