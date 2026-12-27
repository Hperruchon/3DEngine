namespace Design.Contracts.Geometry;

// ADR-0880 (TASK-1741): the capability of a backend that says from which source body each triangle of a cut body comes. The
// kernel keeps the exact planes: a triangle gives only the number of its source and of the flat face of that source.
public interface IProvenanceOps
{
    // Stores under `result` a copy of `source` that is one source of its own. Without it, two moved copies of one body have
    // the same source number, and a tool that a cut made has several numbers. No point moves. Throws if `result` is already
    // taken, or if the backend has no solid under `source`.
    void MarkSource(BodyHandle result, BodyHandle source);

    // The triangles of a body, each with its source. Throws if the backend has no solid under `handle`.
    BodyTrace Trace(BodyHandle handle);
}

// Sources and Faces hold one value for each triangle of Mesh. The trace of a source body gives its own number and its own
// faces, and a body cut from it gives the same values. A source number has a meaning in one run of the program only: do not
// store it.
public sealed record BodyTrace(Tessellation Mesh, uint[] Sources, ulong[] Faces);
