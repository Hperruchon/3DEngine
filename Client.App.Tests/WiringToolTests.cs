using System.Numerics;
using Client.App.Ui;
using Client.Core.Input;
using Client.Vulkan;
using Design.Contracts.Wiring;
using Design.Core.Commands;
using Design.Values;

namespace Client.App.Tests;

// Rows S5.8 and S5.9 (TASK-1678, TASK-1679; sheet « electronique », EL-09 and EL-10): the tool « Câbler », with the mouse on the PC and by touch on the phone.
[Collection(DearImGui.Collection)]
public sealed class WiringToolTests
{
    private const string Plus = "p plus voltsMin=4 voltsMax=7", Plug = "c p m contactOhmMax=0.02 contactAmpMax=3";

    public static TheoryData<uint, uint, bool> Sizes => new() { { 1440, 900, false }, { 384, 823, true }, { 360, 640, true } };

    // Case 2: a battery, two wires of 0.5 m and a motor of 2 A. The two wires lose 0.05315 ohm x 2 A = 0.106 V at 20 °C.
    [Theory]
    [MemberData(nameof(Sizes))]
    public void A_Battery_Two_Wires_And_A_Motor_Get_Their_Words(uint width, uint height, bool phone) => TestLanguage.In("fr", () =>
    {
        using var screen = Open(width, height, phone);
        Assert.StartsWith("Aucun composant", screen.Ui.Pieces.WiringTool.Shown.Guide, StringComparison.Ordinal);
        Case2(screen);
        Assert.StartsWith("2 composants, aucun branchement", screen.Ui.Pieces.WiringTool.Shown.Guide, StringComparison.Ordinal);

        // Five touches make a wire: the part, its pin, the other part, its pin, and « Créer ». One wire is one step.
        Connect(screen, "Batterie", "p", "Moteur", "p");
        Assert.Contains(Shown(screen).Wires[0].Reasons, reason => reason.Word == Verdict.Refused && reason.Text.Contains("Il manque le fil du moins", StringComparison.Ordinal));
        Connect(screen, "Batterie", "m", "Moteur", "m");
        Assert.DoesNotContain("Il manque le fil", string.Concat(Shown(screen).Wires.SelectMany(wire => wire.Reasons).Select(reason => reason.Text)), StringComparison.Ordinal);
        Assert.All(Shown(screen).Wires, wire => Assert.NotEqual(Verdict.Good, wire.Word));

        // The length accepts a number, and the answer runs again.
        Length(screen, "500");
        Assert.Equal("500 mm", Shown(screen).Wires[1].Length);
        screen.Press(WiringTool.BackItem);
        Press(screen, WiringTool.WireItem(Shown(screen).Wires[0].Id));
        Length(screen, "500");
        Assert.Contains(Shown(screen).Wires[0].Reasons, reason => reason.Text.Contains("fusible", StringComparison.Ordinal) && reason.Word == Verdict.Refused);

        screen.Do(new UndoAction());
        Settle(screen);
        Assert.Null(Shown(screen).Wires[0].Length);
        Press(screen, WiringTool.CutItem);
        Settle(screen);
        Assert.Single(Shown(screen).Wires);
    });

    // A good circuit is good only after the person confirmed the order of the pins of the two parts.
    [Theory]
    [MemberData(nameof(Sizes))]
    public void A_Good_Circuit_Waits_For_The_Order_Of_The_Pins(uint width, uint height, bool phone) => TestLanguage.In("fr", () =>
    {
        using var screen = Open(width, height, phone);
        Good(screen);
        foreach (var part in Shown(screen).Parts.ToList())
        {
            Assert.All(Shown(screen).Wires, wire => Assert.Equal(Verdict.NotVerified, wire.Word));
            Press(screen, WiringTool.PartItem(part.Id));
            Press(screen, WiringTool.WhyItem);
            Press(screen, WiringTool.MeasuredItem);
            Settle(screen);
            Press(screen, WiringTool.BackItem);
            Press(screen, WiringTool.BackItem);
        }

        Assert.All(Shown(screen).Wires, wire => Assert.True(wire.Word == Verdict.Good, string.Join('\n', wire.Reasons)));
    });

