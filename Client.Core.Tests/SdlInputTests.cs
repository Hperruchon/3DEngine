using SDL;
using Client.Core.Input;
using Client.Vulkan;
using static SDL.SDL3;

namespace Client.Core.Tests;

// The translation of SDL events into samples (ADR-0026 item 4, TASK-0082), with events
// that the test builds and no window.
public unsafe class SdlInputTests
{
    private static SDL_Event Finger(SDL_EventType type, ulong finger, float x, float y, ulong ms)
    {
        SDL_Event e = default;
        e.type = (uint)(type);
        e.tfinger.timestamp = ms * 1_000_000;
        e.tfinger.touchID = (SDL_TouchID)1UL;
        e.tfinger.fingerID = (SDL_FingerID)finger;
        e.tfinger.x = x;
        e.tfinger.y = y;
        e.tfinger.pressure = 1;
        return e;
    }

    // The mouse event that SDL makes from a touch carries the device SDL_TOUCH_MOUSEID.
    private static SDL_Event SyntheticMotion(float x, float y, float dx, ulong ms)
    {
        SDL_Event e = default;
        e.type = (uint)(SDL_EventType.SDL_EVENT_MOUSE_MOTION);
        e.motion.timestamp = ms * 1_000_000;
        e.motion.which = SDL_TOUCH_MOUSEID;
        e.motion.state = (SDL_MouseButtonFlags)SDL_BUTTON_LMASK;
        e.motion.x = x;
        e.motion.y = y;
        e.motion.xrel = dx;
        return e;
    }

    private static SDL_Event SyntheticButton(SDL_EventType type, float x, float y, ulong ms)
    {
        SDL_Event e = default;
        e.type = (uint)(type);
        e.button.timestamp = ms * 1_000_000;
        e.button.which = SDL_TOUCH_MOUSEID;
        e.button.button = 1;
        e.button.down = type == SDL_EventType.SDL_EVENT_MOUSE_BUTTON_DOWN;
        e.button.x = x;
        e.button.y = y;
        return e;
    }

    private static SDL_Event Key(SDL_EventType type, SDL_Scancode code)
    {
        SDL_Event e = default;
        e.type = (uint)(type);
        e.key.scancode = code;
        return e;
    }

    // Decision D8: a touch counts one time, also when SDL makes mouse events from it.
    [Fact]
    public void A_Finger_With_Its_Synthetic_Mouse_Events_Gives_One_Orbit()
    {
        var input = new SdlInput();
        var machine = new IntentMachine();
        var intents = new List<Intent>();

        foreach (var frame in new[]
        {
            new[] { Finger(SDL_EventType.SDL_EVENT_FINGER_DOWN, 5, 0.1f, 0.1f, 0), SyntheticButton(SDL_EventType.SDL_EVENT_MOUSE_BUTTON_DOWN, 100, 100, 0) },
            new[] { Finger(SDL_EventType.SDL_EVENT_FINGER_MOTION, 5, 0.12f, 0.1f, 10), SyntheticMotion(120, 100, 20, 10) },
            new[] { Finger(SDL_EventType.SDL_EVENT_FINGER_MOTION, 5, 0.14f, 0.1f, 20), SyntheticMotion(140, 100, 20, 20) },
            new[] { Finger(SDL_EventType.SDL_EVENT_FINGER_UP, 5, 0.14f, 0.1f, 400), SyntheticButton(SDL_EventType.SDL_EVENT_MOUSE_BUTTON_UP, 140, 100, 400) },
        })
        {
            foreach (var e in frame)
                input.Translate(e, 1000, 1000);
            intents.AddRange(machine.Step(input.TakeFrame()));
        }

        // Two motions of 20 pixels each: two orbits of 6 degrees, and nothing from the mouse.
        Assert.Equal(2, intents.Count);
        Assert.All(intents, intent => Assert.Equal(-6, ((OrbitIntent)intent).YawDegrees, 3));
    }

