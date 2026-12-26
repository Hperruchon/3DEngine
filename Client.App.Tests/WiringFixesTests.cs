using System.Text.RegularExpressions;
using Client.App.Ui;
using Client.Vulkan;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Values;

namespace Client.App.Tests;

// Row S5.10 (TASK-1681; sheet « electronique », EL-11): the list of connections, a ready-made cable and « Corriger ».
[Collection(DearImGui.Collection)]
public sealed class WiringFixesTests
{
    private const string Wire20 = "ohmPerMetre20 0.032415 ohm/m, coreMm2 0.519 mm2, coreDiameter 0.96 mm, outerDiameter 1.8 mm, insulationCelsius 200 C",
        Wire22 = "ohmPerMetre20 0.05315 ohm/m, coreMm2 0.324 mm2, coreDiameter 0.76 mm, outerDiameter 1.7 mm, insulationCelsius 200 C",
        Wire28 = "ohmPerMetre20 0.2129 ohm/m, coreMm2 0.081 mm2, coreDiameter 0.38 mm, outerDiameter 1 mm, insulationCelsius 200 C",
        Pack = "voltsFull 8.4 V, voltsEmpty 6 V, ohmLow 0.14 ohm, ohmHigh 0.14 ohm, ampsLong 20 A, capacityAh 2 Ah",
        Servo = "voltsLow 4 V, voltsHigh 7.4 V, stallAmps 2.027027 A @6 V", Power = "p plus, m minus";

    // The parts are "name | kind | pins | values | plug", and the wires are "part.pin part.pin millimetres".
    private static readonly Dictionary<string, (string Wire, string[] Parts, string[] Wires)> Projects = new()
    {
        ["9"] = (Wire20, [$"Batterie|battery|{Power}|{Pack}", $"Servo|servo|p plus voltsMax=7.4, m minus|{Servo}"], ["Batterie.p Servo.p 150", "Batterie.m Servo.m 150"]),
        ["13"] = (Wire22, [$"Batterie|battery|{Power}|voltsFull 6 V, voltsEmpty 6 V, ohmLow 0.125 ohm, ohmHigh 0.125 ohm, ampsLong 20 A, capacityAh 2 Ah",
            .. Enumerable.Range(1, 4).Select(i => $"Servo {i}|servo|p plus number=1, m minus number=2|{Servo}|c p m contactOhmMax=0.02 contactAmpMax=3")],
            [.. from i in Enumerable.Range(1, 4) from pin in "pm" select $"{(i == 1 ? "Batterie" : $"Servo {i - 1}")}.{pin} Servo {i}.{pin} {(i == 1 ? 300 : 200)}"]),
        ["20"] = (Wire28, [$"Batterie|battery|{Power}|{Pack}", "Fusible|10", $"Carte|card|p plus voltsMax=9, m minus|amps 0.2 A"], ["Batterie.p Fusible.a 50 20", "Fusible.b Carte.p 1000", "Batterie.m Carte.m 1000"]),
        ["27.1"] = (Wire28, ["Carte|card|" + string.Join(", ", Five.Select(i => $"d{i} digitalOut ampsMax=0.012 ampsMaxAll=0.05")) + ", m minus|amps 0.1 A", .. Five.Select(i => $"Diode {i}|sensor|{Power}|amps 0.012 A")],
            [.. Five.Select(i => $"Carte.d{i} Diode {i}.p 100")]),
        ["27.2"] = (Wire28, [$"Batterie|battery|{Power}|voltsFull 5 V, voltsEmpty 5 V, ohmLow 0.1 ohm, ohmHigh 0.1 ohm, ampsLong 5 A, capacityAh 2 Ah", "Carte|card|m minus, d digitalIn voltsMax=3.6|amps 0.1 A"], ["Batterie.m Carte.m 100", "Batterie.p Carte.d 100"]),
        ["27.3"] = (Wire28, ["Carte|card|m minus, d sda, c scl|amps 0.1 A", .. Two.Select(i => $"Capteur {i}|sensor|m minus, d sda addressDefault=54, c scl|amps 0.01 A")], [.. Two.SelectMany(i => new[] { $"Carte.d Capteur {i}.d 100", $"Carte.c Capteur {i}.c 100" })]),
        ["27.4"] = (Wire28, ["Carte|card|m minus, b servoBus|amps 0.1 A", .. Five.Take(4).Select(i => $"Servo {i}|servo|{Power}, b servoBus addressDefault=1|{Servo}")], [.. Five.Take(4).Select(i => $"Carte.b Servo {i}.b 100")]),
    };

    private static IEnumerable<int> Two => [1, 2];

    private static IEnumerable<int> Five => [1, 2, 3, 4, 5];

