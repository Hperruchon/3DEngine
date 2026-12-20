using Vortice.Vulkan;

namespace ThreeDEngine.Vulkan;

// A buffer that the CPU writes and the GPU reads (TASK-0069). Its memory is visible to the host and coherent, so the copy needs
// no staging buffer and no one-time command buffer. InDeviceMemory makes a buffer in the memory of the device instead (V15).
// The offscreen target also uses one as the destination of a copy that the CPU
// reads (TASK-0076).
public sealed unsafe class GpuBuffer : IDisposable
{
    private readonly GraphicsDevice _device;
    private readonly VkDeviceMemory _memory;

    // False for a buffer in the memory of the device, which the CPU cannot map (V15).
    private readonly bool _mapped;

    public GpuBuffer(GraphicsDevice device, VkBufferUsageFlags usage, ReadOnlySpan<byte> data)
        : this(device, usage, (ulong)data.Length, VkMemoryPropertyFlags.HostVisible | VkMemoryPropertyFlags.HostCoherent)
    {
        void* mapped;
        device.DeviceApi.vkMapMemory(_memory, 0, Size, 0, &mapped).CheckResult();
        data.CopyTo(new Span<byte>(mapped, data.Length));
        device.DeviceApi.vkUnmapMemory(_memory);
    }

    private GpuBuffer(GraphicsDevice device, VkBufferUsageFlags usage, ulong size, VkMemoryPropertyFlags properties)
    {
        _device = device;
        Size = size;
        _mapped = (properties & VkMemoryPropertyFlags.HostVisible) != 0;

        VkBufferCreateInfo bufferInfo = new()
        {
            size = Size,
            usage = usage,
            sharingMode = VkSharingMode.Exclusive,
        };
        device.DeviceApi.vkCreateBuffer(&bufferInfo, out VkBuffer buffer).CheckResult();
        Handle = buffer;

        device.DeviceApi.vkGetBufferMemoryRequirements(Handle, out VkMemoryRequirements requirements);
        VkMemoryAllocateInfo allocateInfo = new()
        {
            allocationSize = requirements.size,
            memoryTypeIndex = device.FindMemoryType(requirements.memoryTypeBits, properties),
        };
        device.DeviceApi.vkAllocateMemory(&allocateInfo, out _memory).CheckResult();
        device.DeviceApi.vkBindBufferMemory(Handle, _memory, 0).CheckResult();
    }

    // Finding V15 of the codebase review (TASK-0632, answer 9 of the owner of 2026-12-20): a buffer in the memory of the device,
    // for the vertices and the indices of a mesh, which the GPU reads at each frame. A buffer that the CPU sees takes the first
    // such memory type, which on a computer with a separate graphics card is the memory of the system, so the GPU read each
    // vertex over the bus at each frame. The data goes through a staging buffer and one copy that the call waits for.
    public static GpuBuffer InDeviceMemory(GraphicsDevice device, VkBufferUsageFlags usage, ReadOnlySpan<byte> data)
    {
        ArgumentNullException.ThrowIfNull(device);
        var buffer = new GpuBuffer(device, usage | VkBufferUsageFlags.TransferDst, (ulong)data.Length, VkMemoryPropertyFlags.DeviceLocal);
        try
        {
            using var staging = new GpuBuffer(device, VkBufferUsageFlags.TransferSrc, data);
            device.Submit(cmd =>
            {
                VkBufferCopy region = new() { size = buffer.Size };
                device.DeviceApi.vkCmdCopyBuffer(cmd, staging.Handle, buffer.Handle, 1, &region);
            });
            return buffer;
        }
        catch
        {
            buffer.Dispose();
            throw;
        }
    }

    public VkBuffer Handle { get; }

    // Copies the memory of the buffer into the destination. The caller first waits
    // until the device ended each write of the buffer.
    public void Read(Span<byte> destination)
    {
        Mapped();
        void* mapped;
        _device.DeviceApi.vkMapMemory(_memory, 0, Size, 0, &mapped).CheckResult();
        new ReadOnlySpan<byte>(mapped, destination.Length).CopyTo(destination);
        _device.DeviceApi.vkUnmapMemory(_memory);
    }

    public ulong Size { get; }

    // Copies the data to the start of the buffer, for a buffer that the CPU writes again
    // at each frame (the user interface, TASK-0084). The caller first waits until the
    // device ended each read of the buffer.
    public void Write(ReadOnlySpan<byte> data)
    {
        if ((ulong)data.Length > Size)
            throw new ArgumentException($"The data ({data.Length} bytes) is larger than the buffer ({Size} bytes).", nameof(data));
        Mapped();

        void* mapped;
        _device.DeviceApi.vkMapMemory(_memory, 0, Size, 0, &mapped).CheckResult();
        data.CopyTo(new Span<byte>(mapped, data.Length));
        _device.DeviceApi.vkUnmapMemory(_memory);
    }

    private void Mapped()
    {
        if (!_mapped)
            throw new InvalidOperationException("The buffer is in the memory of the device, so the CPU cannot read or write it.");
    }

    // The caller waits until the device is idle before it disposes a buffer.
    public void Dispose()
    {
        _device.DeviceApi.vkDestroyBuffer(Handle);
        _device.DeviceApi.vkFreeMemory(_memory);
    }
}
