using System.Numerics;
using System.Runtime.InteropServices;
using Client.Core.Rendering;
using Vortice.Vulkan;

namespace Client.Vulkan;

// The values that sun.frag reads for one frame, in the order of its block Light.
[StructLayout(LayoutKind.Sequential)]
public readonly record struct SunValues(Matrix4x4 ToSun, Vector4 Sun, Vector4 Sky, Vector4 Across, Vector4 Centre, Vector4 Lit, Vector4 Shade);

// The shadow of the sun (ADR-0838, row B7.12): the picture of the depths that the sun sees, and the two pipelines that read it,
// for a part and for the floor. One picture serves each frame: the frames of the window go through one queue, and the
// dependencies of the pass make a frame wait for the reads of the frame before it.
public sealed unsafe class SunShadow : IDisposable
{
    // The side of the picture in texels.
    public const uint Side = 2048;

    private readonly GraphicsDevice _device;
    private readonly DepthBuffer _depth;
    private readonly GpuBuffer _values;
    private readonly RenderPipeline _caster;
    private readonly DrawListExecutor _casters;
    private readonly RenderPipeline _part;
    private readonly DrawListExecutor _parts;
    private readonly GroundPipeline _floor;
    private readonly VkRenderPass _pass;
    private readonly VkFramebuffer _framebuffer;
    private readonly VkSampler _nearest;
    private readonly VkSampler _comparing;
    private readonly VkDescriptorSetLayout _setLayout;
    private readonly VkDescriptorPool _pool;
    private readonly VkDescriptorSet _set;

