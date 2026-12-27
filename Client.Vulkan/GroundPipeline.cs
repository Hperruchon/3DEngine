using System.Numerics;
using Vortice.Vulkan;

namespace Client.Vulkan;

// The pipeline of the ground of the scene (ADR-0186 item 2, phase R18p, TASK-0458), in subpass 0 of the render pass of its
// target. It draws one triangle that covers the target, with no vertex buffer, no depth test, no depth write and no blend,
// as the first draw after the clear. So each body, image, edge and overlay draws over it, and the depth of the clear stays.
// The push block holds the colour of the middle, the colour of a corner and the size of the target: 40 bytes.
public sealed unsafe class GroundPipeline : IDisposable
{
    public const uint PushConstantSize = (4 + 4 + 2) * sizeof(float);

    // ADR-0838 (row B7.12): the block of floor.vert: the projection, the centre and the two half sides of the floor.
    public const uint FloorConstantSize = (16 + 4 + 4 + 4) * sizeof(float);

    private readonly GraphicsDevice _device;

    public GroundPipeline(GraphicsDevice device, VkRenderPass renderPass)
        : this(device, renderPass, fail: null)
    {
    }

    // ADR-0838: the pipeline of the floor under the parts. sun.frag draws it, with the set of this layout, over the ground.
    public GroundPipeline(GraphicsDevice device, VkRenderPass renderPass, VkDescriptorSetLayout light)
        : this(device, renderPass, fail: null, light)
    {
    }

    // TASK-0461 (finding V234 of the codebase review of 2026-11-23): the modules are made inside the try, and a pipeline that
    // fails frees its layout, so a failed start frees each object that it made. Until TASK-0461 a failed module leaked the other
    // module, and a failed pipeline leaked the layout. A test gives fail, which runs before each object ("vertex", "fragment",
    // "layout", "pipeline") and can throw there.
    internal GroundPipeline(GraphicsDevice device, VkRenderPass renderPass, Action<string>? fail, VkDescriptorSetLayout light = default)
    {
        _device = device;
        var api = device.DeviceApi;
        var floor = light.IsNotNull;

        VkShaderModule vertex = default;
        VkShaderModule fragment = default;
        var made = false;
        try
        {
            fail?.Invoke("vertex");
            vertex = device.CreateShaderModule(ShaderLibrary.Load(floor ? "floor.vert" : "ground.vert"));
            fail?.Invoke("fragment");
            fragment = device.CreateShaderModule(ShaderLibrary.Load(floor ? "sun.frag" : "ground.frag"));
            // Row B18.2: sun.frag declares the colour of a part, which the floor does not read.
            VkPushConstantRange* pushConstants = stackalloc VkPushConstantRange[2];
            pushConstants[0] = new() { stageFlags = floor ? VkShaderStageFlags.Vertex : VkShaderStageFlags.Fragment, offset = 0, size = floor ? FloorConstantSize : PushConstantSize };
            pushConstants[1] = new() { stageFlags = VkShaderStageFlags.Fragment, offset = RenderPipeline.TintOffset, size = RenderPipeline.TintSize };
            VkPipelineLayoutCreateInfo layoutInfo = new() { pushConstantRangeCount = floor ? 2u : 1u, pPushConstantRanges = pushConstants, setLayoutCount = floor ? 1u : 0u, pSetLayouts = &light };
            fail?.Invoke("layout");
            api.vkCreatePipelineLayout(&layoutInfo, null, out VkPipelineLayout layout).CheckResult();
            Layout = layout;

            fixed (byte* main = "main"u8)
            {
                VkPipelineShaderStageCreateInfo* stages = stackalloc VkPipelineShaderStageCreateInfo[2];
                stages[0] = new VkPipelineShaderStageCreateInfo { stage = VkShaderStageFlags.Vertex, module = vertex, pName = main };
                stages[1] = new VkPipelineShaderStageCreateInfo { stage = VkShaderStageFlags.Fragment, module = fragment, pName = main };

                // sun.frag draws a part, and with its constant 0 the floor.
                VkBool32 isFloor = true;
                VkSpecializationMapEntry entry = new() { constantID = 0, offset = 0, size = sizeof(uint) };
                VkSpecializationInfo constants = new() { mapEntryCount = 1, pMapEntries = &entry, dataSize = sizeof(uint), pData = &isFloor };
                if (floor)
                    stages[1].pSpecializationInfo = &constants;

                VkPipelineVertexInputStateCreateInfo vertexInput = new();
                VkPipelineInputAssemblyStateCreateInfo inputAssembly = new() { topology = floor ? VkPrimitiveTopology.TriangleStrip : VkPrimitiveTopology.TriangleList };
                VkPipelineViewportStateCreateInfo viewportState = new() { viewportCount = 1, scissorCount = 1 };
                VkPipelineRasterizationStateCreateInfo rasterization = new()
                {
                    polygonMode = VkPolygonMode.Fill,
                    cullMode = VkCullModeFlags.None,
                    frontFace = VkFrontFace.CounterClockwise,
                    lineWidth = 1.0f,
                };
                VkPipelineMultisampleStateCreateInfo multisample = new() { rasterizationSamples = VkSampleCountFlags.Count1 };
                VkPipelineDepthStencilStateCreateInfo depthStencil = new() { depthTestEnable = false, depthWriteEnable = false };
                VkPipelineColorBlendAttachmentState blendAttachment = new()
                {
                    blendEnable = floor,
                    srcColorBlendFactor = VkBlendFactor.One, // sun.frag gives the colour times its cover
                    dstColorBlendFactor = VkBlendFactor.OneMinusSrcAlpha,
                    colorBlendOp = VkBlendOp.Add,
                    srcAlphaBlendFactor = VkBlendFactor.Zero,
                    dstAlphaBlendFactor = VkBlendFactor.One,
                    alphaBlendOp = VkBlendOp.Add,
                    colorWriteMask = VkColorComponentFlags.All,
                };
                VkPipelineColorBlendStateCreateInfo colorBlend = new() { attachmentCount = 1, pAttachments = &blendAttachment };
                VkDynamicState* dynamicStates = stackalloc VkDynamicState[] { VkDynamicState.Viewport, VkDynamicState.Scissor };
                VkPipelineDynamicStateCreateInfo dynamicState = new() { dynamicStateCount = 2, pDynamicStates = dynamicStates };

                VkGraphicsPipelineCreateInfo pipelineInfo = new()
                {
                    stageCount = 2,
                    pStages = stages,
                    pVertexInputState = &vertexInput,
                    pInputAssemblyState = &inputAssembly,
                    pViewportState = &viewportState,
                    pRasterizationState = &rasterization,
                    pMultisampleState = &multisample,
                    pDepthStencilState = &depthStencil,
                    pColorBlendState = &colorBlend,
                    pDynamicState = &dynamicState,
                    layout = Layout,
                    renderPass = renderPass,
                    subpass = 0,
                };

                VkPipeline pipeline;
                fail?.Invoke("pipeline");
                api.vkCreateGraphicsPipelines(VkPipelineCache.Null, 1, &pipelineInfo, &pipeline).CheckResult();
                Handle = pipeline;
                made = true;
            }
        }
        finally
        {
            if (!made && Layout.IsNotNull)
                api.vkDestroyPipelineLayout(Layout);
            if (vertex.IsNotNull)
                api.vkDestroyShaderModule(vertex);
            if (fragment.IsNotNull)
                api.vkDestroyShaderModule(fragment);
        }
    }

