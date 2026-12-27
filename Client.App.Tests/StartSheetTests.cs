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
}
