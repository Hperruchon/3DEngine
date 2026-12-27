using System.Globalization;
using System.Numerics;
using Client.App.Ui;
using Client.Vulkan;
using Design.Contracts.Joints;
using Design.Core.Commands;
using Design.Core.Persistence;
using Design.Values;
using static Client.App.Tests.OrdersToolTests;

namespace Client.App.Tests;

// Row S3.9 (TASK-1693): « Jouer » asks for the calculation of the motion, and one card gives its word.
[Collection(DearImGui.Collection)]
public sealed class MotionCardTests
{
    private const string Joint = "5f0c1d2e-0000-4000-8000-000000000001";
    private const string NotCounted = "Pas compté\u00a0: réglage du moteur, frottements sans fiche, usure, chaleur, flexion";

    public static TheoryData<uint, uint, bool> Sizes => new() { { 1440, 900, false }, { 384, 823, true }, { 823, 384, true }, { 360, 640, true } };

    // The word is the worst word of the lines. An unknown reason is said as unknown, and a line that is not good never leaves the card.
    [Theory]
    [InlineData("motor J|Good|", "Bon. Les moteurs suivent les ordres.", "Moteur de Roue\u00a0: bon, 13\u00a0% du moteur au plus")]
    [InlineData("motor J|Refused|the motor does not follow its order", "Refusé. Le moteur de Roue ne suit pas son ordre. Dès 0,34 s.", "")]
    [InlineData("motor J|Good|;contact|Refused|the body a and the body b", "Refusé. Deux pièces sont à la même place pendant le mouvement. Dès 0,34 s.", "Moteur de Roue\u00a0: bon, 13\u00a0% du moteur au plus")]
    [InlineData("motor J|Depends|a value is only supposed;floor|Good|", "Ça dépend. Une valeur de Roue est seulement supposée, ou pas assez précise.", "Appui au sol\u00a0: bon")]
    [InlineData("motor J|NotVerified|a new reason;floor|Good|", "Pas vérifié. Le calcul donne une raison que l’app ne sait pas encore dire.", "Appui au sol\u00a0: bon")]
    [InlineData("joint J|NotVerified|another part of the machine;joint J|NotVerified|no motor moves or holds this joint", "Pas vérifié. Aucun moteur ne fait bouger Roue.", "Liaison de Roue\u00a0: pas vérifié")]
    [InlineData("a|Good|;b|Good|;c|Good|;d|Good|;e|Good|;f|Good|;motor J|NotVerified|x;motion|NotVerified|x", "Pas vérifié. Le calcul donne une raison que l’app ne sait pas encore dire.", "Machine entière\u00a0: pas vérifié")]
    [InlineData("orders of the joint J|NotVerified|an order has no time and no speed", "Pas vérifié. Un ordre de Roue n’a ni durée ni vitesse. Ajoute par exemple «\u00a0en 0,2\u00a0s\u00a0».", "")]
    [InlineData("orders of the joint J|NotVerified|a joint turns with no stop after it, moves before it stops", "Pas vérifié. Roue tourne sans «\u00a0arrête\u00a0» après, repart avant de s’arrêter, ou son moteur est relâché. Le calcul ne le fait pas encore.", "")]
    public void The_Card_Says_The_Word_Of_The_Calculation(string lines, string sentence, string row) => TestLanguage.In("fr", () =>
    {
        var answer = new CalculationAnswer([.. lines.Split(';').Select(line => line.Split('|')).Select(cells => new ResultLine(cells[0].Replace("J", Joint), Enum.Parse<Verdict>(cells[1]), cells[2] is "" ? null : cells[2],
            [new("part of the motor that the motion uses", 0.123, "1"), new("first instant at which the motion asks more than the weakest motor gives", 0.34, "s")]))])
        {
            NotCounted = ["the setting of the motor", "the wires of the motor", "a new limit"],
        };
        var card = MotionCard.Of("Mouvement", answer.Verdict, answer, id => id == Guid.Parse(Joint) ? "Roue" : null, WindowTexts.Of(CultureInfo.GetCultureInfo("fr")));
        Assert.Equal(sentence, card.Sentence);
        Assert.Contains(NotCounted + ", fils et prises, autres points\u00a0: 1. Calculé, pas mesuré.", card.Rows[^1].Text);
        Assert.True(card.Rows.Count <= AnswerCard.MostRows);
        if (row.Length > 0)
            Assert.StartsWith(row, card.Rows[0].Text);
    });

