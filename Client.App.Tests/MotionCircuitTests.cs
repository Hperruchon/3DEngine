using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using Client.App.Ui;
using Client.Vulkan;
using Design.Contracts.Joints;
using Design.Core.Commands;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Values;
using static Client.App.Tests.OrdersToolTests;

namespace Client.App.Tests;

/// <summary>The circuit on the card of a motion, with the machines A and B of the cases ELE-50 and ELE-43 (S6.6).</summary>
[Collection(DearImGui.Collection)]
public sealed class MotionCircuitTests
{
    private const string Id = "5f0c1d2e-0000-4000-8000-000000000001";

    // Each line of the circuit says its two numbers, rounded to the side that looks worse. It is always on the card, and an instant or a part gives « Voir ».
    [Theory]
    [InlineData("supply of the motor|Good|", "4.689 3.012 0.271", "Bon. Les moteurs suivent les ordres.", "Courant du moteur de Roue\u00a0: bon. Au pire 4,68 V, il en faut 3,02. 0,28 A au plus")]
    [InlineData("supply of the motor|Depends|the circuit gives less than the need", "4.661 5.351 0.34", "Ça dépend. Le courant qui arrive au moteur de Roue n’est pas sûr.", "Courant du moteur de Roue\u00a0: ça dépend. Au pire 4,66 V, il en faut 5,36. 0,34 A au plus")]
    [InlineData("fuse|Depends|a peak or the mean current of the motion can open the fuse", "4.201 5", "Ça dépend. Roue peut sauter pendant le mouvement.", "Courant dans Roue\u00a0: ça dépend. 4,21 A au plus, calibre 5 A")]
    [InlineData("heat of the wire|Refused|the wire can become too hot when the motion starts again", "54.2 54", "Refusé. Il peut trop chauffer si le mouvement se répète sans pause\u00a0: Roue.", "Chaleur de Roue\u00a0: refusé. 55 °C au plus, 54 °C permis")]
    [InlineData("time of the battery|Refused|a new and full battery is empty", "29.9 30", "Refusé. Roue se vide avant la durée voulue.", "Durée de Roue\u00a0: refusé. 29 min au moins, 30 min voulues")]
    [InlineData("fuse|NotVerified|the sheet does not give the current of the fuse", "", "Pas vérifié. La fiche de Roue ne donne pas son courant dans cet air.", "")]
    [InlineData("fuse|NotVerified|a value of the circuit is missing", "", "Pas vérifié. Une valeur du circuit manque pour Roue.", "")]
    [InlineData("fuse|Depends|a peak or the mean current of the motion can open the fuse|en", "4.201 5", "It depends. Roue can open during the motion.", "Current in Roue: it depends. 4.21 A at most, rating 5 A")]
    public void The_Card_Says_The_Numbers_Of_The_Circuit(string line, string numbers, string sentence, string row) => TestLanguage.In(line.EndsWith("|en", StringComparison.Ordinal) ? "en" : "fr", () =>
    {
        var cells = line.Split('|');
        string[] names = cells[0] switch
        {
            "fuse" => ["highest current of the fuse", "rating of the fuse"],
            "heat of the wire" => ["highest temperature of the wire", "highest temperature that is permitted"],
            "time of the battery" => ["time of the battery, at least", "time that the project wants"],
            _ => ["lowest voltage of the motor against its need", "voltage that the motion needs at this instant", "highest current of the motor"],
        };
        var part = Guid.NewGuid();
        var answer = new CalculationAnswer([.. Enumerable.Range(0, 6).Select(other => new ResultLine($"joint {other}", Verdict.Good, null, [])),
            new($"{cells[0]} {Id}", Enum.Parse<Verdict>(cells[1]), cells[2] is "" ? null : cells[2], [.. numbers.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select((value, at) => new ResultNumber(names[at], double.Parse(value, CultureInfo.InvariantCulture), "1"))])]);
        var card = MotionCard.Of("Mouvement", answer.Verdict, answer, _ => "Roue", WindowTexts.Of(CultureInfo.GetCultureInfo(cells.Length > 3 ? "en" : "fr")));
        Assert.Equal(sentence, card.Sentence);
        Assert.True(card.Rows.Count <= AnswerCard.MostRows);
        if (row.Length > 0)
            Assert.Equal(row, card.Rows[0].Text);
    });

