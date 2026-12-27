using System.Numerics;
using Design.Contracts;
using Client.App;
using Client.App.Ui;

namespace Client.App.Tests;

// ADR-0221 (phase R47, TASK-0531): on a phone the units of the window are the points of Android (dp), and each control of
// the home screen, the ring and the pad is at least 48 units in each direction, so at least 48 dp. The layout rule of
// ADR-0113 holds for the interface of a phone at the sizes in points of the S23 Ultra and of the emulator of the pipeline.
// The desktop keeps 44 units. ADR-0221 names this file in its enforced-by field.
[Collection(DearImGui.Collection)]
public sealed class PhoneTargetTests
{
    // ADR-0221 item 1: the S23 Ultra (1440 by 3088 pixels at 3.75) and the emulator (1080 by 2253 at 2.625) in points, in
    // portrait and in landscape, and the smallest phone of ADR-0113 item 1.
    public static TheoryData<int, int> Sizes => new()
    {
        { 384, 823 }, { 411, 858 }, { 823, 384 }, { 858, 411 }, { 360, 640 },
    };

    // Row S5.9 (EL-10): five touches and no drag make a wire on the smallest phone. Each target has 48 units, and the sheet of the tool hides no part.
    [Fact]
    public void Five_Touches_Make_A_Wire_On_The_Smallest_Phone() => TestLanguage.In("fr", () =>
    {
        using var screen = WiringToolTests.Open(360, 640, true, bodies: true);
        WiringToolTests.Case2(screen, bodies: true);
        var (battery, motor) = (WiringToolTests.Id(screen, "Batterie"), WiringToolTests.Id(screen, "Moteur"));
        foreach (var target in new[] { WiringTool.PartItem(battery), WiringTool.PinItem("p"), WiringTool.PartItem(motor), WiringTool.PinItem("p"), WiringTool.MainItem })
        {
            screen.Press(target);
            WiringToolTests.Settle(screen);
            Assert.All(screen.Ui.ItemRectangles.Where(item => item.Key.StartsWith("Wiring ", StringComparison.Ordinal)),
                item => Assert.True(item.Value.Z - item.Value.X >= 47.5f && item.Value.W - item.Value.Y >= 47.5f, $"{target}: {item}"));
            var top = screen.Ui.Pieces.WiringTool.Box!.Value.Y;
            Assert.All(screen.Live.Select(body => screen.Box(body.Id)).SelectMany(box => ((double, double, double)[])[box.Min, box.Max, (box.Min.X, box.Max.Y, box.Min.Z), (box.Max.X, box.Min.Y, box.Min.Z)]),
                corner => Assert.InRange(screen.Place(corner.Item1, corner.Item2, corner.Item3).Y, TopBar.SmallRoom, top));
        }

        Assert.Single(WiringToolTests.Shown(screen).Wires);
        // The whole scene comes back with the end of the tool.
        var ceiling = screen.Ui.Pieces.WiringTool.Ceiling;
        screen.Press(WiringTool.CloseItem);
        screen.Frames(2);
        Assert.Contains(screen.Live.Select(body => screen.Box(body.Id)), box => screen.Place(box.Max.X, box.Min.Y, box.Min.Z).Y > ceiling);
    });

    // The controls of the home screen, the anchors and the pad, by the names of their items.
    private static bool Target(string name)
        => name is StartSheet.OpenItem or StartSheet.AxisItem or StartSheet.ArmItem or StartSheet.BackItem or StartSheet.NewItem or "Frame" or TopBar.BackItem
            || name.StartsWith("Recent:", StringComparison.Ordinal)
            || name.StartsWith(NumberPad.Item(string.Empty), StringComparison.Ordinal);
}
