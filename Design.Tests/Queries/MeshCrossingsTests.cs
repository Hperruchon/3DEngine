using System.Buffers.Binary;
using System.Text;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Joints;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Assets;
using Design.Core.Commands;
using Design.Core.Hosting;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Kernel;
using Design.Tests.Geometry;

namespace Design.Tests.Queries;

// Row K27 (TASK-0516): the class of a pair with a mesh body from the crossings of the boundaries and one test of a point inside.
// ADR-0210 names this file in enforced-by. Each expected class comes from a computation by hand or from the exact intersection
// of the owned kernel (PlanarBoolean.Intersect) and the exact nearest pair, not from the code under test. The tests of the
// check use the native backend, because only that backend gives the triangles of a mesh body.
public sealed class MeshCrossingsTests
{
    // ADR-0210 item 2: a turned block of side 6 with its first corner at the centre of the cube of 10 crosses the boundary of the
    // cube. The pair is Overlapping with the basis Crossings, no volume, no box, a gap of 0 and no points; Fault is true unless
    // the pair is intended. The kernel gives a volume above zero.
    [NativeManifoldFact]
    public async Task A_Crossing_Of_Two_Meshes_Is_Overlapping_With_The_Basis_Crossings()
    {
        var turned = Block(5, 5, 5, [4, 2, -4], [2, 4, 4], [4, -4, 2]);
        using var backend = new ManifoldGeometryBackend();
        var (session, assets) = Session(backend);
        var (cube, block) = (await Mesh(session, assets, Cube(0, 0, 0, 10)), await Mesh(session, assets, turned));

        var pair = await Pair(session, cube, block);
        Assert.Equal((PairClass.Overlapping, 0.0, (Aabb?)null, 0.0, (DatumPoint?)null, (DatumPoint?)null, true, true, CheckBasis.Crossings),
            (pair.Class, pair.Volume, pair.Box, pair.Gap, pair.PointA, pair.PointB, pair.Fault, pair.MeshOnly, pair.Basis));
        Assert.False((await Pair(session, cube, block, $"{cube}:{block}")).Fault);
        Assert.Equal(PairClass.Overlapping, Exact(Cube(0, 0, 0, 10), turned).Class);
    }

    // ADR-0239 item 3 (phase P11e, TASK-0552, the answer of the owner of 2026-12-14): the crossings give no thickness, so the pair of
    // a joint whose class comes from crossings keeps Overlapping and Crossings and has no fault, and it is not intended. A joined
    // pair whose overlap the geometry measures, as a mesh inside a mesh, is a fault.
    [NativeManifoldFact]
    public async Task A_Joint_Pair_Of_Meshes_That_Cross_Has_No_Fault_And_A_Measured_Overlap_Has_One()
    {
        var turned = Block(5, 5, 5, [4, 2, -4], [2, 4, 4], [4, -4, 2]);
        using var backend = new ManifoldGeometryBackend();
        var (session, assets) = Session(backend);
        var (cube, block) = (await Mesh(session, assets, Cube(0, 0, 0, 10)), await Mesh(session, assets, turned));
        var (outer, inner) = (await Mesh(session, assets, Cube(30, 0, 0, 10)), await Mesh(session, assets, Cube(33, 3, 3, 4)));
        foreach (var (parent, child) in new[] { (cube, block), (outer, inner) })
        {
            var x = parent == cube ? 0 : 30;
            await Applied(session, new AddJointCommand
            {
                Kind = JointRecord.Fixed, ParentBodyId = parent, ParentMesh = "frame",
                ParentX1 = x + 5, ParentY1 = 5, ParentZ1 = 0, ParentX2 = x, ParentY2 = 0, ParentZ2 = -1, ParentX3 = x + 6, ParentY3 = 5, ParentZ3 = 0,
                ChildBodyId = child, AsPlaced = true,
            });
        }

        var crossing = await Pair(session, cube, block);
        Assert.Equal((PairClass.Overlapping, CheckBasis.Crossings, false, false), (crossing.Class, crossing.Basis, crossing.Intended, crossing.Fault));
        var measured = await Pair(session, outer, inner);
        Assert.Equal((PairClass.Overlapping, CheckBasis.Guaranteed, false, true), (measured.Class, measured.Basis, measured.Intended, measured.Fault));
    }