    // ADR-0858: the row of the sheet that is nearest to the nominal voltage of the one source. The rows of the servo are 3.7 V, 5 V and 6 V.
    [Theory]
    [InlineData("supply 4.75 5.25", 5.0)]
    [InlineData("supply 5.4 5.6", 5.0)]
    [InlineData("supply 11 13", 6.0)]
    [InlineData("battery 3.6", 3.7)]
    [InlineData("regulator 4.75 5.25", null)]
    [InlineData("supply 4.75 5.25;supply 4.75 5.25", null)]
    [InlineData("", null)]
    public async Task The_Motors_Take_The_Row_Of_The_Source(string sources, double? volts)
    {
        using var screen = Machine(false, false, "0.5", 1, sources);
        Assert.Equal(volts, (await MotionChecks.QueryOf(screen.Session, screen.Query<MotionsInfo>(new GetMotionsQuery()).Motions[0].Motion.Id)).Volts);
    }

    // Machine A has the supply of 5 V and machine B has the old battery. A slow motion passes, and a quick one asks for more volts than the motor gets.
    public static TheoryData<bool, string, bool, string, string> Machines => new()
    {
        { false, "0.5", false, "Bon. Les moteurs suivent les ordres.", "bon. Au pire 4,68 V, il en faut 3,02" },
        { false, "0.25", true, "Ça dépend. Le courant qui arrive au moteur de Bras 1 n’est pas sûr.", "ça dépend. Au pire 4,66 V, il en faut 5,36" },
        { true, "1", true, "Ça dépend. Le courant qui arrive au moteur de Bras 1 n’est pas sûr.", "ça dépend. Au pire 5,63 V, il en faut 4,88" },
        { true, "0.7", false, "Ça dépend. Le courant qui arrive au moteur de Bras 1 n’est pas sûr.", "ça dépend. Au pire 5,61 V, il en faut 6,4" },
    };

    [Theory]
    [MemberData(nameof(Machines))]
    public void The_Machines_Show_Their_Circuit(bool isB, string seconds, bool phone, string sentence, string row)
        => TestLanguage.In("fr", () => Play(isB, seconds, phone, sentence, row, null));