    // ADR-0221 item 1 (phase R47, TASK-0531): on a phone SDL gives the place of a mouse in pixels, and the window is in points
    // of Android, so the place divides by the scale of the user interface. A finger is a fraction of the window, so the scale
    // does not change it.
    [Fact]
    public void The_Place_Of_A_Mouse_Divides_By_The_Scale_Of_The_User_Interface()
    {
        var input = new SdlInput();
        SDL_Event motion = default;
        motion.type = (uint)SDL_EventType.SDL_EVENT_MOUSE_MOTION;
        motion.motion.which = (SDL_MouseID)1;
        motion.motion.x = 375f;
        motion.motion.y = 750f;
        SDL_Event press = default;
        press.type = (uint)SDL_EventType.SDL_EVENT_MOUSE_BUTTON_DOWN;
        press.button.which = (SDL_MouseID)1;
        press.button.button = 1;
        press.button.down = true;
        press.button.x = 750f;
        press.button.y = 1500f;

        input.Translate(motion, 384, 823, 3.75f);
        input.Translate(press, 384, 823, 3.75f);
        input.Translate(Finger(SDL_EventType.SDL_EVENT_FINGER_DOWN, 9, 0.25f, 0.5f, 3), 384, 823, 3.75f);

        var samples = input.TakeFrame().Cast<PointerSample>().ToList();
        Assert.Equal((100.0, 200.0), (samples[0].X, samples[0].Y));
        Assert.Equal((200.0, 400.0), (samples[1].X, samples[1].Y));
        Assert.Equal((96.0, 411.5), (samples[2].X, samples[2].Y));
    }

    // ADR-0221 item 1: the S23 Ultra gives 1440 by 3088 pixels at a scale of 3.75, and the emulator 1080 by 2253 at 2.625.
    [Theory]
    [InlineData(1440, 3.75f, 384u)]
    [InlineData(3088, 3.75f, 823u)]
    [InlineData(1080, 2.625f, 411u)]
    [InlineData(2253, 2.625f, 858u)]
    [InlineData(1280, 1f, 1280u)]
    [InlineData(1000, 3.75f, 267u)]
    public void A_Length_Of_SDL_Is_In_Units_Of_The_User_Interface(int sdl, float scale, uint units)
        => Assert.Equal(units, Window.InUnits(sdl, scale));

    [Fact]
    public void A_Finger_Is_A_Touch_Sample_In_Pixels_Of_The_Window()
    {
        var input = new SdlInput();

        input.Translate(Finger(SDL_EventType.SDL_EVENT_FINGER_DOWN, 9, 0.25f, 0.5f, 3), 800, 600);

        var sample = Assert.IsType<PointerSample>(Assert.Single(input.TakeFrame()));
        Assert.Equal(DeviceKind.Touch, sample.Kind);
        Assert.Equal(9UL, sample.PointerId);
        Assert.Equal((200.0, 300.0), (sample.X, sample.Y));
        Assert.Equal(PointerPhase.Down, sample.Phase);
    }

    // Finding V104 of the codebase review of 2026-11-06 (d) (TASK-0243): a finger that Android cancels is a touch sample
    // with the phase Cancel, so the intent layer ends it, and a later tap of a new finger selects again.
    [Fact]
    public void A_Cancelled_Finger_Ends_And_A_Later_Tap_Selects()
    {
        var input = new SdlInput();
        var machine = new IntentMachine();
        IReadOnlyList<Intent> Run(params SDL_Event[] events)
        {
            foreach (var e in events)
                input.Translate(e, 800, 600);
            return machine.Step(input.TakeFrame());
        }

        Run(Finger(SDL_EventType.SDL_EVENT_FINGER_DOWN, 4, 0.5f, 0.5f, 0));
        Run(Finger(SDL_EventType.SDL_EVENT_FINGER_CANCELED, 4, 0.5f, 0.5f, 50));
        Run(Finger(SDL_EventType.SDL_EVENT_FINGER_DOWN, 5, 0.25f, 0.5f, 2000));
        var tap = Run(Finger(SDL_EventType.SDL_EVENT_FINGER_UP, 5, 0.25f, 0.5f, 2100));

        Assert.Equal([new SelectIntent(200, 300)], tap);
    }

    // ADR-0027 item 5 (TASK-0084): the text input of SDL becomes one text sample, in UTF-16,
    // and an empty text gives none.
    [Fact]
    public void The_Text_Input_Of_SDL_Is_A_Text_Sample()
    {
        var input = new SdlInput();
        var utf8 = System.Text.Encoding.UTF8.GetBytes("Boîte 1\0");
        var empty = new byte[] { 0 };

        fixed (byte* text = utf8)
        fixed (byte* nothing = empty)
        {
            SDL_Event e = default;
            e.type = (uint)(SDL_EventType.SDL_EVENT_TEXT_INPUT);
            e.text.text = text;
            input.Translate(e, 800, 600);
            e.text.text = nothing;
            input.Translate(e, 800, 600);
        }

        var sample = Assert.IsType<TextSample>(Assert.Single(input.TakeFrame()));
        Assert.Equal("Boîte 1", sample.Text);
    }

