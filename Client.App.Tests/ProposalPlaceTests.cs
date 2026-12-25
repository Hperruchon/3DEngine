using System.Numerics;
using Design.Core.Queries;
using Client.App;
using Client.App.Ui;

namespace Client.App.Tests;

// ADR-0134 (phase R18n, TASK-0365): the arc of a proposal on the ring of the selected body lies on no row of the body and on
// no tool of the ring: its ring moves right of the rows, and the command lines keep off the tools. With no GPU. ADR-0134 names
// this file in its enforced-by field.
[Collection(DearImGui.Collection)]
public sealed class ProposalPlaceTests
{
    private static readonly Guid Bracket = Guid.Parse("77000000-0000-0000-0000-000000000001");
    private static readonly Guid Sketch = Guid.Parse("77000000-0000-0000-0000-000000000002");
    private static readonly Guid Width = Guid.Parse("77000000-0000-0000-0000-000000000003");
    private static readonly LiveBody Body = new(Bracket, "Extrude", "Bracket", true);

    private static readonly IReadOnlyList<HistoryStep> Steps =
    [
        new(Bracket, "Extrude", "Bracket", GetFeaturesQueryHandler.Correct, null, HistoryTap.SelectBody),
        new(Sketch, "CreateSketch", "Plate on XY", GetFeaturesQueryHandler.Correct, null, HistoryTap.EditSketch, true),
    ];

    private static readonly ProposalCard Card = new(Guid.Parse("77000000-0000-0000-0000-000000000009"), "Widen the bracket to 75 mm",
        ["SetSketchConstraintValue 77000000 77000000 75"], Values: [new ProposedValue(Sketch, Width, null, 75) { Name = "Plate", Label = "C1", Now = 60 }],
        CommandIds: [Guid.Parse("77000000-0000-0000-0000-00000000000a")]);

    private static bool Meets(Vector4 a, Vector4 b) => a.X < b.Z && b.X < a.Z && a.Y < b.W && b.Y < a.W;

    // Items 1 and 2 (gap H2): at each landscape size, with the body at three places, each item of the arc is inside the
    // display, no item of the arc lies on the rows of the body, and neither the caption nor a line lies on the target of a tool
    // of the ring that shows. Until TASK-0365 the arc and Reject lay on the rows "Made from" and "Distance" at 1024 by 768.
    // ADR-0152 (phase P0.157, TASK-0388): under 1024 pixels wide a smaller ring of the arc is right of the rows; until
    // TASK-0388 the arc stayed on the ring of the body at 800 by 600 and 900 by 600 and lay on the rows (R-0066).
    [Theory]
    [InlineData(800, 600, true)]
    [InlineData(900, 600, true)]
    [InlineData(1024, 768, true)]
    [InlineData(1280, 720, true)]
    [InlineData(1440, 900, true)]
    [InlineData(1920, 1080, true)]
    public void The_Arc_Lies_On_No_Row(int width, int height, bool large)
    {
        var display = new Vector2(width, height);
        IReadOnlyList<EdgeValues.Value> values =
        [
            new(EdgeValues.DistanceKey(Bracket), "10.000 mm", new Vector2(width * 0.3f, height * 0.6f), 10, Bracket, null, null, "Distance"),
            new(EdgeValues.ConstraintKey(Width), "60.000 mm", new Vector2(width * 0.45f, height * 0.4f), 60, Bracket, Sketch, Width, "Width", Name: "C1"),
        ];
        var faults = new List<string>();
        var moved = 0;
        foreach (var across in new[] { 0.4f, 0.5f, 0.6f })
        {
            var centre = new Vector2(width * across, height * 0.55f);
            using var ui = new WindowUi("http://127.0.0.1:5180", Design.Contracts.Document.Millimetre);
            for (var frame = 0; frame < 3; frame++)
            {
                ui.Route([]);
                ui.Frame(1f / 60f, display, Vector2.One, [Body], Bracket, null, values: values, history: Steps, proposals: [Card]);
            }

            var rows = ui.RowsArea ?? throw new InvalidOperationException("No rows.");
            var ring = ui.ProposalRing ?? throw new InvalidOperationException("No ring.");
            moved += ring.Centre.X > centre.X + 1f ? 1 : 0;
            var arc = new[] { WindowUi.ProposalRejectItem, WindowUi.ProposalAcceptItem }.Concat(ui.ProposalTexts.Keys.Where(item => item.StartsWith("Proposal:", StringComparison.Ordinal) && item != WindowUi.ProposalWaitingItem))
                .Select(item => (Item: item, Box: ui.ItemRectangle(item))).Where(entry => entry.Box is not null).Select(entry => (entry.Item, Box: entry.Box!.Value))
                .Concat(ui.ProposalWords.Select(word => (Item: "word", Box: word))).ToList();
            foreach (var (item, box) in arc)
            {
                if (large && Meets(box, rows))
                    faults.Add($"{across}: {item} {box} lies on the rows {rows}");
                if (box.X < 0f || box.Y < 0f || box.Z > width || box.W > height)
                    faults.Add($"{across}: {item} {box} is out of the display");
            }
        }

        Assert.True(faults.Count == 0, string.Join("; ", faults));
        if (width <= 1024)
            Assert.True(moved > 0, $"No ring of the arc moved right of the rows at {width} by {height}.");
    }

