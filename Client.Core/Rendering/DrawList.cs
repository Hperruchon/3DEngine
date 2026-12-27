using System.Numerics;

namespace Client.Core.Rendering;

/// <summary>
/// The list of draws of one frame (ADR-0023 item 4). The host fills it from the scene,
/// and a backend executes it. Each record names a mesh and gives its model-view
/// matrix relative to the eye; the record holds no backend handle, so a later backend
/// can execute the same list in another way, for example with indirect draws.
/// </summary>
public interface IDrawList
{
    /// <summary>Adds one draw of the mesh with the given model-view matrix.</summary>
    void Add(string meshId, Matrix4x4 modelView);
}

/// <summary>One draw of a frame. Fill is the colour of the part, red, green, blue and alpha from 0 to 1, or null for the usual colour (row B18.2).</summary>
public readonly record struct DrawRecord(string MeshId, Matrix4x4 ModelView, Vector4? Fill = null)
{
    /// <summary>The colour of a part with no colour of its own.</summary>
    public static readonly Vector4 UsualFill = new(0.55f, 0.65f, 0.80f, 1);
}

/// <summary>A draw list that keeps its records in order, for a backend that executes them one by one.</summary>
public sealed class DrawList : IDrawList
{
    private readonly List<DrawRecord> _records = [];

    public IReadOnlyList<DrawRecord> Records => _records;

    public void Add(string meshId, Matrix4x4 modelView) => _records.Add(new DrawRecord(meshId, modelView));

    /// <summary>Removes each record, before the walk of the next frame.</summary>
    public void Clear() => _records.Clear();
}
