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

    // The commands that name no other thing of the design. A step that makes a part shows that part, and the step of the floor shows its text only.
    private static readonly string[] NameNothing = ["AddSavedView", "CreateBox", "CreateCone", "CreateCylinder", "CreateSphere", "CreateTorus", "RemoveFloor", "SetMotionConditions"];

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

    // The records of each kind come from the commands. Each command of the app has a text, and the list finds each thing that it names.
    [Fact]
    public void Each_Command_Has_A_Text_And_The_Things_That_It_Names()
    {
        using var screen = new StartScreen(phone: false);
        var commands = typeof(HandlerCatalog).Assembly.GetTypes().Where(type => type.IsSubclassOf(typeof(Command)) && !type.IsAbstract && type.GetConstructor(Type.EmptyTypes) is not null).ToList();
        Assert.True(commands.Count > 50, $"The test found {commands.Count} commands only.");
        var (missing, nothing) = (new List<string>(), new List<string>());
        foreach (var type in commands)
        {
            var command = (Command)Activator.CreateInstance(type)!;
            if (command.Name is "Undo" or "Redo" or "NoOp" || HandlerCatalog.CommandHandlers().All(handler => handler.CommandName != command.Name))
                continue;
            var named = new List<Guid>();
            foreach (var property in type.GetProperties().Where(property => property.DeclaringType == type && property.CanWrite))
            {
                var id = Guid.NewGuid();
                if (property.PropertyType == typeof(Design.Contracts.Fasteners.FasteningRecord))
                    property.SetValue(command, new Design.Contracts.Fasteners.FasteningRecord(Guid.NewGuid(), "through", id, Guid.NewGuid(), [Guid.NewGuid()], [Guid.NewGuid()]));
                else if (property.PropertyType == typeof(Guid) || property.PropertyType == typeof(Guid?))
                    property.SetValue(command, id);
                else if (property.PropertyType == typeof(Design.Contracts.View.SavedViewRecord))
                    property.SetValue(command, new Design.Contracts.View.SavedViewRecord(id, "V", new(0, 0, 200), new(0, 0, 0), new(0, 1, 0), 50, null, new(0, 0, 1), 1, 1));
                else if (property.PropertyType == typeof(Design.Contracts.Fasteners.HardwareRecord))
                    property.SetValue(command, new Design.Contracts.Fasteners.HardwareRecord(Guid.NewGuid(), "nut", Guid.NewGuid(), "M4", null, id, new(Guid.NewGuid(), "side", null), new(Guid.NewGuid(), "top", null)));
                else if (property.PropertyType == typeof(string))
                    property.SetValue(command, $"{id:D}");
                else
                    continue;
                if (property.PropertyType != typeof(string) && command.Name != "AddSavedView") // Its view takes the id of the command.
                    named.Add(id);
            }

            if (StepTexts.Key(command.Name) is null)
                missing.Add($"{command.Name}: no text");
            var found = HistorySteps.NamesOf(screen.Session, command);
            if (named.Except(found).Any())
                missing.Add($"{command.Name}: a thing that it names");
            if (found.Count == 0)
                nothing.Add(command.Name);
        }

        Assert.Empty(missing);
        nothing.Sort(StringComparer.Ordinal);
        Assert.True(NameNothing.SequenceEqual(nothing), string.Join(" ", nothing));
    }

    // A press on a step selects its part, on a PC and on a phone. On the phone the sheet leaves the upper half free, and it goes after the press.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_Press_On_A_Step_Selects_Its_Part(bool phone)
    {
        using var screen = Opened("lamp", phone);
        var history = screen.Ui.Pieces.HistoryList;
        Assert.Null(screen.Ui.ItemRectangle(HistoryList.LineItem(0)));
        Open(screen, phone);
        Assert.True(history.Open);
        Assert.True(!phone || !history.Covers(screen.Width / 2f, (screen.Height / 2f) - 2f));
        Assert.True(phone || !history.Covers(screen.Width / 2f, screen.Height / 2f));
        var index = Enumerable.Range(0, history.Steps.Count).First(at => history.Steps[at].Tap == HistoryTap.SelectBody && screen.Ui.ItemRectangle(HistoryList.LineItem(at)) is not null);
        var target = history.Steps[index].Target;
        screen.Press(HistoryList.LineItem(index));
        Assert.Equal(target, screen.Actions.Selection);
        Assert.Equal(!phone, history.Open);
    }

    // A press on the step of a sketch opens that sketch.
    [Fact]
    public void A_Press_On_The_Step_Of_A_Sketch_Opens_It()
    {
        using var screen = Opened("sketches-and-sheets", phone: true);
        Open(screen, phone: true);
        var history = screen.Ui.Pieces.HistoryList;
        var index = Enumerable.Range(0, history.Steps.Count).First(at => history.Steps[at].Tap == HistoryTap.EditSketch);
        var target = history.Steps[index].Target;
        for (var turn = 0; turn < 40 && screen.Ui.ItemRectangle(HistoryList.LineItem(index)) is null; turn++)
            screen.Drag(190, 640, 190, 560);
        screen.Press(HistoryList.LineItem(index));
        Assert.Equal(target, screen.Sketch.Active);
    }

    // On a phone, one list is open at a time, and Escape closes it. On a PC the steps go with the column.
    [Fact]
    public void One_List_Is_Open_On_A_Phone_And_The_Steps_Go_With_The_Column()
    {
        using var phone = Opened("lamp", phone: true);
        var pieces = phone.Ui.Pieces;
        Open(phone, phone: true);
        phone.Press(ViewControls.MoreItem);
        phone.Press(ViewControls.LineItem("parts"));
        Assert.Equal((true, false), (pieces.PartsList.Open, pieces.HistoryList.Open));
        Open(phone, phone: true);
        Assert.Equal((false, true), (pieces.PartsList.Open, pieces.HistoryList.Open));
        phone.Key(InputKey.Escape);
        Assert.False(pieces.HistoryList.Open);

        using var wide = Opened("lamp", phone: false);
        Open(wide, phone: false);
        wide.Press(TopBar.PartsItem);
        Assert.False(wide.Ui.Pieces.HistoryList.Open);
    }

    // A step that an undo took away is not in the list, and the word of a kind is never the name of its command.
    [Fact]
    public void An_Undone_Step_Goes_And_Each_Kind_Has_A_Word()
    {
        using var screen = new StartScreen(phone: false);
        var first = screen.Sent(new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }, "bodyId");
        screen.Send(new CreateBoxCommand { SizeX = 20, SizeY = 10, SizeZ = 10 });
        screen.Send(new UndoCommand());
        screen.Ui.Pieces.PartsList.Open = true;
        screen.Ui.Pieces.HistoryList.Open = true;
        screen.Frames(2);
        Assert.Equal([first], screen.Ui.Pieces.HistoryList.Steps.Select(step => step.Target));
        Assert.All(HandlerCatalog.CommandHandlers().Select(handler => handler.CommandName).Where(name => name is not ("Undo" or "Redo" or "NoOp")), name => Assert.NotEqual(name, HistorySteps.KindText(name)));
    }

    // The marks of the joints and of the screws show, and the person hides them, on a PC and on a phone.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_Marks_Of_The_Joints_And_Of_The_Screws_Hide(bool phone)
    {
        using var screen = Opened("assembly-of-bodies", phone);
        (screen.Camera.YawDegrees, screen.Camera.PitchDegrees, screen.Camera.Distance) = (20, 35, 900);
        screen.Frames(2);
        var marks = screen.Ui.Pieces.AssemblyMarks;
        Assert.True(marks.ConstraintsDrawn);
        Assert.True(marks.ScrewLinesDrawn > 0);
        BarHand.View(screen.Ui, "Joints", samples => screen.Frame(samples), phone ? DeviceKind.Touch : DeviceKind.Mouse);
        Assert.False(marks.ConstraintsDrawn);
        Assert.Equal(0, marks.ScrewLinesDrawn);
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
