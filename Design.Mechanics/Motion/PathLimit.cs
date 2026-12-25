namespace Design.Mechanics.Motion;

// The largest speed and acceleration that a part can have on the path between the two ends of a step, for the origin of its frame and for its turn. In m, rad
// and s. TurnAcceleration has the pull to the middle of a turn in it, so a point at a distance r of the origin has at most the acceleration
// Acceleration + r x TurnAcceleration.
internal readonly record struct PathLimit(double Speed, double Acceleration, double Turn, double TurnAcceleration)
{
    public PathLimit At(double distance) => this with { Speed = Speed + Turn * distance, Acceleration = Acceleration + TurnAcceleration * distance };
}