    // ADR-0807 item 5 (TASK-1627, finding E305): a joint that waits places nothing, so two meshes that cross are a fault. The cube of 10 and the turned
    // cube of 12 have the same centre.
    [NativeManifoldFact]
    public async Task A_Joint_That_Waits_Does_Not_Hide_A_Crossing_Of_Two_Meshes()
    {
        using var backend = new ManifoldGeometryBackend();
        var (session, assets) = Session(backend);
        var (cube, block) = (await Mesh(session, assets, Cube(0, 0, 0, 10)), await Mesh(session, assets, Block(-5, 3, 3, [8, 4, -8], [4, 8, 8], [8, -8, 4])));
        await Applied(session, new AddJointCommand
        {
            Kind = JointRecord.Fixed, State = JointRecord.Waiting, ParentBodyId = cube, ParentMesh = "frame",
            ParentX1 = 5, ParentY1 = 5, ParentZ1 = 0, ParentX2 = 0, ParentY2 = 0, ParentZ2 = -1, ParentX3 = 6, ParentY3 = 5, ParentZ3 = 0,
            ChildBodyId = block, AsPlaced = true,
        });

        var pair = await Pair(session, cube, block);
        Assert.Equal((PairClass.Overlapping, CheckBasis.Crossings, true), (pair.Class, pair.Basis, pair.Fault));

        // The joint declares no contact, so the person can declare one.
        await Applied(session, new AddIntendedContactCommand { BodyIdA = cube, BodyIdB = block });
    }

    // ADR-0210 item 2: a bar of 2 by 2 by 20 goes through the cube of 10 from z = -5 to z = 15. Each long edge of the bar goes
    // through the faces z = 0 and z = 10 of the cube strictly inside them, and no edge of the cube meets a face of the bar. So
    // the evidence comes from the edges of one side only, in each order of the two bodies.
    [NativeManifoldFact]
    public async Task An_Edge_Of_Either_Side_Through_A_Face_Of_The_Other_Is_Evidence()
    {
        using var backend = new ManifoldGeometryBackend();
        var (session, assets) = Session(backend);
        var cube = await Mesh(session, assets, Cube(0, 0, 0, 10));
        var bar = await Mesh(session, assets, Block(4, 4, -5, [2, 0, 0], [0, 2, 0], [0, 0, 20]));

        Assert.Equal((PairClass.Overlapping, CheckBasis.Crossings), Classed(await Pair(session, cube, bar)));
        Assert.Equal((PairClass.Overlapping, CheckBasis.Crossings), Classed(await Pair(session, bar, cube)));
    }

    // ADR-0210 item 2: two cubes of 10 with an offset of 5 along x share their faces y = 0, y = 10, z = 0 and z = 10 in part, and
    // no edge of one goes through a face of the other strictly inside it. So only two polygons of one plane with normals in the
    // same direction give the evidence. Two copies of one cube give it too.
    [NativeManifoldFact]
    public async Task Two_Flush_Meshes_That_Share_An_Area_Of_A_Face_Are_Overlapping_With_The_Basis_Crossings()
    {
        using var backend = new ManifoldGeometryBackend();
        var (session, assets) = Session(backend);
        var cube = await Mesh(session, assets, Cube(0, 0, 0, 10));
        var offset = await Mesh(session, assets, Cube(5, 0, 0, 10));
        var copy = await Mesh(session, assets, Cube(0, 0, 0, 10));

        Assert.Equal((PairClass.Overlapping, CheckBasis.Crossings), Classed(await Pair(session, cube, offset)));
        Assert.Equal((PairClass.Overlapping, CheckBasis.Crossings), Classed(await Pair(session, cube, copy)));
    }

    // ADR-0210 items 3 and 4 (K27 Q2 A): an L prism (the profile (0, 0), (20, 0), (20, 10), (10, 10), (10, 20), (0, 20), from
    // z = 0 to z = 10) holds a cube of 10 at (10, 10, 0) in its corner: the boxes share a volume, the faces x = 10 and y = 10 meet
    // with normals in opposite directions, and no edge crosses. So the exact path gives Touching with the basis Guaranteed. A
    // cube of 8 at (12, 12, 0) is 2 from the two faces of the corner: the gap is above zero, neither body is inside the other, so
    // the pair is Apart, with no exact intersection.
    [NativeManifoldFact]
    public async Task A_Mesh_In_The_Corner_Of_An_L_Touches_It_Or_Is_Apart()
    {
        using var backend = new ManifoldGeometryBackend();
        var (session, assets) = Session(backend);
        var l = await Mesh(session, assets, Prism([(10, 10), (10, 20), (0, 20), (0, 0), (20, 0), (20, 10)], 0, 10));
        var corner = await Mesh(session, assets, Cube(10, 10, 0, 10));
        var near = await Mesh(session, assets, Block(12, 12, 0, [8, 0, 0], [0, 8, 0], [0, 0, 10]));

        var touch = await Pair(session, l, corner);
        Assert.Equal((PairClass.Touching, 0.0, CheckBasis.Guaranteed), (touch.Class, touch.Gap, touch.Basis));
        var apart = await Pair(session, l, near);
        Assert.Equal((PairClass.Apart, 2.0, false, CheckBasis.Guaranteed), (apart.Class, apart.Gap, apart.Fault, apart.Basis));
    }

