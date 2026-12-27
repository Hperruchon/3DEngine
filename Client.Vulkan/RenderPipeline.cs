using System.Numerics;
using System.Runtime.InteropServices;
using Vortice.Vulkan;

namespace Client.Vulkan;

// The graphics pipeline of a mesh, in subpass 0 of the render pass of its target:
// the swapchain or the offscreen target (ADR-0022 item 2, ADR-0025 item 2, roadmap
// phase R3). It reads one MeshVertex for each vertex, and
// one push constant for the vertex shader: the model-view matrix of the draw and the
// projection (TASK-0070). It tests the depth and keeps the greater depth, which the
// reversed projection gives to a nearer fragment (ADR-0023 item 1). A test reads the
// fixed state below with no GPU.
//
// The viewport has a negative height, so y points up in clip space, as in the
// space of the engine. A triangle that is counter-clockwise when seen from outside
// a body (ADR-0018 item 9) is then counter-clockwise on the screen, and it is the
// front face; the pipeline culls each back face. A negative height is core in
// Vulkan 1.1, and the instance asks for 1.3.
//
// A highlight pipeline (ADR-0029 item 2, TASK-0086) draws a mesh again over itself: it
// keeps a fragment whose depth is greater than or equal to the stored depth, writes no
// depth, and blends with the alpha of its fragment shader. The constants above are the
// state of the mesh pipeline.
//
// A depth pipeline (ADR-0109 item 3, phase R18b, TASK-0333) writes the depth of a mesh and no colour, so the transparent
// fill of the selected body (the highlight pipeline after it) tints each pixel one time, and its hidden edges find their
// depth.
//
// ADR-0187 item 9 (phase R33, TASK-0470): a highlight pipeline has a second push constant range for the fragment shader,
// the colour of its tint at TintOffset, after the two matrices. Tint sets it after the bind. Until TASK-0470 the colour was a
// constant of highlight.frag. Row B18.2: a pipeline with the light of sun.frag has it too, for the colour of each part.
public sealed unsafe class RenderPipeline : IDisposable
{
    public const VkPrimitiveTopology Topology = VkPrimitiveTopology.TriangleList;
    public const VkCullModeFlags CullMode = VkCullModeFlags.Back;
    public const VkFrontFace FrontFace = VkFrontFace.CounterClockwise;
    public const VkCompareOp DepthCompare = VkCompareOp.Greater;
    public const uint PushConstantSize = 2 * 16 * sizeof(float);
    public const uint TintOffset = PushConstantSize;
    public const uint TintSize = 4 * sizeof(float);

    private readonly GraphicsDevice _device;
    private readonly bool _tinted;

    public RenderPipeline(GraphicsDevice device, VkRenderPass renderPass, string vertexShader, string? fragmentShader, bool highlight = false, bool depthOnly = false, VkDescriptorSetLayout light = default)
        : this(device, renderPass, vertexShader, fragmentShader, highlight, depthOnly, fail: null, light)
    {
    }

