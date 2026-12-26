using System.Text;
using Client.App.Ui;
using Client.Vulkan;
using Design.Core.Commands;
using Design.Core.Export;
using Design.Core.Queries;
using Design.Values;

namespace Client.App.Tests;

// Row S5.16 (TASK-0832, ADR-0413): the pages of « Notice de câblage », their files, and « Fait » in the tool « Câbler ».
[Collection(DearImGui.Collection)]
public sealed class WiringNoticeTests
{
    // Case 35 with plugs that the sheets show from their mating side. ELE-35 gives the list.
    internal const string Wires = "BAT.plus - F1.in; BAT.minus - CARD.minus; F1.out - CARD.plus; CARD.minus - S1.minus; CARD.minus - S2.minus; CARD.minus - DRV.minus; CARD.plus - S1.plus; CARD.plus - S2.plus; "
        + "CARD.plus - DRV.plus; CARD.bus - S1.bus; CARD.bus - S2.bus; CARD.out - DRV.in; DRV.outA - M1.a; DRV.outB - M1.b";

    [Fact]
    public void The_files_hold_each_wire_and_the_battery_is_last() => TestLanguage.In("fr", () =>
    {
        using var screen = WiringToolTests.Open(1440, 900, phone: false);
        Machine(screen);
        var info = screen.Query<WiringStepsInfo>(new GetWiringStepsQuery());
        var pages = WiringNotice.Pages(info);
        // 16 steps, and the list before the first power stands before the two wires of the battery.
        Assert.Equal((17, "Avant le premier courant"), (pages.Count, pages[14].Title));
        Assert.Contains(Texts(pages[14].Picture), text => text.Contains("entre 5 et 7,25 V", StringComparison.Ordinal));
        // The pin of the servo stands at the right, because its plug is seen from the side of the wire.
        var minus = pages[2].Picture;
        Assert.Contains("Prise vue du côté du fil", Texts(minus));
        Assert.Equal(["3", "2", "1"], minus.Shapes.OfType<PictureText>().Where(text => text.IsCentred && text.Text is "1" or "2" or "3").OrderBy(text => text.X).Select(text => text.Text));
        Assert.Contains(Texts(minus), text => text.StartsWith("L’ordre des broches n’est pas confirmé", StringComparison.Ordinal));
        Assert.All(pages, page => Assert.All(page.Picture.Shapes.OfType<PictureText>(), text => Assert.InRange(text.Y, 0, page.Picture.Height)));

        var csv = Encoding.UTF8.GetString(WiringNotice.File(info, SheetFormat.Csv));
        Assert.StartsWith("\ufeffÉtape;Type;Étiquette;", csv, StringComparison.Ordinal);
        Assert.Equal(17, csv.Split("\r\n", StringSplitOptions.RemoveEmptyEntries).Length);
        Assert.Contains("\r\n16;Fil de la source;", csv, StringComparison.Ordinal);
        var pdf = Encoding.ASCII.GetString(WiringNotice.File(info, SheetFormat.Pdf));
        Assert.Contains("/Count 17 >>", pdf, StringComparison.Ordinal);
        Assert.DoesNotContain("?", string.Concat(pdf.Split('\n').Where(line => line.Contains(" Tj", StringComparison.Ordinal))), StringComparison.Ordinal);
        Assert.Equal(17, System.Xml.Linq.XDocument.Parse(Encoding.UTF8.GetString(WiringNotice.File(info, SheetFormat.Svg))).Root!.Elements().Count(one => one.Name.LocalName == "g"));

        string? saved = null;
        Assert.Equal("La notice de câblage est dans machine.csv.", SheetExports.WriteNotice(screen.Session, SheetFormat.Csv, "machine", (path, _) =>
        {
            saved = path;
            return null;
        }));
        Assert.Equal("machine.csv", saved);
    });

    // « Fait » goes to the next page and stays on the device. Another wiring asks for the measures again.
    [Theory]
    [MemberData(nameof(WiringToolTests.Sizes), MemberType = typeof(WiringToolTests))]
    public void The_tool_shows_each_page_and_keeps_what_is_done(uint width, uint height, bool phone) => TestLanguage.In("fr", () =>
    {
        using var screen = WiringToolTests.Open(width, height, phone);
        WiringToolTests.Case2(screen);
        Join(screen, "Batterie.p - Moteur.p");
        WiringToolTests.Settle(screen);
        var tool = screen.Ui.Pieces.WiringTool;
        Read(screen);
        Assert.Equal(["Avant le premier courant", "1. Fil de la source"], tool.Notice!.Select(page => page.Title));
        screen.Press(WiringTool.MainItem);
        screen.Press(WiringTool.MainItem);
        screen.Press(WiringTool.MainItem);
        screen.Frames(2);
        Assert.Equal(2, tool.Done.Count);
        WiringToolTests.Press(screen, WiringTool.NoticeFileItem(SheetFormat.Pdf));
        Assert.Equal(DialogPurpose.ExportPdf, screen.Dialogs[^1]);

        Join(screen, "Batterie.m - Moteur.m");
        screen.Press(WiringTool.BackItem);
        WiringToolTests.Settle(screen);
        Read(screen);
        Assert.Equal([false, true, false], tool.Notice!.Select(page => tool.Done.Contains(page.Key)));
    });