    // ADR-0210 item 3: a cube of 4 at (3, 3, 3) inside a cube of 10 has no crossing and a gap of 3 to the faces of the cube. One
    // test of a point inside finds it, in each order of the bodies; the overlap is the whole inner cube, 64 mm³ in the box from 3
    // to 7, with the basis Guaranteed.
    [NativeManifoldFact]
    public async Task A_Mesh_Inside_A_Mesh_Gives_The_Exact_Volume_And_Box_Of_The_Inner_Body()
    {
        using var backend = new ManifoldGeometryBackend();
        var (session, assets) = Session(backend);
        var outer = await Mesh(session, assets, Cube(0, 0, 0, 10));
        var inner = await Mesh(session, assets, Cube(3, 3, 3, 4));

        foreach (var pair in new[] { await Pair(session, outer, inner), await Pair(session, inner, outer) })
        {
            Assert.Equal((PairClass.Overlapping, 64.0, (Aabb?)new Aabb(3, 3, 3, 7, 7, 7), 0.0, (DatumPoint?)null, true, CheckBasis.Guaranteed),
                (pair.Class, pair.Volume, pair.Box, pair.Gap, pair.PointA, pair.Fault, pair.Basis));
        }
    }

    // ADR-0210 item 4: a tetrahedron on four corners of the cube of 10 has each edge on a face of the cube, so no edge crosses a
    // face strictly inside it, no two polygons of one plane share an area, and the gap is zero. The exact path gives the
    // volume 1000 / 3 in the box of the cube.
    [NativeManifoldFact]
    public async Task A_Contact_With_No_Crossing_Takes_The_Exact_Intersection()
    {
        float[][] tetra = [[0, 0, 0, 10, 10, 0, 10, 0, 10], [0, 0, 0, 10, 0, 10, 0, 10, 10], [0, 0, 0, 0, 10, 10, 10, 10, 0], [10, 10, 0, 0, 10, 10, 10, 0, 10]];
        using var backend = new ManifoldGeometryBackend();
        var (session, assets) = Session(backend);
        var cube = await Mesh(session, assets, Cube(0, 0, 0, 10));
        var inscribed = await Mesh(session, assets, tetra);

        var pair = await Pair(session, cube, inscribed);
        Assert.Equal((PairClass.Overlapping, 1000.0 / 3, (Aabb?)new Aabb(0, 0, 0, 10, 10, 10), CheckBasis.Guaranteed), (pair.Class, pair.Volume, pair.Box, pair.Basis));
        Assert.Equal((PairClass.Overlapping, 1000.0 / 3), Exact(Cube(0, 0, 0, 10), tetra));
    }

    // ADR-0210 items 3 and 4: an octahedron of radius 3 about (7, 5, 5) has its first vertex (10, 5, 5) on the face x = 10 of the
    // cube of 10, and each other point inside the cube. The gap is zero, so the exact path gives its whole volume, 4 / 3 × 27 =
    // 36, in the box from (4, 2, 2) to (10, 8, 8). A test of that vertex inside the cube would find no crossing and give Touching.
    [NativeManifoldFact]
    public async Task A_Mesh_Inside_A_Mesh_That_Touches_Its_Boundary_Takes_The_Exact_Intersection()
    {
        float[] X(float sign) => [7 + (3 * sign), 5, 5];
        float[] Y(float sign) => [7, 5 + (3 * sign), 5];
        float[] Z(float sign) => [7, 5, 5 + (3 * sign)];
        float[][][] faces =
        [
            [X(1), Y(1), Z(1)], [X(1), Z(1), Y(-1)], [X(1), Z(-1), Y(1)], [X(1), Y(-1), Z(-1)],
            [X(-1), Z(1), Y(1)], [X(-1), Y(-1), Z(1)], [X(-1), Y(1), Z(-1)], [X(-1), Z(-1), Y(-1)],
        ];
        using var backend = new ManifoldGeometryBackend();
        var (session, assets) = Session(backend);
        var cube = await Mesh(session, assets, Cube(0, 0, 0, 10));
        var octahedron = await Mesh(session, assets, [.. faces.Select(face => (float[])[.. face[0], .. face[1], .. face[2]])]);

        var pair = await Pair(session, cube, octahedron);
        Assert.Equal((PairClass.Overlapping, 36.0, (Aabb?)new Aabb(4, 2, 2, 10, 8, 8), CheckBasis.Guaranteed), (pair.Class, pair.Volume, pair.Box, pair.Basis));
    }

