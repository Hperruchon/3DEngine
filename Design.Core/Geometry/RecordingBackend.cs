using Design.Contracts;
using Design.Contracts.Geometry;

namespace Design.Core.Geometry;

// ADR-0277 item 2 (P0.249, TASK-0617; finding E21 of the codebase review of 2026-10-04, answer Q3 A of the owner of 2026-12-20):
// the backend that the bus gives to one command handler. Each call that makes a solid or a mesh goes to the backend of the bus,
// and on success the view records the handle of the result. When the command does not commit, the bus calls Release, and the
// backend frees each recorded handle, the last one first. Each other capability is the capability of the backend of the bus.
//
// An operation of the backend that makes a solid has a result handle as its first parameter and gives no value.
// RecordingBackendTests holds that this class implements each such interface of Design.Contracts.Geometry, so a new one cannot
// pass the view unrecorded.
internal sealed class RecordingBackend(IGeometryBackend inner)
    : IGeometryBackend, IMeshOps, ITransformOps, IBooleanOps, IExtrudeOps, IMeshImportOps, ISolidMeshOps, IProvenanceOps
{
    // The handles that the handler made, in the order of the calls.
    private readonly List<BodyHandle> _made = [];

    // The interfaces whose calls the view records.
    internal static readonly IReadOnlyList<Type> Recorded =
        [typeof(IMeshOps), typeof(ITransformOps), typeof(IBooleanOps), typeof(IExtrudeOps), typeof(IMeshImportOps), typeof(ISolidMeshOps), typeof(IProvenanceOps)];

    public BackendCapabilities Capabilities => inner.Capabilities;

    public BackendIdentity Identity => inner.Identity;

    public T? TryGet<T>() where T : class
    {
        var own = inner.TryGet<T>();
        if (own is null || !Recorded.Contains(typeof(T)))
            return own;
        return this as T;
    }

    // ADR-0277 item 1: a release goes to the backend of the bus.
    public void Release(BodyHandle handle) => inner.Release(handle);

    // ADR-0277 item 2: frees each handle that the handler made, the last one first.
    internal void ReleaseMade()
    {
        for (var i = _made.Count - 1; i >= 0; i--)
            inner.Release(_made[i]);
        _made.Clear();
    }

    public void CreateBox(BodyHandle handle, BoxParameters parameters)
    {
        inner.TryGet<IMeshOps>()!.CreateBox(handle, parameters);
        _made.Add(handle);
    }

    public void Translate(BodyHandle result, BodyHandle source, double dx, double dy, double dz)
    {
        inner.TryGet<ITransformOps>()!.Translate(result, source, dx, dy, dz);
        _made.Add(result);
    }

    public void Rotate(BodyHandle result, BodyHandle source, Rotation rotation)
    {
        inner.TryGet<ITransformOps>()!.Rotate(result, source, rotation);
        _made.Add(result);
    }

    public void Subtract(BodyHandle result, BodyHandle minuend, BodyHandle subtrahend)
    {
        inner.TryGet<IBooleanOps>()!.Subtract(result, minuend, subtrahend);
        _made.Add(result);
    }

    public void Union(BodyHandle result, BodyHandle first, BodyHandle second)
    {
        inner.TryGet<IBooleanOps>()!.Union(result, first, second);
        _made.Add(result);
    }

    public void Intersect(BodyHandle result, BodyHandle first, BodyHandle second)
    {
        inner.TryGet<IBooleanOps>()!.Intersect(result, first, second);
        _made.Add(result);
    }

    public void Extrude(BodyHandle handle, ExtrudeParameters parameters)
    {
        inner.TryGet<IExtrudeOps>()!.Extrude(handle, parameters);
        _made.Add(handle);
    }

    public void ImportMesh(BodyHandle handle, ReadOnlySpan<float> triangles)
    {
        inner.TryGet<IMeshImportOps>()!.ImportMesh(handle, triangles);
        _made.Add(handle);
    }

    public void CreateSolid(BodyHandle handle, ReadOnlySpan<double> positions, ReadOnlySpan<int> triangles)
    {
        inner.TryGet<ISolidMeshOps>()!.CreateSolid(handle, positions, triangles);
        _made.Add(handle);
    }

    public void MarkSource(BodyHandle result, BodyHandle source)
    {
        inner.TryGet<IProvenanceOps>()!.MarkSource(result, source);
        _made.Add(result);
    }

    public BodyTrace Trace(BodyHandle handle) => inner.TryGet<IProvenanceOps>()!.Trace(handle);
}