    // Finding V183 of the codebase review of 2026-11-14 (c) (TASK-0367): with the chip of the width at each place inside the
    // ring, each block of lines that moved left has the left corners of its plate inside the inner circle (ADR-0134 item 2).
    // The plate is 10 pixels wider than the widest line on each side, 6 pixels higher than the first line and 6 pixels lower
    // than the last.
    [Theory]
    [InlineData(1024, 768)]
    [InlineData(1366, 768)]
    [InlineData(1440, 900)]
    public void A_Block_That_Moves_Left_Stays_Inside_The_Inner_Circle(int width, int height)
    {
        var display = new Vector2(width, height);
        var centre = new Vector2(width * 0.5f, height * 0.52f);
        var faults = new List<string>();
        var moved = 0;
        for (var dx = -240; dx <= 240; dx += 30)
        {
            for (var dy = -240; dy <= 60; dy += 15)
            {
                IReadOnlyList<EdgeValues.Value> values = [new(EdgeValues.ConstraintKey(Width), "60.000 mm", centre + new Vector2(dx, dy), 60, Bracket, Sketch, Width, "Width", Name: "C1")];
                using var ui = new WindowUi("http://127.0.0.1:5180", Design.Contracts.Document.Millimetre);
                for (var frame = 0; frame < 3; frame++)
                {
                    ui.Route([]);
                    ui.Frame(1f / 60f, display, Vector2.One, [Body], Bracket, null, values: values, history: Steps, proposals: [Card]);
                }

                var ring = ui.ProposalRing ?? throw new InvalidOperationException("No ring.");
                var lines = ui.ProposalTexts.Keys.Where(item => item.StartsWith("Proposal:line:", StringComparison.Ordinal) || item is WindowUi.ProposalCountItem or WindowUi.ProposalWholeCaptionItem)
                    .Select(item => ui.ItemRectangle(item)).Where(box => box is not null).Select(box => box!.Value).ToList();
                if (lines.Count == 0)
                    continue;
                var plate = new Vector4(lines.Min(box => box.X) - 10f, lines.Min(box => box.Y) - 6f, lines.Max(box => box.Z) + 10f, lines.Max(box => box.W) + 6f);
                if ((plate.X + plate.Z) / 2f >= ring.Centre.X - 1f)
                    continue;
                moved++;
                foreach (var corner in new[] { new Vector2(plate.X, plate.Y), new Vector2(plate.X, plate.W) })
                {
                    if (Vector2.Distance(corner, ring.Centre) > ring.Inner + 0.5f)
                        faults.Add($"chip at {dx}/{dy}: the corner {corner} of the plate {plate} is {Vector2.Distance(corner, ring.Centre) - ring.Inner} pixels past the inner circle");
                }
            }
        }

        Assert.True(faults.Count == 0, string.Join("; ", faults));
    }
}