    // ADR-0210 items 3 and 4: a mesh of two cubes, one of 2 at (1, 1, 1) in the wall of a hollow cube (the cube of 20 with a
    // void from 4 to 16) and one of 2 at (9, 9, 9) in the void. A body of two shells takes the exact path: only the first cube
    // overlaps, so the volume is 8. A test of its first vertex inside would give the volume of both cubes, 16.
    [NativeManifoldFact]
    public async Task A_Mesh_Of_Two_Shells_Takes_The_Exact_Intersection()
    {
        static float[][] Turned(float[][] triangles) => [.. triangles.Select(t => (float[])[t[0], t[1], t[2], t[6], t[7], t[8], t[3], t[4], t[5]])];
        using var backend = new ManifoldGeometryBackend();
        var (session, assets) = Session(backend);
        var hollow = await Mesh(session, assets, [.. Cube(0, 0, 0, 20), .. Turned(Cube(4, 4, 4, 12))]);
        var two = await Mesh(session, assets, [.. Cube(1, 1, 1, 2), .. Cube(9, 9, 9, 2)]);

        var pair = await Pair(session, hollow, two);
        Assert.Equal((PairClass.Overlapping, 8.0, (Aabb?)new Aabb(1, 1, 1, 3, 3, 3), CheckBasis.Guaranteed), (pair.Class, pair.Volume, pair.Box, pair.Basis));
    }

    // ADR-0210 items 2 and 4: a mesh and a native box. The box of 10 at (10, 10, 10), from 5 to 15, crosses the mesh cube of 10:
    // Crossings. A native box of 4 inside the mesh cube gives the exact volume 64 with the basis Guaranteed. The values do not
    // show the path: a native body is not a mesh of one shell, so the code takes the exact path.
    [NativeManifoldFact]
    public async Task A_Mesh_And_A_Native_Box_Give_Crossings_Or_The_Exact_Path()
    {
        using var backend = new ManifoldGeometryBackend();
        var (session, assets) = Session(backend);
        var cube = await Mesh(session, assets, Cube(0, 0, 0, 10));
        var crossing = Output(await Applied(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }));
        crossing = Output(await Applied(session, new TranslateCommand { BodyId = crossing, Dx = 10, Dy = 10, Dz = 10 }));
        var inside = Output(await Applied(session, new CreateBoxCommand { SizeX = 4, SizeY = 4, SizeZ = 4 }));
        inside = Output(await Applied(session, new TranslateCommand { BodyId = inside, Dx = 5, Dy = 5, Dz = 5 }));

