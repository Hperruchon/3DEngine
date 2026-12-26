using System.Numerics;
using Client.App.Ui;
using Client.Core.Imaging;
using Client.Core.Models;
using Client.Vulkan;
using Design.Contracts.Sketch;
using Design.Contracts.View;
using Design.Core.Commands;
using Design.Geometry.Manifold;
using Vortice.Vulkan;

namespace Client.App.Tests;

// Row B7.8 (TASK-0697): the picture of a saved view, with its light and its shadow.
[Collection(DearImGui.Collection)]
public sealed class ViewPictureTests
{
    private const int Wide = (int)ViewPicture.Width, High = (int)ViewPicture.Height, Window = 1200;

    private static SavedViewRecord View(SunLight light, double? lens = 35)
        => new(Guid.NewGuid(), "De côté", new DatumPoint(150, -190, 120), new DatumPoint(0, 0, 15), new DatumAxis(0, 0, 1), lens, lens is null ? 130 : null,
            new DatumAxis(light.Toward.X, light.Toward.Y, light.Toward.Z), light.Force, light.Softness);

    // The window shows a saved view with SceneRenderer, Camera.Place and the light of the view. A window with the same short side as the picture holds
    // the same pixels as the middle of the picture, within the limit of the picture tests.
    [VulkanImageFact]
    public async Task The_Picture_Is_The_Saved_View_With_Its_Light_And_Its_Shadow()
    {
        using var host = new LocalSessionHost(new ManifoldGeometryBackend());
        await host.Session.Apply(new CreateBoxCommand { SizeX = 70, SizeY = 50, SizeZ = 30 });
        await host.Session.Apply(new CreateCylinderCommand { Radius = 8, Height = 60 });
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null);
        var messages = GraphicsDevice.ValidationMessageCount;
        var pictures = new List<byte[]>();
        foreach (var (name, view) in new[] { ("travail", View(SunLight.Work)), ("photo", View(SunLight.Photo)), ("plat", View(SunLight.Photo, null)) })
        {
            var file = ViewPicture.Make(device, host, null, view);
            var folder = Environment.GetEnvironmentVariable("IMAGE_TEST_OUTPUT") is { Length: > 0 } output ? output : Path.Combine(AppContext.BaseDirectory, "pictures");
            await File.WriteAllBytesAsync(Path.Combine(Directory.CreateDirectory(folder).FullName, $"b7-8-{name}.png"), file);
            var picture = PngReader.Read(file);
            Assert.Equal((Wide, High), (picture.Width, picture.Height));
            for (var alpha = 3; alpha < picture.Rgba.Length; alpha += 4)
                if (picture.Rgba[alpha] != 255)
                    Assert.Fail($"{name}: the picture has a transparent pixel.");
            var different = name == "travail" ? 0 : Different(picture.Rgba, OnWindow(device, host, view), Window);
            Assert.True(different < Window * High / 1000, $"{name}: {different} pixels are not the pixels of the view.");
            pictures.Add(picture.Rgba);
        }

        Assert.True(Different(pictures[0], pictures[1], Wide) > Wide * High / 100, "The light and the shadow of the view change nothing in its picture.");
        Assert.True(Different(pictures[1], pictures[2], Wide) > Wide * High / 100, "The lens of the view changes nothing in its picture.");
        Assert.Equal(messages, GraphicsDevice.ValidationMessageCount);
    }

    // The button of the page gives the file. The view is the last one that the person chose, as the project has it now, or the view on the screen.
    [Theory]
    [InlineData(false, true, true)]
    [InlineData(false, false, false)]
    [InlineData(true, true, false)]
    [InlineData(true, false, true)]
    public void The_Button_Gives_The_File_Of_The_Chosen_View(bool phone, bool chosen, bool parts) => TestLanguage.In("fr", () =>
    {
        using var screen = new StartScreen(phone);
        var pictured = new List<SavedViewRecord>();
        screen.Pictured = view =>
        {
            pictured.Add(view);
            return Client.Core.Imaging.Png.Bytes(1, 1, [1, 2, 3, 255]);
        };
        screen.Frames(3);
        if (parts)
            screen.Press(StartSheet.LidItem);
        var kept = View(SunLight.Photo);
        screen.Session.Apply(new AddSavedViewCommand { CommandId = kept.Id, View = kept }).GetAwaiter().GetResult();
        if (chosen)
            screen.Ui.Pieces.CameraAndLight.Choose(kept.Id, "An old name");
        screen.Press(SpaceBar.SpaceItem(Space.Make));
        screen.Ui.Pieces.PartsList.Open = true;
        screen.Frames(3);
        screen.Press(MakingPage.PictureItem);

        Assert.Equal(DialogPurpose.ExportPicture, screen.Dialogs[^1]);
        var view = Assert.Single(pictured);
        Assert.Equal(chosen, view == kept);
        Assert.Equal(chosen ? kept.Eye.X : screen.Camera.Eye().X, view.Eye.X, 3);
        var folder = Directory.CreateTempSubdirectory("b78-");
        try
        {
            var path = Path.Combine(folder.FullName, "vue.png");
            Assert.Equal($"Image de 1920 x 1080 dans vue.png : {(chosen ? "De côté" : "la vue de l’écran")}", screen.Chosen(path, DialogPurpose.ExportPicture).Line);
            Assert.Equal([1, 2, 3, 255], PngReader.Read(File.ReadAllBytes(path)).Rgba);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    });

    private static byte[] OnWindow(GraphicsDevice device, LocalSessionHost host, SavedViewRecord view)
    {
        using var target = new OffscreenTarget(device, new VkExtent2D(Window, High));
        using var renderer = new SceneRenderer(device, target.RenderPass, host) { Light = ViewPicture.LightOf(view) };
        var (scene, camera, aspect) = (new Scene(), new Camera { ZUp = true }, (float)Window / High);
        renderer.Update(scene, camera, aspect);
        ViewPicture.Place(camera, view, aspect, (0, 0));
        renderer.Update(scene, camera, aspect);
        return target.Render((commands, framebuffer, extent) => renderer.Record(commands, framebuffer, extent, scene, camera));
    }

    // The pixels of the picture, in its middle part of this width, that are not the pixels of the other one.
    private static int Different(byte[] picture, byte[] other, int width)
    {
        var count = 0;
        for (var row = 0; row < High; row++)
            for (var column = 0; column < width; column++)
            {
                var (a, b) = (((row * Wide) + ((Wide - width) / 2) + column) * 4, ((row * width) + column) * 4);
                if (Math.Abs(picture[a] - other[b]) > 40 || Math.Abs(picture[a + 1] - other[b + 1]) > 40 || Math.Abs(picture[a + 2] - other[b + 2]) > 40)
                    count++;
            }

        return count;
    }
}
