using System.Globalization;
using Client.App.Ui;

namespace Client.App.Tests;

// Row B2.8 (TASK-0673): the axis of a turn and the part that waits for the kind of its joint.
public sealed class PlaceControlsTests
{
    [Fact]
    public void The_Turn_Names_The_Axis_Of_The_View()
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr");
        var controls = new PlaceControls(WindowTexts.Of(CultureInfo.CurrentUICulture));
        var titles = new List<string>();
        foreach (var axis in new[] { 0, 1, 2, 7 })
        {
            controls.Show(axis, null);
            titles.Add(controls.TurnTitle);
        }

        Assert.Equal(3, titles.Distinct().Count());
        Assert.Equal((titles[2], 2), (titles[3], controls.ViewAxis));
    }

    [Fact]
    public void Only_The_Part_Of_The_Joint_Waits_For_Its_Kind()
    {
        var controls = new PlaceControls(WindowTexts.Of(CultureInfo.InvariantCulture));
        var (child, other) = (Guid.NewGuid(), Guid.NewGuid());
        Assert.False(controls.Chooses(child));
        controls.Show(1, child);
        Assert.True(controls.Chooses(child));
        Assert.False(controls.Chooses(other));
        controls.Show(1, null);
        Assert.False(controls.Chooses(child));
    }
}