    public VkPipeline Handle { get; }

    public VkPipelineLayout Layout { get; }

    // Draws the ground over the whole target. Each colour is red, green and blue from 0 to 1. The viewport has y down, as the
    // target: the light is symmetric, so the direction of y does not change a pixel.
    public void Execute(VkCommandBuffer commandBuffer, VkExtent2D extent, Vector3 middle, Vector3 corner)
    {
        var api = _device.DeviceApi;
        api.vkCmdBindPipeline(commandBuffer, VkPipelineBindPoint.Graphics, Handle);
        api.vkCmdSetViewport(commandBuffer, 0, new VkViewport { x = 0, y = 0, width = extent.width, height = extent.height, minDepth = 0, maxDepth = 1 });
        api.vkCmdSetScissor(commandBuffer, 0, new VkRect2D(0, 0, extent.width, extent.height));
        float* block = stackalloc float[(int)(PushConstantSize / sizeof(float))];
        (block[0], block[1], block[2], block[3]) = (middle.X, middle.Y, middle.Z, 1f);
        (block[4], block[5], block[6], block[7]) = (corner.X, corner.Y, corner.Z, 1f);
        (block[8], block[9]) = (extent.width, extent.height);
        api.vkCmdPushConstants(commandBuffer, Layout, VkShaderStageFlags.Fragment, 0, PushConstantSize, block);
        api.vkCmdDraw(commandBuffer, 3, 1, 0, 0);
    }

    // Draws the floor after the ground and before each part, so a part draws over it with no depth test. The centre and the two
    // half sides are in the space of the view.
    public void Lay(VkCommandBuffer commandBuffer, VkExtent2D extent, VkDescriptorSet light, Matrix4x4 projection, Vector3 centre, Vector3 right, Vector3 up)
    {
        var api = _device.DeviceApi;
        api.vkCmdBindPipeline(commandBuffer, VkPipelineBindPoint.Graphics, Handle);
        api.vkCmdSetViewport(commandBuffer, 0, RenderPipeline.Viewport(extent));
        api.vkCmdSetScissor(commandBuffer, 0, new VkRect2D(0, 0, extent.width, extent.height));
        api.vkCmdBindDescriptorSets(commandBuffer, VkPipelineBindPoint.Graphics, Layout, 0, light);
        var block = (Projection: projection, Centre: new Vector4(centre, 0), Right: new Vector4(right, 0), Up: new Vector4(up, 0));
        api.vkCmdPushConstants(commandBuffer, Layout, VkShaderStageFlags.Vertex, 0, FloorConstantSize, &block);
        api.vkCmdDraw(commandBuffer, 4, 1, 0, 0);
    }

    // The caller waits until the device is idle before it disposes a pipeline.
    public void Dispose()
    {
        _device.DeviceApi.vkDestroyPipeline(Handle);
        _device.DeviceApi.vkDestroyPipelineLayout(Layout);
    }
}