    // The keys of text editing keep Control from the key events, as an arrow keeps Shift.
    [Fact]
    public void Control_And_A_Key_Of_Text_Editing_Give_A_Key_With_Control()
    {
        var input = new SdlInput();

        input.Translate(Key(SDL_EventType.SDL_EVENT_KEY_DOWN, SDL_Scancode.SDL_SCANCODE_LCTRL), 800, 600);
        input.Translate(Key(SDL_EventType.SDL_EVENT_KEY_DOWN, SDL_Scancode.SDL_SCANCODE_BACKSPACE), 800, 600);
        input.Translate(Key(SDL_EventType.SDL_EVENT_KEY_UP, SDL_Scancode.SDL_SCANCODE_LCTRL), 800, 600);
        input.Translate(Key(SDL_EventType.SDL_EVENT_KEY_DOWN, SDL_Scancode.SDL_SCANCODE_RETURN), 800, 600);

        Assert.Collection(
            input.TakeFrame(),
            sample => Assert.Equal((InputKey.Backspace, KeyModifiers.Control), (((KeySample)sample).Key, ((KeySample)sample).Modifiers)),
            sample => Assert.Equal((InputKey.Enter, KeyModifiers.None), (((KeySample)sample).Key, ((KeySample)sample).Modifiers)));
    }

    // The state machine of intents reads no text and no key of text editing, so a text field
    // can take them without a move of the camera. Finding 1 of the review of Codex of v0.221 (TASK-0237): Escape gives
    // CancelIntent, so it is not in the list; while a text field is active, the router gives each key to the panel.
    [Fact]
    public void Text_And_The_Keys_Of_Text_Editing_Give_No_Intent()
    {
        var machine = new IntentMachine();
        var editing = new[] { InputKey.Backspace, InputKey.Delete, InputKey.Home, InputKey.End, InputKey.Enter, InputKey.Tab };
        var frame = new List<InputSample> { new TextSample("a", 0) };
        frame.AddRange(editing.Select(key => new KeySample(key, true, KeyModifiers.None, 1)));

        Assert.Empty(machine.Step(frame));
    }

    // The translation keeps Shift from the key events, so an arrow with Shift pans.
    [Fact]
    public void Shift_And_An_Arrow_Give_A_Key_With_Shift()
    {
        var input = new SdlInput();

        input.Translate(Key(SDL_EventType.SDL_EVENT_KEY_DOWN, SDL_Scancode.SDL_SCANCODE_LSHIFT), 800, 600);
        input.Translate(Key(SDL_EventType.SDL_EVENT_KEY_DOWN, SDL_Scancode.SDL_SCANCODE_LEFT), 800, 600);
        input.Translate(Key(SDL_EventType.SDL_EVENT_KEY_UP, SDL_Scancode.SDL_SCANCODE_LSHIFT), 800, 600);
        input.Translate(Key(SDL_EventType.SDL_EVENT_KEY_DOWN, SDL_Scancode.SDL_SCANCODE_LEFT), 800, 600);

        Assert.Collection(
            input.TakeFrame(),
            sample => Assert.Equal(KeyModifiers.Shift, ((KeySample)sample).Modifiers),
            sample => Assert.Equal(KeyModifiers.None, ((KeySample)sample).Modifiers));
    }

    // ADR-0032 item 9: Z and Y follow the letter of the layout. On an AZERTY keyboard the place of
    // W gives the letter z and the place of Z gives w; on a QWERTZ keyboard the place of Z gives y.
    [Fact]
    public void Z_And_Y_Follow_The_Letter_And_Not_The_Place_Of_The_Key()
    {
        var input = new SdlInput();

        input.Translate(Key(SDL_EventType.SDL_EVENT_KEY_DOWN, SDL_Scancode.SDL_SCANCODE_LCTRL), 800, 600);
        input.Translate(Letter(SDL_Scancode.SDL_SCANCODE_W, SDLK_Z), 800, 600);
        input.Translate(Letter(SDL_Scancode.SDL_SCANCODE_Z, SDLK_W), 800, 600);
        input.Translate(Letter(SDL_Scancode.SDL_SCANCODE_Z, SDLK_Y), 800, 600);

        Assert.Collection(
            input.TakeFrame(),
            sample => Assert.Equal((InputKey.Z, KeyModifiers.Control), (((KeySample)sample).Key, ((KeySample)sample).Modifiers)),
            sample => Assert.Equal((InputKey.Y, KeyModifiers.Control), (((KeySample)sample).Key, ((KeySample)sample).Modifiers)));
    }

