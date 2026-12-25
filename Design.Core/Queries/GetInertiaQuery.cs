using Design.Contracts;
using Design.Contracts.Sketch;

namespace Design.Core.Queries;

// ADR-0805 items 3 to 6 (row S3.1, TASK-1622): the mass of a body, its centre and its inertia. It gives no verdict of a check.
public sealed record GetInertiaQuery : Query
{
    public override string Name => "GetInertia";
    public override int SchemaVersion => 1;

    public required Guid BodyId { get; init; }
}

// Six numbers of a symmetric matrix, in kg.m2. The point is the centre of mass of the answer. The axes are those of the document, x, y and z, for the
// body at its place. Xx is the sum of m (y2 + z2). Xy is MINUS the sum of m x y, and the same for Xz and Yz, so the six numbers go in a matrix as
// they are.
public sealed record InertiaMatrix(double Xx, double Yy, double Zz, double Xy, double Xz, double Yz);

// MassFrom is a word of InertiaWords. The masses are in g. Mass is the typical number. The true mass is between MassLow and MassHigh when the
// two are known, each place of a print has at least the typed filling, and no reason speaks of flat facets: facets can give a volume a little too
// small. MassHigh is null when it is not known. MassLow is 0 when no low side is known. State and Source are those of the typed mass, or of the density. When the body
// changed after its mass was typed, State is "supposed" and the numbers are those of the body before the change: they prove nothing.
//
// Centre is in mm, in the axes of the document. InertiaLow, Inertia and InertiaHigh are the matrix for MassLow, Mass and MassHigh, so a number beside
// the diagonal of InertiaLow can be above the one of InertiaHigh.
//
// Reasons says what is not known, with words of InertiaWords. An empty list is the only sign that each number is sure. ShapeError says why the shape
// has no centre and no inertia.
public sealed record InertiaInfo(
    Guid BodyId,
    string MassFrom,
    double? MassLow,
    double? Mass,
    double? MassHigh,
    string? State,
    string? Source,
    DatumPoint? Centre,
    InertiaMatrix? InertiaLow,
    InertiaMatrix? Inertia,
    InertiaMatrix? InertiaHigh,
    IReadOnlyList<string> Reasons,
    ErrorDetail? ShapeError);

public static class InertiaWords
{
    // The three words of MassFrom.
    public const string Typed = "typed";
    public const string Calculated = "calculated";
    public const string NotVerified = "not-verified";

    // The words of Reasons. With one of the first three, no mass is known: NoShape has this meaning when MassFrom is "not-verified".
    public const string NoMaterial = "no material";
    public const string NoDensity = "no density for this filling";
    public const string NoShape = "the shape has no inertia";
    public const string Changed = "the body changed after its mass was typed";
    public const string NoLow = "no low side of the mass";
    public const string NoHigh = "no high side of the mass";

    // The value has the state "supposed" or a weaker one.
    public const string OnlySupposed = "the mass is only supposed";

    // The centre and the inertia are those of a body with the same matter at each place. InertiaLow and InertiaHigh of a typed mass are then no limits:
    // matter that is only in the walls gives a larger inertia.
    public const string FillingUnknown = "the filling is not known";
    public const string FillingPart = "the filling is not full";
    public const string Facets = "a round face counts as flat facets";
}
