using Engine.Core;
using Engine.Geometry.Manifold;

namespace Engine.Api.Http;

// The composition root of engine-api-http: one engine for each process, and
// restart resets state, because no persistence exists before phase P8a
// (ADR-0015). Per ADR-0014 section 4 only a composition root may name
// Engine.Geometry.Manifold, so the choice of the backend lives here and not in
// the surface library (ADR-0019 item 3, TASK-0038).
//
// The host requires the native Manifold backend (TASK-0036). When its library does
// not load, Create throws BackendUnavailableException with E-GEOM-BACKEND-INIT, and
// the program stops before it serves a request, with exit code 3. Until TASK-0036
// the host took the managed backend with no message, which holds boxes only;
// anti-objective 9 refuses that silent fallback. Only a test selects the managed
// backend, through the BackendChoice in the service container. ADR-0204 item 6 (TASK-0507,
// finding E39): the choice is the one function of Engine.Geometry.Manifold that each host
// uses; until TASK-0507 this file held its own copy and its own record of the options.
internal static class ServerEngine
{
    // ADR-0083 item 2 (TASK-0258): assets is the store of the surface, which the import of an STL file reads.
    // Finding E35 of the codebase review of 2026-10-08 (TASK-0139): /schema/backend gives the identity of the backend that
    // each entry of the log records (ADR-0015 item 5). ADR-0185 item 2 (TASK-0456): each fork of a preview gets a new backend
    // of the same kind, from the same factory.
    public static EngineHost Create(BackendChoice choice, DocumentFileOptions? file = null, Engine.Core.Assets.IAssetSource? assets = null)
    {
        ArgumentNullException.ThrowIfNull(choice);

        var create = choice.Choose(out var reason)
            ?? throw new BackendUnavailableException($"{DiagnosticCodes.GeomBackendInit}: {reason}");
        return new EngineHost(create(), file, assets, create);
    }
}

internal sealed class BackendUnavailableException(string message) : InvalidOperationException(message);