    // ADR-0098 item 1 (TASK-0312): K follows the letter of the layout, as Z and Y do, so Control and K reach the command line
    // on each keyboard; the place of K with the letter j gives no sample.
    [Fact]
    public void K_Follows_The_Letter_And_Not_The_Place_Of_The_Key()
    {
        var input = new SdlInput();

        input.Translate(Key(SDL_EventType.SDL_EVENT_KEY_DOWN, SDL_Scancode.SDL_SCANCODE_LCTRL), 800, 600);
        input.Translate(Letter(SDL_Scancode.SDL_SCANCODE_SEMICOLON, SDLK_K), 800, 600);
        input.Translate(Letter(SDL_Scancode.SDL_SCANCODE_K, SDLK_J), 800, 600);

        Assert.Collection(
            input.TakeFrame(),
            sample => Assert.Equal((InputKey.K, KeyModifiers.Control), (((KeySample)sample).Key, ((KeySample)sample).Modifiers)));
    }

    // Row B2.7 (TASK-0672): Back of a phone does what Escape does.
    [Fact]
    public void Back_Of_A_Phone_Gives_Escape()
    {
        var input = new SdlInput();
        input.Translate(Key(SDL_EventType.SDL_EVENT_KEY_DOWN, SDL_Scancode.SDL_SCANCODE_AC_BACK), 800, 600);
        Assert.Equal(InputKey.Escape, Assert.IsType<KeySample>(Assert.Single(input.TakeFrame())).Key);
    }

    // ADR-0127 item 4 (TASK-0354): F follows the letter of the layout too, so F frames on each keyboard; the place of F with
    // the letter g gives no sample.
    [Fact]
    public void F_Follows_The_Letter_And_Not_The_Place_Of_The_Key()
    {
        var input = new SdlInput();

        input.Translate(Letter(SDL_Scancode.SDL_SCANCODE_SEMICOLON, SDLK_F), 800, 600);
        input.Translate(Letter(SDL_Scancode.SDL_SCANCODE_F, SDLK_M), 800, 600);

        Assert.Collection(
            input.TakeFrame(),
            sample => Assert.Equal((InputKey.F, KeyModifiers.None), (((KeySample)sample).Key, ((KeySample)sample).Modifiers)));
    }

    // ADR-0166 item 3 (phase R30a, TASK-0406): L follows the letter of the layout too; the place of L with the letter m gives no
    // sample.
    [Fact]
    public void L_Follows_The_Letter_And_Not_The_Place_Of_The_Key()
    {
        var input = new SdlInput();

        input.Translate(Letter(SDL_Scancode.SDL_SCANCODE_SEMICOLON, SDLK_L), 800, 600);
        input.Translate(Letter(SDL_Scancode.SDL_SCANCODE_L, SDLK_M), 800, 600);

        Assert.Collection(
            input.TakeFrame(),
            sample => Assert.Equal((InputKey.L, KeyModifiers.None), (((KeySample)sample).Key, ((KeySample)sample).Modifiers)));
    }

    // Row B2.8 (TASK-0673, ADR-0309 item 3): each digit follows the place of the key, on the top row and on the pad, so an AZERTY
    // keyboard gives it with no Shift; a letter of a tool follows the letter, and not the place.
    [Fact]
    public void Each_Letter_Of_A_Tool_Follows_The_Letter()
    {
        var input = new SdlInput();
        foreach (var letter in new[] { SDLK_C, SDLK_E, SDLK_I, SDLK_N, SDLK_O, SDLK_P })
            input.Translate(Letter(SDL_Scancode.SDL_SCANCODE_H, (uint)letter), 800, 600);
        input.Translate(Key(SDL_EventType.SDL_EVENT_KEY_DOWN, SDL_Scancode.SDL_SCANCODE_SPACE), 800, 600);

        Assert.Equal([InputKey.C, InputKey.E, InputKey.I, InputKey.N, InputKey.O, InputKey.P, InputKey.Space], input.TakeFrame().Select(sample => ((KeySample)sample).Key));
    }

