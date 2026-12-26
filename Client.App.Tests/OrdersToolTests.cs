using System.Numerics;
using System.Text.Json.Nodes;
using Client.App.Ui;
using Client.Core.Input;
using Client.Vulkan;
using Design.Contracts.Joints;
using Design.Contracts.Mechanics;
using Design.Core.Commands;
using Design.Core.Queries;

namespace Client.App.Tests;

// Row S3.8 (TASK-1687, screens.md 2.2 and 6.4): the one list « Ordres » of the space « Animer », with the keys of a PC and by touch on a phone.
[Collection(DearImGui.Collection)]
public sealed class OrdersToolTests
{
    public static TheoryData<uint, uint, bool> Sizes => new() { { 1440, 900, false }, { 384, 823, true }, { 360, 640, true } };

    // The hand, the typed line, the text of all the orders and the agent give one stored text. Each one is one step, and « Annuler » removes it.
    [Theory]
    [MemberData(nameof(Sizes))]
    public void Hand_Text_And_Agent_Give_The_Same_Orders(uint width, uint height, bool phone) => TestLanguage.In("fr", () =>
    {
        using var screen = Open(width, height, phone, out var frame, out var carriage, out _);
        var agent = $$"""[{"do":"start","axis":"joint:{{carriage}}","at":"0","unit":"mm"},{"do":"moveTo","axis":"joint:{{carriage}}","to":"140","unit":"mm","in":"1"}]""";
        var text = false;
        foreach (var way in new Action[]
        {
            () => screen.Pull(carriage, new JointValue(1, 0, 140)),
            () => Type(screen, "Chariot va à 140 mm en 1 s"),
            () =>
            {
                Press(screen, OrdersTool.TextItem);
                Press(screen, OrdersTool.PageItem);
                screen.Frame(new TextSample("chariot  va a 140mm en 1s", 0));
                screen.Frames(2);
                text = screen.Ui.ItemRectangle(OrdersTool.DoneItem) is not null;
                Press(screen, OrdersTool.DoneItem);
            },
        })
        {
            var steps = screen.Log().Count;
            way();
            Settle(screen);
            var stored = Assert.Single(Motions(screen));
            Assert.True(JsonNode.DeepEquals(JsonNode.Parse(agent), JsonNode.Parse(stored.Orders)), stored.Orders);
            var typed = screen.Log().Skip(steps).ToList();
            Assert.IsType<AddMotionCommand>(Assert.Single(typed));
            screen.Do(new UndoAction());
            Settle(screen);
            Assert.Empty(Motions(screen));
        }

        Assert.True(text);
        screen.Send(new AddMotionCommand { MotionName = "Mouvement", Orders = agent, HeldBodyIds = frame.ToString(), WeightX = 0, WeightY = 0, WeightZ = -1 });
        Settle(screen);
        Assert.Equal(["Départ : Chariot à 0 mm", "Chariot va à 140 mm en 1 s"], Rows(screen));
    });

    // The focus stays in the field after each line. A wrong unit leaves the line, and « Laquelle ? » takes the answer. There is no button « Poser une clé ».
    [Theory]
    [MemberData(nameof(Sizes))]
    public void The_Field_Keeps_The_Focus_And_The_Line(uint width, uint height, bool phone) => TestLanguage.In("fr", () =>
    {
        using var screen = Open(width, height, phone, out _, out _);
        var tool = screen.Ui.Pieces.OrdersTool;
        Type(screen, "Chariot va à 90 °");
        Assert.Empty(Motions(screen));
        Assert.True(tool.Writes);
        // The line is still there: three keys correct it.
        foreach (var _ in "90 °")
            screen.Key(InputKey.Backspace);
        Enter(screen, "90 mm");
        Enter(screen, "attends 0,5 s");
        Assert.True(tool.Writes);
        Enter(screen, "Roue va à 45°");
        Assert.Equal(3, Rows(screen).Length);
        Press(screen, OrdersTool.ChoiceItem(1));
        Settle(screen);
        Assert.Equal(["Départ : Chariot à 0 mm", "Départ : Roue 2 à 0°", "Chariot va à 90 mm", "Attends 0,5 s", "Roue 2 va à 45°"], Rows(screen));
        Assert.True(tool.Writes);
        Assert.DoesNotContain(screen.Ui.ItemRectangles.Keys, item => (item.StartsWith("Order ", StringComparison.Ordinal) || item.StartsWith("Play ", StringComparison.Ordinal)) && item.Contains("key", StringComparison.OrdinalIgnoreCase));
    });

