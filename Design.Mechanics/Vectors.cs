namespace Design.Mechanics;

// The numbers of a force (ADR-0801). Row S2.1 adds the operations that the step needs.
public readonly record struct Vector3D(double X, double Y, double Z);

// A symmetric 3x3 matrix. The factor L D LT of the step needs a symmetric sum, so this type cannot hold another one.
public readonly record struct SymmetricMatrix(double XX, double YY, double ZZ, double XY, double XZ, double YZ);

// A turn as four numbers with the length 1. An angle never places a body (CLAUDE.md, determinism rule 2).
public readonly record struct UnitQuaternion(double W, double X, double Y, double Z);
