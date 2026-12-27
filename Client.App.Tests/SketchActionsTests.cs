using Design.Api.Http;
using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Geometry.Manifold;
using Client.Core.Input;
using Client.Core.Models;
using Client.Core.Sketching;
using Client.App;
using Client.Desktop;

namespace Client.App.Tests;

// The sketch tools of the desktop with a session and no GPU (ADR-0034 items 2 to 7 and 10,
// TASK-0101). The central test is the comparison of logs of anti-objective 7: a touch script and
// a mouse script that draw one closed rectangle give the same commands.
public class SketchActionsTests
{
    private const double Width = 1280;
    private const double Height = 720;
    private const ulong Ms = 1_000_000;

    // The camera looks along -z at the plane XY, as the sketch mode turns it (ADR-0034 item 6).
    private static Camera Facing() => new() { Target = (0, 0, 0), Distance = 100, YawDegrees = 0, PitchDegrees = 0 };

    // The corners of a rectangle in pixels, and the first corner again to close it.
    private static readonly (double X, double Y)[] Corners = [(440, 460), (840, 460), (840, 260), (440, 260), (444, 457)];

    private static PointerSample Touch(double x, double y, PointerPhase phase, ulong ms)
        => new(DeviceKind.Touch, 1, 5, x, y, 1, PointerButtons.None, KeyModifiers.None, phase, ms * Ms);

    private static PointerSample Mouse(double x, double y, PointerPhase phase, ulong ms)
        => new(DeviceKind.Mouse, 1, 0, x, y, 1, PointerButtons.Left, KeyModifiers.None, phase, ms * Ms);

    private static InputSample[][] Script(Func<double, double, PointerPhase, ulong, PointerSample> sample)
        => [.. Corners.SelectMany((corner, index) => new InputSample[][]
        {
            [sample(corner.X, corner.Y, PointerPhase.Down, (ulong)(1000 * index))],
            [sample(corner.X, corner.Y, PointerPhase.Up, (ulong)(1000 * index + 100))],
        })];

    // Runs a script through the machine in the mode Sketch, the tool and the actions, and gives the
    // commands after CreateSketch. A point is named by the order of its command, so two runs with
    // two sets of identifiers compare.
    private static async Task<List<string>> Log(InputSample[][] script)
    {
        using var host = new DesignHost(new InProcessMeshBackend());
        var actions = new SketchActions(host.Session);
        Assert.NotNull(actions.Create(Datums.XY.Id));
        var machine = new IntentMachine { Mode = IntentMode.Sketch };
        foreach (var frame in script)
        {
            foreach (var intent in machine.Step(frame))
            {
                if (intent is SketchPointIntent point)
                    actions.Tap(Facing(), point.X, point.Y, Width, Height);
            }
        }

        return await host.Session.Read((document, _) =>
        {
            var names = new Dictionary<Guid, string>();
            var log = new List<string>();
            foreach (var command in document.Log.Skip(1).Select(entry => entry.Command))
            {
                switch (command)
                {
                    case AddSketchPointCommand point:
                        names[point.CommandId] = $"p{names.Count + 1}";
                        log.Add($"point {point.X} {point.Y}");
                        break;
                    case AddSketchLineCommand line:
                        log.Add($"line {names[line.StartPointId]} {names[line.EndPointId]}");
                        break;
                    default:
                        log.Add(command.Name);
                        break;
                }
            }

            return log;
        });
    }

    [Fact]
    public async Task A_Touch_Script_And_A_Mouse_Script_Draw_The_Same_Closed_Rectangle()
    {
        var fromTouch = await Log(Script(Touch));
        var fromMouse = await Log(Script(Mouse));

        Assert.Equal(fromMouse, fromTouch);
        // Four points, four lines, and the last line ends on the first point. One millimetre is
        // about 6.2 pixels at this zoom, so the step is 2 mm and each coordinate is a multiple of
        // it (ADR-0034 item 3): the pixel 440 is at -32.07 mm, and it rounds to -32.
        Assert.Equal(
            ["point -32 -16", "point 32 -16", "line p1 p2", "point 32 16", "line p2 p3", "point -32 16", "line p3 p4", "line p4 p1"],
            fromTouch);
    }

    // ADR-0034 items 5 and 6: an undo of the last point ends the chain, and an undo of CreateSketch
    // ends the mode.
    [Fact]
    public async Task An_Undo_Ends_The_Chain_Then_The_Mode()
    {
        using var host = new DesignHost(new InProcessMeshBackend());
        using var live = new SessionSketches(new HostedSession(host));
        var actions = new SketchActions(host.Session);
        actions.Create(Datums.XY.Id);
        actions.Next(1, 1);
        Assert.NotNull(actions.Tool.Last);

        await host.Session.Apply(new UndoCommand());
        live.Apply();
        actions.Follow(live.Live);
        Assert.Null(actions.Tool.Last);
        Assert.NotNull(actions.Active);

        await host.Session.Apply(new UndoCommand());
        live.Apply();
        actions.Follow(live.Live);
        Assert.Null(actions.Active);
    }
}