    // A held machine with no floor says it. With a line of the floor, this line says what the floor does.
    [Theory]
    [InlineData("motor J", true, true)]
    [InlineData("motor J", false, false)]
    [InlineData("floor", true, false)]
    public void The_Card_Says_What_Holds_The_Machine(string line, bool isHeld, bool says) => TestLanguage.In("fr", () =>
    {
        var card = MotionCard.Of("Mouvement", Verdict.Good, new([new(line.Replace("J", Joint), Verdict.Good, null, [])]), _ => "Roue", WindowTexts.Of(CultureInfo.GetCultureInfo("fr")), null, isHeld);
        Assert.Equal(says, card.Rows[^1].Text.StartsWith("Tenu par son socle, sans toucher le sol. " + NotCounted, StringComparison.Ordinal));
    });

    // Two parts have the same name, and only the second motor has an inertia: the first line never gets it (review of S4.4). The part of a sheet names its motor.
    [Theory]
    [InlineData("motor J", false)]
    [InlineData("motor K", true)]
    public void The_Inertia_Belongs_To_The_Motor_Of_The_Sentence(string first, bool says) => TestLanguage.In("fr", () =>
    {
        string Id(string line) => line.Replace("J", Joint).Replace("K", Joint[..^1] + "2");
        string[] names = [first, first == "motor J" ? "motor K" : "motor J"];
        var answer = new CalculationAnswer([.. names.Select(name => new ResultLine(Id(name), Verdict.NotVerified, "the inertia of the rotor",
            name == "motor K" ? [new("largest inertia of the rotor with which the weakest motor follows", 0.0279129, "kg.m2")] : []))]);
        var card = MotionCard.Of("Mouvement", Verdict.NotVerified, answer, _ => "Roue", WindowTexts.Of(CultureInfo.GetCultureInfo("fr")));
        Assert.Equal(says, card.Sentence.Contains("Le plus faible de la série suit encore", StringComparison.Ordinal));
    });

    // The four sizes. The project does not change, the card stays in the window, and it hides neither a part on its way nor the bar.
    [Theory]
    [MemberData(nameof(Sizes))]
    public void Play_Asks_And_The_Card_Answers(uint width, uint height, bool phone) => TestLanguage.In("fr", () => Play(width, height, phone, null));

