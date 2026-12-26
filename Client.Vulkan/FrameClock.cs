using Vortice.Vulkan;

namespace Client.Vulkan;

// The time that the graphics card takes for the draw of one frame (ADR-0838, row B7.12). It never waits: the time of a frame
// comes some frames later, when the card gives it.
public sealed unsafe class FrameClock : IDisposable
{
    // More frames than a swapchain has in flight.
    private const uint Slots = 8;

    private readonly GraphicsDevice _device;
    private readonly VkQueryPool _pool;
    private readonly float _nanoseconds;
    private readonly bool[] _written = new bool[Slots];
    private uint _slot;

    public FrameClock(GraphicsDevice device)
    {
        _device = device;
        device.InstanceApi.vkGetPhysicalDeviceProperties(device.PhysicalDevice, out VkPhysicalDeviceProperties properties);
        _nanoseconds = properties.limits.timestampPeriod;
        // With this limit each graphics queue has a clock.
        CanMeasure = properties.limits.timestampComputeAndGraphics && _nanoseconds > 0;
        if (!CanMeasure)
            return;
        VkQueryPoolCreateInfo info = new() { queryType = VkQueryType.Timestamp, queryCount = 2 * Slots };
        device.DeviceApi.vkCreateQueryPool(&info, null, out _pool).CheckResult();
    }

    public bool CanMeasure { get; }

    // Gives the time in milliseconds of the oldest frame that this clock holds, or null, and starts the time of this frame.
    public double? Start(VkCommandBuffer commandBuffer)
    {
        if (!CanMeasure)
            return null;
        var api = _device.DeviceApi;
        _slot = (_slot + 1) % Slots;
        double? time = null;
        if (_written[_slot])
        {
            ulong* ticks = stackalloc ulong[2];
            if (api.vkGetQueryPoolResults(_pool, 2 * _slot, 2, 2 * sizeof(ulong), ticks, sizeof(ulong), VkQueryResultFlags.Bit64) == VkResult.Success && ticks[1] >= ticks[0])
                time = (ticks[1] - ticks[0]) * (double)_nanoseconds / 1e6;
        }

        _written[_slot] = false;
        api.vkCmdResetQueryPool(commandBuffer, _pool, 2 * _slot, 2);
        api.vkCmdWriteTimestamp(commandBuffer, VkPipelineStageFlags.TopOfPipe, _pool, 2 * _slot);
        return time;
    }

    // Ends the time of this frame. keep is false for a frame whose time the caller does not want.
    public void Stop(VkCommandBuffer commandBuffer, bool keep)
    {
        if (!CanMeasure)
            return;
        _device.DeviceApi.vkCmdWriteTimestamp(commandBuffer, VkPipelineStageFlags.BottomOfPipe, _pool, (2 * _slot) + 1);
        _written[_slot] = keep;
    }

    // The caller waits until the device is idle.
    public void Dispose()
    {
        if (CanMeasure)
            _device.DeviceApi.vkDestroyQueryPool(_pool);
    }
}
