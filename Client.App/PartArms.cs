using Client.App.Ui;
using Client.Core.Input;

namespace Client.App;

// Row B2.5 (TASK-0674, screens.md 2.2): « Réunir » has three modes, and it needs two parts.
internal enum JoinMode
{
    Union,
    Cut,
    Common,
}

// Row B2.5: the arm of one tap of the scene, a state of the client (ADR-0007). A tap to select gives the tap. The key Escape gives null
// and ends the arm.
internal class PartArm
{
    // The part in the hand when the arm started, or null when no arm is active.
    public Guid? Body { get; private set; }

    public void Arm(Guid body) => Body = body;

    public void End() => Body = null;

    public bool Take(Intent intent, out SelectIntent? tap)
    {
        ArgumentNullException.ThrowIfNull(intent);
        tap = intent as SelectIntent;
        if (Body is null || (tap is null && intent is not CancelIntent { ByKey: true }))
            return false;
        if (tap is null)
            End();
        return true;
    }
}

// « Réunir »: the next tap names the other part, and the card gives the mode.
internal sealed class JoinArm : PartArm
{
    public JoinMode Mode { get; set; }

    public FunctionTool.Sheet Sheet(string name)
    {
        var (sentence, key) = Mode switch
        {
            JoinMode.Cut => ("join.cut-says", "join.cut"),
            JoinMode.Common => ("join.common-says", "join.common"),
            _ => ("join.union-says", "join.union"),
        };
        FunctionTool.Choice Way(JoinMode mode, string label) => new(WindowTexts.Say(label), new JoinModeAction(mode), label == key);
        return new(WindowTexts.Say(sentence, name), [WindowTexts.Say("join.touch")],
            [Way(JoinMode.Union, "join.union"), Way(JoinMode.Cut, "join.cut"), Way(JoinMode.Common, "join.common"), new(WindowTexts.Say("join.cancel"), new CloseJoinAction())]);
    }
}
