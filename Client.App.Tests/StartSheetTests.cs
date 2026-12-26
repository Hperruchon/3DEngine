using System.Numerics;
using Client.App.Ui;
using Client.Core.Input;
using Client.Vulkan;
using Design.Core.Commands;
using Design.Core.Queries;

namespace Client.App.Tests;

// Row B2.10 (TASK-0677): the start sheet, one gesture for the rectangle and the circle, the examples, and task 1 with task 5 in the
// window, on a computer and on a phone that a person holds upright.
[Collection(DearImGui.Collection)]
public sealed class StartSheetTests
{
    public static TheoryData<bool> Devices => [false, true];

    [Theory]
    [MemberData(nameof(Devices))]
    public void The_First_Finger_Draws_A_Rectangle_And_One_Undo_Takes_It_Away(bool phone)
    {
        using var screen = new StartScreen(phone);
        Assert.True(screen.Start.Shown && screen.Start.Empty && screen.Start.InHand && !screen.Start.Page);

        var (from, to) = (screen.Place(-40, -20), screen.Place(24, 12));
        screen.Finger(PointerPhase.Down, from);
        screen.Finger(PointerPhase.Move, to);
        Assert.NotNull(screen.Preview);
        screen.Frame();
        Assert.Null(screen.Ui.ItemRectangle(StartSheet.OpenItem));
        Assert.Empty(screen.Log());
        screen.Finger(PointerPhase.Up, to);
        screen.Frames(4);

        var sketch = Assert.Single(screen.Sketches);
        Assert.Equal(4, sketch.Lines.Count);
        Assert.Equal(sketch.SketchId, screen.Sketch.Active);
        Assert.False(screen.Start.Shown);
        Assert.Null(screen.Preview);
        Assert.Single(screen.Log().Select(command => command.GroupId).Distinct());

        screen.Do(new UndoAction());
        Assert.Empty(screen.Sketches);
        Assert.Null(screen.Sketch.Active);
        Assert.True(screen.Start.Empty && screen.Start.InHand);
    }

    [Theory]
    [MemberData(nameof(Devices))]
    public void A_Circle_Is_One_Gesture_From_Its_Centre(bool phone)
    {
        using var screen = new StartScreen(phone);
        BarHand.Tool(screen.Ui, Space.Draw, "circle", samples => screen.Frame(samples));
        screen.Frames(4);
        screen.Drag(0, 0, 25, 0);
        Assert.Single(Assert.Single(screen.Sketches).Circles);
        Assert.Contains(screen.Sketches[0].Constraints, constraint => constraint.Values.Count > 0);
    }

    // The four checks of the row: a second gesture during the first one, an undo during the gesture, a very small shape, and a phone
    // that turns. Each one leaves the document as it was, and the next gesture draws.
    [Theory]
    [InlineData("second finger")]
    [InlineData("undo")]
    [InlineData("small")]
    [InlineData("turned")]
    [InlineData("tap")]
    public void A_Gesture_That_Something_Stops_Leaves_No_Trace(string cause)
    {
        using var screen = new StartScreen(phone: true);
        var (from, to) = (screen.Place(-30, -15), screen.Place(30, 15));
        screen.Finger(PointerPhase.Down, from);
        if (cause != "tap")
            screen.Finger(PointerPhase.Move, cause == "small" ? from + new Vector2(9, 9) : to);
        switch (cause)
        {
            case "second finger":
                screen.Finger(PointerPhase.Down, to + new Vector2(20, 60), finger: 1);
                screen.Finger(PointerPhase.Move, to + new Vector2(30, 80), finger: 1);
                screen.Finger(PointerPhase.Up, to + new Vector2(30, 80), finger: 1);
                break;
            case "undo":
                screen.Do(new UndoAction());
                break;
            case "turned":
                screen.Turn();
                break;
        }

        if (cause == "undo")
        {
            // Nothing is there to undo, and the finger still draws.
            screen.Finger(PointerPhase.Up, to);
            screen.Frames(4);
            Assert.Single(screen.Sketches);
            return;
        }

        screen.Finger(PointerPhase.Up, cause is "small" or "tap" ? from + new Vector2(cause == "small" ? 9 : 0, cause == "small" ? 9 : 0) : to);
        screen.Frames(4);
        Assert.Empty(screen.Log());
        Assert.Null(screen.Preview);
        if (cause is "small" or "tap")
            Assert.False(string.IsNullOrEmpty(screen.Line.Text));

        screen.Drag(-20, -10, 20, 10);
        Assert.Single(screen.Sketches);
    }