    // TASK-0473 (finding V236 of the codebase review of 2026-11-25): the form of TASK-0461. The modules are made inside the try,
    // and a pipeline that fails frees its layout, so a failed start frees each object that it made. Until TASK-0473 a failed
    // module leaked the other module, and a failed pipeline leaked the layout. A test gives fail, which runs before each object
    // ("vertex", "fragment", "layout", "pipeline") and can throw there.
    // ADR-0838 (row B7.12): with no fragment shader the pipeline draws the depths that the sun sees: its pass has no colour, and an
    // open mesh of a section casts from both sides. light is the layout of the set that sun.frag reads.
    internal RenderPipeline(GraphicsDevice device, VkRenderPass renderPass, string vertexShader, string? fragmentShader, bool highlight, bool depthOnly, Action<string>? fail, VkDescriptorSetLayout light = default)
    {
        _device = device;
        _tinted = highlight || light.IsNotNull;

        VkShaderModule vertex = default;
        VkShaderModule fragment = default;
        var made = false;
        try
        {
            fail?.Invoke("vertex");
            vertex = device.CreateShaderModule(ShaderLibrary.Load(vertexShader));
            fail?.Invoke("fragment");
            if (fragmentShader is not null)
                fragment = device.CreateShaderModule(ShaderLibrary.Load(fragmentShader));
            VkPushConstantRange* pushConstants = stackalloc VkPushConstantRange[2];
            pushConstants[0] = new() { stageFlags = VkShaderStageFlags.Vertex, offset = 0, size = PushConstantSize };
            pushConstants[1] = new() { stageFlags = VkShaderStageFlags.Fragment, offset = TintOffset, size = TintSize };
            VkPipelineLayoutCreateInfo layoutInfo = new() { pushConstantRangeCount = _tinted ? 2u : 1u, pPushConstantRanges = pushConstants, setLayoutCount = light.IsNull ? 0u : 1u, pSetLayouts = &light };
            fail?.Invoke("layout");
            device.DeviceApi.vkCreatePipelineLayout(&layoutInfo, null, out VkPipelineLayout layout).CheckResult();
            Layout = layout;

            fixed (byte* main = "main"u8)
            {
                VkPipelineShaderStageCreateInfo* stages = stackalloc VkPipelineShaderStageCreateInfo[2];
                stages[0] = new VkPipelineShaderStageCreateInfo { stage = VkShaderStageFlags.Vertex, module = vertex, pName = main };
                stages[1] = new VkPipelineShaderStageCreateInfo { stage = VkShaderStageFlags.Fragment, module = fragment, pName = main };

                VkVertexInputBindingDescription binding = MeshVertex.Binding;
                VkVertexInputAttributeDescription position = MeshVertex.Position;
                VkPipelineVertexInputStateCreateInfo vertexInput = new()
                {
                    vertexBindingDescriptionCount = 1,
                    pVertexBindingDescriptions = &binding,
                    vertexAttributeDescriptionCount = 1,
                    pVertexAttributeDescriptions = &position,
                };
                VkPipelineInputAssemblyStateCreateInfo inputAssembly = new() { topology = Topology };
                VkPipelineViewportStateCreateInfo viewportState = new() { viewportCount = 1, scissorCount = 1 };
                VkPipelineRasterizationStateCreateInfo rasterization = new()
                {
                    polygonMode = VkPolygonMode.Fill,
                    cullMode = fragmentShader is null ? VkCullModeFlags.None : CullMode,
                    frontFace = FrontFace,
                    lineWidth = 1.0f,
                };
                VkPipelineMultisampleStateCreateInfo multisample = new() { rasterizationSamples = VkSampleCountFlags.Count1 };
                VkPipelineDepthStencilStateCreateInfo depthStencil = new()
                {
                    depthTestEnable = true,
                    depthWriteEnable = !highlight,
                    depthCompareOp = highlight ? VkCompareOp.GreaterOrEqual : DepthCompare,
                };
                VkPipelineColorBlendAttachmentState blendAttachment = highlight
                    ? new()
                    {
                        blendEnable = true,
                        srcColorBlendFactor = VkBlendFactor.SrcAlpha,
                        dstColorBlendFactor = VkBlendFactor.OneMinusSrcAlpha,
                        colorBlendOp = VkBlendOp.Add,
                        srcAlphaBlendFactor = VkBlendFactor.Zero,
                        dstAlphaBlendFactor = VkBlendFactor.One,
                        alphaBlendOp = VkBlendOp.Add,
                        colorWriteMask = VkColorComponentFlags.All,
                    }
                    : new() { colorWriteMask = depthOnly ? VkColorComponentFlags.None : VkColorComponentFlags.All };
                VkPipelineColorBlendStateCreateInfo colorBlend = new() { attachmentCount = fragmentShader is null ? 0u : 1u, pAttachments = &blendAttachment };
                VkDynamicState* dynamicStates = stackalloc VkDynamicState[] { VkDynamicState.Viewport, VkDynamicState.Scissor };
                VkPipelineDynamicStateCreateInfo dynamicState = new() { dynamicStateCount = 2, pDynamicStates = dynamicStates };

                VkGraphicsPipelineCreateInfo pipelineInfo = new()
                {
                    stageCount = fragmentShader is null ? 1u : 2u,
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
                device.DeviceApi.vkCreateGraphicsPipelines(VkPipelineCache.Null, 1, &pipelineInfo, &pipeline).CheckResult();
                Handle = pipeline;
                made = true;
            }
        }
        finally
        {
            if (!made && Layout.IsNotNull)
                device.DeviceApi.vkDestroyPipelineLayout(Layout);
            if (vertex.IsNotNull)
                device.DeviceApi.vkDestroyShaderModule(vertex);
            if (fragment.IsNotNull)
                device.DeviceApi.vkDestroyShaderModule(fragment);
        }
    }

    public VkPipeline Handle { get; }

    public VkPipelineLayout Layout { get; }

    // The viewport of the whole extent, with y up: it starts at the bottom edge and
    // has a negative height.
    public static VkViewport Viewport(VkExtent2D extent) => new()
    {
        x = 0,
        y = extent.height,
        width = extent.width,
        height = -(float)extent.height,
        minDepth = 0,
        maxDepth = 1,
    };

    // Binds the pipeline, and sets the viewport and the scissor of the extent.
    public void Bind(VkCommandBuffer commandBuffer, VkExtent2D extent)
    {
        _device.DeviceApi.vkCmdBindPipeline(commandBuffer, VkPipelineBindPoint.Graphics, Handle);
        _device.DeviceApi.vkCmdSetViewport(commandBuffer, 0, Viewport(extent));
        _device.DeviceApi.vkCmdSetScissor(commandBuffer, 0, new VkRect2D(0, 0, extent.width, extent.height));
    }

    // Gives the matrices of one draw to the vertex shader. A matrix of System.Numerics
    // acts on row vectors; the shader reads its bytes as a column-major matrix, which
    // is the transpose, and that acts on column vectors in the same way.
    public void Push(VkCommandBuffer commandBuffer, Matrix4x4 modelView, Matrix4x4 projection)
    {
        byte* block = stackalloc byte[(int)PushConstantSize];
        WritePushConstants(new Span<byte>(block, (int)PushConstantSize), modelView, projection);
        _device.DeviceApi.vkCmdPushConstants(commandBuffer, Layout, VkShaderStageFlags.Vertex, 0, PushConstantSize, block);
    }

    // ADR-0187 item 9 (TASK-0470): gives the colour of the tint to the fragment shader of a highlight pipeline (highlight.frag),
    // red, green, blue and alpha from 0 to 1. The caller sets it after Bind and before the first draw. Row B18.2: or the colour of
    // one part to sun.frag, before the draw of the part.
    public void Tint(VkCommandBuffer commandBuffer, Vector4 colour)
    {
        if (!_tinted)
            throw new InvalidOperationException("Only a highlight pipeline and a lit pipeline have a tint.");
        _device.DeviceApi.vkCmdPushConstants(commandBuffer, Layout, VkShaderStageFlags.Fragment, TintOffset, TintSize, &colour);
    }

    // The bytes of the push constant block of one draw: the model-view matrix at offset
    // 0 and the projection at offset 64, as the block Draw of mesh.vert declares them. A
    // test reads the same block from the SPIR-V (finding V13 of the codebase review of
    // 2026-10-13, TASK-0074).
    public static void WritePushConstants(Span<byte> block, Matrix4x4 modelView, Matrix4x4 projection)
    {
        MemoryMarshal.Write(block[..64], in modelView);
        MemoryMarshal.Write(block[64..(int)PushConstantSize], in projection);
    }

    // The caller waits until the device is idle before it disposes a pipeline.
    public void Dispose()
    {
        _device.DeviceApi.vkDestroyPipeline(Handle);
        _device.DeviceApi.vkDestroyPipelineLayout(Layout);
    }
}
