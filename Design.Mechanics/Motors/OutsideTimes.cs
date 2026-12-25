namespace Design.Mechanics.Motors;

// The times of the outside forces: the caller knows them, and the calculation cannot find them (docs/design/sheets/pieces-reliees.md, section 3.12). A push that
// nobody names here can come and go between two points, and the answer is then false.
//
// Instants  each instant when a force changes at once, in s.
// Shortest  the shortest time in which a force changes little by little, in s. Infinity: no force does.
public readonly record struct OutsideTimes(IReadOnlyList<double> Instants, double Shortest)
{
    // No outside force, or only forces that never change. With a force that changes, a word can be a false "good": the query of S3.6 reads the times in the forces.
    public static OutsideTimes None => new([], double.PositiveInfinity);
}
