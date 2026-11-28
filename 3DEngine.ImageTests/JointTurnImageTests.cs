using Engine.Contracts;
using Engine.Contracts.Joints;
using Engine.Core;
using Engine.Core.Commands;
using Engine.Geometry.Manifold;
using ThreeDEngine.Desktop;
using ThreeDEngine.Vulkan;
using Vortice.Vulkan;

namespace ThreeDEngine.ImageTests;

// ADR-0199 item 5 (phase R23, TASK-0497): the preview of a drag of the turn handle, in a picture. The renderer draws the parent box
// and the child box of a pivot, with a knob fixed on the child. The preview of a turn of 90 degrees gives the picture that the
// renderer draws after the command SetJointValue of the same turn, and the two pictures differ from the picture at rest. The
// validation layer checks the synchronization, and each message fails the test.
[Collection(DearImGui.Collection)]
public sealed class JointTurnImageTests
{
    private const uint Width = 320;
    private const uint Height = 240;

    [VulkanImageFact]
    public async Task The_Preview_Of_A_Turn_Shows_The_Picture_Of_The_Command()
    {
        var messagesBefore = GraphicsDevice.ValidationMessageCount;
        using var host = new LocalSessionHost(new ManifoldGeometryBackend());
        var parent = (await host.Session.Apply(new CreateBoxCommand { SizeX = 40, SizeY = 30, SizeZ = 10 })).Outputs.TryGet<Guid>("bodyId", out var p) ? p : throw new InvalidOperationException("No parent.");
        var child = (await host.Session.Apply(new CreateBoxCommand { SizeX = 20, SizeY = 10, SizeZ = 6 })).Outputs.TryGet<Guid>("bodyId", out var c) ? c : throw new InvalidOperationException("No child.");
        var added = await host.Session.Apply(new AddJointCommand
        {
            Kind = JointRecord.Pivot, ParentBodyId = parent, ParentFeatureId = parent, ParentElement = "+x",
            ChildBodyId = child, ChildFeatureId = child, ChildElement = "-z", Cos = 1, Sin = 0,
        });
        Assert.Equal(CommandStatus.Applied, added.Status);
        // A knob on the face +y of the child, off the axis of the pivot, so the preview must move it about the pivot and not only
        // turn it about the centre of its own box.
        var knob = (await host.Session.Apply(new CreateBoxCommand { SizeX = 6, SizeY = 6, SizeZ = 6 })).Outputs.TryGet<Guid>("bodyId", out var k) ? k : throw new InvalidOperationException("No knob.");
        Assert.Equal(CommandStatus.Applied, (await host.Session.Apply(new AddJointCommand
        {
            Kind = JointRecord.Fixed, ParentBodyId = child, ParentFeatureId = child, ParentElement = "+y",
            ChildBodyId = knob, ChildFeatureId = knob, ChildElement = "-z",
        })).Status);
        var joint = await host.Session.Read((document, _) => document.Joints.First(record => record.Kind == JointRecord.Pivot));
        var axis = TurnHandle.Of(joint, BodyPlacement.Identity);
        var value = new JointValue(0, 1, 0);

        var scene = SessionScene.Create();
        var camera = scene.Cameras[0];
        byte[] rest, preview, after;
        using (var device = new GraphicsDevice("3DEngine.ImageTests", enableValidation: true, window: null, synchronizationValidation: true))
        {
            using var target = new OffscreenTarget(device, new VkExtent2D(Width, Height));
            using var renderer = new SceneRenderer(device, target.RenderPass, host);
            renderer.Update(scene, camera, (float)Width / Height);
            byte[] Picture() => target.Render((commandBuffer, framebuffer, extent) => renderer.Record(commandBuffer, framebuffer, extent, scene, camera));

            rest = Picture();
            foreach (var body in new[] { child, knob })
                renderer.PreviewTurn(body, axis.Pivot, TurnHandle.Turn(axis, joint.Value, value));
            preview = Picture();
            foreach (var body in new[] { child, knob })
                renderer.PreviewTurn(body, axis.Pivot, null);
            Assert.Equal(CommandStatus.Applied, (await host.Session.Apply(new SetJointValueCommand { JointId = joint.Id, Cos = value.Cos, Sin = value.Sin })).Status);
            renderer.Update(scene, camera, (float)Width / Height);
            after = Picture();
        }

        Assert.True(GraphicsDevice.ValidationMessageCount == messagesBefore,
            $"The validation layer gave {GraphicsDevice.ValidationMessageCount - messagesBefore} messages:\n"
            + string.Join("\n", GraphicsDevice.ValidationMessages.Skip(messagesBefore)));

        var pixels = (int)(Width * Height);
        var moved = Different(rest, after);
        var left = Different(preview, after);
        // On 2026-11-28 the turn changed 828 pixels at the frame of the start camera, and the preview and the command 0.
        Assert.True(moved > pixels / 200, $"The turn changed {moved} of {pixels} pixels; the test needs a turn that shows.");
        Assert.True(Different(rest, preview) > pixels / 200, "The preview did not change the picture.");
        Assert.True(left < pixels / 1000, $"The preview and the command differ at {left} of {pixels} pixels; the turn changed {moved}.");
    }

    // The count of the pixels whose colour differs by more than 40 in a channel.
    private static int Different(byte[] a, byte[] b)
    {
        var count = 0;
        for (var i = 0; i + 3 < a.Length; i += 4)
        {
            if (Math.Abs(a[i] - b[i]) > 40 || Math.Abs(a[i + 1] - b[i + 1]) > 40 || Math.Abs(a[i + 2] - b[i + 2]) > 40)
                count++;
        }

        return count;
    }
}
