using System.Numerics;
using Design.Contracts;
using Client.Core.Input;
using Client.App;
using Client.App.Ui;

namespace Client.App.Tests;

// ADR-0261 (row R50, TASK-0577): a ring of a body with no room for each tool turns. ADR-0261 names this file in its enforced-by
// field. The scene: one box, selected, with its ring at the middle of the display.
[Collection(DearImGui.Collection)]
public sealed class RingTurnTests
{
    private static readonly Guid Box = Guid.Parse("76000000-0000-0000-0000-000000000001");
    private static readonly LiveBody Body = new(Box, "Box", "Box", true);

    private static void Step(WindowUi ui, Vector2 display, params InputSample[] samples) => Step(ui, display, null, samples);

    private static void Step(WindowUi ui, Vector2 display, FaceLine? face, params InputSample[] samples)
    {
        ui.Route(samples);
        ui.Frame(1f / 60f, display, Vector2.One, [Body], Box, null, face: face, ringCentre: display / 2f, ringBody: 80f);
    }

    private static InputSample Pointer(Vector2 at, PointerPhase phase, ulong time)
        => new PointerSample(DeviceKind.Touch, 1, 0, at.X, at.Y, 1, PointerButtons.Left, KeyModifiers.None, phase, time);

    private static Vector2 Middle(Vector4 target) => new((target.X + target.Z) / 2f, (target.Y + target.W) / 2f);

    // A swipe from the middle of the target of a tool along the band of the ring by a count of segments.
    private static void Swipe(WindowUi ui, Vector2 display, string from, float segments)
    {
        var ring = ui.RingLayoutOfFrame ?? throw new InvalidOperationException("No ring.");
        var start = Middle(ui.RingTarget(from) ?? throw new InvalidOperationException($"No target {from}."));
        var d = start - ring.Centre;
        var angle = MathF.Atan2(d.Y, d.X) + (segments * (ring.Segment + 0.04f));
        var end = ring.Centre + (new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * d.Length());
        Step(ui, display, Pointer(start, PointerPhase.Down, 0));
        Step(ui, display, Pointer(Vector2.Lerp(start, end, 0.5f), PointerPhase.Move, 50_000_000));
        Step(ui, display, Pointer(end, PointerPhase.Up, 100_000_000));
        Step(ui, display);
        Step(ui, display);
    }

    // Items 1 to 3: on a phone the ring of a box holds each tool of the ring of a large window, less "Rename" (ADR-0131 item 1), in
    // a cycle; with no turn it is the ring of before R50; a swipe turns it by its count of segments and gives no tool; "Dimensions"
    // comes back and takes its tap; each target is at least 48 pixels; three dots show past the last segment.
    [Theory]
    [InlineData(360, 640)]
    [InlineData(412, 915)]
    public void A_Small_Ring_Turns_To_Each_Tool(int width, int height)
    {
        using var large = new WindowUi(string.Empty, Document.Millimetre);
        for (var i = 0; i < 3; i++)
            Step(large, new Vector2(1920, 1080));
        Assert.False(large.RingTurnable);
        var all = large.RingLabels.Where(label => label != WindowUi.RenameLabel).ToHashSet();

        var display = new Vector2(width, height);
        using var ui = new WindowUi(string.Empty, Document.Millimetre, phone: true);
        for (var i = 0; i < 3; i++)
            Step(ui, display);
        Assert.True(ui.RingTurnable);
        // ADR-0803 item 10: a large ring with no room for "does it hold" does not turn for it, and the command line has it.
        Assert.Equal([.. all, BendingTool.Label(ui.Pieces.Texts), FunctionTool.Label(ui.Pieces.Texts)], ui.RingTools.ToHashSet());
        var shown = ui.RingLabels.ToList();
        Assert.Equal(shown, ui.RingTools.Take(shown.Count));
        Assert.Equal([WindowUi.MoveLabel, WindowUi.HideLabel, WindowUi.RemoveBodyLabel, WindowUi.FocusLabel], shown);
        Assert.DoesNotContain(WindowUi.DimensionsLabel, shown);
        Assert.NotNull(ui.ItemRectangle(WindowUi.RingMoreItem));

        // A swipe of one segment back shows the next tool of the cycle at the end, and gives no tool.
        Swipe(ui, display, shown[1], -1f);
        Assert.Equal(1, ui.RingTurns);
        Assert.Equal(ui.RingTools.Skip(1).Take(shown.Count), ui.RingLabels);
        Assert.False(ui.ShowDimensions);

        // A swipe forward goes back.
        Swipe(ui, display, ui.RingLabels[0], 1f);
        Assert.Equal(shown, ui.RingLabels);

        for (var i = 0; i < ui.RingTools.Count && !ui.RingLabels.Contains(WindowUi.DimensionsLabel); i++)
            Swipe(ui, display, ui.RingLabels[1], -1f);
        Assert.Contains(WindowUi.DimensionsLabel, ui.RingLabels);
        foreach (var label in ui.RingLabels)
        {
            var target = ui.RingTarget(label) ?? throw new InvalidOperationException($"No target {label}.");
            Assert.True(target.Z - target.X >= 48f && target.W - target.Y >= 48f, $"The target of {label} is {target}.");
        }

        var tap = Middle(ui.RingTarget(WindowUi.DimensionsLabel)!.Value);
        Step(ui, display, Pointer(tap, PointerPhase.Down, 0));
        Step(ui, display, Pointer(tap, PointerPhase.Up, 50_000_000));
        Step(ui, display);
        Assert.True(ui.ShowDimensions);
    }

    // ADR-0306 item 8: with no selected face a full ring of a PC gives up "Function" and does not turn for it. With a selected face the
    // person is at work on a gap, so the ring shows the tool with no turn, and another tool leaves.
    [Fact]
    public void A_Selected_Face_Brings_The_Function()
    {
        var display = new Vector2(1920, 1080);
        using var ui = new WindowUi(string.Empty, Document.Millimetre);
        var label = FunctionTool.Label(ui.Pieces.Texts);
        for (var i = 0; i < 3; i++)
            Step(ui, display);
        Assert.Equal((false, false), (ui.RingTurnable, ui.RingLabels.Contains(label)));
        for (var i = 0; i < 3; i++)
            Step(ui, display, new FaceLine("Face", true, []));
        Assert.Contains(label, ui.RingLabels);
    }

    // Item 2: the count of segments of a swipe is the nearest whole number, and a release off the band or less than half a segment
    // away gives none.
    [Fact]
    public void The_Steps_Of_A_Swipe_Are_The_Nearest_Whole_Count()
    {
        var ring = new WindowUi.RingLayout(new Vector2(0, 0), 150f, MathF.PI, 1f, 0.3f);
        var radius = 184f;
        Vector2 At(float angle) => new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius;
        Assert.Equal(1, WindowUi.TurnSteps(ring, At(3.5f), At(3.5f + 0.34f)));
        Assert.Equal(-2, WindowUi.TurnSteps(ring, At(3.5f), At(3.5f - 0.70f)));
        Assert.Equal(0, WindowUi.TurnSteps(ring, At(3.5f), At(3.5f + 0.16f)));
        Assert.Equal(0, WindowUi.TurnSteps(ring, At(3.5f), At(3.5f + 0.34f) * 2f));
    }
}