    // The cases ELE-09, ELE-13, ELE-20 and the four parts of ELE-27: the word is at the part or at the wire that has the error.
    [Theory]
    [InlineData("9", "Servo", Verdict.Refused, "Broche + : La tension ne convient pas à cette pièce. Avec la source pleine. Calculé : 8,4 V. Permis : de 4 V à 7,4 V.")]
    [InlineData("13", "Batterie + vers Servo 1 +", Verdict.Depends, "Courant : ça dépend. Calculé : 9,01 A. Permis : 3 A au plus.")]
    [InlineData("20", "Fusible b vers Carte +", Verdict.Refused, "Le fil brûle avant le fusible. Mets un fusible plus petit ou un fil plus gros. Calculé : 59,3 A.")]
    [InlineData("27.1", "Carte", Verdict.Refused, "Les broches de cette carte donnent trop de courant ensemble. Calculé : 0,06 A. Permis : 0,05 A au plus.")]
    [InlineData("27.2", "Carte", Verdict.Refused, "5 V. Permis : 3,6 V au plus.")]
    [InlineData("27.3", "Capteur 2", Verdict.Refused, "Broche d : Deux pièces du même bus ont la même adresse.")]
    [InlineData("27.4", "Servo 4", Verdict.Refused, "Broche b : Deux pièces du même bus ont la même adresse.")]
    public void An_Error_Shows_At_Its_Place(string name, string place, Verdict word, string sentence) => TestLanguage.In("fr", () =>
    {
        using var screen = Build(name);
        var shown = WiringToolTests.Shown(screen);
        var reasons = shown.Parts.FirstOrDefault(part => part.Name == place)?.Reasons ?? shown.Wires.Single(wire => wire.Label == place).Reasons;
        Assert.True(reasons.Any(reason => reason.Word == word && Plain(reason.Text).Contains(sentence)), string.Join("\n", reasons));
    });

    // Each correction gives the count that it promises, it adds no "refused", and one step back takes it away.
    [Theory]
    [InlineData("9", "Batterie + vers Servo +", 1440, 900, false, "")]
    [InlineData("13", "Batterie + vers Servo 1 +", 384, 823, true, "Un fil pour chaque moteur")]
    [InlineData("20", "Fusible b vers Carte +", 360, 640, true, "Un fil plus gros|Un autre fusible")]
    public void A_Correction_Keeps_Its_Promise(string name, string label, uint width, uint height, bool phone, string names) => TestLanguage.In("fr", () =>
    {
        using var screen = Build(name, width, height, phone);
        Ask(screen, label);
        var fixes = screen.Ui.Pieces.WiringTool.Fixes;
        Assert.True(names.Split('|', StringSplitOptions.RemoveEmptyEntries).All(one => fixes.Any(fix => fix.Name.StartsWith(one))) && fixes.Count <= 3 && fixes.Count == 0 == (names == ""), string.Join("\n", fixes));
        for (var i = 0; i < fixes.Count; i++)
        {
            var before = Counts(screen);
            Ask(screen, label);
            WiringToolTests.Press(screen, WiringTool.FixItem(i));
            Assert.Null(screen.Line.Text);
            WiringToolTests.Settle(screen);
            var after = Counts(screen);
            Assert.True(after.Refused <= before.Refused, fixes[i].Name);
            Assert.Equal(fixes[i].Before.Word == Verdict.Refused ? $"Refus en tout : {before.Refused} avant, {after.Refused} après" : $"« Ça dépend » en tout : {before.Depends} avant, {after.Depends} après",
                Plain(fixes[i].Count));
            screen.Send(new UndoCommand());
            WiringToolTests.Settle(screen);
            Assert.Equal(before, Counts(screen));
        }
    });

    // The two plugs of the pins take one cable. It has one length, and « Débrancher » takes the whole cable away.
    [Fact]
    public void A_Ready_Made_Cable_Joins_All_Pins_Of_Two_Plugs() => TestLanguage.In("fr", () =>
    {
        using var screen = Build("13");
        var sheet = screen.Sent(new AddDataSheetCommand { Sheet = WiringToolTests.Sheet("cable", "", Wire22) }, "sheetId");
        screen.Send(new SetDataValueCommand { SheetId = sheet, Key = "pinMap", Text = "1-1, 2-2", Unit = "1", State = "measured", Source = "Meter.", Date = "2026-12-26" });
        WiringToolTests.Settle(screen);
        var tool = screen.Ui.Pieces.WiringTool;
        foreach (var pin in "+-")
        {
            WiringToolTests.Press(screen, WiringTool.WireItem(tool.Shown.Wires.Single(wire => wire.Label == $"Servo 3 {pin} vers Servo 4 {pin}").Id));
            WiringToolTests.Press(screen, WiringTool.CutItem);
            WiringToolTests.Settle(screen);
        }

        var count = tool.Shown.Wires.Count;
        foreach (var item in new[] { WiringTool.PartItem(WiringToolTests.Id(screen, "Servo 3")), WiringTool.PinItem("p"), WiringTool.PartItem(WiringToolTests.Id(screen, "Servo 4")), WiringTool.PinItem("p"), WiringTool.CableItem, WiringTool.MainItem })
            WiringToolTests.Press(screen, item);
        Assert.Null(screen.Line.Text);
        WiringToolTests.Settle(screen);
        Assert.Equal(count + 2, tool.Shown.Wires.Count);
        WiringToolTests.Length(screen, "250");
        var cable = tool.Shown.Wires.Where(wire => wire.Cable is not null).ToList();
        Assert.Equal(["250 mm", "250 mm"], cable.Select(wire => Plain(wire.Length!)));
        WiringToolTests.Press(screen, WiringTool.CutItem);
        WiringToolTests.Settle(screen);
        Assert.Equal(count, tool.Shown.Wires.Count);
    });