    [Fact]
    public void The_Digits_Follow_The_Place_Of_The_Key()
    {
        var input = new SdlInput();
        foreach (var code in new[] { SDL_Scancode.SDL_SCANCODE_1, SDL_Scancode.SDL_SCANCODE_KP_3, SDL_Scancode.SDL_SCANCODE_7, SDL_Scancode.SDL_SCANCODE_KP_0, SDL_Scancode.SDL_SCANCODE_2 })
            input.Translate(Key(SDL_EventType.SDL_EVENT_KEY_DOWN, code), 800, 600);

        Assert.Equal([InputKey.Digit1, InputKey.Digit3, InputKey.Digit7, InputKey.Digit0, InputKey.Digit2], input.TakeFrame().Select(sample => ((KeySample)sample).Key));
    }

    // ADR-0150 item 1 (phase P0.154, TASK-0385): on macOS the Command key gives Control to the keys after it, so Command and K
    // open the command line; on the other platforms the key of the system gives no modifier.
    [Theory]
    [InlineData(true, KeyModifiers.Control)]
    [InlineData(false, KeyModifiers.None)]
    public void The_Command_Key_Of_MacOS_Gives_The_Modifier_Of_The_Shortcuts(bool macOS, KeyModifiers expected)
    {
        var input = new SdlInput(macOS);
        input.Translate(Key(SDL_EventType.SDL_EVENT_KEY_DOWN, SDL_Scancode.SDL_SCANCODE_LGUI), 800, 600);
        input.Translate(Letter(SDL_Scancode.SDL_SCANCODE_K, 'k'), 800, 600);
        input.Translate(Key(SDL_EventType.SDL_EVENT_KEY_UP, SDL_Scancode.SDL_SCANCODE_LGUI), 800, 600);
        input.Translate(Letter(SDL_Scancode.SDL_SCANCODE_K, 'k'), 800, 600);

        var keys = input.TakeFrame().OfType<KeySample>().ToArray();
        Assert.Equal([(InputKey.K, expected), (InputKey.K, KeyModifiers.None)], keys.Select(sample => (sample.Key, sample.Modifiers)));
    }

    private static SDL_Event Letter(SDL_Scancode code, uint letter)
    {
        var e = Key(SDL_EventType.SDL_EVENT_KEY_DOWN, code);
        e.key.key = (SDL_Keycode)letter;
        return e;
    }

    private static SDL_Event MouseMotion(float x, float y, bool held)
    {
        SDL_Event e = default;
        e.type = (uint)(SDL_EventType.SDL_EVENT_MOUSE_MOTION);
        e.motion.which = (SDL_MouseID)1;
        e.motion.state = held ? (SDL_MouseButtonFlags)SDL_BUTTON_LMASK : 0;
        e.motion.x = x;
        e.motion.y = y;
        return e;
    }

    private static SDL_Event MouseButton(SDL_EventType type, float x, float y)
    {
        SDL_Event e = default;
        e.type = (uint)(type);
        e.button.which = (SDL_MouseID)1;
        e.button.button = 1;
        e.button.down = type == SDL_EventType.SDL_EVENT_MOUSE_BUTTON_DOWN;
        e.button.x = x;
        e.button.y = y;
        return e;
    }

    // Finding V85 of the codebase review of 2026-11-05 (b) (TASK-0191): a hand gives a motion before each press, so SDL
    // gives the press at its place. A click at (500, 300) and a motion of the hand to (560, 300) in the same poll select
    // at the place of the click. TASK-0188 took the place of the cursor at the poll, and the select came at (560, 300).
    [Fact]
    public void A_Click_Keeps_The_Place_Of_Its_Event_When_The_Hand_Moves_On_In_The_Same_Poll()
    {
        var input = new SdlInput();
        var machine = new IntentMachine();

        input.Translate(MouseMotion(500, 300, held: false), 800, 600);
        input.Translate(MouseButton(SDL_EventType.SDL_EVENT_MOUSE_BUTTON_DOWN, 500, 300), 800, 600);
        input.Translate(MouseButton(SDL_EventType.SDL_EVENT_MOUSE_BUTTON_UP, 500, 300), 800, 600);
        input.Translate(MouseMotion(560, 300, held: false), 800, 600);

        Assert.Equal(new SelectIntent(500, 300), Assert.Single(machine.Step(input.TakeFrame()).OfType<SelectIntent>()));
    }

