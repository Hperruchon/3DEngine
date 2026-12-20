using ThreeDEngine.Desktop;
using ThreeDEngine.Vulkan;
using Vortice.Vulkan;

namespace ThreeDEngine.ImageTests;

// Finding V15 of the codebase review (TASK-0632, answer 9 of the owner of 2026-12-20): the vertices and the indices of a mesh are
// in the memory of the device, filled through a staging copy, and the setting "Desktop:Measure" runs the measure of the frames.
[Collection(DearImGui.Collection)]
public sealed class DeviceMemoryTests
{
    // GpuBuffer.InDeviceMemory: the buffer holds the bytes of the staging copy, the CPU cannot map it, and the validation layer
    // gives no message, also for the synchronization.
    [VulkanImageFact]
    public unsafe void A_Buffer_In_Device_Memory_Holds_The_Bytes_Of_Its_Staging_Copy()
    {
        var data = Enumerable.Range(0, 4096).Select(i => (byte)(i * 7)).ToArray();
        var bytes = new byte[data.Length];
        var messagesBefore = GraphicsDevice.ValidationMessageCount;
        using (var device = new GraphicsDevice("3DEngine.ImageTests", enableValidation: true, window: null, synchronizationValidation: true))
        {
            using var buffer = GpuBuffer.InDeviceMemory(device, VkBufferUsageFlags.VertexBuffer | VkBufferUsageFlags.TransferSrc, data);
            using var readback = new GpuBuffer(device, VkBufferUsageFlags.TransferDst, new byte[data.Length]);
            device.Submit(cmd =>
            {
                VkBufferCopy region = new() { size = (ulong)data.Length };
                device.DeviceApi.vkCmdCopyBuffer(cmd, buffer.Handle, readback.Handle, 1, &region);
            });
            readback.Read(bytes);
            Assert.Throws<InvalidOperationException>(() => buffer.Read(new byte[4]));
            Assert.Throws<InvalidOperationException>(() => buffer.Write(new byte[4]));
        }

        Assert.Equal(data, bytes);
        Assert.True(GraphicsDevice.ValidationMessageCount == messagesBefore,
            $"The validation layer gave {GraphicsDevice.ValidationMessageCount - messagesBefore} messages:\n"
            + string.Join("\n", GraphicsDevice.ValidationMessages.Skip(messagesBefore)));
    }

    // The setting takes true or false only, as the other settings of the desktop.
    [Fact]
    public void A_Measure_Setting_That_Is_Not_True_Or_False_Stops_The_Start()
    {
        var folder = Path.Combine(Path.GetTempPath(), "3de-measure-" + Guid.NewGuid().ToString("N"));
        try
        {
            var (surface, code, message) = DesktopSurface.Start(
            [
                "--port", "0",
                $"--{DesktopSurface.DocumentFolderSetting}={Path.Combine(folder, "documents")}",
                $"--{DesktopSurface.UnsavedFolderSetting}={Path.Combine(folder, "unsaved")}",
                $"--Engine:AssetFolder={Path.Combine(folder, "assets")}",
                $"--{DesktopSurface.MeasureSetting}=yes",
            ]);
            Assert.Null(surface);
            Assert.Equal(DesktopSurface.ExitSettingInvalid, code);
            Assert.Contains(DesktopSurface.MeasureSetting, message);
        }
        finally
        {
            if (Directory.Exists(folder))
                Directory.Delete(folder, recursive: true);
        }
    }
}
