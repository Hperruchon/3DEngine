using System.Numerics;
using Client.App.Ui;
using Client.Core.Models;
using Client.Vulkan;
using Design.Mechanics.Solid;

namespace Client.App;

// Row S8.11 (TASK-1691): the triangles of the bent shape on the GPU, one mesh for each colour. The answer of the engine is in the frame of the project, so
// these meshes have their own scene. They never enter the document (ADR-0007).
// shortcut: the plane of a section and the view of one body alone do not cut the bent shape, when a person asks for the inside of a loaded part.
internal sealed class BentMeshes
{
    private BentDrawing? _shown;

    // Changes with each drawn shape, so that the picture draws again.
    public int Version { get; private set; }

    public Scene Scene { get; } = new();

    // The body that the bent shape takes the place of, while it has colours to draw.
    public Guid? Body => Scene.Entities.Count > 0 ? _shown?.Body : null;

    // C41: one violet scale from dark to light, and grey for a place with no number.
    public static uint Colour(int? band) => band switch { 0 => 0xFF732F3B, 1 => 0xFFA6495A, 2 => 0xFFD06F7F, 3 => 0xFFE89FAB, 4 => 0xFFFBD6DC, _ => 0xFF8C8782 };

    public static string MeshId(int? band) => $"strength:{band ?? BentPart.Bands}";

    public static IEnumerable<(string MeshId, Vector4 Colour)> Fills
        => Enumerable.Range(0, BentPart.Bands + 1).Select(band => (MeshId(band), Fill(Colour(band))));

    // The packed colour has its red in the low byte.
    private static Vector4 Fill(uint colour) => new((colour & 0xFF) / 255f, ((colour >> 8) & 0xFF) / 255f, ((colour >> 16) & 0xFF) / 255f, 0.9f);

    public void Follow(BentDrawing? wanted, IDictionary<string, GpuMesh> meshes, GraphicsDevice device)
    {
        if (ReferenceEquals(wanted, _shown))
            return;
        Clear(meshes, device);
        _shown = wanted;
        Version++;
        foreach (var band in wanted?.Part.Pieces.GroupBy(piece => wanted.Part.BandOf(piece) ?? BentPart.Bands) ?? [])
        {
            var positions = band.SelectMany(piece => StrengthChecks.Corners(piece, wanted!.Factor)).ToArray();
            try
            {
                var centre = MeshVertex.Centre(positions);
                meshes[MeshId(band.Key)] = new GpuMesh(device, MeshVertex.Narrow(positions, centre, 1.0), [.. Enumerable.Range(0, positions.Length / 3).Select(i => (uint)i)]);
                Scene.Entities.Add(new Entity { Name = MeshId(band.Key), MeshId = MeshId(band.Key), Origin = centre });
            }
            catch (Exception exception)
            {
                // With one colour missing the shape would have a hole: the part shows as it is, and the numbers stay.
                Console.WriteLine($"[WARN] The bent shape was not drawn: {exception.GetType().Name}: {exception.Message}");
                Clear(meshes, device);
                return;
            }
        }
    }

    private void Clear(IDictionary<string, GpuMesh> meshes, GraphicsDevice device)
    {
        if (Scene.Entities.Count == 0)
            return;
        // A frame in flight can still read the buffers of a mesh.
        device.WaitIdle();
        foreach (var entity in Scene.Entities)
        {
            if (entity.MeshId is { } id && meshes.Remove(id, out var mesh))
                mesh.Dispose();
        }

        Scene.Entities.Clear();
    }
}
