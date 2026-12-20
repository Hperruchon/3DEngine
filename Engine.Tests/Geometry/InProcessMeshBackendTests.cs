using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Core.Geometry;

namespace Engine.Tests.Geometry;

public class InProcessMeshBackendTests
{
    // ADR-0282 (TASK-0629, finding C1): the contract holds no reserved marker. Each public interface of Engine.Contracts has a
    // member, so a capability that nobody designed cannot enter the public shape as an empty interface again.
    [Fact]
    public void No_Public_Interface_Of_The_Contracts_Is_An_Empty_Marker()
    {
        var empty = typeof(IGeometryBackend).Assembly.GetExportedTypes()
            .Where(type => type.IsInterface && type.GetMembers().Length == 0 && type.GetInterfaces().Length == 0)
            .Select(type => type.FullName)
            .ToArray();
        Assert.Empty(empty);
    }

    [Fact]
    public void Capabilities_Are_Mesh_And_Query()
    {
        var backend = new InProcessMeshBackend();
        Assert.Equal(BackendCapabilities.Mesh | BackendCapabilities.Query, backend.Capabilities);
    }

    [Fact]
    public void TryGet_Returns_Self_For_Mesh_Ops()
    {
        var backend = new InProcessMeshBackend();
        var mesh = backend.TryGet<IMeshOps>();
        Assert.NotNull(mesh);
        Assert.Same(backend, mesh);
    }

    [Fact]
    public void TryGet_Returns_Self_For_Geometry_Query()
    {
        var backend = new InProcessMeshBackend();
        var query = backend.TryGet<IGeometryQuery>();
        Assert.NotNull(query);
        Assert.Same(backend, query);
    }

    // The managed stub honestly lacks transform + boolean capabilities (P7c):
    // it stores only box dimensions and cannot represent a moved or carved solid,
    // so callers get a clean E-GEOM-CAP-MISSING rather than a fake result.
    [Fact]
    public void TryGet_Returns_Null_For_Transform_Ops()
    {
        var backend = new InProcessMeshBackend();
        Assert.Null(backend.TryGet<ITransformOps>());
    }

    [Fact]
    public void TryGet_Returns_Null_For_Boolean_Ops()
    {
        var backend = new InProcessMeshBackend();
        Assert.Null(backend.TryGet<IBooleanOps>());
    }

    [Fact]
    public void CreateBox_Stores_Body_Under_Given_Handle()
    {
        var backend = new InProcessMeshBackend();
        var handle = new BodyHandle(Guid.NewGuid());
        backend.CreateBox(handle, new BoxParameters(1.0, 2.0, 3.0));
        Assert.True(backend.Contains(handle));
        Assert.Equal(1, backend.BodyCount);
    }

    [Fact]
    public void GetBoundingBox_Returns_Axis_Aligned_Box_Centered_At_Origin()
    {
        var backend = new InProcessMeshBackend();
        var handle = new BodyHandle(Guid.NewGuid());
        backend.CreateBox(handle, new BoxParameters(10.0, 20.0, 40.0));
        var aabb = backend.GetBoundingBox(handle);
        Assert.Equal(-5.0, aabb.MinX);
        Assert.Equal(-10.0, aabb.MinY);
        Assert.Equal(-20.0, aabb.MinZ);
        Assert.Equal(5.0, aabb.MaxX);
        Assert.Equal(10.0, aabb.MaxY);
        Assert.Equal(20.0, aabb.MaxZ);
    }

    [Fact]
    public void CreateBox_With_Duplicate_Handle_Throws()
    {
        var backend = new InProcessMeshBackend();
        var handle = new BodyHandle(Guid.NewGuid());
        backend.CreateBox(handle, new BoxParameters(1, 1, 1));
        Assert.Throws<InvalidOperationException>(
            () => backend.CreateBox(handle, new BoxParameters(2, 2, 2)));
    }

    [Fact]
    public void GetBoundingBox_For_Unknown_Handle_Throws_KeyNotFound()
    {
        var backend = new InProcessMeshBackend();
        Assert.Throws<KeyNotFoundException>(
            () => backend.GetBoundingBox(new BodyHandle(Guid.NewGuid())));
    }
}
