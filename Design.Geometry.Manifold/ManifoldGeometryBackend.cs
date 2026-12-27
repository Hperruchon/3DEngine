using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Geometry.Manifold.Native;

// The tests read the volume of a solid to measure the winding of a tessellation
// (ADR-0018 item 9, TASK-0028).
[assembly: InternalsVisibleTo("Design.Tests")]

namespace Design.Geometry.Manifold;

// Native geometry backend (ADR-0014), backed by the native Manifold kernel via manifoldc.
// P7b shipped the mesh + query surface (parity with the managed InProcessMeshBackend);
// P7c (ADR-0012 Amendment 1) adds transform (Translate) and boolean (Subtract) ops that
// the managed stub deliberately does not implement — real solids the stub can't represent.
// R2 (ADR-0018, TASK-0028) adds the tessellation, which the stub does not implement either.
// K0a (ADR-0036, TASK-0103) adds the extrude of one closed loop, which the stub does not
// implement either.
//
// Threading (ADR-0014 §3): single-threaded from the engine's view. Each call from a
// command and each call from a query runs inside the serial section of the
// DocumentSession of the host (TASK-0034), so no internal lock is taken. A caller
// that uses a bus with no session must keep its calls in series itself.
//
// Lifecycle (ADR-0014 §2): owns native handles; Dispose() releases them. Native object
// + its caller-allocated buffer are owned as a unit by ManifoldSolidHandle.
//
// Host-wired in P7b. Since TASK-0036 each host requires this backend: when the native
// library does not load, the host stops with E-GEOM-BACKEND-INIT and the sentence of
// UnavailableReason, and it does not take the managed backend, which holds boxes only
// (anti-objective 9 refuses a silent fallback). Only a test selects the managed backend,
// with an explicit option of the host. Native failures still throw
// plain exceptions rather than E-GEOM-* codes (TASK-0012 §5, pending). It mirrors
// InProcessMeshBackend's exception contract (InvalidOperationException on duplicate,
// KeyNotFoundException on missing) so the existing handlers behave the same.
public sealed class ManifoldGeometryBackend
    : IGeometryBackend, IMeshOps, IGeometryQuery, ITransformOps, IBooleanOps, ITessellationOps, IExtrudeOps, IMeshImportOps, ISolidMeshOps, IProvenanceOps, IDisposable
{
    private readonly Dictionary<Guid, ManifoldSolidHandle> _solids = new();

    // ADR-0083 item 8 (TASK-0258): the triangles of each mesh body, as the STL file gave them. A mesh body is not a solid
    // of Manifold, so it has no native object, and no operation of Manifold takes it.
    private readonly Dictionary<Guid, float[]> _meshes = new();
    private bool _disposed;

    // ADR-0015 item 5: the name and the version of the native library.
    public BackendIdentity Identity { get; } = new("manifold", NativeVersion);

    public BackendCapabilities Capabilities
        => BackendCapabilities.Mesh | BackendCapabilities.Query
         | BackendCapabilities.Transform | BackendCapabilities.Booleans
         | BackendCapabilities.Tessellation | BackendCapabilities.Extrude;

    public T? TryGet<T>() where T : class => this as T;

    // The name of the native library and the version of Manifold that it is built from.
    // The version is the version of the package Engine.Geometry.Manifold.Native in the
    // project file, and a test holds the two equal. /schema/backend gives both.
    public const string NativeLibraryName = "manifoldc";
    public const string NativeVersion = "3.5.2";

    // Whether the native library can be loaded on this platform. A host that cannot load
    // it stops (TASK-0036). The canonical replay gate stays on the managed backend, so
    // this platform-dependent check does not affect core determinism.
    public static bool IsNativeAvailable()
    {
        try
        {
            if (NativeLibrary.TryLoad(
                    NativeLibraryName, typeof(ManifoldGeometryBackend).Assembly, null, out var handle))
            {
                NativeLibrary.Free(handle);
                return true;
            }
        }
        catch
        {
            // Treat any probe failure as "unavailable".
        }
        return false;
    }

    // Until TASK-0048 a method here loaded libmanifold first by its full path, because
    // the package of 2026-09 stored the build folder of a runner as the search path of
    // that dependency, and the library loaded on no Linux or macOS computer (register
    // entry R-0035). The package 3.5.2.1 stores $ORIGIN and @loader_path, so the
    // system loader finds the dependency in the folder of libmanifoldc by itself.

    // The sentence that a host gives when the native library does not load: the library,
    // the platform and the platforms that have a payload (register entry R-0020 holds the
    // others). The host adds the code E-GEOM-BACKEND-INIT.
    public static string UnavailableReason() => UnavailableReason(RuntimeInformation.RuntimeIdentifier);

    // The platforms of the folder runtimes of the package Engine.Geometry.Manifold.Native 3.5.2.2. Phase R14d (ADR-0061
    // item 7, TASK-0196) added android-arm64 and android-x64; TASK-0226 adopted the package.
    internal static readonly string[] PackagedPlatforms = ["win-x64", "linux-x64", "osx-arm64", "android-arm64", "android-x64"];

    // Finding E38 of the codebase review of 2026-10-08 (TASK-0138): on win-x64 the sentence said that
    // the package holds win-x64, which tells nothing. A platform of the package and a platform with no
    // payload now give two causes.
    internal static string UnavailableReason(string platform)
        => $"The native geometry library '{NativeLibraryName}' (Manifold {NativeVersion}) did not load "
         + $"on the platform {platform}. "
         + (PackagedPlatforms.Contains(platform)
             ? $"The native package holds {platform}, so the file is not in the folder of the program, "
               + "or the system cannot load it. "
             : "The native package holds the platforms win-x64, linux-x64, osx-arm64, android-arm64 and android-x64 only. ")
         + "The managed backend holds boxes only and cannot move or cut a solid, therefore the host "
         + "does not start with it.";

    // IMeshOps. Builds a native, origin-centered Manifold cube and stores it under the
    // handle. Throws on duplicate (mirrors the stub), because the bus derives handles
    // from CommandId. The idempotency cache of a live bus stops a command that comes
    // again only while the cache holds its result: the cache keeps the last 1,024
    // results by default (IdempotencyCache.DefaultCapacity), and it keeps no cancelled
    // result. An older command that comes again reaches this method, and the handler
    // gives E-GEOM-NATIVE-OP. An open does not look in the cache (ApplyEntry), and a
    // replay has none, so the handler gives E-GEOM-NATIVE-OP for the second entry too
    // (E31; E110 corrected this comment; finding E24 of the codebase review of
    // 2026-10-04, R-0033, TASK-0321, gave the limit of the cache).
    public void CreateBox(BodyHandle handle, BoxParameters parameters)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_solids.ContainsKey(handle.Id))
            throw new InvalidOperationException(
                $"Backend already holds a body under handle '{handle.Id}'.");

        nint buffer = Marshal.AllocHGlobal((nint)ManifoldNative.manifold_manifold_size());
        nint solid = ManifoldNative.manifold_cube(
            buffer, parameters.SizeX, parameters.SizeY, parameters.SizeZ, center: 1);

        int status = ManifoldNative.manifold_status(solid);
        if (status != 0)
        {
            Release(solid, buffer);
            throw new ManifoldNativeException(
                $"manifold_cube failed with status {status} for handle '{handle.Id}'.");
        }

        _solids[handle.Id] = new ManifoldSolidHandle(solid, buffer);
    }

    // ITransformOps. Stores a translated copy of `source` under `result`, leaving the
    // source intact (ADR-0012 Amendment 1). Throws on a duplicate result handle or an
    // unknown source, mirroring CreateBox's contract.
    public void Translate(BodyHandle result, BodyHandle source, double dx, double dy, double dz)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_solids.ContainsKey(result.Id))
            throw new InvalidOperationException(
                $"Backend already holds a body under handle '{result.Id}'.");
        if (!_solids.TryGetValue(source.Id, out var src))
            throw new KeyNotFoundException(
                $"Backend has no body under handle '{source.Id}'.");

        nint buffer = Marshal.AllocHGlobal((nint)ManifoldNative.manifold_manifold_size());
        // `src` is rooted in _solids for the call, so its raw handle stays alive.
        nint solid = ManifoldNative.manifold_translate(
            buffer, src.DangerousGetHandle(), dx, dy, dz);

        int status = ManifoldNative.manifold_status(solid);
        if (status != 0)
        {
            Release(solid, buffer);
            throw new ManifoldNativeException(
                $"manifold_translate failed with status {status} for handle '{result.Id}'.");
        }

        _solids[result.Id] = new ManifoldSolidHandle(solid, buffer);
    }

    // ITransformOps, ADR-0112 item 4 (TASK-0335). Stores a turned copy of `source` under `result`, with the source intact.
    // manifold_transform reads the images of the x, y and z axes, then the move, which is zero.
    public void Rotate(BodyHandle result, BodyHandle source, Rotation rotation)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_solids.ContainsKey(result.Id))
            throw new InvalidOperationException(
                $"Backend already holds a body under handle '{result.Id}'.");
        if (!_solids.TryGetValue(source.Id, out var src))
            throw new KeyNotFoundException(
                $"Backend has no body under handle '{source.Id}'.");

        var r = rotation;
        nint buffer = Marshal.AllocHGlobal((nint)ManifoldNative.manifold_manifold_size());
        // `src` is rooted in _solids for the call, so its raw handle stays alive.
        nint solid = ManifoldNative.manifold_transform(
            buffer, src.DangerousGetHandle(), r.Xx, r.Xy, r.Xz, r.Yx, r.Yy, r.Yz, r.Zx, r.Zy, r.Zz, 0, 0, 0);

        int status = ManifoldNative.manifold_status(solid);
        if (status != 0)
        {
            Release(solid, buffer);
            throw new ManifoldNativeException(
                $"manifold_transform failed with status {status} for handle '{result.Id}'.");
        }

        _solids[result.Id] = new ManifoldSolidHandle(solid, buffer);
    }

    // IBooleanOps. Stores (minuend - subtrahend) under `result`, leaving both operands
    // intact (ADR-0012 Amendment 1). Throws on a duplicate result handle, an unknown
    // operand, or an empty/degenerate difference (subtrahend fully contains minuend).
    public void Subtract(BodyHandle result, BodyHandle minuend, BodyHandle subtrahend)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_solids.ContainsKey(result.Id))
            throw new InvalidOperationException(
                $"Backend already holds a body under handle '{result.Id}'.");
        if (!_solids.TryGetValue(minuend.Id, out var a))
            throw new KeyNotFoundException(
                $"Backend has no body under handle '{minuend.Id}'.");
        if (!_solids.TryGetValue(subtrahend.Id, out var b))
            throw new KeyNotFoundException(
                $"Backend has no body under handle '{subtrahend.Id}'.");

        nint buffer = Marshal.AllocHGlobal((nint)ManifoldNative.manifold_manifold_size());
        // Both operands are rooted in _solids for the call, so their raw handles stay alive.
        nint solid = ManifoldNative.manifold_difference(
            buffer, a.DangerousGetHandle(), b.DangerousGetHandle());

        int status = ManifoldNative.manifold_status(solid);
        if (status != 0)
        {
            Release(solid, buffer);
            throw new ManifoldNativeException(
                $"manifold_difference failed with status {status} for handle '{result.Id}'.");
        }

        if (ManifoldNative.manifold_is_empty(solid) != 0)
        {
            Release(solid, buffer);
            throw new ManifoldNativeException(
                $"Subtraction produced an empty solid for handle '{result.Id}' " +
                "(the subtrahend fully contains the minuend).");
        }

        _solids[result.Id] = new ManifoldSolidHandle(solid, buffer);
    }

    // ADR-0181 item 4 (phase K16, TASK-0433): IBooleanOps. Stores (first ∪ second) under `result`, in the form of
    // Subtract: both operands stay intact, and a duplicate result, an unknown operand or an empty result throws.
    public void Union(BodyHandle result, BodyHandle first, BodyHandle second)
        => Combine(result, first, second, ManifoldNative.manifold_union, "manifold_union", "The union produced an empty solid");

    // ADR-0181 item 4: stores (first ∩ second) under `result`. Two bodies apart give an empty result, which throws as an
    // empty difference does. Two bodies that touch on a face can give a flat solid of no volume, which is not empty for
    // Manifold; the handler refuses that case with the owned kernel first (ADR-0181 item 3).
    public void Intersect(BodyHandle result, BodyHandle first, BodyHandle second)
        => Combine(result, first, second, ManifoldNative.manifold_intersection, "manifold_intersection", "The intersection produced an empty solid (the two bodies share no volume)");

    // The steps of Subtract for another boolean of Manifold.
    private void Combine(BodyHandle result, BodyHandle first, BodyHandle second, Func<nint, nint, nint, nint> operation, string name, string text)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_solids.ContainsKey(result.Id))
            throw new InvalidOperationException(
                $"Backend already holds a body under handle '{result.Id}'.");
        if (!_solids.TryGetValue(first.Id, out var a))
            throw new KeyNotFoundException(
                $"Backend has no body under handle '{first.Id}'.");
        if (!_solids.TryGetValue(second.Id, out var b))
            throw new KeyNotFoundException(
                $"Backend has no body under handle '{second.Id}'.");

        nint buffer = Marshal.AllocHGlobal((nint)ManifoldNative.manifold_manifold_size());
        // Both operands are rooted in _solids for the call, so their raw handles stay alive.
        nint solid = operation(buffer, a.DangerousGetHandle(), b.DangerousGetHandle());

        int status = ManifoldNative.manifold_status(solid);
        if (status != 0)
        {
            Release(solid, buffer);
            throw new ManifoldNativeException(
                $"{name} failed with status {status} for handle '{result.Id}'.");
        }

        if (ManifoldNative.manifold_is_empty(solid) != 0)
        {
            Release(solid, buffer);
            throw new ManifoldNativeException(
                $"{text} for handle '{result.Id}'.");
        }

        _solids[result.Id] = new ManifoldSolidHandle(solid, buffer);
    }

    // IExtrudeOps (ADR-0036 item 6). One simple polygon of the loop, extruded along +Z
    // with no slice, no twist and the scale 1, then moved into the frame by the matrix
    // of the columns U, V and N and the move Origin. Each entry of a frame of an origin
    // plane is 0 or ±1, so the move is exact. Throws on a duplicate handle, as
    // CreateBox does.
    public unsafe void Extrude(BodyHandle handle, ExtrudeParameters parameters)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_solids.ContainsKey(handle.Id))
            throw new InvalidOperationException(
                $"Backend already holds a body under handle '{handle.Id}'.");

        var points = new ManifoldVec2[parameters.Loop.Count];
        for (var i = 0; i < points.Length; i++)
            points[i] = new ManifoldVec2(parameters.Loop[i].X, parameters.Loop[i].Y);

        nint polygonBuffer = Marshal.AllocHGlobal((nint)ManifoldNative.manifold_simple_polygon_size());
        nint polygonsBuffer = Marshal.AllocHGlobal((nint)ManifoldNative.manifold_polygons_size());
        nint polygon = 0;
        nint polygons = 0;
        nint prismBuffer = Marshal.AllocHGlobal((nint)ManifoldNative.manifold_manifold_size());
        nint prism;
        try
        {
            fixed (ManifoldVec2* first = points)
                polygon = ManifoldNative.manifold_simple_polygon(polygonBuffer, (nint)first, (nuint)points.Length);
            nint list = polygon;
            polygons = ManifoldNative.manifold_polygons(polygonsBuffer, (nint)(&list), 1);

            prism = ManifoldNative.manifold_extrude(
                prismBuffer, polygons, parameters.Height, slices: 0, twistDegrees: 0, scaleX: 1, scaleY: 1);
        }
        finally
        {
            // manifold_polygons copies each polygon, so both go after the extrude.
            if (polygons != 0) ManifoldNative.manifold_destruct_polygons(polygons);
            if (polygon != 0) ManifoldNative.manifold_destruct_simple_polygon(polygon);
            Marshal.FreeHGlobal(polygonsBuffer);
            Marshal.FreeHGlobal(polygonBuffer);
        }

        int status = ManifoldNative.manifold_status(prism);
        if (status != 0 || ManifoldNative.manifold_is_empty(prism) != 0)
        {
            Release(prism, prismBuffer);
            throw new ManifoldNativeException(
                $"manifold_extrude failed with status {status}, or gave an empty solid, for handle '{handle.Id}'.");
        }

        var (u, v, n, origin) = (parameters.U, parameters.V, parameters.N, parameters.Origin);
        nint buffer = Marshal.AllocHGlobal((nint)ManifoldNative.manifold_manifold_size());
        nint solid = ManifoldNative.manifold_transform(
            buffer, prism, u.X, u.Y, u.Z, v.X, v.Y, v.Z, n.X, n.Y, n.Z, origin.X, origin.Y, origin.Z);
        Release(prism, prismBuffer);

        status = ManifoldNative.manifold_status(solid);
        if (status != 0)
        {
            Release(solid, buffer);
            throw new ManifoldNativeException(
                $"manifold_transform failed with status {status} for handle '{handle.Id}'.");
        }

        _solids[handle.Id] = new ManifoldSolidHandle(solid, buffer);
    }

    // Finding E14 (TASK-0115): a solid in a buffer of Marshal.AllocHGlobal goes with its
    // destructor in place and then with Marshal.FreeHGlobal, never with the C++ delete.
    internal static void Release(nint solid, nint buffer)
    {
        ManifoldNative.manifold_destruct_manifold(solid);
        Marshal.FreeHGlobal(buffer);
    }

    // ISolidMeshOps (ADR-0089 item 1, TASK-0288). The mesh of the engine becomes a solid of Manifold, which takes each
    // operation of a solid. A mesh that is not closed or not manifold gives a status that is not zero, or an empty solid.
    public unsafe void CreateSolid(BodyHandle handle, ReadOnlySpan<double> positions, ReadOnlySpan<int> triangles)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (positions.Length == 0 || positions.Length % 3 != 0 || triangles.Length == 0 || triangles.Length % 3 != 0)
            throw new ArgumentException("A mesh holds three doubles for each vertex and three indices for each triangle.");
        if (_solids.ContainsKey(handle.Id) || _meshes.ContainsKey(handle.Id))
            throw new InvalidOperationException($"Backend already holds a body under handle '{handle.Id}'.");

        var vertexCount = positions.Length / 3;
        var indices = new ulong[triangles.Length];
        for (var i = 0; i < triangles.Length; i++)
        {
            if (triangles[i] < 0 || triangles[i] >= vertexCount)
                throw new ArgumentException($"Triangle index {triangles[i]} is outside the {vertexCount} vertices.", nameof(triangles));
            indices[i] = (ulong)triangles[i];
        }

        var vertices = positions.ToArray();
        nint meshBuffer = Marshal.AllocHGlobal((nint)ManifoldNative.manifold_meshgl64_size());
        nint solidBuffer = Marshal.AllocHGlobal((nint)ManifoldNative.manifold_manifold_size());
        nint mesh = 0;
        nint solid;
        try
        {
            fixed (double* first = vertices)
            fixed (ulong* firstIndex = indices)
            {
                mesh = ManifoldNative.manifold_meshgl64(meshBuffer, (nint)first, (nuint)vertexCount, 3, (nint)firstIndex, (nuint)(indices.Length / 3));
                solid = ManifoldNative.manifold_of_meshgl64(solidBuffer, mesh);
            }
        }
        finally
        {
            if (mesh != 0) ManifoldNative.manifold_destruct_meshgl64(mesh);
            Marshal.FreeHGlobal(meshBuffer);
        }

        int status = ManifoldNative.manifold_status(solid);
        if (status != 0 || ManifoldNative.manifold_is_empty(solid) != 0)
        {
            Release(solid, solidBuffer);
            throw new ManifoldNativeException(
                $"manifold_of_meshgl64 failed with status {status}, or gave an empty solid, for handle '{handle.Id}'.");
        }

        // Finding E186 of the codebase review of 2026-11-08 (TASK-0295): Manifold takes a closed mesh whose triangles are
        // clockwise from outside and gives a solid of negative volume, so a cut by it makes a body larger. ISolidMeshOps asks
        // for counter-clockwise triangles, and a volume below zero is refused. Finding E194 of the codebase review of 2026-11-08
        // (b) (TASK-0302): a volume of zero or NaN comes from a size that underflows or overflows the doubles, not from the
        // winding, and Manifold made those solids before TASK-0295, so a document with one still opens.
        double volume = ManifoldNative.manifold_volume(solid);
        if (volume < 0)
        {
            Release(solid, solidBuffer);
            throw new ManifoldNativeException(
                $"The mesh for handle '{handle.Id}' has the volume {volume}; its triangles are not counter-clockwise from outside.");
        }

        _solids[handle.Id] = new ManifoldSolidHandle(solid, solidBuffer);
    }

    // IMeshImportOps (ADR-0083 item 8). The floats are copied as they are.
    public void ImportMesh(BodyHandle handle, ReadOnlySpan<float> triangles)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (triangles.Length == 0 || triangles.Length % 9 != 0)
            throw new ArgumentException("A mesh holds nine floats for each triangle, and at least one triangle.", nameof(triangles));
        if (_solids.ContainsKey(handle.Id) || _meshes.ContainsKey(handle.Id))
            throw new InvalidOperationException($"Backend already holds a body under handle '{handle.Id}'.");
        _meshes[handle.Id] = triangles.ToArray();
    }

    // IGeometryQuery. Native axis-aligned bounding box. Throws if the handle is unknown
    // to this backend — the query handler surfaces that as a structured error.
    public Aabb GetBoundingBox(BodyHandle handle)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_meshes.TryGetValue(handle.Id, out var triangles))
            return MeshBox(triangles);
        if (!_solids.TryGetValue(handle.Id, out var solid))
            throw new KeyNotFoundException(
                $"Backend has no body under handle '{handle.Id}'.");

        nint boxBuffer = Marshal.AllocHGlobal((nint)ManifoldNative.manifold_box_size());
        // `solid` is rooted in _solids for the duration of this call, so the raw handle
        // stays alive; DangerousGetHandle is safe here.
        nint box = ManifoldNative.manifold_bounding_box(boxBuffer, solid.DangerousGetHandle());
        try
        {
            ManifoldVec3 min = ManifoldNative.manifold_box_min(box);
            ManifoldVec3 max = ManifoldNative.manifold_box_max(box);
            return new Aabb(min.X, min.Y, min.Z, max.X, max.Y, max.Z);
        }
        finally
        {
            // The destructor in place, then the allocator that gave the buffer (E14).
            ManifoldNative.manifold_destruct_box(box);
            Marshal.FreeHGlobal(boxBuffer);
        }
    }

    // ITessellationOps (ADR-0018). The triangles of the body from MeshGL64, in double
    // precision. Throws if the handle is unknown to this backend, as GetBoundingBox does.
    public Tessellation Tessellate(BodyHandle handle)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_meshes.TryGetValue(handle.Id, out var triangles))
            return MeshTessellation(triangles);
        if (!_solids.TryGetValue(handle.Id, out var solid))
            throw new KeyNotFoundException(
                $"Backend has no body under handle '{handle.Id}'.");

        nint meshBuffer = Marshal.AllocHGlobal((nint)ManifoldNative.manifold_meshgl64_size());
        // `solid` is rooted in _solids for the call, so its raw handle stays alive.
        nint mesh = ManifoldNative.manifold_get_meshgl64(meshBuffer, solid.DangerousGetHandle());
        try
        {
            return ReadMesh(mesh, handle);
        }
        finally
        {
            // The destructor in place, then the allocator that gave the buffer frees it
            // (see manifold_destruct_meshgl64).
            ManifoldNative.manifold_destruct_meshgl64(mesh);
            Marshal.FreeHGlobal(meshBuffer);
        }
    }

    // Each vertex holds numProp values, and the first three are x, y and z (MeshGLP of
    // Manifold). The stride is read and never assumed to be 3. Each index is 64-bit in
    // MeshGL64, and the wire form holds 32 bits (ADR-0018 item 2), so an index that
    // does not fit, or that names no vertex, is a failure and not a silent wrap.
    private static unsafe Tessellation ReadMesh(nint mesh, BodyHandle handle)
    {
        var stride = checked((int)ManifoldNative.manifold_meshgl64_num_prop(mesh));
        var vertexCount = checked((int)ManifoldNative.manifold_meshgl64_num_vert(mesh));
        var propertyLength = checked((int)ManifoldNative.manifold_meshgl64_vert_properties_length(mesh));
        var indexLength = checked((int)ManifoldNative.manifold_meshgl64_tri_length(mesh));

        if (stride < 3 || propertyLength != checked(vertexCount * stride) || indexLength % 3 != 0)
            throw new ManifoldNativeException(
                $"The mesh of handle '{handle.Id}' has {stride} properties for each vertex, {vertexCount} vertices, "
                + $"{propertyLength} property values and {indexLength} indices, which do not agree.");

        var properties = new double[propertyLength];
        var triVerts = new ulong[indexLength];
        fixed (double* target = properties)
            ManifoldNative.manifold_meshgl64_vert_properties((nint)target, mesh);
        fixed (ulong* target = triVerts)
            ManifoldNative.manifold_meshgl64_tri_verts((nint)target, mesh);

        var positions = new double[vertexCount * 3];
        for (var vertex = 0; vertex < vertexCount; vertex++)
        {
            positions[3 * vertex] = properties[stride * vertex];
            positions[3 * vertex + 1] = properties[stride * vertex + 1];
            positions[3 * vertex + 2] = properties[stride * vertex + 2];
        }

        var indices = new uint[indexLength];
        for (var i = 0; i < indexLength; i++)
        {
            if (triVerts[i] >= (ulong)vertexCount)
                throw new ManifoldNativeException(
                    $"Index {i} of the mesh of handle '{handle.Id}' is {triVerts[i]}, and the mesh has {vertexCount} vertices.");
            indices[i] = (uint)triVerts[i];
        }

        return new Tessellation(positions, indices);
    }

    // IProvenanceOps (ADR-0880).
    public void MarkSource(BodyHandle result, BodyHandle source)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_solids.ContainsKey(result.Id) || _meshes.ContainsKey(result.Id))
            throw new InvalidOperationException($"Backend already has a body under handle '{result.Id}'.");
        if (!_solids.TryGetValue(source.Id, out var solid))
            throw new KeyNotFoundException($"Backend has no solid under handle '{source.Id}'.");

        nint buffer = Marshal.AllocHGlobal((nint)ManifoldNative.manifold_manifold_size());
        nint copy = ManifoldNative.manifold_as_original(buffer, solid.DangerousGetHandle());
        int status = ManifoldNative.manifold_status(copy);
        if (status != 0)
        {
            Release(copy, buffer);
            throw new ManifoldNativeException($"manifold_as_original failed with status {status} for handle '{result.Id}'.");
        }

        _solids[result.Id] = new ManifoldSolidHandle(copy, buffer);
    }

    public BodyTrace Trace(BodyHandle handle)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!_solids.TryGetValue(handle.Id, out var solid))
            throw new KeyNotFoundException($"Backend has no solid under handle '{handle.Id}'.");

        nint meshBuffer = Marshal.AllocHGlobal((nint)ManifoldNative.manifold_meshgl64_size());
        nint mesh = ManifoldNative.manifold_get_meshgl64(meshBuffer, solid.DangerousGetHandle());
        try
        {
            return ReadTrace(mesh, handle);
        }
        finally
        {
            ManifoldNative.manifold_destruct_meshgl64(mesh);
            Marshal.FreeHGlobal(meshBuffer);
        }
    }

    // A triangle with no source is a failure and never a source zero.
    private static unsafe BodyTrace ReadTrace(nint mesh, BodyHandle handle)
    {
        var tessellation = ReadMesh(mesh, handle);
        var starts = new ulong[checked((int)ManifoldNative.manifold_meshgl64_run_index_length(mesh))];
        var ids = new uint[checked((int)ManifoldNative.manifold_meshgl64_run_original_id_length(mesh))];
        var faces = new ulong[checked((int)ManifoldNative.manifold_meshgl64_face_id_length(mesh))];
        fixed (ulong* target = starts)
            ManifoldNative.manifold_meshgl64_run_index((nint)target, mesh);
        fixed (uint* target = ids)
            ManifoldNative.manifold_meshgl64_run_original_id((nint)target, mesh);
        fixed (ulong* target = faces)
            ManifoldNative.manifold_meshgl64_face_id((nint)target, mesh);

        var sources = new uint[tessellation.TriangleCount];
        var next = 0;
        if (starts.Length == ids.Length + 1 && faces.Length == sources.Length)
            for (var run = 0; run < ids.Length && starts[run] == 3 * (ulong)next; run++)
                while (next < sources.Length && 3 * (ulong)next < starts[run + 1])
                    sources[next++] = ids[run];
        if (next != sources.Length)
            throw new ManifoldNativeException(
                $"The mesh of handle '{handle.Id}' has {sources.Length} triangles, {faces.Length} faces, {ids.Length} sources "
                + $"and {starts.Length} starts, and only {next} triangles have a source.");

        return new BodyTrace(tessellation, sources, faces);
    }

    // For the tests only: the volume that Manifold computes for the body, which the
    // signed volume of its tessellation must equal (ADR-0018 item 9).
    internal double Volume(BodyHandle handle)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return ManifoldNative.manifold_volume(_solids[handle.Id].DangerousGetHandle());
    }

    // For the tests only: the length of the merge vectors of the mesh of the body. The
    // task records it for a box (TASK-0028, notes for the implementer).
    internal int MergeLength(BodyHandle handle)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        nint meshBuffer = Marshal.AllocHGlobal((nint)ManifoldNative.manifold_meshgl64_size());
        nint mesh = ManifoldNative.manifold_get_meshgl64(meshBuffer, _solids[handle.Id].DangerousGetHandle());
        try
        {
            return checked((int)ManifoldNative.manifold_meshgl64_merge_length(mesh));
        }
        finally
        {
            ManifoldNative.manifold_destruct_meshgl64(mesh);
            Marshal.FreeHGlobal(meshBuffer);
        }
    }

    // ADR-0083 item 8: the box of a mesh body, from comparisons of its floats only.
    internal static Aabb MeshBox(float[] triangles)
    {
        var (min, max) = ((float[])[triangles[0], triangles[1], triangles[2]], (float[])[triangles[0], triangles[1], triangles[2]]);
        for (var i = 0; i < triangles.Length; i++)
        {
            var axis = i % 3;
            min[axis] = Math.Min(min[axis], triangles[i]);
            max[axis] = Math.Max(max[axis], triangles[i]);
        }

        return new Aabb(min[0], min[1], min[2], max[0], max[1], max[2]);
    }

    // ADR-0083 item 8: each float as the double of the same value, and the vertices of each triangle in the order of the
    // file, with no shared vertex.
    internal static Tessellation MeshTessellation(float[] triangles)
    {
        var positions = new double[triangles.Length];
        for (var i = 0; i < triangles.Length; i++)
            positions[i] = triangles[i];
        var indices = new uint[triangles.Length / 3];
        for (var i = 0; i < indices.Length; i++)
            indices[i] = (uint)i;
        return new Tessellation(positions, indices);
    }

    // ADR-0277 item 1 (P0.249, TASK-0617): the native solid or the triangles under the handle go. After Dispose, nothing is
    // held, so the call changes nothing.
    public void Release(BodyHandle handle)
    {
        _meshes.Remove(handle.Id);
        if (_solids.Remove(handle.Id, out var solid))
            solid.Dispose();
    }

    public void Dispose()
    {
        if (_disposed) return;
        _meshes.Clear();
        foreach (var solid in _solids.Values)
            solid.Dispose();
        _solids.Clear();
        _disposed = true;
    }
}