    // An example opens as one step, holds, and its parts do not touch wrongly.
    [Theory]
    [InlineData(StartSheet.AxisItem, 3)]
    [InlineData(StartSheet.ArmItem, 4)]
    public void An_Example_Opens_And_Works_With_No_Assistant(string item, int least)
    {
        using var screen = new StartScreen(phone: true);
        screen.Press(item);
        Assert.True(screen.Live.Count >= least, $"{screen.Live.Count} parts; {screen.Line.Text}");
        Assert.All(screen.Live, body => Assert.False(string.IsNullOrEmpty(body.Name)));
        Assert.False(screen.Start.Shown);
        Assert.Single(screen.Log().Select(command => command.GroupId).Distinct());

        // The boxes of two parts have no common volume, so the parts have none.
        var boxes = screen.Live.Select(body => screen.Box(body.Id)).ToList();
        foreach (var (a, i) in boxes.Select((box, i) => (box, i)))
        {
            foreach (var b in boxes.Skip(i + 1))
                Assert.True(a.Max.X <= b.Min.X || b.Max.X <= a.Min.X || a.Max.Y <= b.Min.Y || b.Max.Y <= a.Min.Y || a.Max.Z <= b.Min.Z || b.Max.Z <= a.Min.Z, $"{a} and {b}");
        }

        var joint = screen.Log().OfType<AddJointCommand>().Last();
        var before = screen.Placement(joint.ChildBodyId);
        screen.Send(joint.Kind == "slider" ? new SetJointValueCommand { JointId = joint.CommandId, Distance = 10 } : new SetJointValueCommand { JointId = joint.CommandId, Cos = 1, Sin = 0 });
        Assert.NotEqual(before, screen.Placement(joint.ChildBodyId));

        screen.Do(new UndoAction());
        screen.Do(new UndoAction());
        Assert.Empty(screen.Live);
        Assert.True(screen.Start.Empty);
        screen.Drag(-20, -10, 20, 10);
        Assert.Single(screen.Sketches);
    }

    // screens.md 4.6, rule 7: the ideas above, the objects below, and « Ouvrir un fichier » under them. A host with no files has only the
    // dialog of an import.
    [Theory]
    [MemberData(nameof(Devices))]
    public void Ouvrir_Un_Fichier_Is_Under_The_Objects(bool phone)
    {
        using var screen = new StartScreen(phone);
        var open = screen.Ui.ItemRectangle(StartSheet.OpenItem)!.Value;
        Assert.True(open.Y > screen.Ui.ItemRectangle(StartSheet.AxisItem)!.Value.W);
        if (!phone)
            Assert.True(open.Y >= screen.Ui.ItemRectangle(StartSheet.RecentItem("C:/Projets/Étagère.3de"))!.Value.W);
        Assert.Null(screen.Ui.ItemRectangle(StartSheet.BackItem));
        screen.Press(StartSheet.OpenItem);
        Assert.Equal([DialogPurpose.OpenProject], screen.Dialogs);
    }

    // Back or Escape closes the sheet, and the way to the start gives the page over a document that holds something, with its arrow.
    [Theory]
    [MemberData(nameof(Devices))]
    public void The_Way_To_The_Start_And_Back_Loses_Nothing(bool phone)
    {
        using var screen = new StartScreen(phone);
        screen.Drag(-20, -10, 20, 10);
        screen.Do(new HomeAction());
        Assert.True(screen.Start.Page);
        Assert.NotNull(screen.Ui.ItemRectangle(StartSheet.NewItem));
        screen.Press(StartSheet.BackItem);
        Assert.False(screen.Start.Shown);
        Assert.Single(screen.Sketches);
        screen.Do(new HomeAction());
        screen.Key(InputKey.Escape);
        Assert.False(screen.Start.Shown);
    }