    // A line moves, changes and goes away, and a change of another hand in the meantime is not lost.
    // Row S6.1 (TASK-1700): the four folded lines. A condition is one undo step, the closed column says what counts, and the floor has its tool.
    [Theory]
    [MemberData(nameof(Sizes))]
    public void The_Four_Lines_Show_What_Counts(uint width, uint height, bool phone) => TestLanguage.In("fr", () => FourLines(width, height, phone, null));

    [VulkanImageFact]
    public void The_Four_Lines_Have_Their_Pictures() => TestLanguage.In("fr", () =>
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        FourLines(1440, 900, false, device);
        FourLines(384, 823, true, device);
        FourLines(360, 640, true, device);
    });

    private static void FourLines(uint width, uint height, bool phone, GraphicsDevice? device)
    {
        using var screen = Open(width, height, phone, out _, out _, out _);
        var program = screen.Ui.Pieces.OrdersTool.Program;
        Assert.Equal(["Scène|Sol inconnu", "Capteurs|Aucun", "Conditions|Aucune", "Essais|Aucun"], Lines());
        Assert.Null(program.Active());
        if (!screen.Ui.Pieces.OrdersTool.Open)
            Press(screen, PlayBar.OrdersItem);
        Reach(ProgramLines.ConditionsItem);
        Reach(ProgramLines.GravityItem);
        Press(screen, NumberPad.Item("Clear"));
        foreach (var sign in "3.71")
            Press(screen, NumberPad.Item(sign.ToString()));
        Look("pad");
        Press(screen, NumberPad.Item("Apply"));
        Settle(screen);
        Assert.Contains("Conditions|1 condition", Lines());
        Assert.Contains("Poids (gravité)|3,71 N/kg", Lines());
        Look("conditions");
        screen.Ui.Pieces.OrdersTool.Close();
        screen.Frames(3);
        Assert.Equal("Actifs\u00a0: 1 condition", screen.Ui.Pieces.PlayBar.Active);
        Assert.True(screen.Ui.Pieces.PlayBar.Over(false) > 0f);
        Look("closed");
        screen.Ui.Pieces.OrdersTool.Toggle();
        screen.Frames(3);
        Press(screen, TopBar.UndoItem);
        Settle(screen);
        Assert.Null(screen.Query<MotionConditionsInfo>(new GetMotionConditionsQuery()).Conditions);
        Assert.Null(program.Active());
        Reach(ProgramLines.SceneItem);
        Reach(ProgramLines.FloorItem);
        Assert.True(screen.Ui.Pieces.FloorTool.Open);

        string[] Lines() => [.. program.Lines(screen.Ui.Pieces.OrdersTool.Motion, (_, _) => { }, []).Select(line => $"{line.Says}|{line.Beside}")];

        // The list is longer than a small sheet, so the wheel brings the line.
        void Reach(string item)
        {
            for (var turn = 0; turn < 30 && !(screen.Ui.ItemRectangle(item) is { } place && place.Y > height / 3f && place.W < height - 150f); turn++)
            {
                var on = screen.Ui.ItemRectangle(OrdersTool.FieldItem)!.Value;
                screen.Frame(new PointerSample(DeviceKind.Mouse, 1, 0, on.X + 20f, on.Y - 40f, 0, PointerButtons.None, KeyModifiers.None, PointerPhase.Move, 1), new WheelSample(turn < 15 ? -1 : 1, 1));
                screen.Frames(4);
            }

            Press(screen, item);
        }

        void Look(string state)
        {
            if (device is not null)
                screen.Picture(device, $"program-{state}");
        }
    }

    // Row S6.2: the instant when a sensor touches. An empty last field keeps it touched, and an empty first field takes the instant away.
    [Fact]
    public void A_Sensor_Gets_Its_Instant_From_The_Pad() => TestLanguage.In("fr", () =>
    {
        using var screen = Open(1440, 900, false, out _, out _);
        var stop = screen.Sent(new AddComponentCommand { ComponentName = "Butée", SheetId = screen.Sent(new AddDataSheetCommand { Sheet = WiringToolTests.Sheet("sensor", "p plus, m minus", string.Empty) }, "sheetId") }, "componentId");
        Type(screen, "Chariot va à 90 mm");
        Enter(screen, "Attends Butée au plus 2 s");
        Press(screen, ProgramLines.SensorsItem);
        Assert.Equal("Touche quand\u00a0?", Beside());
        foreach (var (first, last, beside, kept) in new (string, string, string, string?)[]
        {
            ("0.8", "", "Touche à 0,8 s", "0.8"), ("0.5", "1.5", "Touche à 0,5 s", "0.5 to 1.5"), ("", "1", "Touche quand\u00a0?", null),
        })
        {
            Press(screen, ProgramLines.SensorItem(stop));
            Fill(first);
            Press(screen, NumberPad.Item("Next"));
            Fill(last);
            Press(screen, NumberPad.Item("Apply"));
            Settle(screen);
            Assert.Equal((beside, kept), (Beside(), screen.Query<ComponentsInfo>(new GetComponentsQuery()).Components.Single().Component.Settings.SingleOrDefault(one => one.Key == "touchAt")?.Value));
        }

        string Beside() => screen.Ui.Pieces.OrdersTool.Program.Lines(screen.Ui.Pieces.OrdersTool.Motion, (_, _) => { }, []).Single(line => line.Says == "Butée").Beside;

        void Fill(string text)
        {
            Press(screen, NumberPad.Item("Clear"));
            foreach (var sign in text)
                Press(screen, NumberPad.Item(sign.ToString()));
        }
    });

    [Fact]
    public void A_Line_Changes_By_Its_Buttons() => TestLanguage.In("fr", () =>
    {
        using var screen = Open(384, 823, true, out var carriage, out _);
        Type(screen, "Chariot va à 90 mm en 1 s, puis attends 2 s");
        screen.Key(InputKey.Escape);
        Press(screen, OrdersTool.RowItem(2));
        Press(screen, OrdersTool.UpItem);
        Settle(screen);
        Assert.Equal(["Départ : Chariot à 0 mm", "Attends 2 s", "Chariot va à 90 mm en 1 s"], Rows(screen));
        Press(screen, OrdersTool.RemoveItem);
        Settle(screen);
        Press(screen, OrdersTool.RowItem(1));
        Press(screen, OrdersTool.EditItem);
        screen.Pull(carriage, new JointValue(1, 0, 20));
        Settle(screen);
        screen.Key(InputKey.Enter);
        Settle(screen);
        Assert.Equal("La liste a changé entre-temps. Regarde-la, puis recommence.", screen.Line.Text);
        Assert.Equal(["Départ : Chariot à 0 mm", "Chariot va à 90 mm en 1 s", "Chariot va à 20 mm en 1 s"], Rows(screen));
    });

    // An order past a limit that came later is marked, and its motion does not play.
    [Fact]
    public void A_Reduced_Limit_Marks_The_Order() => TestLanguage.In("fr", () =>
    {
        using var screen = Open(1440, 900, false, out var carriage, out _);
        Type(screen, "Chariot va à 140 mm");
        screen.Send(new SetJointLimitsCommand { JointId = carriage, LowerDistance = 0, UpperDistance = 100 });
        Settle(screen);
        Assert.Equal([1], screen.Ui.Pieces.OrdersTool.Motion!.Course.Refused.Keys);
        screen.Ui.Pieces.PlayBar.Run();
        Assert.False(screen.Ui.Pieces.PlayBar.Playing);
    });

    // The motion moves the drawing only, and the parts come back: no step, the same place, and no drawing of another place at the end.
    [Fact]
    public void The_Motion_Plays_And_Changes_Nothing() => TestLanguage.In("fr", () =>
    {
        using var screen = Open(384, 823, true, out _, out var body);
        Type(screen, "Chariot va à 90 mm en 0,3 s");
        Press(screen, OrdersTool.CloseItem);
        var (steps, place) = (screen.Log().Count, screen.Placement(body));
        var far = 0f;
        screen.Press(PlayBar.RunItem);
        Assert.True(screen.Ui.Pieces.PlayBar.Playing);
        for (var i = 0; i < 60 && screen.Ui.Pieces.PlayBar.Playing; i++)
        {
            screen.Frame();
            far = MathF.Max(far, screen.Posed?.TryGetValue(body, out var pose) == true ? pose.Shift.Length() : 0f);
        }

        screen.Frame();
        Assert.InRange(far, 80f, 90.001f);
        Assert.Null(screen.Posed);
        Assert.False(screen.Ui.Pieces.PlayBar.Playing);
        Assert.Equal((steps, place), (screen.Log().Count, screen.Placement(body)));
    });

    // Two wheels and a carriage on one frame.
    internal static StartScreen Open(uint width, uint height, bool phone, out Guid carriage, out Guid body) => Open(width, height, phone, out _, out carriage, out body);

    private static StartScreen Open(uint width, uint height, bool phone, out Guid frame, out Guid carriage, out Guid body)
    {
        var screen = new StartScreen(phone);
        screen.Size(width, height);
        var basis = frame = Box("Bâti", 300, 60, 10);
        body = Box("Chariot", 40, 40, 30);
        carriage = Joint(body, JointRecord.Slider);
        Joint(Box("Roue", 30, 10, 10), JointRecord.Pivot);
        Joint(Box("Roue", 20, 20, 10), JointRecord.Pivot);
        screen.Press(SpaceBar.SpaceItem(Space.Animate));
        Settle(screen);
        return screen;

        Guid Box(string name, double x, double y, double z)
        {
            var box = screen.Sent(new CreateBoxCommand { SizeX = x, SizeY = y, SizeZ = z }, "bodyId");
            screen.Send(new RenameBodyCommand { BodyId = box, NewName = name });
            return box;
        }

        Guid Joint(Guid child, string kind) => screen.Sent(new AddJointCommand
        {
            Kind = kind, ParentBodyId = basis, ParentFeatureId = basis, ParentElement = "+z", ChildBodyId = child, ChildFeatureId = child, ChildElement = "-z",
            Cos = kind == JointRecord.Pivot ? 1 : null, Sin = kind == JointRecord.Pivot ? 0 : null, Distance = kind == JointRecord.Slider ? 0 : null,
        }, "jointId");
    }

    internal static void Type(StartScreen screen, string line)
    {
        if (!screen.Ui.Pieces.OrdersTool.Open)
            Press(screen, PlayBar.OrdersItem);
        Press(screen, OrdersTool.FieldItem);
        Enter(screen, line);
    }

    private static void Enter(StartScreen screen, string line)
    {
        screen.Frame(new TextSample(line, 0));
        screen.Key(InputKey.Enter);
        Settle(screen);
    }

    internal static void Press(StartScreen screen, string item)
    {
        screen.Press(item);
        screen.Frames(3);
    }

    // The list is read away from the frame.
    internal static void Settle(StartScreen screen)
    {
        for (var i = 0; i < 6; i++)
        {
            screen.Frames(2);
            screen.SettleOrders();
        }
    }

    private static IReadOnlyList<MotionRecord> Motions(StartScreen screen) => [.. screen.Query<MotionsInfo>(new GetMotionsQuery()).Motions.Select(entry => entry.Motion)];

    private static string[] Rows(StartScreen screen) => [.. screen.Ui.Pieces.OrdersTool.Motion!.Rows.Select(row => row.Text.Replace('\u00a0', ' ').Replace('\u202f', ' '))];
}