    [Fact]
    public void The_device_keeps_the_pages()
    {
        var folder = Directory.CreateTempSubdirectory("wiring-notice").FullName;
        var file = Path.Combine(folder, DeviceSettings.FileName);
        Assert.Empty(new DeviceSettings(file).WiringDone);
        new DeviceSettings(file).WiringDone = ["a", "b 2"];
        Assert.Equal(["a", "b 2"], new DeviceSettings(file).WiringDone);
        Directory.Delete(folder, recursive: true);
    }

    // The pictures of the row. The SVG file is what two readers get.
    [VulkanImageFact]
    public void Each_page_has_its_picture() => TestLanguage.In("fr", () =>
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        foreach (var (width, height, phone) in ((uint, uint, bool)[])[(1440, 900, false), (384, 823, true), (360, 640, true)])
        {
            using var screen = WiringToolTests.Open(width, height, phone);
            Machine(screen);
            WiringToolTests.Settle(screen);
            Read(screen);
            screen.Picture(device, "notice-1-list");
            // Two readers make the list of the wires from these files only (ELE-35).
            foreach (var format in SheetExports.NoticeFormats)
                File.WriteAllBytes(Path.Combine(AppContext.BaseDirectory, "pictures", $"notice.{SheetExports.Filter(format).Pattern}"), WiringNotice.File(screen.Query<WiringStepsInfo>(new GetWiringStepsQuery()), format));
            foreach (var (name, step) in new[] { ("2-address", 0), ("3-wire", 2), ("4-first", 14) })
            {
                WiringToolTests.Press(screen, WiringTool.StepItem(step));
                screen.Frames(2);
                screen.Picture(device, $"notice-{name}");
                screen.Press(WiringTool.BackItem);
            }
        }
    });

    private static IEnumerable<string> Texts(PicturePage page) => page.Shapes.OfType<PictureText>().Select(text => text.Text);

    private static void Read(StartScreen screen)
    {
        WiringToolTests.Press(screen, WiringTool.NoticeItem);
        for (var i = 0; i < 400 && screen.Ui.Pieces.WiringTool.Notice is null; i++)
        {
            Thread.Sleep(5);
            screen.Frame();
        }

        Assert.NotNull(screen.Ui.Pieces.WiringTool.Notice);
        screen.Frames(2);
    }

    internal static void Machine(StartScreen screen)
    {
        foreach (var (name, kind, pins, values, plug) in new[]
        {
            ("BAT", "battery", "plus plus, minus minus", "voltsEmpty 5 V, voltsFull 7.25 V, ohmLow 0.1 ohm, ohmHigh 0.2 ohm", "lead plus minus viewSide=mating"),
            ("F1", "fuse", "in none, out none", "amps 3 A", ""),
            ("CARD", "card", "plus plus, minus minus, bus servoBus, out digitalOut", "amps 0.1 A", ""),
            ("DRV", "driver", "plus plus, minus minus, in digitalIn, outA motorOut, outB motorOut", "", ""),
            ("M1", "motor", "a plus, b minus", "", ""),
            ("S1", "servo", "minus minus number=1, plus plus number=2, bus servoBus number=3 addressDefault=1", "", "plug minus plus bus viewSide=mating"),
            ("S2", "servo", "minus minus number=1, plus plus number=2, bus servoBus number=3 addressDefault=1", "", "plug minus plus bus viewSide=mating"),
        })
        {
            var part = screen.Sent(new AddComponentCommand { ComponentName = name, SheetId = screen.Sent(new AddDataSheetCommand { Sheet = WiringToolTests.Sheet(kind, pins, values, plug) }, "sheetId") }, "componentId");
            if (name[0] == 'S')
                screen.Send(new SetComponentSettingCommand { ComponentId = part, Key = "address", Value = name == "S1" ? "2" : "3" });
        }

        foreach (var wire in Wires.Split("; "))
            Join(screen, wire);
    }

    private static void Join(StartScreen screen, string wire)
    {
        var parts = screen.Query<ComponentsInfo>(new GetComponentsQuery()).Components.ToDictionary(part => part.Component.Name, part => part.Component.Id);
        var ends = wire.Split(" - ").Select(end => end.Split('.')).ToList();
        var role = string.Join(' ', ends.Select(end => end[1]));
        screen.Send(new ConnectPinsCommand
        {
            ComponentA = parts[ends[0][0]], PinA = ends[0][1], ComponentB = parts[ends[1][0]], PinB = ends[1][1], LengthMillimetres = "320",
            Color = role.Contains("minus", StringComparison.Ordinal) ? "black" : role.Contains("plus", StringComparison.Ordinal) ? "red" : "yellow",
        });
    }
}