    public SunShadow(GraphicsDevice device, VkRenderPass renderPass)
    {
        _device = device;
        var api = device.DeviceApi;
        var extent = new VkExtent2D(Side, Side);
        try
        {
            _depth = new DepthBuffer(device, extent, sampled: true);
            _values = GpuBuffer.InDeviceMemory(device, VkBufferUsageFlags.UniformBuffer, new byte[sizeof(SunValues)]);
            _pass = Pass(device);
            var view = _depth.View;
            VkFramebufferCreateInfo framebufferInfo = new() { renderPass = _pass, attachmentCount = 1, pAttachments = &view, width = Side, height = Side, layers = 1 };
            api.vkCreateFramebuffer(&framebufferInfo, null, out _framebuffer).CheckResult();

            // Outside the picture the depth is 0, the farthest, so nothing there makes a shadow.
            VkSamplerCreateInfo samplerInfo = new()
            {
                addressModeU = VkSamplerAddressMode.ClampToBorder,
                addressModeV = VkSamplerAddressMode.ClampToBorder,
                addressModeW = VkSamplerAddressMode.ClampToBorder,
                borderColor = VkBorderColor.FloatTransparentBlack,
            };
            api.vkCreateSampler(&samplerInfo, null, out _nearest).CheckResult();
            // Vulkan does not promise a filter for D32: with no filter the compare takes the nearest texel.
            device.InstanceApi.vkGetPhysicalDeviceFormatProperties(device.PhysicalDevice, DepthBuffer.Format, out VkFormatProperties format);
            var filters = (format.optimalTilingFeatures & VkFormatFeatureFlags.SampledImageFilterLinear) != 0;
            samplerInfo.magFilter = samplerInfo.minFilter = filters ? VkFilter.Linear : VkFilter.Nearest;
            samplerInfo.compareEnable = true;
            samplerInfo.compareOp = VkCompareOp.GreaterOrEqual;
            api.vkCreateSampler(&samplerInfo, null, out _comparing).CheckResult();

            VkDescriptorSetLayoutBinding* bindings = stackalloc VkDescriptorSetLayoutBinding[3];
            for (uint at = 0; at < 3; at++)
                bindings[at] = new() { binding = at, descriptorType = at == 0 ? VkDescriptorType.UniformBuffer : VkDescriptorType.CombinedImageSampler, descriptorCount = 1, stageFlags = VkShaderStageFlags.Fragment };
            VkDescriptorSetLayoutCreateInfo setLayoutInfo = new() { bindingCount = 3, pBindings = bindings };
            api.vkCreateDescriptorSetLayout(&setLayoutInfo, null, out _setLayout).CheckResult();
            VkDescriptorPoolSize* sizes = stackalloc VkDescriptorPoolSize[2];
            sizes[0] = new() { type = VkDescriptorType.UniformBuffer, descriptorCount = 1 };
            sizes[1] = new() { type = VkDescriptorType.CombinedImageSampler, descriptorCount = 2 };
            VkDescriptorPoolCreateInfo poolInfo = new() { maxSets = 1, poolSizeCount = 2, pPoolSizes = sizes };
            api.vkCreateDescriptorPool(&poolInfo, null, out _pool).CheckResult();
            var setLayout = _setLayout;
            VkDescriptorSetAllocateInfo allocateInfo = new() { descriptorPool = _pool, descriptorSetCount = 1, pSetLayouts = &setLayout };
            VkDescriptorSet set;
            api.vkAllocateDescriptorSets(&allocateInfo, &set).CheckResult();
            _set = set;

            VkDescriptorBufferInfo buffer = new() { buffer = _values.Handle, range = (ulong)sizeof(SunValues) };
            VkDescriptorImageInfo* images = stackalloc VkDescriptorImageInfo[2];
            images[0] = new() { sampler = _nearest, imageView = view, imageLayout = VkImageLayout.DepthStencilReadOnlyOptimal };
            images[1] = images[0] with { sampler = _comparing };
            VkWriteDescriptorSet* writes = stackalloc VkWriteDescriptorSet[3];
            writes[0] = new() { dstSet = set, dstBinding = 0, descriptorCount = 1, descriptorType = VkDescriptorType.UniformBuffer, pBufferInfo = &buffer };
            writes[1] = new() { dstSet = set, dstBinding = 1, descriptorCount = 1, descriptorType = VkDescriptorType.CombinedImageSampler, pImageInfo = &images[0] };
            writes[2] = new() { dstSet = set, dstBinding = 2, descriptorCount = 1, descriptorType = VkDescriptorType.CombinedImageSampler, pImageInfo = &images[1] };
            api.vkUpdateDescriptorSets(3, writes, 0, null);

            _caster = new RenderPipeline(device, _pass, "mesh.vert", null);
            _casters = new DrawListExecutor(device, _caster);
            _part = new RenderPipeline(device, renderPass, "mesh.vert", "sun.frag", light: _setLayout);
            _parts = new DrawListExecutor(device, _part);
            _floor = new GroundPipeline(device, renderPass, _setLayout);
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    // Draws the depths that the sun sees, before the pass of the picture. A record holds the matrix from its mesh to the space
    // of the view, and ToSun goes from there to the sun.
    public void Cast(VkCommandBuffer commandBuffer, in SunValues values, IReadOnlyDictionary<string, GpuMesh> meshes, params ReadOnlySpan<IReadOnlyList<DrawRecord>> lists)
    {
        var api = _device.DeviceApi;
        Barrier(commandBuffer, VkPipelineStageFlags.FragmentShader, VkAccessFlags.None, VkPipelineStageFlags.Transfer, VkAccessFlags.TransferWrite);
        fixed (SunValues* data = &values)
            api.vkCmdUpdateBuffer(commandBuffer, _values.Handle, 0, (ulong)sizeof(SunValues), data);
        Barrier(commandBuffer, VkPipelineStageFlags.Transfer, VkAccessFlags.TransferWrite, VkPipelineStageFlags.FragmentShader, VkAccessFlags.UniformRead);

        var extent = new VkExtent2D(Side, Side);
        VkClearValue clear = new() { depthStencil = new VkClearDepthStencilValue(DepthBuffer.ClearDepth, 0) };
        VkRenderPassBeginInfo begin = new() { renderPass = _pass, framebuffer = _framebuffer, renderArea = new VkRect2D(0, 0, Side, Side), clearValueCount = 1, pClearValues = &clear };
        api.vkCmdBeginRenderPass(commandBuffer, &begin, VkSubpassContents.Inline);
        foreach (var records in lists)
            _casters.Execute(commandBuffer, extent, records, meshes, values.ToSun);
        api.vkCmdEndRenderPass(commandBuffer);
    }

    public void DrawParts(VkCommandBuffer commandBuffer, VkExtent2D extent, IReadOnlyList<DrawRecord> records, IReadOnlyDictionary<string, GpuMesh> meshes, Matrix4x4 projection)
        => _parts.Execute(commandBuffer, extent, records, meshes, projection, light: _set);

    public void DrawFloor(VkCommandBuffer commandBuffer, VkExtent2D extent, Matrix4x4 projection, Vector3 centre, Vector3 right, Vector3 up)
        => _floor.Lay(commandBuffer, extent, _set, projection, centre, right, up);

    private void Barrier(VkCommandBuffer commandBuffer, VkPipelineStageFlags from, VkAccessFlags wrote, VkPipelineStageFlags to, VkAccessFlags reads)
    {
        VkBufferMemoryBarrier barrier = new()
        {
            srcAccessMask = wrote,
            dstAccessMask = reads,
            srcQueueFamilyIndex = Vortice.Vulkan.Vulkan.VK_QUEUE_FAMILY_IGNORED,
            dstQueueFamilyIndex = Vortice.Vulkan.Vulkan.VK_QUEUE_FAMILY_IGNORED,
            buffer = _values.Handle,
            size = _values.Size,
        };
        _device.DeviceApi.vkCmdPipelineBarrier(commandBuffer, from, to, VkDependencyFlags.None, 0, null, 1, &barrier, 0, null);
    }

    // The pass of the sun: one depth attachment that the shaders read after it.
    private static VkRenderPass Pass(GraphicsDevice device)
    {
        VkAttachmentDescription attachment = new(
            DepthBuffer.Format, VkSampleCountFlags.Count1,
            VkAttachmentLoadOp.Clear, VkAttachmentStoreOp.Store, VkAttachmentLoadOp.DontCare, VkAttachmentStoreOp.DontCare,
            VkImageLayout.Undefined, VkImageLayout.DepthStencilReadOnlyOptimal);
        VkAttachmentReference reference = new(0, VkImageLayout.DepthStencilAttachmentOptimal);
        VkSubpassDescription subpass = new() { pipelineBindPoint = VkPipelineBindPoint.Graphics, pDepthStencilAttachment = &reference };
        const VkPipelineStageFlags Tests = VkPipelineStageFlags.EarlyFragmentTests | VkPipelineStageFlags.LateFragmentTests;
        VkSubpassDependency* dependencies = stackalloc VkSubpassDependency[2];
        dependencies[0] = new()
        {
            srcSubpass = Vortice.Vulkan.Vulkan.VK_SUBPASS_EXTERNAL, dstSubpass = 0,
            srcStageMask = VkPipelineStageFlags.FragmentShader | Tests, dstStageMask = Tests,
            srcAccessMask = VkAccessFlags.DepthStencilAttachmentWrite, dstAccessMask = VkAccessFlags.DepthStencilAttachmentRead | VkAccessFlags.DepthStencilAttachmentWrite,
        };
        dependencies[1] = new()
        {
            srcSubpass = 0, dstSubpass = Vortice.Vulkan.Vulkan.VK_SUBPASS_EXTERNAL,
            srcStageMask = Tests, dstStageMask = VkPipelineStageFlags.FragmentShader,
            srcAccessMask = VkAccessFlags.DepthStencilAttachmentWrite, dstAccessMask = VkAccessFlags.ShaderRead,
        };
        VkRenderPassCreateInfo info = new() { attachmentCount = 1, pAttachments = &attachment, subpassCount = 1, pSubpasses = &subpass, dependencyCount = 2, pDependencies = dependencies };
        device.DeviceApi.vkCreateRenderPass(&info, null, out var pass).CheckResult();
        return pass;
    }

    // The caller waits until the device is idle.
    public void Dispose()
    {
        var api = _device.DeviceApi;
        // A field is null when the constructor threw before it.
        _floor?.Dispose();
        _part?.Dispose();
        _caster?.Dispose();
        api.vkDestroyDescriptorPool(_pool);
        api.vkDestroyDescriptorSetLayout(_setLayout);
        api.vkDestroySampler(_comparing);
        api.vkDestroySampler(_nearest);
        api.vkDestroyFramebuffer(_framebuffer);
        api.vkDestroyRenderPass(_pass);
        _values?.Dispose();
        _depth?.Dispose();
    }
}
