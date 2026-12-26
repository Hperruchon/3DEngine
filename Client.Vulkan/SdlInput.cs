using SDL;
using Client.Core.Input;
using static SDL.SDL3;

namespace Client.Vulkan;

// The translation of SDL events into the samples of the intent layer (ADR-0026 item 4,
// TASK-0082). The window turns the hint SDL_HINT_TOUCH_MOUSE_EVENTS off; this translation
// also drops each mouse event whose device is SDL_TOUCH_MOUSEID, so a touch never counts
// two times (decision D8). It keeps the state of the Shift and Control keys from the key
// events, so it makes no call of SDL, and a test gives it events that it builds. The text
// input of SDL becomes a text sample (ADR-0027 item 5, TASK-0084).
//
// Register entry R-0043 and finding V85 (TASK-0188, TASK-0191): a press and a release keep the place of the event.
// Window corrects the place that SDL holds before SDL reads a button message, on Windows.
public sealed unsafe class SdlInput
{
    private readonly List<InputSample> _frame = new();
    private KeyModifiers _modifiers;

    // TASK-0392 (finding V193 of the codebase review of 2026-11-15): the keys of a modifier that are down. A flag holds while
    // any key of it is down, so the release of one of two keys does not clear it.
    private readonly HashSet<SDL_Scancode> _modifierKeys = [];

    // ADR-0150 item 1 (phase P0.154, TASK-0385): on macOS the Command key gives the modifier of the shortcuts, Control, as the
    // key Control does on the other platforms, so Command and K open the command line there. The other platforms leave the
    // key of the system out, as before.
    private readonly bool _macOS;

    public SdlInput()
        : this(OperatingSystem.IsMacOS())
    {
    }

    public SdlInput(bool macOS) => _macOS = macOS;

    // The samples since the last call of TakeFrame, in their order.
    public IReadOnlyList<InputSample> TakeFrame()
    {
        var frame = _frame.ToArray();
        _frame.Clear();
        return frame;
    }

    // One event of a window of this size in pixels; an event that gives no sample is left out. ADR-0221 item 1 (phase R47,
    // TASK-0531): the size is in the units of the user interface, and scale is Window.UiScale, so the place of a mouse, which SDL
    // gives in its own units, divides by it.
    public void Translate(in SDL_Event sdlEvent, double windowWidth, double windowHeight, float scale = 1f)
    {
        var time = sdlEvent.common.timestamp;
        switch (sdlEvent.Type)
        {
            case SDL_EventType.SDL_EVENT_MOUSE_MOTION when sdlEvent.motion.which != SDL_TOUCH_MOUSEID:
                _frame.Add(Mouse(sdlEvent.motion.which, sdlEvent.motion.x / scale, sdlEvent.motion.y / scale, Buttons(sdlEvent.motion.state), PointerPhase.Move, time));
                break;

            case SDL_EventType.SDL_EVENT_MOUSE_BUTTON_DOWN or SDL_EventType.SDL_EVENT_MOUSE_BUTTON_UP when sdlEvent.button.which != SDL_TOUCH_MOUSEID:
                _frame.Add(Mouse(
                    sdlEvent.button.which,
                    sdlEvent.button.x / scale,
                    sdlEvent.button.y / scale,
                    Button(sdlEvent.button.button),
                    sdlEvent.Type == SDL_EventType.SDL_EVENT_MOUSE_BUTTON_DOWN ? PointerPhase.Down : PointerPhase.Up,
                    time));
                break;

            case SDL_EventType.SDL_EVENT_MOUSE_WHEEL when sdlEvent.wheel.which != SDL_TOUCH_MOUSEID:
                var steps = sdlEvent.wheel.direction == SDL_MouseWheelDirection.SDL_MOUSEWHEEL_FLIPPED ? -sdlEvent.wheel.y : sdlEvent.wheel.y;
                _frame.Add(new WheelSample(steps, time));
                break;

            // Finding V104 of the codebase review of 2026-11-06 (d) (TASK-0243): Android cancels a finger that the system
            // takes, as for the gesture of the back from the edge. Until TASK-0243 no sample ended it, so the finger stayed
            // down in the intent layer, and each later finger was a second contact that gave no tap.
            case SDL_EventType.SDL_EVENT_FINGER_DOWN or SDL_EventType.SDL_EVENT_FINGER_MOTION or SDL_EventType.SDL_EVENT_FINGER_UP
                or SDL_EventType.SDL_EVENT_FINGER_CANCELED:
                var finger = sdlEvent.tfinger;
                var phase = sdlEvent.Type switch
                {
                    SDL_EventType.SDL_EVENT_FINGER_DOWN => PointerPhase.Down,
                    SDL_EventType.SDL_EVENT_FINGER_UP => PointerPhase.Up,
                    SDL_EventType.SDL_EVENT_FINGER_CANCELED => PointerPhase.Cancel,
                    _ => PointerPhase.Move,
                };
                // SDL gives a finger in the range 0 to 1 of the window.
                _frame.Add(new PointerSample(
                    DeviceKind.Touch, (ulong)finger.touchID, (ulong)finger.fingerID,
                    finger.x * windowWidth, finger.y * windowHeight, finger.pressure,
                    PointerButtons.None, _modifiers, phase, time));
                break;

            case SDL_EventType.SDL_EVENT_KEY_DOWN or SDL_EventType.SDL_EVENT_KEY_UP:
                Key(sdlEvent.key.scancode, sdlEvent.key.key, sdlEvent.Type == SDL_EventType.SDL_EVENT_KEY_DOWN, time);
                break;

            case SDL_EventType.SDL_EVENT_TEXT_INPUT:
                var text = NativeStrings.Read(sdlEvent.text.text);
                if (text.Length > 0)
                    _frame.Add(new TextSample(text, time));
                break;

            case SDL_EventType.SDL_EVENT_WINDOW_FOCUS_LOST:
                _modifiers = KeyModifiers.None;
                _modifierKeys.Clear();
                _frame.Add(new FocusLostSample(time));
                break;
        }
    }

