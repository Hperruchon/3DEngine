using System.Globalization;
using Client.App.Ui;
using Client.Vulkan;
using Design.Contracts.Joints;
using Design.Core.Commands;
using static Client.App.Tests.OrdersToolTests;

namespace Client.App.Tests;

// Row S4.4 (TASK-0835): a leg, then a robot of 28 bodies that its trunk holds. The card names the worst motor first, and it says that no part touches the floor.
[Collection(DearImGui.Collection)]
public sealed class HeldMachineTests
{
    private const string Held = "Tenu par son socle, sans toucher le sol. Pas compté\u00a0: ";

    // The servo of the cases MOT-25 and MOT-50 at 7.4 V: the friction goes from 0 to 0.1 N.m and the rotor from 0.022 to 0.026 kg.m2.
    private static string Servo(bool hasRotor = true)
    {
        string[] values =
        [
            "stallTorque|1.912|N.m|V", "stallAmps|2.5|A|V", "freeSpeed|312.5|deg/s|V", "freeAmps|0.15|A|V", "ratedTorque|0.441/0.490/0.539|N.m|V", .. hasRotor ? ["rotorInertia|0.022/0.024/0.026|kg.m2"] : Array.Empty<string>(),
            "gearRatio|1|1", "gearLimit|100|N.m", "holdFriction|0/0.05/0.1|N.m", "slideFriction|0/0.05/0.1|N.m", "play|0.001|deg",
        ];
        return $$"""{"format":1,"family":"component","kind":"servo","key":"k-held","version":1,"name":"STS3215","reference":"ST-3215-C046","values":[{{string.Join(',', values.Select(Value))}}]}""";

        static string Value(string text)
        {
            var (cells, sides) = (text.Split('|'), text.Split('|')[1].Split('/'));
            return $$"""{"key":"{{cells[0]}}","low":"{{sides[0]}}","value":"{{sides[sides.Length / 2]}}","high":"{{sides[^1]}}","unit":"{{cells[2]}}",{{(cells.Length > 3 ? "\"condition\":\"7.4 V\"," : "")}}"state":"sheet","source":"Written for the test."}""";
        }
    }

    // The first half of one step is enough: the three steps are equal, and the largest effort of each motor is in the first half. Time is the time of the three steps.
    // The case MOT-28 gives an energy, which the window does not show.
    [Theory]
    [InlineData("2.4", true, "Refusé. Le moteur de Tibia ne suit pas son ordre. Dès 0 s.", "Moteur de Cuisse")]
    [InlineData("4.5", true, "Ça dépend. Le moteur de Tibia force plus longtemps que sa fiche ne le permet.", "Moteur de Cuisse")]
    [InlineData("5.7", true, "Ça dépend. Le moteur de Tibia force plus longtemps que sa fiche ne le permet.", "Moteur de Cuisse")]
    [InlineData("4.5", false, "Pas vérifié. Il manque dans la fiche du moteur de Tibia : inertie du rotor. Le plus faible de la série suit encore si cette inertie est de 27900 kg·mm2 au plus.", "Moteur de Cuisse")]
    [InlineData("0", true, "Bon. Les moteurs suivent les ordres.", "Moteur de Cuisse : bon")]
    public void The_Leg_Gets_Its_Word(string time, bool hasRotor, string sentence, string row) => TestLanguage.In("fr", () =>
    {
        using var screen = new StartScreen(false);
        screen.Size(1440, 900);
        Leg(screen, decimal.Parse(time, CultureInfo.InvariantCulture), hasRotor);
        Play(screen);
        var card = screen.Motion.Card!;
        Assert.Equal(sentence, Plain(card.Sentence));
        Assert.Contains(card.Rows, line => Plain(line.Text).StartsWith(row, StringComparison.Ordinal));
        Assert.StartsWith(Held, card.Rows[^1].Text);

        static string Plain(string text) => text.Replace('\u00a0', ' ').Replace("\u202f", string.Empty);
    });

    // The size of the PC is in the test of the pictures, because the calculation of 18 motors takes about 40 seconds.
    [Fact]
    public void The_Robot_Of_28_Bodies_Gets_Its_Word() => TestLanguage.In("fr", () => Robot(384, 823, true, null));

