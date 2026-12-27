using System.Globalization;
using Client.App.Ui;
using Client.Core.Input;
using Client.Vulkan;
using Design.Contracts;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Assets;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Core.Queries;

namespace Client.App.Tests;

// Row B2.18 (TASK-0681, screens.md 2.3): « Histoire » shows each step of a project, and a press on a step shows its part or its sketch.
[Collection(DearImGui.Collection)]
public sealed class HistoryListTests : IDisposable
{
    private static readonly string Projects = Path.Combine(HomeStateCollectionTests.RepositoryRoot(), "testdata", "projects");

    private readonly string _folder = Directory.CreateTempSubdirectory("project-history-").FullName;
    private readonly CultureInfo _culture = CultureInfo.CurrentUICulture;

    public HistoryListTests() => CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr");

    public void Dispose()
    {
        CultureInfo.CurrentUICulture = _culture;
        Directory.Delete(_folder, recursive: true);
    }

    public static TheoryData<string> Names() => [.. Directory.GetFiles(Projects, "*.3de").Select(path => Path.GetFileNameWithoutExtension(path)).Order(StringComparer.Ordinal)];

    private StartScreen Opened(string name, bool phone)
    {
        var copy = Path.Combine(_folder, $"{name}-{phone}.3de");
        File.Copy(Path.Combine(Projects, name + ".3de"), copy);
        var meshes = new AssetBytes();
        foreach (var path in Directory.GetFiles(Path.Combine(Projects, "..", "stl")))
            meshes.Add(File.ReadAllBytes(path));
        var screen = new StartScreen(phone, copy, meshes);
        screen.Do(new FrameAction());
        return screen;
    }

    // The list opens in the way of the person: the line at the foot of the parts, or the menu of a phone.
    private static void Open(StartScreen screen, bool phone)
    {
        if (phone)
        {
            screen.Press(ViewControls.MoreItem);
            screen.Press(ViewControls.LineItem("history"));
            return;
        }

        if (!screen.Ui.Pieces.PartsList.Open)
            screen.Press(TopBar.PartsItem);
        screen.Press(HistoryList.HeadItem);
    }

    // Each step in effect of the log has a line with a French text, the last one first. Each sketch, and each live part
    // that a step made, has a line that shows it. A copy of a pattern has no step of its own: the step of the pattern shows the first part.
    [Theory]
    [MemberData(nameof(Names))]
    public void Each_Step_Of_An_Old_Project_Shows(string name)
    {
        using var screen = Opened(name, phone: false);
        Open(screen, phone: false);
        var steps = screen.Ui.Pieces.HistoryList.Steps;
        Assert.NotEmpty(steps);
        Assert.Equal(InEffect(screen.Log()), steps.Select(step => step.Id).Reverse());
        Assert.All(steps, step => Assert.Equal(StepTexts.StepName(step.Kind), step.Text));
        Assert.All(steps, step => Assert.NotNull(StepTexts.Key(step.Kind)));
        Assert.Equal(screen.Live.Select(body => body.Id).Intersect(steps.Select(step => step.Id)).Order(), steps.Where(step => step.Tap == HistoryTap.SelectBody).Select(step => step.Target).Distinct().Intersect(steps.Select(step => step.Id)).Order());
        Assert.All(steps.Where(step => step.Tap == HistoryTap.SelectBody), step => Assert.Contains(screen.Live, body => body.Id == step.Target));
        Assert.Equal(screen.Sketches.Select(sketch => sketch.SketchId).Order(), steps.Where(step => step.Tap == HistoryTap.EditSketch).Select(step => step.Target).Distinct().Order());
    }

    // A second way to the steps in effect: an undo takes the last step or the last group away, and a redo gives it back.
    private static List<Guid> InEffect(IReadOnlyList<Command> log)
    {
        var (units, undone) = (new List<List<Command>>(), new Stack<List<Command>>());
        foreach (var command in log)
        {
            if (command.Name == "Undo" && units.Count > 0)
            {
                if (command.GroupId is null)
                    undone.Push(units[^1]);
                units.RemoveAt(units.Count - 1);
            }
            else if (command.Name == "Redo" && undone.Count > 0)
            {
                units.Add(undone.Pop());
            }
            else if (command.Name is not ("Undo" or "Redo"))
            {
                undone.Clear();
                if (command.GroupId is { } group && units.Count > 0 && units[^1][0].GroupId == group)
                    units[^1].Add(command);
                else
                    units.Add([command]);
            }
        }

        return [.. units.SelectMany(unit => unit).Select(command => command.CommandId)];
    }

    [VulkanImageFact]
    public void The_Steps_And_The_Marks_On_A_Computer_And_On_A_Phone()
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        foreach (var phone in new[] { false, true })
        {
            using (var marks = Opened("assembly-of-bodies", phone))
            {
                marks.Picture(device, "marks");
                BarHand.View(marks.Ui, "Joints", samples => marks.Frame(samples), phone ? DeviceKind.Touch : DeviceKind.Mouse);
                marks.Picture(device, "marks-hidden");
            }

            using var screen = Opened("bookcase-modules", phone);
            Open(screen, phone);
            screen.Picture(device, "history");
        }
    }
}