    // Register entry R-0043 and finding V85 (TASK-0188, TASK-0191): the rule of the hook of Window. A button message whose
    // place is not the place that SDL holds gives its place, as signed words of lParam; the same place, and each other
    // message, give nothing.
    [Theory]
    [InlineData(0x0201u, 300, 200, 300f, 200f, false)]
    [InlineData(0x0201u, 300, 200, 50f, 60f, true)]
    // Finding V89 of the codebase review of 2026-11-06 (TASK-0198): a place that differs on one axis only. With the test
    // x == heldX || y == heldY in Correction, each case of the theory passed.
    [InlineData(0x0201u, 300, 200, 300f, 60f, true)]
    [InlineData(0x0201u, 300, 200, 50f, 200f, true)]
    [InlineData(0x0202u, 300, 200, 50f, 60f, true)]
    [InlineData(0x0203u, 300, 200, 50f, 60f, true)]
    [InlineData(0x0204u, 300, 200, 50f, 60f, true)]
    [InlineData(0x0208u, 300, 200, 50f, 60f, true)]
    [InlineData(0x0209u, 300, 200, 50f, 60f, true)]
    [InlineData(0x0201u, -5, -7, 0f, 0f, true)]
    [InlineData(0x0200u, 300, 200, 50f, 60f, false)]
    [InlineData(0x020Au, 300, 200, 50f, 60f, false)]
    public void A_Button_Message_At_Another_Place_Than_The_Place_Of_SDL_Gives_Its_Place(uint message, int x, int y, float heldX, float heldY, bool corrected)
    {
        var lParam = (nint)(((y & 0xFFFF) << 16) | (x & 0xFFFF));

        Assert.Equal(corrected ? ((float X, float Y)?)((float)x, (float)y) : null, Window.Correction(message, lParam, heldX, heldY));
    }

    // Finding V90 of the codebase review of 2026-11-06 (TASK-0198): a later session flushes the input events of the time
    // between two sessions. Each type of event that SdlInput reads lies in a range of Window.InputRanges, and each range
    // holds only the input of one class of device.
    [Theory]
    [InlineData(SDL_EventType.SDL_EVENT_KEY_DOWN)]
    [InlineData(SDL_EventType.SDL_EVENT_KEY_UP)]
    [InlineData(SDL_EventType.SDL_EVENT_TEXT_INPUT)]
    [InlineData(SDL_EventType.SDL_EVENT_MOUSE_MOTION)]
    [InlineData(SDL_EventType.SDL_EVENT_MOUSE_BUTTON_DOWN)]
    [InlineData(SDL_EventType.SDL_EVENT_MOUSE_BUTTON_UP)]
    [InlineData(SDL_EventType.SDL_EVENT_MOUSE_WHEEL)]
    [InlineData(SDL_EventType.SDL_EVENT_FINGER_DOWN)]
    [InlineData(SDL_EventType.SDL_EVENT_FINGER_UP)]
    [InlineData(SDL_EventType.SDL_EVENT_FINGER_MOTION)]
    [InlineData(SDL_EventType.SDL_EVENT_FINGER_CANCELED)]
    public void A_Later_Session_Flushes_Each_Input_Event_That_SdlInput_Reads(SDL_EventType type)
    {
        Assert.Single(Window.InputRanges, range => type >= range.First && type <= range.Last);
        Assert.DoesNotContain(Window.InputRanges, range => SDL_EventType.SDL_EVENT_QUIT >= range.First && SDL_EventType.SDL_EVENT_QUIT <= range.Last);
        Assert.DoesNotContain(Window.InputRanges, range => SDL_EventType.SDL_EVENT_WINDOW_CLOSE_REQUESTED >= range.First && SDL_EventType.SDL_EVENT_WINDOW_CLOSE_REQUESTED <= range.Last);
    }

