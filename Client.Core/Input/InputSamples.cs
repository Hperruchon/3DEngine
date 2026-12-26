namespace Client.Core.Input;

// The samples of the input of one window (ADR-0026 item 1). The host collects the
// samples of one frame, in their order, and gives them to the IntentMachine. A sample
// names its kind of device; an intent does not.

public enum DeviceKind
{
    Mouse,
    Touch,

    // A pen takes the path of one finger (ADR-0026 item 1, decision D2).
    Pen,
}

public enum PointerPhase
{
    Down,
    Move,
    Up,

    // The pointer is lost, for example when the window loses the focus.
    Cancel,
}

[Flags]
public enum PointerButtons
{
    None = 0,
    Left = 1,
    Middle = 2,
    Right = 4,
}

[Flags]
public enum KeyModifiers
{
    None = 0,
    Shift = 1,
    Control = 2,
    Alt = 4,
}

// The keys that the default map of gestures reads (ADR-0026 item 3), and the keys of text
// editing that a text field of the user interface reads (ADR-0027 item 5). The state machine
// of intents reads none of the keys of text editing.
public enum InputKey
{
    ArrowLeft,
    ArrowRight,
    ArrowUp,
    ArrowDown,
    Plus,
    Minus,
    Backspace,
    Delete,
    Home,
    End,
    Enter,
    Escape,
    Tab,

    // The key H: hide, and with Shift show all (ADR-0029 item 4).
    H,

    // With Control: Z undoes, and Y, or Shift and Z, redoes (ADR-0032 item 9).
    Z,
    Y,

    // With Control: the command line takes the keys (ADR-0098 item 1, TASK-0312).
    K,

    // With no Control: the view shows each visible body (ADR-0127 item 4, TASK-0354).
    F,

    // Row B2.8 (TASK-0673, ADR-0309 item 3): a digit goes to the value field, by the place of the key, so an AZERTY keyboard
    // needs no Shift. The space bar opens the same field. They replace the keys of the flat views (ADR-0138).
    Digit0,
    Digit1,
    Digit2,
    Digit3,
    Digit4,
    Digit5,
    Digit6,
    Digit7,
    Digit8,
    Digit9,
    Space,

    // Row B2.8 (ADR-0309 item 3): the letters of the tools and of the view, by the letter of the layout. A row that adds a tool
    // adds its letter.
    A,
    C,
    E,
    G,
    I,
    J,
    L,
    N,
    O,
    P,
    R,
    T,
    V,
}

// One sample, at a time in nanoseconds of one clock of the host.
public abstract record InputSample(ulong TimestampNs);

// A pointer: the button that changed for a Down or an Up, and the buttons held for a Move.
// The position is in pixels of the window, with x to the right and y down.
public sealed record PointerSample(
    DeviceKind Kind,
    ulong DeviceId,
    ulong PointerId,
    double X,
    double Y,
    float Pressure,
    PointerButtons Buttons,
    KeyModifiers Modifiers,
    PointerPhase Phase,
    ulong TimestampNs) : InputSample(TimestampNs);

// A turn of the wheel: positive away from the person.
public sealed record WheelSample(double Steps, ulong TimestampNs) : InputSample(TimestampNs);

// A key that goes down (also when it repeats) or up.
public sealed record KeySample(InputKey Key, bool Down, KeyModifiers Modifiers, ulong TimestampNs) : InputSample(TimestampNs);

// The text that the keyboard gives, in UTF-16, for example one character or the result of a
// composition (ADR-0027 item 5). It is apart from the key sample of the same press: a text
// field reads the text, and the state machine of intents reads the key.
public sealed record TextSample(string Text, ulong TimestampNs) : InputSample(TimestampNs);

// The window lost the focus, so each pointer that is down is lost.
public sealed record FocusLostSample(ulong TimestampNs) : InputSample(TimestampNs);
