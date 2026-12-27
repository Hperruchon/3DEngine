using System.Numerics;
using Client.Core.Rendering;
using Vortice.Vulkan;

namespace Client.Vulkan;

// Executes a draw list with one direct indexed draw for each record (ADR-0023 item 4,
// TASK-0070). A later executor can draw the same list with indirect draws.
public sealed unsafe class DrawListExecutor
{
    private readonly GraphicsDevice _device;
    private readonly RenderPipeline _pipeline;

    public DrawListExecutor(GraphicsDevice device, RenderPipeline pipeline)
    {
        _device = device;
        _pipeline = pipeline;
    }

    // Draws each record whose mesh is in the table. A record of an unknown mesh is a
    // defect of the host, so it throws. ADR-0187 item 9 (phase R33, TASK-0470): a highlight
    // pipeline takes the colour of its tint, which the executor sets after the bind.
    public void Execute(
        VkCommandBuffer commandBuffer,
        VkExtent2D extent,
        IReadOnlyList<DrawRecord> records,
        IReadOnlyDictionary<string, GpuMesh> meshes,
        Matrix4x4 projection,
        Vector4? tint = null,
        VkDescriptorSet light = default)
    {
        _pipeline.Bind(commandBuffer, extent);
        if (tint is { } colour)
            _pipeline.Tint(commandBuffer, colour);
        // ADR-0838: the values and the depths of the sun, for sun.frag.
        if (light.IsNotNull)
            _device.DeviceApi.vkCmdBindDescriptorSets(commandBuffer, VkPipelineBindPoint.Graphics, _pipeline.Layout, 0, light);

        foreach (var record in records)
        {
            if (!meshes.TryGetValue(record.MeshId, out var mesh))
                throw new InvalidOperationException($"The draw list names the mesh '{record.MeshId}', which the GPU does not hold.");

            _pipeline.Push(commandBuffer, record.ModelView, projection);
            // Row B18.2: the colour of the part, for sun.frag.
            if (light.IsNotNull)
                _pipeline.Tint(commandBuffer, record.Fill ?? DrawRecord.UsualFill);
            VkBuffer vertexBuffer = mesh.Vertices;
            ulong offset = 0;
            _device.DeviceApi.vkCmdBindVertexBuffers(commandBuffer, 0, 1, &vertexBuffer, &offset);
            _device.DeviceApi.vkCmdBindIndexBuffer(commandBuffer, mesh.Indices, 0, VkIndexType.Uint32);
            _device.DeviceApi.vkCmdDrawIndexed(commandBuffer, mesh.IndexCount, 1, 0, 0, 0);
        }
    }
}
