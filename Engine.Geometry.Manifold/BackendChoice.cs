using Engine.Contracts.Geometry;

namespace Engine.Geometry.Manifold;

// ADR-0204 item 6 (phase P0.206, TASK-0507, finding E39 of the codebase review of 2026-10-08): the one choice of the backend of
// a host. The command line, the server, the desktop and the phone each held their own copy of this choice until TASK-0507, and two
// of them held their own record of the options, so the copies could drift.
//
// A person has one choice: the native backend, or a stop. A host that gets no factory stops before its first command and writes
// the code E-GEOM-BACKEND-INIT and the reason. This project references Engine.Contracts only (ADR-0014 section 4), and the
// constant of the code is in Engine.Core, so the host writes the code. Anti-objective 9 refuses a silent fallback to the managed
// backend, which holds boxes only.
//
// Managed is the factory that a test gives in place of the native backend, and IsNativeAvailable is the probe of the library,
// which a test replaces to show the stop. No argument and no setting of a host gives either one.
public sealed record BackendChoice(Func<IGeometryBackend>? Managed, Func<bool> IsNativeAvailable)
{
    public static BackendChoice Native { get; } = new(null, ManifoldGeometryBackend.IsNativeAvailable);

    // The factory of the backend, or null with the reason of the stop. A host that makes a fork of a preview calls the
    // factory again, so each fork gets a new backend of the same kind.
    public Func<IGeometryBackend>? Choose(out string? reason)
    {
        reason = null;
        if (Managed is not null)
            return Managed;
        if (IsNativeAvailable())
            return static () => new ManifoldGeometryBackend();
        reason = ManifoldGeometryBackend.UnavailableReason();
        return null;
    }
}
