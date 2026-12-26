using System.Text;
using Client.App.Ui;
using Client.Vulkan;
using Design.Core.Commands;

namespace Client.App.Tests;

// Row S5.16 (TASK-1689; the sheet « electronique », section 7, case 35): the wiring notice in the window and in its three files.
[Collection(DearImGui.Collection)]
public sealed class WiringNoticeTests
{
    private static readonly string[] Wires = ["BAT.plus F1.in 120 red", "BAT.minus CARD.minus 150 black", "F1.out CARD.plus 80 red", "CARD.minus S1.minus 200 black", "CARD.minus S2.minus 260 black", "CARD.minus DRV.minus 90 black",
        "CARD.plus S1.plus 200 red", "CARD.plus S2.plus 260 red", "CARD.plus DRV.plus 90 red", "CARD.bus S1.bus 200 yellow", "CARD.bus S2.bus 260 yellow", "CARD.out DRV.in 95 green", "DRV.outA M1.a 300 blue", "DRV.outB M1.b 300 white"];

    // One touch opens the notice, one touch says that a step is done, and the main button writes the file.
    [Theory]
    [MemberData(nameof(WiringToolTests.Sizes), MemberType = typeof(WiringToolTests))]
    public void The_Steps_And_The_File_By_Touch(uint width, uint height, bool phone) => TestLanguage.In("fr", () =>
    {
        using var screen = Build(width, height, phone);
        WiringToolTests.Press(screen, WiringTool.NoticeItem);
        var tool = screen.Ui.Pieces.WiringTool;
        Assert.Equal(16, tool.Shown.Stages.Count);
        var first = tool.Shown.Stages[0].Key;
        WiringToolTests.Press(screen, WiringTool.StageItem(first));
        Assert.Equal([first], tool.Done);
        var file = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.csv");
        try
        {
            WiringToolTests.Press(screen, WiringTool.StageItem(WiringNotice.Csv));
            Assert.Equal(DialogPurpose.ExportNotice, screen.Dialogs[^1]);
            Assert.Contains("Notice de câblage", screen.Chosen(file, DialogPurpose.ExportNotice).Line);
            Assert.Equal(Encoding.UTF8.GetPreamble(), File.ReadAllBytes(file)[..3]);
            var rows = File.ReadAllLines(file).Skip(1).Select(line => line.Split(';').Select(cell => cell.Trim('"')).ToArray()).ToList();
            Assert.Equal(Wires.ToHashSet(), rows.Skip(2).Select(row => $"{row[2].Split(' ')[0]}.{Pins[row[2].Split(' ')[0]][row[3]]} {row[4].Split(' ')[0]}.{Pins[row[4].Split(' ')[0]][row[5]]} {row[7]} {Colors[row[6]]}").ToHashSet());
            Assert.Equal("1 2 3 4 5 6 7 8 9 10 11 12 13 14 15 16", string.Join(' ', rows.Select(row => row[0])));
            Assert.All(rows, row => Assert.All(Says(row), said => Assert.Contains(said, row[9])));
            Assert.All(rows.Skip(2), row => Assert.Equal(row[7] == "90" ? "" : "0,5", row[8]));
            // The device keeps the steps that are done.
            new DeviceSettings(file + ".json").WiringSteps = tool.Done;
            Assert.Equal([first], new DeviceSettings(file + ".json").WiringSteps);
        }
        finally
        {
            File.Delete(file);
            File.Delete(file + ".json");
        }

        WiringToolTests.Press(screen, WiringTool.StageItem(first));
        Assert.Empty(tool.Done);
        screen.Press(WiringTool.MainItem);
        Assert.Equal(2, screen.Dialogs.Count(purpose => purpose == DialogPurpose.ExportNotice));
    });

    // Two readers of the pages asked for these sentences: where the power of an address comes from, which end stays free, the fuse, and what to measure.
    private static IEnumerable<string> Says(string[] row)
    {
        if (row[1] == "Adresse")
            yield return row[2] == "S1" ? "étapes 3, 7, 10, et son courant vient de CARD" : "étapes 4, 8, 11, et son courant vient de CARD";
        string[] ends = [row[2].Split(' ')[0], row[4].Split(' ')[0]];
        foreach (var free in ends.Where(end => end is "BAT" or "M1" || (end is "S1" or "S2" && row[1] != "Adresse")))
            yield return $"Laisse libre le bout sur {free}.";
        if (ends.Contains("F1"))
            yield return "Fusible F1\u00A0: 5 A.";
        if (ends.Contains("BAT"))
            yield return "pointe rouge sur la broche 2 et noire sur la broche 1";
        if (row[1] != "Adresse" && ends.Contains("S1"))
            yield return "la broche 1 bipe avec le moins connu";
    }

