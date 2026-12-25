using System.Numerics;
using SDL;
using Client.Core.Input;
using Client.App;
using Client.App.Ui;
using Client.Vulkan;
using static SDL.SDL3;

namespace Client.App.Tests;

// Register entry R-0043 and finding V85 (TASK-0188, TASK-0191): the order of the samples of a click whose cursor moved
// with no motion message before the press. A probe of 2026-11-05 posted messages to a hidden window of SDL 3.2.10 on
// Windows and moved no cursor: a press posted at (300, 200) came as a press at (0, 299), the last place of a motion,
// because SDL_mouse.c fills button.x and button.y from mouse->x and mouse->y. So the press of such a click reaches the
// place of the last motion, and the next motion with the button down reaches the place of the click. With that order
// the panel moves or the camera turns, the two faults of the visual check of K2b. The hook of Window warps the mouse of
// SDL to the place of the button message first, so SDL gives a motion and then the press at the place of the click.
// These tests give both orders to SdlInput, the panel and the intent machine.
[Collection(DearImGui.Collection)]
public class FocusClickTests
{
    private static readonly Vector2 Display = new(1280, 720);

    private static readonly LiveBody[] Bodies =
    [
        new(Guid.Parse("11111111-0000-0000-0000-000000000000"), "Box", null, true),
    ];

    private static WindowUi Opened()
    {
        var ui = new WindowUi("http://127.0.0.1:5180", Design.Contracts.Document.Millimetre);
        ui.Pieces.PartsList.Open = true;
        ui.Route([]);
        ui.Frame(1f / 60f, Display, Vector2.One, Bodies);
        ui.Route([]);
        ui.Frame(1f / 60f, Display, Vector2.One, Bodies);
        return ui;
    }

    private static SDL_Event Motion(float x, float y, bool held)
    {
        SDL_Event e = default;
        e.type = (uint)(SDL_EventType.SDL_EVENT_MOUSE_MOTION);
        e.motion.which = (SDL_MouseID)1;
        e.motion.state = held ? (SDL_MouseButtonFlags)SDL_BUTTON_LMASK : 0;
        e.motion.x = x;
        e.motion.y = y;
        return e;
    }

    private static SDL_Event Button(bool down, float x, float y)
    {
        SDL_Event e = default;
        e.type = (uint)(down ? SDL_EventType.SDL_EVENT_MOUSE_BUTTON_DOWN : SDL_EventType.SDL_EVENT_MOUSE_BUTTON_UP);
        e.button.which = (SDL_MouseID)1;
        e.button.button = 1;
        e.button.down = down;
        e.button.x = x;
        e.button.y = y;
        return e;
    }

    // The events of SDL for a click at the place "click" after a last motion at the place "last", a frame with the
    // button down as a hand gives, and the release at the click. With no correction: the press at the last place, then
    // the motion with the button down at the click. With the warp of the hook: a motion at the click, then the press
    // there. Each frame of events goes through SdlInput, the panel and the intent machine.
    private static (Vector4 PanelBefore, Vector4 PanelAfter, List<Intent> Intents, List<PointerSample> Presses) Click(
        (float X, float Y) last, (float X, float Y) click, bool warped)
    {
        using var ui = Opened();
        var input = new SdlInput();
        var machine = new IntentMachine();
        var intents = new List<Intent>();
        var presses = new List<PointerSample>();
        var before = PartsBox(ui);

        SDL_Event[] press = warped
            ? [Motion(click.X, click.Y, held: false), Button(true, click.X, click.Y)]
            : [Button(true, last.X, last.Y), Motion(click.X, click.Y, held: true)];
        SDL_Event[][] frames =
        [
            [Motion(last.X, last.Y, held: false)],
            press,
            [],
            [Button(false, click.X, click.Y)],
            [],
            [],
        ];
        foreach (var frame in frames)
        {
            foreach (var e in frame)
                input.Translate(e, Display.X, Display.Y);
            var samples = input.TakeFrame();
            presses.AddRange(samples.OfType<PointerSample>().Where(sample => sample.Phase == PointerPhase.Down));
            intents.AddRange(machine.Step(ui.Route(samples)));
            ui.Frame(1f / 60f, Display, Vector2.One, Bodies);
        }

        return (before, PartsBox(ui), intents, presses);
    }

    // A place of the scene with no control. ADR-0174 item 1 (TASK-0419): the ring of the part has "Bodies" at (900, 500), the place
    // of the scene of these tests until TASK-0419.
    private static readonly (float X, float Y) Viewport = (1050, 600);

    // The list « Pièces » of a wide window is beside the part and it does not move.
    private static Vector4 PartsBox(WindowUi ui)
    {
        Assert.NotNull(ui.ItemRectangle(PartsList.CloseItem));
        return new Vector4(0f, TopBar.WideRoom, PartsList.Room, Display.Y - SpaceBar.WideTools);
    }

    private static (float X, float Y) TitleOf(Vector4 panel) => ((panel.X + panel.Z) / 2, panel.Y + 6);

    // ADR-0093 item 2 (TASK-0304): the panel has no title bar and does not move, so the press at the stale place over its top
    // moves nothing; until TASK-0304 it moved the panel. The test of the camera below keeps a stale press that does harm.
    [Fact]
    public void A_Press_At_The_Last_Place_Over_The_Top_Of_The_Panel_Moves_Nothing_And_The_Warp_Of_The_Hook_Gives_The_Viewport()
    {
        Vector4 panel;
        using (var ui = Opened())
            panel = PartsBox(ui);
        var title = TitleOf(panel);
        (float X, float Y) viewport = Viewport;
        Assert.False(panel.X <= viewport.X && viewport.X < panel.Z && panel.Y <= viewport.Y && viewport.Y < panel.W);

        var stale = Click(title, viewport, warped: false);
        Assert.Equal(stale.PanelBefore, stale.PanelAfter);

        var warped = Click(title, viewport, warped: true);
        Assert.Equal(warped.PanelBefore, warped.PanelAfter);
        var press = Assert.Single(warped.Presses);
        Assert.Equal((viewport.X, viewport.Y), ((float)press.X, (float)press.Y));
        Assert.DoesNotContain(warped.Intents, intent => intent is OrbitIntent);
    }

    [Fact]
    public void A_Press_At_The_Last_Place_In_The_Viewport_Turns_The_Camera_And_The_Warp_Of_The_Hook_Does_Not()
    {
        Vector4 panel;
        using (var ui = Opened())
            panel = PartsBox(ui);
        // ADR-0174 item 3 (TASK-0419): the middle of the folded structure view is its first row, which opens it, so the press is on
        // the margin at the top of the panel, which holds no control.
        var inside = TitleOf(panel);
        (float X, float Y) viewport = Viewport;

        var stale = Click(viewport, inside, warped: false);
        Assert.Contains(stale.Intents, intent => intent is OrbitIntent);

        var warped = Click(viewport, inside, warped: true);
        Assert.DoesNotContain(warped.Intents, intent => intent is OrbitIntent);
        Assert.Equal(warped.PanelBefore, warped.PanelAfter);
    }
}
