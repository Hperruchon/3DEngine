using Design.Core.Commands;

namespace Design.Tests.Wiring;

// The cases ELE-19 and ELE-20 as projects, and the inputs of the review: a fuse opens before its wire burns, and the pins of a card give enough current (row S5.10).
public class FuseWiresTests
{
    private const string Pack = "voltsEmpty 8.4 V, voltsFull 8.4 V, ohmLow 0.14 ohm, ohmHigh 0.14 ohm, ampsLong 60 A, capacityAh 2 Ah";
    private const string Rows = "\"tables\":[{\"key\":\"rows\",\"columns\":[{\"key\":\"percent\",\"unit\":\"%\"},{\"key\":\"longestSeconds\",\"unit\":\"s\"}],"
        + "\"rows\":[[\"110\",\"360000\"],[\"135\",\"600\"],[\"160\",\"50\"],[\"200\",\"5\"],[\"350\",\"0.5\"],[\"600\",\"0.1\"]],\"state\":\"published\",\"source\":\"test\"}],";

    private static readonly Dictionary<string, string> Wires = new()
    {
        ["thin"] = "ohmPerMetre20 0.2129 ohm/m, coreMm2 0.081 mm2, coreDiameter 0.381 mm, outerDiameter 0.9 mm, insulationCelsius 80 C",
        ["thick"] = "ohmPerMetre20 0.032415 ohm/m, coreMm2 0.5176 mm2, coreDiameter 0.94 mm, outerDiameter 1.8 mm, insulationCelsius 80 C",
    };

    // Each row: the fuses with their breaking current (? is a source with no highest resistance), the wires with their sheet and their millimetres (? is not known), and the words of the source and of the first wire.
    // ELE-20: 10 A burns the thin wire. With 2 A, a fault near the fuse has a current that the resistance of the wire does not limit, so the word is below the one of the case,
    // which looks at the far end only. ELE-19: the thick wire holds the fault, but 5 A lets a current pass for an hour that is warm for a printed part.
    [Theory]
    [InlineData("f 10 1000", "f.b c.p thin 1000, b.p f.a thin 50, b.m c.m thin 1000", "good", "refused")]
    [InlineData("f 5 1000", "f.b c.p thin 1000, b.p f.a thin 50, b.m c.m thin 1000", "good", "refused")]
    [InlineData("f 2 1000", "f.b c.p thin 1000, b.p f.a thin 50, b.m c.m thin 1000", "good", "depends")]
    [InlineData("f 5 1000", "f.b c.p thick 300, b.p f.a thick 50, b.m c.m thick 300", "good", "depends")]
    [InlineData("f 3 1000", "f.b c.p thick 300, b.p f.a thick 50, b.m c.m thick 300", "good", "good")]
    [InlineData("f 3 1000", "f.b c.p thick 300, b.p f.a thick 300, b.m c.m thick 300", "depends", "good")]
    [InlineData("f 3 1000", "f.b c.p thick 300, b.p f.a thick 1200, b.m c.m thick 300", "refused", "good")]
    [InlineData("f 3 1000", "f.b c.p thick ?, b.p f.a thick 50, b.m c.m thick 300", "good", "not-verified")]
    [InlineData("f 3 1000", "f.b c.p thick 300, b.p f.a none 1200, b.m c.m thick 300", "not-verified", "not-verified")]
    [InlineData("f 3 20", "f.b c.p thick 300, b.p f.a thick 50, b.m c.m thick 300", "refused", "good")]
    [InlineData("f 3 20 ?", "f.b c.p thick 300, b.p f.a thick 50, b.m c.m thick 300", "not-verified", "not-verified")]
    [InlineData("f 30 1000, g 3 20", "g.b c.p thick 300, b.p f.a thick 50, f.b g.a thick 50, b.m c.m thick 300", "refused", "good")]
    [InlineData("f 4 1000, g 4 1000", "b.m j.a thick 300, b.p f.a thick 50, b.p g.a thick 50, f.b c.p thick 300, g.b d.p thick 300, c.m j.b thick 100, d.m j.c thick 100", "good", "depends")]
    [InlineData("f 10 1000, g 10 1000", "f.b c.p thin 1000, b.p f.a thin 50, b.p g.a thin 50, g.b c.p thin 1000, b.m c.m thin 1000", "not-verified", "not-verified")]
    [InlineData("f 10 1000", "j.b c.p thin 1000, j.c c.p thick 100, b.p f.a thick 50, f.b j.a thick 50, b.m c.m thick 300", "good", "depends")]
    [InlineData("f 1..10 1000", "f.b c.p thin 1000, b.p f.a thin 50, b.m c.m thin 1000", "good", "depends")]
    public async Task A_fuse_opens_before_its_wire_burns(string fuses, string wires, string ofSource, string ofWire)
    {
        WiringProject project = new();
        Dictionary<string, Guid> parts = new() { ["b"] = await project.Part("battery", "p plus, m minus", fuses.Contains('?') ? Pack.Replace("ohmHigh 0.14 ohm, ", "") : Pack), ["j"] = await project.Part("connector", "a none, b none, c none", links: "a-b ohm=0, b-c ohm=0") };
        foreach (var fuse in fuses.Split(", ").Select(one => one.Split(' ')))
            parts[fuse[0]] = await project.Applied(new AddComponentCommand { ComponentName = "Fuse", SheetId = await project.Sheet(WiringProject.Text("fuse", "a none, b none",
                $"amps {fuse[1]} A, voltsMax 32 V, breakingAmps {fuse[2]} A, ohmCold 0.001 ohm", more: Rows)) }, "componentId");
        foreach (var (card, amps) in new[] { ("c", "0.1"), ("d", "3") }.Where(one => wires.Contains(one.Item1 + ".p")))
            parts[card] = await project.Part("card", "p plus voltsMin=4 voltsMax=9, m minus", $"amps {amps} A");
        List<Guid> made = [];
        foreach (var wire in wires.Split(", ").Select(one => one.Split(' ', '.')))
            made.Add(await project.Wire(parts[wire[0]], wire[1], parts[wire[2]], wire[3], Wires.TryGetValue(wire[4], out var text) ? await project.Sheet(WiringProject.Text("wire", values: text)) : null, wire[5] == "?" ? null : wire[5]));
        var lines = (await project.Check()).Lines;
        Assert.True((ofSource, ofWire) == (lines.Single(line => line.Kind == "protection").Verdict, lines.Single(line => line.Kind == "wire-fuse" && line.Subject == made[0]).Verdict), await project.Words());
    }