    // Finding V94 of the codebase review of 2026-11-06 (b) (TASK-0225): the test of V90 read the table of the ranges only,
    // so no test failed when the flush went. The queue of SDL, with its events subsystem and no window: a key, a button
    // and a finger go, and a quit stays.
    [Fact]
    public void The_Flush_Removes_Each_Input_Event_And_Keeps_A_Quit()
    {
        Assert.True(SDL_InitSubSystem(SDL_InitFlags.SDL_INIT_EVENTS), "SDL did not start its events.");
        try
        {
            SDL_FlushEvents(SDL_EventType.SDL_EVENT_FIRST, SDL_EventType.SDL_EVENT_LAST);
            foreach (var type in new[] { SDL_EventType.SDL_EVENT_KEY_DOWN, SDL_EventType.SDL_EVENT_MOUSE_BUTTON_DOWN, SDL_EventType.SDL_EVENT_FINGER_DOWN, SDL_EventType.SDL_EVENT_QUIT })
            {
                SDL_Event e = default;
                e.type = (uint)type;
                Assert.True(SDL_PushEvent(&e), $"SDL refused the event {type}.");
            }

            Window.FlushInput();

            var events = new SDL_Event[8];
            int count;
            fixed (SDL_Event* first = events)
                count = SDL_PeepEvents(first, events.Length, SDL_EventAction.SDL_PEEKEVENT, (uint)SDL_EventType.SDL_EVENT_FIRST, (uint)SDL_EventType.SDL_EVENT_LAST);
            Assert.Equal([SDL_EventType.SDL_EVENT_QUIT], events.Take(count).Select(e => e.Type));
        }
        finally
        {
            SDL_FlushEvents(SDL_EventType.SDL_EVENT_FIRST, SDL_EventType.SDL_EVENT_LAST);
            SDL_QuitSubSystem(SDL_InitFlags.SDL_INIT_EVENTS);
        }
    }

    // TASK-0392 (finding V193 of the codebase review of 2026-11-15): a flag of a modifier stays while one of its keys is down.
    // On macOS the two Control keys and the two Command keys give Control; the two Shift keys give Shift. Before TASK-0392
    // the release of one key cleared the flag while another key of it was down.
    [Theory]
    [InlineData(true, SDL_Scancode.SDL_SCANCODE_LCTRL, SDL_Scancode.SDL_SCANCODE_LGUI, KeyModifiers.Control)]
    [InlineData(true, SDL_Scancode.SDL_SCANCODE_RGUI, SDL_Scancode.SDL_SCANCODE_LGUI, KeyModifiers.Control)]
    [InlineData(false, SDL_Scancode.SDL_SCANCODE_LCTRL, SDL_Scancode.SDL_SCANCODE_RCTRL, KeyModifiers.Control)]
    [InlineData(false, SDL_Scancode.SDL_SCANCODE_LSHIFT, SDL_Scancode.SDL_SCANCODE_RSHIFT, KeyModifiers.Shift)]
    public void A_Modifier_Stays_While_One_Of_Its_Keys_Is_Down(bool macOS, SDL_Scancode first, SDL_Scancode second, KeyModifiers flag)
    {
        var input = new SdlInput(macOS);
        KeyModifiers After(params SDL_Event[] events)
        {
            foreach (var e in events)
                input.Translate(e, 800, 600);
            SDL_Event motion = default;
            motion.type = (uint)SDL_EventType.SDL_EVENT_MOUSE_MOTION;
            motion.motion.which = (SDL_MouseID)1;
            input.Translate(motion, 800, 600);
            return Assert.IsType<PointerSample>(input.TakeFrame().Last()).Modifiers;
        }

        Assert.Equal(flag, After(Key(SDL_EventType.SDL_EVENT_KEY_DOWN, first), Key(SDL_EventType.SDL_EVENT_KEY_DOWN, second)));
        Assert.Equal(flag, After(Key(SDL_EventType.SDL_EVENT_KEY_UP, first)));
        Assert.Equal(KeyModifiers.None, After(Key(SDL_EventType.SDL_EVENT_KEY_UP, second)));
        Assert.Equal(flag, After(Key(SDL_EventType.SDL_EVENT_KEY_DOWN, second)));
        Assert.Equal(KeyModifiers.None, After(new SDL_Event { type = (uint)SDL_EventType.SDL_EVENT_WINDOW_FOCUS_LOST }));
        Assert.Equal(KeyModifiers.None, After(Key(SDL_EventType.SDL_EVENT_KEY_UP, second)));
    }
}
