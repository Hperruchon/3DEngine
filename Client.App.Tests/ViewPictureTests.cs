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
    private static SavedViewRecord View(SunLight light, double? lens = 35)
        => new(Guid.NewGuid(), "De côté", new DatumPoint(150, -190, 120), new DatumPoint(0, 0, 15), new DatumAxis(0, 0, 1), lens, lens is null ? 130 : null,
            new DatumAxis(light.Toward.X, light.Toward.Y, light.Toward.Z), light.Force, light.Softness);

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
}