    [VulkanImageFact]
    public void The_Machines_Have_Their_Pictures() => TestLanguage.In("fr", () =>
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        foreach (var machine in Machines)
            Play((bool)machine[0], (string)machine[1], (bool)machine[2], (string)machine[3], (string)machine[4], device);
    });

    private static void Play(bool isB, string seconds, bool phone, string sentence, string row, GraphicsDevice? device)
    {
        using var screen = Machine(phone, isB, seconds);
        Press(screen, PlayBar.RunItem);
        screen.SettleMotion();
        var card = screen.Motion.Card!;
        Assert.Equal(sentence, card.Sentence);
        Assert.True(card.Rows[0].Text.StartsWith("Courant du moteur de Bras 1\u00a0: " + row, StringComparison.Ordinal), string.Join(" | ", card.Rows.Select(one => one.Text)));
        Assert.Equal(card.Sentence[0] == 'B' ? "" : "Voir Corriger", string.Join(' ', card.Foot.Select(button => button.Label)));
        foreach (var (width, height) in phone ? new[] { (823u, 384u), (360u, 640u), (384u, 823u) } : [(1440u, 900u)])
        {
            screen.Size(width, height);
            Settle(screen);
            if (screen.Ui.Pieces.AnswerCard.ItemRectangles.ContainsKey(AnswerCard.FoldButton) && !screen.Ui.Pieces.AnswerCard.ItemRectangles.ContainsKey(AnswerCard.RowItem(0)))
                Tap(AnswerCard.FoldButton);
            Look("card");
        }

        if (card.Foot.Count == 0)
            return;
        // « Voir » goes to the instant and takes the part of the line, and the card stays.
        Tap(AnswerCard.FootItem(0));
        Assert.InRange(screen.Ui.Pieces.PlayBar.Time, double.Epsilon, double.Parse(seconds, CultureInfo.InvariantCulture));
        Assert.Equal("Bras 1", screen.Live.Single(body => body.Id == screen.Actions.Selection).Name);
        Look("seen");

        void Tap(string item)
        {
            var box = screen.Ui.Pieces.AnswerCard.ItemRectangles[item];
            screen.Tap(new Vector2(box.X + box.Z, box.Y + box.W) / 2f);
            Settle(screen);
        }

        void Look(string state)
        {
            var box = screen.Ui.ItemRectangle(nameof(AnswerCard))!.Value;
            if (device is not null)
                screen.Picture(device, $"circuit-{(isB ? "b" : "a")}-{seconds}-{state}");
            Assert.True(box.X >= 0 && box.Y >= 0 && box.Z <= screen.Width && box.W <= screen.Height, $"{state}: the card {box} is outside the window.");
            Assert.False(MotionCardTests.Crosses(box, screen.Ui.ItemRectangle(PlayBar.RunItem)!.Value), $"{state}: the card {box} hides the key.");
            Assert.All(screen.Ui.Pieces.AnswerCard.ItemRectangles.Where(item => item.Key.StartsWith("row ", StringComparison.Ordinal)), item => Assert.True(item.Value.Z <= box.Z, $"{state}: {item.Key} is cut."));
        }
    }

    // Four servos that move together: each one lifts a small weight by a quarter turn. A row of the servo is "V, N.m, A blocked, free turn, A free".
    private static StartScreen Machine(bool phone, bool isB, string seconds, int servos = 4, string? sources = null)
    {
        var screen = new StartScreen(phone);
        screen.Size(phone ? 384u : 1440u, phone ? 823u : 900u);
        string[] rows = isB ? ["7.4 V|1.9123|2.5|312.5 deg/s|0.15", "6 V|1.618|2|252.1 deg/s|0.13"] : ["3.7 V|0.42|1.11|76 1/min|0.15", "5 V|0.52|1.47|103 1/min|0.15", "6 V|0.6|1.74|123 1/min|0.15"];
        var values = string.Join(", ", rows.Select(row => row.Split('|')).Select(row => $"stallTorque {row[1]} N.m @{row[0]}, ratedTorque {row[1]} N.m @{row[0]}, stallAmps {row[2]} A @{row[0]}, freeSpeed {row[3]} @{row[0]}"
            + (row[4].Length > 0 ? $", freeAmps {row[4]} A @{row[0]}" : "")));
        var servo = Sheet("servo", "p plus, m minus", $"{values}, rotorInertia 0.000001 kg.m2, gearRatio 1 1, holdFriction 0.000000001 N.m, slideFriction 0.000000001 N.m, gearLimit 100 N.m, play 0.001 deg, voltsLow {(isB ? "4" : "3.7")} V, voltsHigh 8.4 V");
        var thick = Wire("0.032415", "0.52", "0.95");
        var thin = Wire("0.05315", "0.324", "0.76");
        var power = sources is not null ? Sources(sources) : isB ? Add("Batterie", Sheet("battery", "p plus, m minus", "voltsFull 7 V, voltsNominal 6 V, voltsEmpty 6 V, ohmLow 0.125 ohm, ohmHigh 0.125 ohm, capacityAh 2 Ah, ampsLong 15 A"))
            : Add("Alimentation", Sheet("supply", "p plus, m minus", "voltsLow 4.75 V, voltsHigh 5.25 V, ampsRated 10 A, ampsLimitMax 12 A, takesCurrentBack yes 1"));
        var fuse = Add("Fusible", Sheet("fuse", "a none, b none", $"amps {(isB ? "7.5" : "5")} A, voltsMax 32 V, breakingAmps 1000 A, ohmCold 0.01 ohm"));
        var card = Add("Carte", Sheet("card", "p plus, m minus", "amps 0.1 A"));
        if (power != Guid.Empty)
            Join(power, "p", fuse, "a", thick, "20");
        Join(fuse, "b", card, "p", thick, isB ? "150" : "500");
        if (power != Guid.Empty)
            Join(card, "m", power, "m", thick, isB ? "150" : "500");
        List<(Guid Pivot, Guid Block)> axes = [];
        for (var i = 0; i < servos; i++)
        {
            var block = Box($"Bloc {i + 1}", 20, 20, 0, 60 * i, "10");
            // Machine B lifts 200 g at 150 mm. Here it is 273 g at 110 mm, the same torque, because the check of the contacts does not read all the places of the longer way.
            var lever = Box($"Bras {i + 1}", isB ? 20 : 120, 10, isB ? 110 : 60, 60 * i + 20, isB ? "273" : "50");
            var pivot = screen.Sent(new AddJointCommand { Kind = JointRecord.Pivot, ParentBodyId = block, ParentFeatureId = block, ParentElement = "+y", ChildBodyId = lever, AsPlaced = true }, "jointId");
            var part = screen.Sent(new AddComponentCommand { ComponentName = $"Servo {i + 1}", SheetId = servo }, "componentId");
            Join(card, "p", part, "p", thin, "300");
            Join(part, "m", card, "m", thin, "300");
            screen.Send(new AddMotorCommand { JointId = pivot, SheetId = servo, ComponentId = part });
            axes.Add((pivot, block));
        }

        screen.Send(new AddMotionCommand
        {
            MotionName = "Lever", HeldBodyIds = string.Join(',', axes.Select(axis => axis.Block)), WeightX = 0, WeightY = 0, WeightZ = -1, AllowedGap = 5, AllowedTurn = "1",
            Orders = $$"""[{{string.Join(',', axes.Select(axis => $$$"""{"do":"start","axis":"joint:{{{axis.Pivot}}}","at":"0","unit":"deg"}"""))}},{"do":"together","lines":[{{string.Join(',', axes.Select(axis => $$$"""[{"do":"moveTo","axis":"joint:{{{axis.Pivot}}}","to":"-90","unit":"deg","in":"{{{seconds}}}"}]"""))}}]}]""",
        });
        screen.Press(SpaceBar.SpaceItem(Space.Animate));
        Settle(screen);
        screen.Do(new FrameAction());
        Settle(screen);
        screen.SettleMotion();
        return screen;

        // "battery 6" or "supply 4.75 5.25", with a semicolon between two sources.
        Guid Sources(string list) => list.Split(';', StringSplitOptions.RemoveEmptyEntries).Select(one => one.Split(' ')).Select(one => Add("Source " + Guid.NewGuid(), Sheet(one[0], "p plus, m minus",
            one[0] == "battery" ? $"voltsNominal {one[1]} V" : one[0] == "supply" ? $"voltsLow {one[1]} V, voltsHigh {one[2]} V" : $"voltsOutLow {one[1]} V, voltsOutHigh {one[2]} V"))).ToList() is [var first, ..] ? first : Guid.Empty;
        Guid Wire(string ohm, string area, string core) => Sheet("wire", "", $"ohmPerMetre20 {ohm} ohm/m, coreMm2 {area} mm2, coreDiameter {core} mm, outerDiameter 1.7 mm, insulationCelsius 200 C");
        Guid Sheet(string kind, string pins, string text) => screen.Sent(new AddDataSheetCommand { Sheet = Regex.Replace(WiringToolTests.Sheet(kind, pins, text).Replace("\"value\":\"yes\"", "\"text\":\"yes\""), "\"value\":(\"[^\"]+\")", "\"low\":$1,\"value\":$1,\"high\":$1") }, "sheetId");
        Guid Add(string name, Guid sheet) => screen.Sent(new AddComponentCommand { ComponentName = name, SheetId = sheet }, "componentId");
        void Join(Guid a, string pinA, Guid b, string pinB, Guid wire, string length)
            => screen.Send(new ConnectPinsCommand { ComponentA = a, PinA = pinA, ComponentB = b, PinB = pinB, WireSheetId = wire, LengthMillimetres = length });
        Guid Box(string name, double sizeX, double sizeY, double x, double y, string mass)
        {
            var body = screen.Sent(new CreateBoxCommand { SizeX = sizeX, SizeY = sizeY, SizeZ = 20 }, "bodyId");
            screen.Send(new PlaceBodyCommand { BodyId = body, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = x, Dy = y, Dz = 40 });
            screen.Send(new RenameBodyCommand { BodyId = body, NewName = name });
            screen.Send(new SetBodyMaterialCommand { BodyId = body, Filling = "full" });
            screen.Send(new SetBodyMassCommand { BodyId = body, Mass = mass, MassLow = mass, MassHigh = mass, State = "measured", Source = "Written for the test." });
            return body;
        }
    }
}
