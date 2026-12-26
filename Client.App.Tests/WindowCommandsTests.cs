using Client.App.Ui;
using Design.Contracts;
using Xunit;

namespace Client.App.Tests;

// The commands of the window by their names: a control that has no room in the bar is still in the search of the commands.
[Collection(DearImGui.Collection)]
public sealed class WindowCommandsTests
{
    private static readonly LiveBody Plate = new(Guid.NewGuid(), "Extrude", "Plate", true);
    private static readonly LiveBody Box = new(Guid.NewGuid(), "Extrude", "Box", true);

    // Rename, a cut and a join with another visible body, the armed tap on a face, and the switches of the dimensions. « Hidden too »
    // has a use only while the dimensions show.
    [Fact]
    public void The_Commands_Hold_The_Controls_That_The_Bar_Hides()
    {
        using var ui = new AppWindow(Document.Millimetre);
        LiveBody[] bodies = [Plate, Box, Box with { Id = Guid.NewGuid(), Name = "Hidden", Visible = false }];
        var names = Names(bodies, Plate.Id);
        Assert.Contains(WindowCommands.RenameLabel, names);
        Assert.Contains(WindowTexts.Say("tool.hole"), names);
        Assert.Contains(WindowTexts.Say("tool.join"), names);
        // A hidden body is no second part, so one visible body has no « Join ».
        Assert.DoesNotContain(WindowTexts.Say("tool.join"), Names([Box, bodies[2]], Box.Id));
        Assert.Contains(WindowCommands.SketchOnFaceLabel, names);
        Assert.Contains(WindowCommands.DimensionsLabel, names);
        Assert.DoesNotContain(WindowCommands.HiddenTooLabel, names);

        Run(WindowCommands.DimensionsLabel);
        Assert.True(ui.Commands.Dimensions);
        Assert.Contains(WindowCommands.HiddenTooLabel, Names(bodies, Plate.Id));
        Run(WindowTexts.Say("tool.join"));
        Run(WindowTexts.Say("tool.hole"));
        Assert.Equal([new JoinAction(Plate.Id), new HoleAction(Plate.Id)], ui.TakeActions());

        List<string> Names(LiveBody[] of, Guid selected) => [.. ui.Commands.Of(of, selected).Select(command => command.Name)];
        void Run(string name) => ui.Commands.Of(bodies, Plate.Id).Single(command => command.Name == name).Run();
    }
}