    [VulkanImageFact]
    public void The_Held_Machines_Have_Their_Pictures() => TestLanguage.In("fr", () =>
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        Robot(1440, 900, false, device);
        using var screen = new StartScreen(true);
        screen.Size(384, 823);
        Leg(screen, 4.5m, false);
        Play(screen);
        screen.Picture(device, "held-leg");
    });

    private static void Robot(uint width, uint height, bool phone, GraphicsDevice? device)
    {
        using var screen = new StartScreen(phone);
        screen.Size(width, height);
        SixLegs(screen);
        Play(screen);
        if (device is not null)
            screen.Picture(device, "held-robot");
        var card = screen.Motion.Card!;
        Assert.Equal("Bon. Les moteurs suivent les ordres.", card.Sentence);
        Assert.StartsWith("Moteur de ", card.Rows[0].Text);
        Assert.StartsWith(Held, card.Rows[^1].Text);
        Assert.Equal(28, screen.Live.Count);
    }

    private static void Play(StartScreen screen)
    {
        screen.Press(SpaceBar.SpaceItem(Space.Animate));
        Settle(screen);
        screen.Do(new FrameAction());
        Settle(screen);
        Press(screen, PlayBar.RunItem);
        screen.SettleMotion();
    }

    // The leg of the case MOT-25 hangs from a trunk. The parts are side by side, so they turn and do not touch. With no time, the leg is level and stays there (case MOT-27).
    private static void Leg(StartScreen screen, decimal time, bool hasRotor)
    {
        var level = time == 0;
        var trunk = Box(screen, "Socle", (-10, -10, 190), (20, 20, 20), "100");
        var thigh = Box(screen, "Cuisse", level ? (0, 10, 190) : (-10, 10, 100), level ? (100, 20, 20) : (20, 20, 100), "49.6");
        var servo = Box(screen, "Servo", level ? (99, 30, 199) : (-1, 30, 99), (2, 2, 2), "55");
        var shin = Box(screen, "Tibia", level ? (100, 32, 190) : (-10, 32, 0), level ? (100, 20, 20) : (20, 20, 100), "49.6");
        var hip = Join(screen, JointRecord.Pivot, trunk, "+y", thigh);
        Join(screen, JointRecord.Fixed, thigh, "+y", servo);
        var knee = Join(screen, JointRecord.Pivot, servo, "+y", shin);
        Motors(screen, Servo(hasRotor), hip, knee);
        Motion(screen, trunk, level ? """[{"do":"wait","for":"0.5"}]"""
            : $$"""[{{Start(hip, "-5")}},{{Start(knee, "-30")}},{"do":"together","lines":[[{{To(hip, "35", time / 6)}}],[{{To(knee, "-70", time / 12)}},{{To(knee, "-30", time / 12)}}]]}]""");
    }

    // « Robot six pattes d'essai » of docs/design/objects.md, 10.2, with 9 more parts on fixed joints. The legs are 10 mm farther out, so no servo is in the trunk. Each leg lifts its foot.
    private static void SixLegs(StartScreen screen)
    {
        var trunk = Box(screen, "Socle", (-100, -60, 50), (200, 120, 60), "450");
        Join(screen, JointRecord.Fixed, trunk, "+z", Box(screen, "Batterie", (-60, -40, 110), (60, 80, 20), "100"));
        Join(screen, JointRecord.Fixed, trunk, "+z", Box(screen, "Carte", (10, -40, 110), (60, 80, 10), "30"));
        Join(screen, JointRecord.Fixed, trunk, "+z", Box(screen, "Capot", (-100, -60, 140), (200, 120, 2), "20"));
        List<Guid> pivots = [];
        List<string> lines = [];
        foreach (var x in new[] { -100, 0, 100 })
        foreach (var side in new[] { -1, 1 })
        {
            var leg = $"{(side < 0 ? "D" : "G")}{(x + 200) / 100}";
            var servo = Box(screen, "Servo " + leg, (x - 10, side * 70 - 10, 60), (20, 20, 20), "50");
            Join(screen, JointRecord.Fixed, trunk, side > 0 ? "+y" : "-y", servo);
            var hip = Box(screen, "Hanche " + leg, (x - 5, side * 80 - 10, 80), (10, 20, 10), "20");
            var thigh = Box(screen, "Cuisse " + leg, (x + 5, side * 105 - 25, 80), (10, 50, 10), "30");
            var shin = Box(screen, "Tibia " + leg, (x + 15, side * 130 - 5, 0), (10, 10, 80), "50");
            var lift = Join(screen, JointRecord.Pivot, hip, "+x", thigh);
            pivots.AddRange([Join(screen, JointRecord.Pivot, servo, "+z", hip), lift, Join(screen, JointRecord.Pivot, thigh, "+x", shin)]);
            lines.Add($"[{To(lift, side > 0 ? "15" : "-15", 0.5m)}]");
        }

        Motors(screen, Servo(), [.. pivots]);
        Motion(screen, trunk, $$"""[{"do":"together","lines":[{{string.Join(',', lines)}}]}]""");
    }

    private static Guid Box(StartScreen screen, string name, (double X, double Y, double Z) low, (double X, double Y, double Z) size, string mass)
    {
        var body = screen.Sent(new CreateBoxCommand { SizeX = size.X, SizeY = size.Y, SizeZ = size.Z }, "bodyId");
        screen.Send(new PlaceBodyCommand { BodyId = body, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = low.X + size.X / 2, Dy = low.Y + size.Y / 2, Dz = low.Z + size.Z / 2 });
        screen.Send(new RenameBodyCommand { BodyId = body, NewName = name });
        screen.Send(new SetBodyMaterialCommand { BodyId = body, Filling = "full" });
        screen.Send(new SetBodyMassCommand { BodyId = body, Mass = mass, MassLow = mass, MassHigh = mass, State = "measured", Source = "Written for the test." });
        return body;
    }

    private static Guid Join(StartScreen screen, string kind, Guid parent, string face, Guid child)
        => screen.Sent(new AddJointCommand { Kind = kind, ParentBodyId = parent, ParentFeatureId = parent, ParentElement = face, ChildBodyId = child, AsPlaced = true }, "jointId");

    private static void Motors(StartScreen screen, string sheet, params Guid[] joints)
    {
        var servo = screen.Sent(new AddDataSheetCommand { Sheet = sheet }, "sheetId");
        foreach (var joint in joints)
            screen.Send(new AddMotorCommand { JointId = joint, SheetId = servo });
    }

    private static void Motion(StartScreen screen, Guid held, string orders)
        => screen.Send(new AddMotionCommand { MotionName = "Pas", HeldBodyIds = held.ToString(), WeightX = 0, WeightY = 0, WeightZ = -1, AllowedGap = 1, AllowedTurn = "1", Orders = orders });

    private static string Start(Guid joint, string place) => $$"""{"do":"start","axis":"joint:{{joint}}","at":"{{place}}","unit":"deg"}""";

    private static string To(Guid joint, string place, decimal time)
        => $$"""{"do":"moveTo","axis":"joint:{{joint}}","to":"{{place}}","unit":"deg","in":"{{time.ToString(CultureInfo.InvariantCulture)}}"}""";
}
