namespace Design.Electric;

// A circuit as numbers, in V, A, ohm and W (ADR-0400). A net is a number from 0 to Nets - 1: the pins that one point of the circuit
// joins. The caller gives the elements in a fixed order, so the same circuit gives the same bits.
public sealed record Circuit(int Nets, IReadOnlyList<Conductor> Conductors, IReadOnlyList<Source> Sources, IReadOnlyList<Load> Loads);

// A wire, a contact, a fuse or a switch. 0 ohm joins the two nets.
public readonly record struct Conductor(int A, int B, double Ohm);

// A battery or a supply: its open voltage and its own resistance. 0 ohm holds the voltage at each current.
public readonly record struct Source(int Plus, int Minus, double Volts, double Ohm);

// What takes the current. A blocked motor is a resistance. A card takes a constant current or a constant power. A motor that turns is a
// resistance with a voltage of its own: its current is (voltage - BackVolts) / ohm, and it gives current back when it goes too fast.
public readonly record struct Load(int Plus, int Minus, LoadKind Kind, double Amount, double BackVolts = 0);

public enum LoadKind
{
    Ohm,
    Amps,
    Watts,
}

// What the solver knows about a load or a source. Only Solved has a number (ADR-0400 item 4).
public enum CircuitState
{
    // The plus pin of the load reaches no source.
    NoSource,

    // The plus pin reaches a source, and the current has no way back to it: a wire is absent, or the two pins are on one net.
    NoReturn,

    // No voltage solves the circuit, or the voltage has no margin: the smallest error makes it fall. It is the state of all loads and all
    // sources that hold together. This state does not say which one is the cause.
    Collapse,

    // The loop did not settle. This proves nothing.
    NotSettled,

    Solved,
}

// Volts          the voltage of each net. 0 V is the minus pin of the first source of its island, so compare two nets of one island only.
//                Null: the net has no source, or its island is not solved.
// Loads          the state of each load.
// LoadVolts      the voltage from the plus pin to the minus pin of each load. Null: the load is not solved.
// Sources        the state of each source. Collapse is also the state of a short circuit with no resistance.
// ConductorAmps  the current of each conductor from A to B. Null: not solved, or a loop of conductors of 0 ohm shares it in a way that
//                nobody knows.
// SourceAmps     the current that leaves the plus pin of each source. Null: the same.
public sealed record CircuitSolution(
    IReadOnlyList<double?> Volts,
    IReadOnlyList<CircuitState> Loads,
    IReadOnlyList<double?> LoadVolts,
    IReadOnlyList<CircuitState> Sources,
    IReadOnlyList<double?> ConductorAmps,
    IReadOnlyList<double?> SourceAmps);
