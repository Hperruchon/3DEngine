using Design.Core.Commands;

namespace Design.Tests.Wiring;

// The cases ELE-19 and ELE-20 as projects: a fuse opens before its wire burns (row S5.10).
public class FuseWiresTests
{
    private const string Thin = "ohmPerMetre20 0.2129 ohm/m, coreMm2 0.081 mm2, coreDiameter 0.381 mm, outerDiameter 0.9 mm, insulationCelsius 80 C";
    private const string Thick = "ohmPerMetre20 0.032415 ohm/m, coreMm2 0.5176 mm2, coreDiameter 0.94 mm, outerDiameter 1.8 mm, insulationCelsius 80 C";
    private const string Pack = "voltsEmpty 8.4 V, voltsFull 8.4 V, ohmLow 0.14 ohm, ohmHigh 0.14 ohm, ampsLong 60 A, capacityAh 2 Ah";
    private const string Rows = "\"tables\":[{\"key\":\"rows\",\"columns\":[{\"key\":\"percent\",\"unit\":\"%\"},{\"key\":\"longestSeconds\",\"unit\":\"s\"}],"
        + "\"rows\":[[\"110\",\"360000\"],[\"135\",\"600\"],[\"160\",\"50\"],[\"200\",\"5\"],[\"350\",\"0.5\"],[\"600\",\"0.1\"]],\"state\":\"published\",\"source\":\"test\"}],";

    // The pack, 50 mm of wire, the fuse, and one card at the end of the two wires.
    private static async Task<(WiringProject Project, Guid Wire, Guid Battery)> Fused(string amps, string wire, string? length = "1000", string near = "50", string breaking = "1000", string load = "0.1")
    {
        WiringProject project = new();
        var sheet = await project.Sheet(WiringProject.Text("wire", values: wire));
        var battery = await project.Part("battery", "p plus, m minus", Pack);
        var fuse = await project.Applied(new AddComponentCommand { ComponentName = "Fuse", SheetId = await project.Sheet(WiringProject.Text("fuse", "a none, b none",
            $"amps {amps} A, voltsMax 32 V, breakingAmps {breaking} A, ohmCold 0.001 ohm", more: Rows)) }, "componentId");
        var card = await project.Part("card", "p plus voltsMin=4 voltsMax=9, m minus", $"amps {load} A");
        await project.Wire(battery, "p", fuse, "a", sheet, near);
        var plus = await project.Wire(fuse, "b", card, "p", sheet, length);
        await project.Wire(battery, "m", card, "m", sheet, length);
        return (project, plus, battery);
    }

    // ELE-20: 10 A burns the thin wire. With 5 A and 2 A, a fault near the fuse has a current that the resistance of the wire does not limit, so the word is below the one of
    // the case, which looks at the far end only. ELE-19: the thick wire holds, and with 5 A the current that the fuse lets pass for an hour is warm for a printed part. The other rows are the place of the fuse, its breaking current and a length that nobody knows.
    [Theory]
    [InlineData("10", Thin, "1000", "50", "1000", "refused", "good")]
    [InlineData("5", Thin, "1000", "50", "1000", "refused", "good")]
    [InlineData("2", Thin, "1000", "50", "1000", "depends", "good")]
    [InlineData("3", Thick, "300", "50", "1000", "good", "good")]
    [InlineData("5", Thick, "300", "50", "1000", "depends", "good")]
    [InlineData("3", Thick, "300", "300", "1000", "good", "depends")]
    [InlineData("3", Thick, "300", "1200", "1000", "good", "refused")]
    [InlineData("3", Thick, "300", "50", "20", "good", "refused")]
    [InlineData("3", Thick, null, "50", "1000", "not-verified", "good")]
    public async Task A_fuse_opens_before_its_wire_burns(string amps, string wire, string? length, string near, string breaking, string ofWire, string ofSource)
    {
        var (project, plus, battery) = await Fused(amps, wire, length, near, breaking);
        var lines = await project.Check();
        Assert.True((ofWire, ofSource) == (lines.Lines.Single(line => line.Kind == "wire-fuse" && line.Subject == plus).Verdict, lines.Lines.Single(line => line.Kind == "protection" && line.Subject == battery).Verdict),
            await project.Words());
    }
}
