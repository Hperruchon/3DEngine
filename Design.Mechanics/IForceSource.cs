namespace Design.Mechanics;

// A force that follows from the time, the places and the speeds: a load, a spring between two points, and later the air (ADR-0801
// item 5). A source holds the numbers of one run. The low side and the high side of a number are two runs with two sources.
public interface IForceSource
{
    // How many numbers the source must remember between two steps. 0: none. The step keeps them, so it can save them and put them back.
    int StateSize { get; }

    // Adds the forces of this instant to the list. It changes nothing else: the step can call it many times for one step.
    void Evaluate(double time, ReadOnlySpan<BodyMotion> bodies, IMedium medium, ReadOnlySpan<double> state, List<ForceRecord> forces);

    // Moves the memory over one accepted step. The time and the bodies are those of the middle of the step.
    void Advance(double time, double step, ReadOnlySpan<BodyMotion> bodies, IMedium medium, Span<double> state);
}