    // The card gives 20 mA for each pin and 30 mA for all. The parts take "amps" from its pins d1 and d2.
    [Theory]
    [InlineData("digitalOut", "0.01", "0.01", "published", "", "good")]
    [InlineData("digitalOut", "0.018", "0.018", "published", "", "refused")]
    [InlineData("digitalBoth", "0.018", "0.018", "published", "", "refused")]
    [InlineData("digitalOut", "0.01", "0.05", "published", "", "refused")]
    [InlineData("digitalOut", "0.01", "0.005..0.03", "published", "", "depends")]
    [InlineData("digitalOut", "0.01", "0.01", "supposed", "", "depends")]
    [InlineData("digitalOut", "0.01", "0.01", "published", ", q plusOut voltsMin=2 voltsMax=2 ampsMax=1", "not-verified")]
    [InlineData("digitalOut", "0.05", "0.01", "published", ", q plus voltsMin=2 voltsMax=9", "depends")]
    public async Task The_pins_of_a_card_give_enough_current_together(string role, string first, string second, string state, string gives, string word)
    {
        const string Limits = " voltsMin=0 voltsMax=3.3 ampsMax=0.02 ampsMaxAll=0.03";
        WiringProject project = new();
        var battery = await project.Part("battery", "p plus, m minus", Pack);
        var card = await project.Applied(new AddComponentCommand { ComponentName = "Card", SheetId = await project.Sheet(
            WiringProject.Text("card", $"p plus voltsMin=4 voltsMax=9, m minus, d1 digitalOut{Limits}, d2 {role}{Limits}", "amps 0.05 A", state: state)) }, "componentId");
        await project.Join(battery, "p", card, "p");
        await project.Join(battery, "m", card, "m");
        foreach (var (pin, amps) in new[] { ("d1", first), ("d2", second) })
        {
            var sensor = await project.Part("sensor", "p plus voltsMin=2 voltsMax=5, m minus" + gives, $"amps {amps} A");
            await project.Join(card, pin, sensor, "p");
            await project.Join(battery, "m", sensor, "m");
            if (gives.Contains("plus "))
                await project.Join(battery, "p", sensor, "q");
            else if (gives.Length > 0)
                await project.Join(sensor, "q", await project.Part("sensor", "p plus voltsMin=2 voltsMax=5", "amps 0.05 A"), "p");
        }

        Assert.True(word == (await project.Line("pin-currents")).Verdict, await project.Words());
    }
}