        Assert.Equal((PairClass.Overlapping, CheckBasis.Crossings), Classed(await Pair(session, cube, crossing)));
        var nested = await Pair(session, cube, inside);
        Assert.Equal((PairClass.Overlapping, 64.0, CheckBasis.Guaranteed), (nested.Class, nested.Volume, nested.Basis));
    }

    // ADR-0210 item 2: two faces of one plane are evidence only when they share an area and their normals point in the same direction.
    // A small block stands on a large one: the top of the large block is 20 by 20, and the bottom of the small block is 4 by 4 inside
    // it. The two blocks touch. With the normals in the same direction, the two blocks share a volume. A triangle beside the top has
    // one corner on an edge of it and shares no area: only that edge separates the two faces, and no edge of the triangle does.
    [Fact]
    public void Two_Faces_Of_One_Plane_Are_Evidence_Only_With_A_Shared_Area_And_One_Direction()
    {
        static NearestPoints.Tree Face(params (int X, int Y)[] corners) => new([new NearestPoints.Piece([.. corners.Select(p => new Vector3R(p.X, p.Y, 0))])]);
        var top = Face((-10, -10), (10, -10), (10, 10), (-10, 10));
        var bottom = Face((-2, -2), (-2, 2), (2, 2), (2, -2));
        var same = Face((-2, -2), (2, -2), (2, 2), (-2, 2));
        var beside = Face((10, 0), (20, -5), (20, 5));

        foreach (var (small, found) in new[] { (bottom, MeshCrossings.Outcome.None), (same, MeshCrossings.Outcome.Found), (beside, MeshCrossings.Outcome.None) })
        {
            Assert.Equal(found, MeshCrossings.Evidence(top, small, new NearestPoints.WorkCount(1000), CancellationToken.None));
            Assert.Equal(found, MeshCrossings.Evidence(small, top, new NearestPoints.WorkCount(1000), CancellationToken.None));
        }
    }

    // ADR-0210 item 2: the walk of the evidence visits each piece whose box meets the other side. A triangle goes through one of ten
    // triangles in a row, each in its turn, and the walk finds it in each order of the two sides. Only one edge of the triangle goes
    // through the row. It is the first, the last or the middle edge of the triangle in turn, so the walk must read each edge.
    [Fact]
    public void The_Walk_Finds_The_Evidence_At_Each_Piece_Of_A_Side()
    {
        var row = Tree([.. Enumerable.Range(0, 10).Select(i => (float[])[20 * i, 0, 0, (20 * i) + 10, 0, 0, 20 * i, 10, 0])]);
        for (var i = 0; i < 10; i++)
        {
            float[][] corners = [[(20 * i) + 2, 2, -5], [(20 * i) + 2, 2, 5], [(20 * i) + 1, 1, 0]];
            var spike = Tree([[.. corners[i % 3], .. corners[(i + 1) % 3], .. corners[(i + 2) % 3]]]);
            Assert.Equal(MeshCrossings.Outcome.Found, MeshCrossings.Evidence(row, spike, new NearestPoints.WorkCount(1000), CancellationToken.None));
            Assert.Equal(MeshCrossings.Outcome.Found, MeshCrossings.Evidence(spike, row, new NearestPoints.WorkCount(1000), CancellationToken.None));
        }
    }

    // ADR-0210 item 3: a point is inside only when a ray from it crosses the boundary an odd number of times. The L prism has its
    // walls at x = 10 to 20 and at y = 10 to 20, and a block of 8 by 8 by 6 is in its corner, 2 from each wall. The box of the L
    // holds the block. Each ray of the first direction goes into the wall at x = 10 and out of it at x = 20, so the block is
    // outside the L and apart by 2.
    [NativeManifoldFact]
    public async Task A_Mesh_Whose_Ray_Goes_Through_A_Wall_Of_The_Other_Is_Apart()
    {
        using var backend = new ManifoldGeometryBackend();
        var (session, assets) = Session(backend);
        var l = await Mesh(session, assets, Prism([(10, 10), (10, 0), (20, 0), (20, 20), (0, 20), (0, 10)], 0, 10));
        var block = await Mesh(session, assets, Block(0, 0, 2, [8, 0, 0], [0, 8, 0], [0, 0, 6]));

        foreach (var pair in new[] { await Pair(session, l, block), await Pair(session, block, l) })
            Assert.Equal((PairClass.Apart, 2.0, CheckBasis.Guaranteed), (pair.Class, pair.Gap, pair.Basis));
    }

    // ADR-0210 items 3 and 4: an octahedron has its six corners on the six directions of the test of a point inside, seen from the
    // origin: (91, 13, 7) is 91 × (1, 1/7, 1/13), and so on. A tetrahedron of volume 1/6 inside it has its first corner at the
    // origin, so each ray of that corner meets a corner of the octahedron, and no direction is of use. The exact path gives the
    // whole tetrahedron. Without it, the two bodies would be apart.
    [NativeManifoldFact]
    public async Task A_Mesh_Inside_A_Mesh_Whose_Rays_Each_Meet_A_Corner_Takes_The_Exact_Intersection()
    {
        var (right, back, top) = ((float[])[91, 13, 7], (float[])[29, 493, 17], (float[])[37, 31, 1147]);
        var (left, front, bottom) = ((float[])[-1763, 129, 205], (float[])[371, -2491, 423], (float[])[671, 767, -3599]);
        float[][][] faces =
        [
            [right, back, top], [right, top, front], [right, bottom, back], [right, front, bottom],
            [left, top, back], [left, front, top], [left, back, bottom], [left, bottom, front],
        ];
        using var backend = new ManifoldGeometryBackend();
        var (session, assets) = Session(backend);
        var octahedron = await Mesh(session, assets, [.. faces.Select(face => (float[])[.. face[0], .. face[1], .. face[2]])]);
        var inner = await Mesh(session, assets, [[0, 0, 0, 0, 1, 0, 1, 0, 0], [0, 0, 0, 1, 0, 0, 0, 0, 1], [0, 0, 0, 0, 0, 1, 0, 1, 0], [1, 0, 0, 0, 1, 0, 0, 0, 1]]);

        var pair = await Pair(session, octahedron, inner);
        Assert.Equal((PairClass.Overlapping, 1.0 / 6, (Aabb?)new Aabb(0, 0, 0, 1, 1, 1), CheckBasis.Guaranteed), (pair.Class, pair.Volume, pair.Box, pair.Basis));
    }

    // ADR-0210 item 5: the walk of the evidence and the test of a point inside count in the work of the check. With the limit at
    // the work that a check counted, the check gives its answer; with one test less, it is refused with E-CHECK-WORK-LIMIT.
    [NativeManifoldFact]
    public async Task The_Evidence_And_The_Test_Inside_Count_In_The_Work_Of_The_Check()
    {
        using var backend = new ManifoldGeometryBackend();
        var (session, assets) = Session(backend);
        var cube = await Mesh(session, assets, Cube(0, 0, 0, 10));
        var crossing = await Mesh(session, assets, Block(5, 5, 5, [4, 2, -4], [2, 4, 4], [4, -4, 2]));
        var inner = await Mesh(session, assets, Cube(3, 3, 3, 4));

        // A test inside runs only for a body whose box is in the box of the other: in each order, the nested pair runs one test.
        // For these two cubes the walks of the evidence and of the gap also count the same work in each order, so the two
        // orders count the same work. This does not hold for each pair of bodies.
        var works = new List<long>();
        foreach (var bodies in new[] { $"{cube},{inner}", $"{inner},{cube}" })
            works.Add((await session.Query<InterferenceInfo>(new CheckInterferenceQuery { BodyIds = bodies })).Result!.Work);
        Assert.Equal(works[0], works[1]);

        foreach (var other in new[] { crossing, inner })
        {
            var query = new CheckInterferenceQuery { BodyIds = $"{cube},{other}" };
            var full = await session.Query<InterferenceInfo>(query);
            Assert.Null(full.Error);
            var work = full.Result!.Work;
            Assert.Null((await session.Query<InterferenceInfo>(query with { WorkLimit = work })).Error);
            Assert.Equal(DiagnosticCodes.CheckWorkLimit, (await session.Query<InterferenceInfo>(query with { WorkLimit = work - 1 })).Error?.Code);
        }
    }

    // ADR-0210 items 2 and 5: one triangle in the plane z = 0 and one in the plane y = 2. When an edge of the second goes through
    // (2, 2, 0), strictly inside the first, the walk finds the evidence; when it goes through (0, 2, 0), on an edge of the first,
    // it does not. Each walk counts 1 for the pair of leaves, with the boxes of the two triangles, and 3 × 3 for the triangles.
    // Two more edges go from z = -1 to z = 3, so they meet the floor at a quarter of their length: one at (2, 2, 0), and one at
    // (22, 2, 0), outside the first triangle. At three quarters, the first is outside it and the second is inside it.
    [Fact]
    public void An_Edge_Through_A_Polygon_Strictly_Inside_It_Is_Evidence_And_An_Edge_On_Its_Edge_Is_Not()
    {
        var floor = Tree([[0, 0, 0, 10, 0, 0, 0, 10, 0]]);
        foreach (var (edgeX, found) in new[] { (2f, MeshCrossings.Outcome.Found), (0f, MeshCrossings.Outcome.None) })
        {
            var wall = Tree([[edgeX, 2, -5, edgeX, 2, 5, edgeX - 3, 2, 0]]);
            var work = new NearestPoints.WorkCount(1000);
            Assert.Equal(found, MeshCrossings.Evidence(floor, wall, work, CancellationToken.None));
            Assert.Equal(10, work.Used);
        }

        Assert.Equal(MeshCrossings.Outcome.Found, MeshCrossings.Evidence(floor, Tree([[-8, 2, -1, 32, 2, 3, 4, 2, 0]]), new NearestPoints.WorkCount(1000), CancellationToken.None));
        Assert.Equal(MeshCrossings.Outcome.None, MeshCrossings.Evidence(floor, Tree([[32, 2, -1, -8, 2, 3, 24, 2, 0]]), new NearestPoints.WorkCount(1000), CancellationToken.None));
        Assert.Equal(MeshCrossings.Outcome.Over, MeshCrossings.Evidence(floor, Tree([[2, 2, -5, 2, 2, 5, -1, 2, 0]]), new NearestPoints.WorkCount(9), CancellationToken.None));
    }

    // ADR-0210 item 3: the centre of the cube of 10 is inside it, and (15, 5, 5) is not. The first direction (1, 1/7, 1/13) from
    // the centre meets the face x = 10 at (10, 40/7, 70/13), strictly inside a triangle, and the test of the 12 triangles counts
    // 12 × 3. When the first point of each of the six directions is a vertex of a triangle, no direction is of use: null.
    [Fact]
    public void The_Test_Of_A_Point_Inside_Counts_Crossings_And_Gives_Null_When_Each_Direction_Meets_A_Vertex()
    {
        var cube = Tree(Cube(0, 0, 0, 10)).Pieces;
        var work = new NearestPoints.WorkCount(1000);
        Assert.Equal(MeshCrossings.Outcome.Found, MeshCrossings.Inside(new Vector3R(5, 5, 5), cube, work, CancellationToken.None));
        Assert.Equal(36, work.Used);
        Assert.Equal(MeshCrossings.Outcome.None, MeshCrossings.Inside(new Vector3R(15, 5, 5), cube, new NearestPoints.WorkCount(1000), CancellationToken.None));
        Assert.Equal(MeshCrossings.Outcome.Over, MeshCrossings.Inside(new Vector3R(5, 5, 5), cube, new NearestPoints.WorkCount(35), CancellationToken.None));

        // The six directions of ADR-0210 item 3, in their order.
        static Rational Part(long a, long b) => (Rational)a / b;
        Vector3R[] rays =
        [
            new(1, Part(1, 7), Part(1, 13)), new(Part(1, 17), 1, Part(1, 29)), new(Part(1, 31), Part(1, 37), 1),
            new(-1, Part(3, 41), Part(5, 43)), new(Part(7, 47), -1, Part(9, 53)), new(Part(11, 59), Part(13, 61), -1),
        ];
        var point = new Vector3R(0, 0, 0);
        var corners = rays.Select(ray => new NearestPoints.Piece([point + ray, point + ray + new Vector3R(1, 0, 0), point + ray + new Vector3R(0, 1, 0)])).ToList();
        Assert.Null(MeshCrossings.Inside(point, corners, new NearestPoints.WorkCount(1000), CancellationToken.None));

        // A triangle in a plane through the point and the first direction, which the ray meets at 2 × (1, 1/7, 1/13), and a
        // triangle in the plane x = 10 that the first ray crosses and the second ray (1/17, 1, 1/29) does not. The first
        // direction is of no use, so the second direction gives no crossing: outside. A test that skips the first triangle
        // would count one crossing.
        var first = rays[0];
        var z = new Vector3R(0, 0, 1);
        NearestPoints.Piece[] grazed =
        [
            new([(first * 2) - z, first * 4, (first * 2) + z]),
            new([new Vector3R(10, -5, -5), new Vector3R(10, 5, -5), new Vector3R(10, 0, 5)]),
        ];
        Assert.Equal(MeshCrossings.Outcome.None, MeshCrossings.Inside(point, grazed, new NearestPoints.WorkCount(1000), CancellationToken.None));
        Assert.Equal(MeshCrossings.Outcome.Found, MeshCrossings.Inside(point, grazed[1..], new NearestPoints.WorkCount(1000), CancellationToken.None));
    }

    private static (DocumentSession Session, AssetBytes Assets) Session(ManifoldGeometryBackend backend)
    {
        var assets = new AssetBytes();
        return (new DocumentSession(DesignHosting.CreateDefault(backend, assets: assets)), assets);
    }

    private static async Task<CommandResult> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static Guid Output(CommandResult result)
        => result.Outputs.TryGet<Guid>("bodyId", out var id) ? id : throw new InvalidOperationException("No output bodyId.");

    private static async Task<Guid> Mesh(DocumentSession session, AssetBytes assets, float[][] triangles)
        => Output(await Applied(session, new ImportStlCommand { Asset = assets.Add(Stl(triangles)) }));

    private static async Task<PairCheck> Pair(DocumentSession session, Guid a, Guid b, string? intended = null)
    {
        var result = await session.Query<InterferenceInfo>(new CheckInterferenceQuery { BodyIds = $"{a},{b}", IntendedPairs = intended });
        Assert.True(result.Error is null, $"CheckInterference: {result.Error?.Code} {result.Error?.Message}");
        return Assert.Single(result.Result!.Pairs);
    }

    private static (PairClass, CheckBasis) Classed(PairCheck pair)
    {
        if (pair.Basis == CheckBasis.Crossings)
            Assert.Equal((0.0, (Aabb?)null), (pair.Volume, pair.Box));
        return (pair.Class, pair.Basis);
    }

    // The class from the exact intersection of the kernel, with its volume, else from the exact nearest pair.
    private static (PairClass Class, double Volume) Exact(float[][] a, float[][] b)
    {
        var (x, y) = (Solid(a), Solid(b));
        if (PlanarBoolean.Intersect(x, y) is { } overlap && overlap.Volume().Sign > 0)
            return (PairClass.Overlapping, overlap.Volume().ToDouble());
        var pair = NearestPoints.Nearest(Pieces(x), Pieces(y))!.Value;
        return (pair.Squared.IsZero ? PairClass.Touching : PairClass.Apart, 0);
    }

    private static KernelSolid Solid(float[][] triangles)
    {
        var vertices = triangles.SelectMany(t => Enumerable.Range(0, 3).Select(k => Vector3R.FromDoubles(t[3 * k], t[(3 * k) + 1], t[(3 * k) + 2]))).ToList();
        return KernelSolid.Mesh(Guid.Empty, "mesh", vertices, [.. Enumerable.Range(0, vertices.Count)]);
    }

    private static List<NearestPoints.Piece> Pieces(KernelSolid solid) => [.. solid.Polygons.Select(polygon => new NearestPoints.Piece(polygon.Vertices))];

    private static NearestPoints.Tree Tree(float[][] triangles)
        => new([.. triangles.Select(t => new NearestPoints.Piece([.. Enumerable.Range(0, 3).Select(k => Vector3R.FromDoubles(t[3 * k], t[(3 * k) + 1], t[(3 * k) + 2]))]))]);

    // The cube of the given side with its first corner at (x, y, z).
    private static float[][] Cube(float x, float y, float z, float side) => Block(x, y, z, [side, 0, 0], [0, side, 0], [0, 0, side]);

    // The 12 triangles of the block from the corner o along u, v and w, with u × v · w above zero, each counter-clockwise when
    // seen from outside.
    private static float[][] Block(float x, float y, float z, float[] u, float[] v, float[] w)
    {
        float[] P(int a, int b, int c) => [x + (a * u[0]) + (b * v[0]) + (c * w[0]), y + (a * u[1]) + (b * v[1]) + (c * w[1]), z + (a * u[2]) + (b * v[2]) + (c * w[2])];
        float[][][] faces =
        [
            [P(0, 0, 0), P(0, 1, 0), P(1, 1, 0), P(1, 0, 0)], [P(0, 0, 1), P(1, 0, 1), P(1, 1, 1), P(0, 1, 1)],
            [P(0, 0, 0), P(1, 0, 0), P(1, 0, 1), P(0, 0, 1)], [P(0, 1, 0), P(0, 1, 1), P(1, 1, 1), P(1, 1, 0)],
            [P(0, 0, 0), P(0, 0, 1), P(0, 1, 1), P(0, 1, 0)], [P(1, 0, 0), P(1, 1, 0), P(1, 1, 1), P(1, 0, 1)],
        ];
        return [.. faces.SelectMany(f => new[] { (float[])[.. f[0], .. f[1], .. f[2]], [.. f[0], .. f[2], .. f[3]] })];
    }

    // The prism of a profile in the plane xy, counter-clockwise seen from +z, from z0 to z1. Each cap is a fan from the first
    // point of the profile, so the first point must see each other point.
    private static float[][] Prism((float X, float Y)[] profile, float z0, float z1)
    {
        var triangles = new List<float[]>();
        for (var i = 1; i + 1 < profile.Length; i++)
        {
            var (a, b, c) = (profile[0], profile[i], profile[i + 1]);
            triangles.Add([a.X, a.Y, z1, b.X, b.Y, z1, c.X, c.Y, z1]);
            triangles.Add([a.X, a.Y, z0, c.X, c.Y, z0, b.X, b.Y, z0]);
        }

        for (var i = 0; i < profile.Length; i++)
        {
            var (p, q) = (profile[i], profile[(i + 1) % profile.Length]);
            triangles.Add([p.X, p.Y, z0, q.X, q.Y, z0, q.X, q.Y, z1]);
            triangles.Add([p.X, p.Y, z0, q.X, q.Y, z1, p.X, p.Y, z1]);
        }

        return [.. triangles];
    }

    // A binary STL file of the triangles, with a normal of zero for each.
    private static byte[] Stl(float[][] triangles)
    {
        var bytes = new byte[84 + (50 * triangles.Length)];
        Encoding.ASCII.GetBytes("a test file").CopyTo(bytes, 0);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(80), (uint)triangles.Length);
        for (var t = 0; t < triangles.Length; t++)
        {
            for (var i = 0; i < 9; i++)
                BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(84 + (50 * t) + 12 + (i * 4)), triangles[t][i]);
        }

        return bytes;
    }
}