    [VulkanImageFact]
    public void The_Card_Has_Its_Pictures() => TestLanguage.In("fr", () =>
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        foreach (var size in Sizes)
            Play((uint)size[0], (uint)size[1], (bool)size[2], device);
    });

    private static void Play(uint width, uint height, bool phone, GraphicsDevice? device)
    {
        using var screen = Machine(width, height, phone, out var wheel, out var orders);
        var steps = screen.Log().Count;
        Press(screen, PlayBar.RunItem);
        Assert.True(screen.Motion.Settled || screen.Motion.Card is { Does.Label: "Arrêter" });
        Look("running");
        screen.SettleMotion();
        Look("good");
        Assert.Equal("Bon. Les moteurs suivent les ordres.", screen.Motion.Card?.Sentence);
        Assert.Equal(steps, screen.Log().Count);

        screen.Send(orders with { Orders = orders.Orders.Replace("\"30\"", "\"40\"") });
        screen.SettleMotion();
        Settle(screen);
        Look("old");
        Assert.StartsWith("Périmé.", screen.Motion.Card?.Sentence);

        var close = screen.Ui.Pieces.AnswerCard.ItemRectangles[AnswerCard.CloseButton];
        screen.Tap(new Vector2(close.X + close.Z, close.Y + close.W) / 2f);
        screen.SettleMotion();
        Assert.Null(screen.Motion.Card);
        screen.Press(SpaceBar.SpaceItem(Space.Make));
        screen.Press(SpaceBar.SpaceItem(Space.Animate));
        Settle(screen);
        screen.Do(new FrameAction());
        Settle(screen);
        screen.SettleMotion();
        Look("again");

        void Look(string state)
        {
            if (device is not null)
                screen.Picture(device, $"motion-{state}");
            if (screen.Ui.ItemRectangle(nameof(AnswerCard)) is not { } box)
            {
                Assert.Equal("again", state);
                return;
            }

            Assert.True(box.X >= 0 && box.Y >= 0 && box.Z <= width && box.W <= height, $"{state}: the card {box} is outside the window.");
            Assert.False(Crosses(box, screen.Around(wheel)), $"{state}: the card {box} hides the wheel.");
            Assert.False(Crosses(box, screen.Ui.ItemRectangle(PlayBar.RunItem)!.Value), $"{state}: the card {box} hides the key.");
            Assert.False(screen.Ui.Pieces.AnswerCard.ItemRectangles.TryGetValue(AnswerCard.SentenceItem, out var sentence) && sentence.W > box.W, $"{state}: the card {box} cuts its sentence.");
        }
    }

    // The sheet of a servo with each of its values.
    internal static string Servo { get; } = $$"""{"format":1,"family":"component","kind":"servo","key":"k-test","version":1,"name":"Test","reference":"ST-3215-C046","values":[{{Values}}]}""";

    private static string Values => string.Join(',', new[] { "stallTorque|0.4|N.m|V", "stallAmps|3|A|V", "freeSpeed|750|1/min|V", "freeAmps|0.000001|A|V", "ratedTorque|0.3|N.m|V", "rotorInertia|0.000001|kg.m2", "gearRatio|1|1",
        "holdFriction|0.000000001|N.m", "slideFriction|0.000000001|N.m", "gearLimit|100|N.m", "play|0.001|deg" }.Select(text => text.Split('|')).Select(value =>
        $$"""{"key":"{{value[0]}}","low":"{{value[1]}}","value":"{{value[1]}}","high":"{{value[1]}}","unit":"{{value[2]}}",{{(value.Length > 3 ? "\"condition\":\"7.4 V\"," : "")}}"state":"sheet","source":"Written for the test."}"""));

    // A wheel on a held block. Its motor turns it by 30 degrees, and the axis is upright: the weight asks nothing of the motor.
    internal static StartScreen Machine(uint width, uint height, bool phone, out Guid wheel, out SetMotionCommand orders)
    {
        var screen = new StartScreen(phone);
        screen.Size(width, height);
        var block = Box("Bloc", 40, 40, 40, 20);
        wheel = Box("Roue", 80, 20, 10, 45);
        var pivot = screen.Sent(new AddJointCommand { Kind = JointRecord.Pivot, ParentBodyId = block, ParentFeatureId = block, ParentElement = "+z", ChildBodyId = wheel, AsPlaced = true }, "jointId");
        screen.Send(new AddMotorCommand
        {
            JointId = pivot,
            SheetId = screen.Sent(new AddDataSheetCommand { Sheet = Sheet("k-test", "Test", "0.4", "0.3") }, "sheetId"),
        });
        var motion = new AddMotionCommand
        {
            MotionName = "Tour", HeldBodyIds = block.ToString(), WeightX = 0, WeightY = 0, WeightZ = -1, AllowedGap = 1, AllowedTurn = "1",
            Orders = $$"""[{"do":"moveTo","axis":"joint:{{pivot}}","to":"30","unit":"deg","in":"0.5"}]""",
        };
        orders = new SetMotionCommand
        {
            MotionId = screen.Sent(motion, "motionId"), MotionName = motion.MotionName, HeldBodyIds = motion.HeldBodyIds, WeightX = 0, WeightY = 0, WeightZ = -1, AllowedGap = 1, AllowedTurn = "1", Orders = motion.Orders,
        };
        screen.Press(SpaceBar.SpaceItem(Space.Animate));
        Settle(screen);
        screen.Do(new FrameAction());
        Settle(screen);
        screen.SettleMotion();
        return screen;

        Guid Box(string name, double x, double y, double z, double height)
        {
            var body = screen.Sent(new CreateBoxCommand { SizeX = x, SizeY = y, SizeZ = z }, "bodyId");
            screen.Send(new PlaceBodyCommand { BodyId = body, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 0, Dy = 0, Dz = height });
            screen.Send(new RenameBodyCommand { BodyId = body, NewName = name });
            screen.Send(new SetBodyMaterialCommand { BodyId = body, Filling = "full" });
            screen.Send(new SetBodyMassCommand { BodyId = body, Mass = "10", MassLow = "10", MassHigh = "10", State = "measured", Source = "Written for the test." });
            return body;
        }
    }

    internal static string Sheet(string key, string name, string stall, string rated)
    {
        var values = string.Join(',', new[] { $"stallTorque|{stall}|N.m|V", "stallAmps|3|A|V", "freeSpeed|750|1/min|V", "freeAmps|0.000001|A|V", $"ratedTorque|{rated}|N.m|V", "rotorInertia|0.000001|kg.m2", "gearRatio|1|1",
            "holdFriction|0.000000001|N.m", "slideFriction|0.000000001|N.m", "gearLimit|100|N.m", "play|0.001|deg" }.Select(text => text.Split('|')).Select(value =>
            $$"""{"key":"{{value[0]}}","low":"{{value[1]}}","value":"{{value[1]}}","high":"{{value[1]}}","unit":"{{value[2]}}",{{(value.Length > 3 ? "\"condition\":\"7.4 V\"," : "")}}"state":"sheet","source":"Written for the test."}"""));
        return $$"""{"format":1,"family":"component","kind":"servo","key":"{{key}}","version":1,"name":"{{name}}","reference":"ST-3215-C046","values":[{{values}}]}""";
    }

    internal static bool Crosses(Vector4 one, Vector4 other) => one.X < other.Z && other.X < one.Z && one.Y < other.W && other.Y < one.W;
}