    // Task 1 with a second box that is cut out, then task 5: the file of the part.
    [Theory]
    [MemberData(nameof(Devices))]
    public void Task_1_And_The_File_Of_Task_5_In_The_Window(bool phone)
    {
        using var screen = new StartScreen(phone);
        var outer = Block(screen, 104, 64);
        BarHand.Tool(screen.Ui, Space.Draw, "rectangle", samples => screen.Frame(samples));
        screen.Frames(4);
        var inner = Block(screen, 100, 60);
        var (a, b) = (screen.Box(outer), screen.Box(inner));
        screen.Do(new MoveBodyAction(inner, ((a.Min.X + a.Max.X) - (b.Min.X + b.Max.X)) / 2, ((a.Min.Y + a.Max.Y) - (b.Min.Y + b.Max.Y)) / 2, 2));
        screen.Do(new SelectBodyAction(outer), new JoinAction(outer));
        screen.Press(FunctionTool.Item((int)JoinMode.Cut));
        // The second box stands 2 above the first one, so a finger finds its top.
        screen.Tap(screen.Place((a.Min.X + a.Max.X) / 2, (a.Min.Y + a.Max.Y) / 2, 34));
        Assert.True(screen.Live.Count == 1, $"{screen.Live.Count}: {screen.Line.Text}");

        var box = screen.Live[0].Id;
        var size = screen.Box(box);
        Assert.Equal((104, 64, 32), (Math.Round(size.Max.X - size.Min.X, 6), Math.Round(size.Max.Y - size.Min.Y, 6), Math.Round(size.Max.Z - size.Min.Z, 6)));
        Assert.Equal((104d * 64 * 32) - (100 * 60 * 30), screen.Volume(box), 3);

        BarHand.Press(screen.Ui, SpaceBar.SpaceItem(Space.Make), samples => screen.Frame(samples));
        screen.Frames(4);
        screen.Do(new ExportStlAction());
        Assert.Equal([DialogPurpose.ExportStl], screen.Dialogs);
        var file = Path.Combine(Path.GetTempPath(), $"b210-{Guid.NewGuid():N}.stl");
        var outcome = screen.Chosen(file, DialogPurpose.ExportStl);
        Assert.Null(outcome.Refusal);
        Assert.True(new FileInfo(file).Length > 84);
        File.Delete(file);
        Assert.Null(Assert.Single(screen.Print()).Error);
    }

    // A rectangle by hand, its two sizes typed, and a height.
    private static Guid Block(StartScreen screen, double width, double depth)
    {
        var known = screen.Live.Select(body => body.Id).ToHashSet();
        screen.Drag(-30, -20, 30, 20);
        var active = screen.Sketch.Active;
        var sketch = screen.Sketches.Single(one => one.SketchId == active);
        var sizes = sketch.Constraints.Where(constraint => constraint.Values.Count == 1).ToList();
        Assert.Equal(2, sizes.Count);
        foreach (var (size, value) in sizes.Zip([width, depth]))
            screen.Do(new SetConstraintValueAction(size.Id, [value]));
        screen.Do(new ExtrudeAction(32));
        Assert.True(string.IsNullOrEmpty(screen.Line.Text), screen.Line.Text);
        return Assert.Single(screen.Live, body => !known.Contains(body.Id)).Id;
    }

    [VulkanImageFact]
    public void The_Sheet_And_A_Drawn_Rectangle_On_A_Computer_And_On_A_Phone()
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        foreach (var phone in new[] { false, true })
        {
            using var screen = new StartScreen(phone);
            screen.Picture(device, "1-sheet");
            if (phone)
            {
                screen.Turn();
                screen.Frames(4);
                screen.Picture(device, "2-turned");
                screen.Turn();
                screen.Frames(4);
            }

            var (from, to) = (screen.Place(-36, -20), screen.Place(28, 20));
            screen.Finger(PointerPhase.Down, from);
            screen.Finger(PointerPhase.Move, to);
            screen.Picture(device, "3-draws");
            screen.Finger(PointerPhase.Up, to);
            screen.Frames(6);
            screen.Picture(device, "4-drawn");
            screen.Do(new HomeAction());
            screen.Picture(device, "5-projects");
        }
    }

    [VulkanImageFact]
    public void The_Examples_On_A_Phone()
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        foreach (var item in new[] { StartSheet.AxisItem, StartSheet.ArmItem })
        {
            using var screen = new StartScreen(phone: true);
            screen.Press(item);
            screen.Picture(device, item.Replace(' ', '-'));
        }
    }
}