    // The pictures of the row: each state on each size.
    [VulkanImageFact]
    public void Each_State_Has_Its_Picture() => TestLanguage.In("fr", () =>
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        foreach (var (width, height, phone) in ((uint, uint, bool)[])[(1440, 900, false), (384, 823, true), (360, 640, true)])
        {
            using var screen = Open(width, height, phone, bodies: true);
            var tool = screen.Ui.Pieces.WiringTool;
            screen.Picture(device, "wiring-1-empty");
            Press(screen, WiringTool.MainItem);
            screen.Picture(device, "wiring-2-library");
            Press(screen, WiringTool.BackItem);
            Case2(screen, bodies: true);
            screen.Picture(device, "wiring-3-no-wire");
            var (battery, motor) = (Id(screen, "Batterie"), Id(screen, "Moteur"));
            Press(screen, WiringTool.PartItem(battery));
            screen.Picture(device, "wiring-4-pins");
            Press(screen, WiringTool.PinItem("p"));
            screen.Picture(device, "wiring-5-other");
            Press(screen, WiringTool.PartItem(motor));
            screen.Picture(device, "wiring-6-other-pin");
            Press(screen, WiringTool.PinItem("p"));
            screen.Picture(device, "wiring-7-wire");
            Press(screen, WiringTool.LengthItem);
            screen.Picture(device, "wiring-8-pad");
            Keys(screen, "500");
            Press(screen, WiringTool.MainItem);
            Settle(screen);
            screen.Picture(device, "wiring-9-answer");
            Connect(screen, "Batterie", "m", "Moteur", "m");
            Press(screen, WiringTool.BackItem);
            screen.Picture(device, "wiring-a-parts");
            Press(screen, WiringTool.WhyItem);
            screen.Picture(device, "wiring-b-why");
            Press(screen, WiringTool.BackItem);
            if (tool.Shown.Parts.Count > 0 && screen.Ui.ItemRectangle(WiringTool.PartItem(battery)) is null)
                screen.Press(WiringTool.BackItem);
            foreach (var (name, change) in ((string, Func<WiringTool.State, WiringTool.State>)[])
                [("c-running", state => Without(state) with { Running = true }), ("d-old", state => Without(state) with { Running = true, Old = true }), ("e-stopped", state => Without(state) with { Stopped = true })])
            {
                screen.Wiring = change;
                screen.Picture(device, $"wiring-{name}");
            }
        }
    });

    private static WiringTool.State Without(WiringTool.State state) => state with
    {
        Guide = string.Empty, First = null, Parts = [.. state.Parts.Select(part => part with { Word = null, Reasons = [] })], Wires = [.. state.Wires.Select(wire => wire with { Word = null, Reasons = [] })],
    };

    internal static StartScreen Open(uint width, uint height, bool phone, bool bodies = false)
    {
        var screen = new StartScreen(phone);
        // The small screen shows the example only after a scroll.
        screen.Size(Math.Max(width, 384), Math.Max(height, 823));
        screen.Press(StartSheet.LidItem);
        screen.Size(width, height);
        if (!bodies)
            screen.Do(new UndoAction());
        screen.Press(SpaceBar.SpaceItem(Space.Assemble));
        screen.Ui.Pieces.WiringTool.Toggle(null);
        Settle(screen);
        return screen;
    }

    internal static void Case2(StartScreen screen, bool bodies = false)
    {
        var live = bodies ? screen.Live.Select(body => (Guid?)body.Id).ToList() : [null, null];
        Add(screen, "Batterie", Sheet("battery", "p plus, m minus", "voltsFull 6 V, voltsEmpty 6 V, ohmLow 0.05 ohm, ohmHigh 0.1 ohm, ampsLong 20 A, capacityAh 2 Ah"), live[0]);
        Add(screen, "Moteur", Sheet("motor", "p plus, m minus", "voltsLow 3 V, voltsHigh 9 V, stallAmps 2 A @6 V"), live[1]);
        AddWire(screen);
    }

    private static void Good(StartScreen screen)
    {
        Add(screen, "Alimentation", Sheet("supply", "p plus, m minus", "voltsLow 5.9 V, voltsHigh 6 V, ampsRated 1 A, ampsLimitMax 1.2 A", Plug), null);
        Add(screen, "Carte", Sheet("card", $"{Plus}, m minus", "amps 0.5 A", Plug), null);
        AddWire(screen);
        foreach (var pin in new[] { "p", "m" })
        {
            Connect(screen, "Alimentation", pin, "Carte", pin);
            Length(screen, "200");
            Press(screen, WiringTool.BackItem);
        }
    }

    // A data sheet from short texts: "p plus voltsMin=4, m minus" for the pins, "stallAmps 2 A @6 V" for the values and "c p m" for a plug.
    internal static string Sheet(string kind, string pins, string values, string plug = "")
    {
        static string Each(string list, Func<string[], string> one) => string.Join(',', list.Split(", ", StringSplitOptions.RemoveEmptyEntries).Select(text => $"{{{one(text.Split(' '))},\"state\":\"published\",\"source\":\"test\"}}"));
        static string Limits(string[] words) => string.Concat(words.Where(word => word.Contains('=')).Select(word => word.Split('=')).Select(pair => $",\"{pair[0]}\":\"{pair[1]}\""));
        return $"{{\"format\":1,\"family\":\"component\",\"kind\":\"{kind}\",\"key\":\"k-{Guid.NewGuid():N}\",\"version\":1,\"name\":\"Test\",\"reference\":\"T-1\",\"values\":["
            + Each(values, words => $"\"key\":\"{words[0]}\",\"value\":\"{words[1]}\",\"unit\":\"{words[2]}\"" + (words.Length > 3 ? $",\"condition\":\"{string.Join(' ', words[3..])[1..]}\"" : ""))
            + "],\"pins\":[" + Each(pins, words => $"\"id\":\"{words[0]}\",\"role\":\"{words[1]}\"{Limits(words)}")
            + "],\"connectors\":[" + Each(plug, words => $"\"id\":\"{words[0]}\",\"pinIds\":[{string.Join(',', words[1..].Where(word => !word.Contains('=')).Select(word => $"\"{word}\""))}]{Limits(words)}") + "],\"links\":[]}";
    }

    private static void AddWire(StartScreen screen)
    {
        screen.Send(new AddDataSheetCommand { Sheet = Sheet("wire", "", "ohmPerMetre20 0.05315 ohm/m, coreMm2 0.324 mm2, coreDiameter 0.76 mm, outerDiameter 1.7 mm, insulationCelsius 200 C") });
        Settle(screen);
    }

    private static void Add(StartScreen screen, string name, string sheet, Guid? body)
        => screen.Send(new AddComponentCommand { ComponentName = name, SheetId = screen.Sent(new AddDataSheetCommand { Sheet = sheet }, "sheetId"), BodyId = body });

    internal static void Connect(StartScreen screen, string a, string pinA, string b, string pinB)
    {
        while (screen.Ui.ItemRectangle(WiringTool.BackItem) is not null)
            Press(screen, WiringTool.BackItem);
        Press(screen, WiringTool.PartItem(Id(screen, a)));
        Press(screen, WiringTool.PinItem(pinA));
        Press(screen, WiringTool.PartItem(Id(screen, b)));
        Press(screen, WiringTool.PinItem(pinB));
        screen.Press(WiringTool.MainItem);
        Assert.Null(screen.Line.Text);
        Settle(screen);
    }

    internal static void Length(StartScreen screen, string millimetres)
    {
        Press(screen, WiringTool.LengthItem);
        Keys(screen, millimetres);
        Assert.Null(screen.Ui.Pieces.NumberPad.Pad);
        Settle(screen);
    }

    internal static void Keys(StartScreen screen, string number)
    {
        foreach (var key in number)
            screen.Press(NumberPad.Item(key.ToString()));
        screen.Press(NumberPad.Item("Apply"));
        screen.Frames(3);
    }

    internal static Guid Id(StartScreen screen, string name) => Shown(screen).Parts.Single(part => part.Name == name).Id;

    internal static WiringTool.State Shown(StartScreen screen) => screen.Ui.Pieces.WiringTool.Shown;

    // The finger moves the list until the row is in sight.
    internal static void Press(StartScreen screen, string item)
    {
        for (var i = 0; i < 12 && screen.Ui.ItemRectangle(item) is null && screen.Ui.Pieces.WiringTool.Box is { } box; i++)
        {
            var at = new Vector2(box.X + 60f, (box.Y + box.W) / 2f);
            foreach (var (phase, up) in new[] { (PointerPhase.Down, 0f), (PointerPhase.Move, 40f), (PointerPhase.Move, 80f), (PointerPhase.Up, 80f) })
                screen.Finger(phase, at - new Vector2(0f, up));
            screen.Frames(2);
        }

        screen.Press(item);
    }

    // The checks run off the thread of the frame.
    internal static void Settle(StartScreen screen)
    {
        screen.Frames(2);
        for (var i = 0; i < 4000 && Shown(screen).Running; i++)
        {
            Thread.Sleep(5);
            screen.Frame();
        }

        Assert.False(Shown(screen).Running || Shown(screen).Stopped);
        screen.Frames(2);
    }
}
