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
