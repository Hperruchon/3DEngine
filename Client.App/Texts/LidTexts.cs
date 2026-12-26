using Design.Core.Commands;

namespace Client.App;

// ADR-0618 item 8 (row B5.5, TASK-1229): what the card of a lid that slides says about its hold. The card itself is the row B5.3.
internal static class LidTexts
{
    public static string Hold(string? held) => WindowTexts.Say(held == CutForLidCommand.Arms ? "lid.arms" : "lid.free");
}