    private PointerSample Mouse(SDL_MouseID which, float x, float y, PointerButtons buttons, PointerPhase phase, ulong time)
        => new(DeviceKind.Mouse, (ulong)which, 0, x, y, 1, buttons, _modifiers, phase, time);

    private void Key(SDL_Scancode code, SDL_Keycode keycode, bool down, ulong time)
    {
        var shift = code is SDL_Scancode.SDL_SCANCODE_LSHIFT or SDL_Scancode.SDL_SCANCODE_RSHIFT;
        var control = code is SDL_Scancode.SDL_SCANCODE_LCTRL or SDL_Scancode.SDL_SCANCODE_RCTRL
            || (_macOS && code is SDL_Scancode.SDL_SCANCODE_LGUI or SDL_Scancode.SDL_SCANCODE_RGUI);
        if (shift || control)
        {
            if (down)
                _modifierKeys.Add(code);
            else
                _modifierKeys.Remove(code);
            var flag = shift ? KeyModifiers.Shift : KeyModifiers.Control;
            var held = shift
                ? _modifierKeys.Contains(SDL_Scancode.SDL_SCANCODE_LSHIFT) || _modifierKeys.Contains(SDL_Scancode.SDL_SCANCODE_RSHIFT)
                : _modifierKeys.Overlaps([SDL_Scancode.SDL_SCANCODE_LCTRL, SDL_Scancode.SDL_SCANCODE_RCTRL, SDL_Scancode.SDL_SCANCODE_LGUI, SDL_Scancode.SDL_SCANCODE_RGUI]);
            _modifiers = held ? _modifiers | flag : _modifiers & ~flag;
            return;
        }

        InputKey? key = code switch
        {
            SDL_Scancode.SDL_SCANCODE_LEFT => InputKey.ArrowLeft,
            SDL_Scancode.SDL_SCANCODE_RIGHT => InputKey.ArrowRight,
            SDL_Scancode.SDL_SCANCODE_UP => InputKey.ArrowUp,
            SDL_Scancode.SDL_SCANCODE_DOWN => InputKey.ArrowDown,
            SDL_Scancode.SDL_SCANCODE_KP_PLUS or SDL_Scancode.SDL_SCANCODE_EQUALS => InputKey.Plus,
            SDL_Scancode.SDL_SCANCODE_KP_MINUS or SDL_Scancode.SDL_SCANCODE_MINUS => InputKey.Minus,
            SDL_Scancode.SDL_SCANCODE_BACKSPACE => InputKey.Backspace,
            SDL_Scancode.SDL_SCANCODE_DELETE => InputKey.Delete,
            SDL_Scancode.SDL_SCANCODE_HOME => InputKey.Home,
            SDL_Scancode.SDL_SCANCODE_END => InputKey.End,
            SDL_Scancode.SDL_SCANCODE_RETURN or SDL_Scancode.SDL_SCANCODE_KP_ENTER => InputKey.Enter,
            // Row B2.7 (TASK-0672): Back of a phone closes the front thing, as Escape does.
            SDL_Scancode.SDL_SCANCODE_ESCAPE or SDL_Scancode.SDL_SCANCODE_AC_BACK => InputKey.Escape,
            SDL_Scancode.SDL_SCANCODE_TAB => InputKey.Tab,
            SDL_Scancode.SDL_SCANCODE_H => InputKey.H,
            // Row B2.8 (ADR-0309 item 3): the digits by the place of the key, on the top row and on the pad.
            SDL_Scancode.SDL_SCANCODE_0 or SDL_Scancode.SDL_SCANCODE_KP_0 => InputKey.Digit0,
            SDL_Scancode.SDL_SCANCODE_1 or SDL_Scancode.SDL_SCANCODE_KP_1 => InputKey.Digit1,
            SDL_Scancode.SDL_SCANCODE_2 or SDL_Scancode.SDL_SCANCODE_KP_2 => InputKey.Digit2,
            SDL_Scancode.SDL_SCANCODE_3 or SDL_Scancode.SDL_SCANCODE_KP_3 => InputKey.Digit3,
            SDL_Scancode.SDL_SCANCODE_4 or SDL_Scancode.SDL_SCANCODE_KP_4 => InputKey.Digit4,
            SDL_Scancode.SDL_SCANCODE_5 or SDL_Scancode.SDL_SCANCODE_KP_5 => InputKey.Digit5,
            SDL_Scancode.SDL_SCANCODE_6 or SDL_Scancode.SDL_SCANCODE_KP_6 => InputKey.Digit6,
            SDL_Scancode.SDL_SCANCODE_7 or SDL_Scancode.SDL_SCANCODE_KP_7 => InputKey.Digit7,
            SDL_Scancode.SDL_SCANCODE_8 or SDL_Scancode.SDL_SCANCODE_KP_8 => InputKey.Digit8,
            SDL_Scancode.SDL_SCANCODE_9 or SDL_Scancode.SDL_SCANCODE_KP_9 => InputKey.Digit9,
            SDL_Scancode.SDL_SCANCODE_SPACE => InputKey.Space,
            _ => null,
        };

        // ADR-0032 item 9: Z and Y follow the letter of the layout, not the place of the key, so
        // Control and Z undoes on a QWERTY, an AZERTY and a QWERTZ keyboard.
        if ((uint)keycode == SDLK_Z)
            key = InputKey.Z;
        else if ((uint)keycode == SDLK_Y)
            key = InputKey.Y;
        // ADR-0098 item 1 (the redesign, slice o, TASK-0312): K follows the letter too, so Control and K open the command line.
        else if ((uint)keycode == SDLK_K)
            key = InputKey.K;
        // ADR-0127 item 4 (phase R18g, TASK-0354): F follows the letter too.
        else if ((uint)keycode == SDLK_F)
            key = InputKey.F;
        // ADR-0166 item 3 (phase R30a, TASK-0406): L follows the letter too.
        else if ((uint)keycode == SDLK_L)
            key = InputKey.L;
        // Row B2.8 (ADR-0309 item 3): and the letters of the tools and of the view.
        else
            key = (uint)keycode switch
            {
                SDLK_A => InputKey.A,
                SDLK_C => InputKey.C,
                SDLK_E => InputKey.E,
                SDLK_G => InputKey.G,
                SDLK_I => InputKey.I,
                SDLK_J => InputKey.J,
                SDLK_N => InputKey.N,
                SDLK_O => InputKey.O,
                SDLK_P => InputKey.P,
                SDLK_R => InputKey.R,
                SDLK_T => InputKey.T,
                SDLK_V => InputKey.V,
                _ => key,
            };
        if (key is { } known)
            _frame.Add(new KeySample(known, down, _modifiers, time));
    }

    private static PointerButtons Buttons(SDL_MouseButtonFlags state)
        => ((state & (SDL_MouseButtonFlags)SDL_BUTTON_LMASK) != 0 ? PointerButtons.Left : PointerButtons.None)
        | ((state & (SDL_MouseButtonFlags)SDL_BUTTON_MMASK) != 0 ? PointerButtons.Middle : PointerButtons.None)
        | ((state & (SDL_MouseButtonFlags)SDL_BUTTON_RMASK) != 0 ? PointerButtons.Right : PointerButtons.None);

    // SDL numbers the buttons 1 (left), 2 (middle) and 3 (right).
    private static PointerButtons Button(byte button) => button switch
    {
        1 => PointerButtons.Left,
        2 => PointerButtons.Middle,
        3 => PointerButtons.Right,
        _ => PointerButtons.None,
    };
}