    [VulkanImageFact]
    public void Each_State_Has_Its_Picture() => TestLanguage.In("fr", () =>
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        foreach (var (width, height, phone) in ((uint, uint, bool)[])[(1440, 900, false), (384, 823, true), (360, 640, true)])
        {
            using var screen = Build(width, height, phone);
            screen.Picture(device, "notice-1-list");
            WiringToolTests.Press(screen, WiringTool.NoticeItem);
            foreach (var stage in screen.Ui.Pieces.WiringTool.Shown.Stages.Take(3))
                WiringToolTests.Press(screen, WiringTool.StageItem(stage.Key));
            screen.Picture(device, "notice-2-steps");
        }
    });

    private static readonly Dictionary<string, string> Colors = new() { ["rouge"] = "red", ["noir"] = "black", ["jaune"] = "yellow", ["vert"] = "green", ["bleu"] = "blue", ["blanc"] = "white" };

    // The pins that the notice names by their number.
    private static readonly Dictionary<string, Dictionary<string, string>> Pins = new()
    {
        ["BAT"] = new() { ["1"] = "minus", ["2"] = "plus" }, ["F1"] = new() { ["in"] = "in", ["out"] = "out" }, ["CARD"] = new() { ["1"] = "plus", ["2"] = "minus", ["3"] = "bus", ["4"] = "out" },
        ["S1"] = new() { ["1"] = "minus", ["2"] = "plus", ["3"] = "bus" }, ["S2"] = new() { ["1"] = "minus", ["2"] = "plus", ["3"] = "bus" },
        ["DRV"] = new() { ["1"] = "plus", ["2"] = "minus", ["3"] = "in", ["4"] = "outA", ["5"] = "outB" }, ["M1"] = new() { ["a"] = "a", ["b"] = "b" },
    };

    private static StartScreen Build(uint width, uint height, bool phone)
    {
        var screen = WiringToolTests.Open(width, height, phone);
        var ids = new Dictionary<string, Guid>();
        foreach (var (name, kind, pins, values, plug) in new[]
        {
            ("BAT", "battery", "minus minus number=1, plus plus number=2", "voltsEmpty 5 V, voltsFull 7.25 V", "XT minus plus viewSide=mating"), ("F1", "fuse", "in none, out none", "amps 5 A", ""),
            ("CARD", "card", "plus plus number=1, minus minus number=2, bus digitalBoth number=3, out digitalOut number=4", "", "J1 plus minus bus out viewSide=mating"),
            ("S1", "servo", "minus minus number=1, plus plus number=2, bus digitalBoth number=3 addressDefault=1", "", "J minus plus bus viewSide=wire"),
            ("S2", "servo", "minus minus number=1, plus plus number=2, bus digitalBoth number=3 addressDefault=1", "", "J minus plus bus viewSide=wire"),
            ("DRV", "driver", "plus plus number=1, minus minus number=2, in digitalIn number=3, outA motorOut number=4, outB motorOut number=5", "", "K plus minus in outA outB viewSide=wire"), ("M1", "motor", "a none, b none", "", ""),
        })
            ids[name] = screen.Sent(new AddComponentCommand { ComponentName = name, SheetId = screen.Sent(new AddDataSheetCommand { Sheet = WiringToolTests.Sheet(kind, pins, values, plug) }, "sheetId") }, "componentId");
        screen.Send(new SetComponentSettingCommand { ComponentId = ids["S1"], Key = "address", Value = "2" });
        screen.Send(new SetComponentSettingCommand { ComponentId = ids["S2"], Key = "address", Value = "3" });
        var sheet = screen.Sent(new AddDataSheetCommand { Sheet = WiringToolTests.Sheet("wire", "", "coreMm2 0.5 mm2") }, "sheetId");
        foreach (var words in Wires.Select(wire => wire.Split(' ', '.')))
            screen.Send(new ConnectPinsCommand { ComponentA = ids[words[0]], PinA = words[1], ComponentB = ids[words[2]], PinB = words[3], LengthMillimetres = words[4], Color = words[5], WireSheetId = words[4] == "90" ? null : sheet });
        WiringToolTests.Settle(screen);
        if (Environment.GetEnvironmentVariable("WIRING_NOTICE") is { Length: > 0 } folder)
            foreach (var format in new[] { WiringNotice.Pdf, WiringNotice.Svg, WiringNotice.Csv })
                File.WriteAllBytes(Path.Combine(folder, "notice" + format), new WiringNotice(screen.Ui.Pieces.Texts, screen.Query<Design.Core.Queries.WiringStepsInfo>(new Design.Core.Queries.GetWiringStepsQuery()), "case").Bytes(format));
        return screen;
    }
}
