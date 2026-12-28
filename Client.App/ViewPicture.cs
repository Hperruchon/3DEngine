using System.Numerics;
using Client.Core.Imaging;
using Client.Core.Models;
using Client.Vulkan;
using Design.Contracts.View;
using Vortice.Vulkan;

namespace Client.App;

// Row B7.8 (TASK-0697): the picture of a view of the project, with its light and its shadow. It has its own target and its own scene, so it changes nothing
// in the window, and no control is on it. The size, the selection, the section and the previews of the window change nothing in the picture of a saved view.
internal static class ViewPicture
{
    public const uint Width = 1920, Height = 1080;

    // The PNG file. The host calls this between two frames, on the thread that draws.
    public static byte[] Make(GraphicsDevice device, ISessionHost host, SessionImages? images, SavedViewRecord view)
        => Draw(device, host, images, (Width, Height), new Shown(LightOf(view)), (camera, aspect, _) => Place(camera, view, aspect, (0, 0)));

    // Row B16.12 (TASK-1763): what the picture for the assistant takes from the window, and the proposal that it adds.
    public sealed record Shown(SunLight Light, SectionCut? Section = null, Func<string, Vector4?>? Colours = null, Guid? Focus = null, PreviewCard? Proposal = null);

    // One flat view, or the view from a corner with no value, of all that the picture shows. The camera of the window does not move.
    public static byte[] Around(GraphicsDevice device, ISessionHost host, SessionImages? images, (uint Width, uint Height) size, Shown shown, FlatView? view)
        => Draw(device, host, images, size, shown, (camera, aspect, box) =>
        {
            if (view is { } flat)
                camera.ShowFlat(flat);
            else
                (camera.YawDegrees, camera.PitchDegrees) = (45, 35.264);
            if (box is { } all)
            {
                camera.FarPlane = camera.FarPlaneFor(all.Min, all.Max);
                camera.Frame(all.Min, all.Max, aspect);
            }
        });

    // The view of the window, with its short side, so the picture shows at least what the short side of the window shows.
    public static byte[] Same(GraphicsDevice device, ISessionHost host, SessionImages? images, (uint Width, uint Height) size, Shown shown, Camera window, float windowAspect)
        => Draw(device, host, images, size, shown, (camera, aspect, _) =>
            camera.Place(window.Eye(), window.Target, window.Axes().Up, window.NoPerspective ? null : window.Lens(windowAspect), window.ShortSide(windowAspect), aspect, (0, 0)));

    private static byte[] Draw(GraphicsDevice device, ISessionHost host, SessionImages? images, (uint Width, uint Height) size, Shown shown,
        Action<Camera, float, ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max)?> place)
    {
        using var target = new OffscreenTarget(device, new VkExtent2D(size.Width, size.Height));
        using var renderer = new SceneRenderer(device, target.RenderPass, host)
        {
            Light = shown.Light, AllAtOnce = true, Section = shown.Section, PartColours = shown.Colours, Focus = shown.Focus,
            ProposalPreview = shown.Proposal is { } card ? new PreviewDraw(card, PreviewMode.Both) : null,
        };
        images?.Each((asset, picture) => renderer.Upload(asset, (uint)picture.Width, (uint)picture.Height, picture.Rgba));
        var (scene, camera, quads, aspect) = (new Scene(), new Camera { ZUp = true }, images?.Quads(), (float)size.Width / size.Height);
        // The first update frames the bodies, so the view comes after it. The second one gives the far plane of the view.
        renderer.Update(scene, camera, aspect, quads);
        place(camera, aspect, renderer.Drawn(quads));
        renderer.Update(scene, camera, aspect, quads);
        var pixels = target.Render((commands, framebuffer, extent) => renderer.Record(commands, framebuffer, extent, scene, camera, images: quads));
        // The window shows no alpha. A file with alpha would show the page behind it.
        for (var at = 3; at < pixels.Length; at += 4)
            pixels[at] = 255;
        return Png.Bytes((int)size.Width, (int)size.Height, pixels);
    }

    public static void Place(Camera camera, SavedViewRecord view, float aspect, (double X, double Y) middle)
        => camera.Place((view.Eye.X, view.Eye.Y, view.Eye.Z), (view.Target.X, view.Target.Y, view.Target.Z), (view.Up.X, view.Up.Y, view.Up.Z), view.Lens, view.Height ?? 0, aspect, middle);

    public static SunLight LightOf(SavedViewRecord view)
        => new(new Vector3((float)view.LightDirection.X, (float)view.LightDirection.Y, (float)view.LightDirection.Z), (float)view.LightForce, (float)view.Shadow);
}
