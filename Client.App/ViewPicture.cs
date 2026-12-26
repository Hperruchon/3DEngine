using System.Numerics;
using Client.Core.Imaging;
using Client.Core.Models;
using Client.Vulkan;
using Design.Contracts.View;
using Vortice.Vulkan;

namespace Client.App;

// Row B7.8 (TASK-0697): the picture of a view of the project, with its light and its shadow. It has its own target and its own scene, so the size, the
// selection, the section and the previews of the window change nothing in it, and no control is on it.
internal static class ViewPicture
{
    public const uint Width = 1920, Height = 1080;

    // The PNG file. The host calls this between two frames, on the thread that draws.
    public static byte[] Make(GraphicsDevice device, ISessionHost host, SessionImages? images, SavedViewRecord view)
    {
        using var target = new OffscreenTarget(device, new VkExtent2D(Width, Height));
        using var renderer = new SceneRenderer(device, target.RenderPass, host) { Light = LightOf(view), LinesAtOnce = true };
        images?.Each((asset, picture) => renderer.Upload(asset, (uint)picture.Width, (uint)picture.Height, picture.Rgba));
        var (scene, camera, quads, aspect) = (new Scene(), new Camera { ZUp = true }, images?.Quads(), (float)Width / Height);
        // The first update frames the bodies, so the view comes after it. The second one gives the far plane of the view.
        renderer.Update(scene, camera, aspect, quads);
        Place(camera, view, aspect, (0, 0));
        renderer.Update(scene, camera, aspect, quads);
        var pixels = target.Render((commands, framebuffer, extent) => renderer.Record(commands, framebuffer, extent, scene, camera, images: quads));
        // The window shows no alpha. A file with alpha would show the page behind it.
        for (var at = 3; at < pixels.Length; at += 4)
            pixels[at] = 255;
        return Png.Bytes((int)Width, (int)Height, pixels);
    }

    public static void Place(Camera camera, SavedViewRecord view, float aspect, (double X, double Y) middle)
        => camera.Place((view.Eye.X, view.Eye.Y, view.Eye.Z), (view.Target.X, view.Target.Y, view.Target.Z), (view.Up.X, view.Up.Y, view.Up.Z), view.Lens, view.Height ?? 0, aspect, middle);

    public static SunLight LightOf(SavedViewRecord view)
        => new(new Vector3((float)view.LightDirection.X, (float)view.LightDirection.Y, (float)view.LightDirection.Z), (float)view.LightForce, (float)view.Shadow);
}