    [VulkanImageFact]
    public void Each_State_Has_Its_Picture() => TestLanguage.In("fr", () =>
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        foreach (var (width, height, phone) in ((uint, uint, bool)[])[(1440, 900, false), (384, 823, true), (360, 640, true)])
        {
            foreach (var (name, label) in new[] { ("20", "Fusible b vers Carte +"), ("13", "Batterie + vers Servo 1 +") })
            {
                using var screen = Build(name, width, height, phone, bodies: true);
                screen.Picture(device, $"fix-{name}-1-list");
                WiringToolTests.Press(screen, WiringTool.WireItem(WiringToolTests.Shown(screen).Wires.Single(wire => wire.Label == label).Id));
                screen.Picture(device, $"fix-{name}-2-wire");
                Ask(screen, label);
                screen.Picture(device, $"fix-{name}-3-fixes");
            }
        }
    });

    private static string Plain(string text) => text.Replace('\u00a0', ' ');

    private static (int Refused, int Depends) Counts(StartScreen screen)
    {
        var lines = screen.Query<ElectricReport>(new CheckElectricQuery()).Lines;
        return (lines.Count(line => line.Verdict == "refused"), lines.Count(line => line.Verdict == "depends"));
    }

    private static void Ask(StartScreen screen, string label)
    {
        var tool = screen.Ui.Pieces.WiringTool;
        while (screen.Ui.ItemRectangle(WiringTool.BackItem) is not null)
            WiringToolTests.Press(screen, WiringTool.BackItem);
        WiringToolTests.Press(screen, WiringTool.WireItem(tool.Shown.Wires.Single(wire => wire.Label == label).Id));
        screen.Press(WiringTool.MainItem);
        Assert.NotNull(tool.Fixing);
        screen.Frames(2);
        for (var i = 0; i < 2000 && tool.FixWaits is not null; i++)
        {
            Thread.Sleep(2);
            screen.Frame();
        }

        Assert.Null(tool.FixWaits);
        screen.Frames(2);
    }

    private static StartScreen Build(string name, uint width = 1440, uint height = 900, bool phone = false, bool bodies = false)
    {
        var (wire, parts, wires) = Projects[name];
        var screen = WiringToolTests.Open(width, height, phone, bodies);
        var live = bodies ? screen.Live.Select(body => body.Id).ToList() : [];
        Dictionary<string, Guid> ids = [], sheets = [];
        foreach (var (i, part) in parts.Select(part => part.Split('|')).Index())
        {
            var text = part.Length == 2 ? screen.Query<LibraryInfo>(new GetLibraryQuery()).Sheets.Single(sheet => sheet.Key == "atof-3a").Text.Replace("\"atof-3a\"", "\"atof-10a\"").Replace("ATOF, 3 A", "ATOF, 10 A").Replace("\"value\":\"3\"", "\"value\":\"10\"")
                : WiringToolTests.Sheet(part[1], part[2], part[3], part.ElementAtOrDefault(4) ?? "");
            ids[part[0]] = screen.Sent(new AddComponentCommand { ComponentName = part[0], SheetId = screen.Sent(new AddDataSheetCommand { Sheet = text }, "sheetId"), BodyId = i < live.Count ? live[i] : null }, "componentId");
        }

        foreach (var words in wires.Select(one => Regex.Match(one, @"^(.+)\.(\w+) (.+)\.(\w+) (\d+)( 20)?$").Groups))
        {
            var kind = words[6].Success ? Wire20 : wire;
            if (!sheets.TryGetValue(kind, out var sheet))
                sheets[kind] = sheet = screen.Sent(new AddDataSheetCommand { Sheet = WiringToolTests.Sheet("wire", "", kind) }, "sheetId");
            screen.Send(new ConnectPinsCommand { ComponentA = ids[words[1].Value], PinA = words[2].Value, ComponentB = ids[words[3].Value], PinB = words[4].Value, WireSheetId = sheet, LengthMillimetres = words[5].Value });
        }

        WiringToolTests.Settle(screen);
        return screen;
    }
}
