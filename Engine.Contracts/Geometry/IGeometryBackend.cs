namespace Engine.Contracts.Geometry;

// The only top-level kernel type that command handlers see. Per ADR-0001 §1
// and ADR-0012 §1. Handlers negotiate the actual capability interface they
// need via TryGet<T>(); the backend declares which capabilities are present
// via the Capabilities flags.
public interface IGeometryBackend
{
    BackendCapabilities Capabilities { get; }

    // Returns the capability interface implementation if this backend
    // implements it, or null. No silent fallbacks (ADR-0001 §4).
    T? TryGet<T>() where T : class;

    // ADR-0015 item 5: the name and the version that each log entry records. No
    // default, so each backend states its own name.
    BackendIdentity Identity { get; }

    // ADR-0277 item 1 (P0.249, TASK-0617; finding E21 of the codebase review of 2026-10-04, answer Q3 A of the owner of
    // 2026-12-20): frees the solid or the mesh under the handle, and forgets the handle, so a later call can use it again. A
    // handle that the backend does not hold changes nothing. The method must not throw: the bus calls it on the path of a
    // failed command, after the failure.
    void Release(BodyHandle handle);
}
