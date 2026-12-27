using Design.Api.Http;
using Design.Contracts;
using Design.Contracts.Images;
using Design.Contracts.Sketch;
using Design.Core.Assets;
using Design.Core.Commands;
using Design.Core.Geometry;
using Client.Core.Input;
using Client.Core.Models;
using Client.App;
using Client.Desktop;

namespace Client.App.Tests;

// ADR-0046 items 2 to 4 (TASK-0153), with no GPU: the quad and the pixel of an image on its datum,
// the place of a file, each refusal of a place, the taps of a calibration, and the projection of
// the session with one upload for each asset.
public sealed class ImageActionsTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "3de-image-actions-" + Guid.NewGuid().ToString("N"));

    public ImageActionsTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string Picture(string name, int width, int height)
    {
        var path = Path.Combine(_folder, name);
        Png.Write(path, width, height, new byte[width * height * 4]);
        return path;
    }

    // ADR-0046 item 4: during a calibration a tap is a pixel of the image, a third tap is kept out,
    // and a tap with no calibration goes to the selection.
    [Fact]
    public async Task Two_Taps_And_A_Distance_Calibrate_The_Image()
    {
        using var host = new DesignHost(new InProcessMeshBackend());
        var actions = new ImageActions(host.Session, new AssetStore(Path.Combine(_folder, "store")));
        actions.Place(Picture("plan.png", 100, 50), Datums.XY.Id);
        var image = Assert.Single(await host.Session.Read((document, _) => document.Images.ToList()));
        var camera = new Camera { Target = (50, 25, 0), Distance = 200, YawDegrees = 0, PitchDegrees = 0 };

        var free = actions.Tap(camera, 100, 100, 800, 600, [image]);
        actions.StartCalibration(image.Id);
        var first = actions.Tap(camera, 300, 300, 800, 600, [image]);
        var second = actions.Tap(camera, 500, 300, 800, 600, [image]);
        var third = actions.Tap(camera, 600, 100, 800, 600, [image]);
        var points = actions.Points.ToList();
        actions.Calibrate(40);

        Assert.False(free);
        Assert.True(first && second && third);
        Assert.Equal(2, points.Count);
        Assert.Equal(points[0].Y, points[1].Y, 9);
        var expected = 40 / Math.Abs(points[1].X - points[0].X);
        var calibrated = Assert.Single(await host.Session.Read((document, _) => document.Images.ToList()));
        Assert.Equal(expected, calibrated.Scale, 12);
        Assert.Null(actions.Calibrating);
        Assert.StartsWith("Calibrated: ", actions.Message);

        actions.Calibrate(40);
        Assert.Equal("First touch two points of the image.", actions.Message);
    }

    // ADR-0046 item 2: the projection reads the live images and each event, uploads each asset one
    // time, gives a quad only for an asset that it uploaded, and warns one time for an asset that
    // is not a PNG file.
    [Fact]
    public async Task The_Projection_Uploads_Each_Asset_One_Time_And_Follows_Undo()
    {
        using var host = new DesignHost(new InProcessMeshBackend());
        var store = new AssetStore(Path.Combine(_folder, "store"));
        var actions = new ImageActions(host.Session, store);
        actions.Place(Picture("plan.png", 8, 8), Datums.XY.Id);
        using var images = new SessionImages(new HostedSession(host), store);
        actions.Place(Picture("plan.png", 8, 8), Datums.XZ.Id);
        var (text, _, _) = await store.Put(new MemoryStream("not a picture"u8.ToArray()));
        Assert.Equal(CommandStatus.Applied, (await host.Session.Apply(new PlaceImageCommand { Asset = text!, DatumId = Datums.YZ.Id, Width = 2, Height = 2 })).Status);

        var uploads = new List<string>();
        images.Apply((asset, _) => uploads.Add(asset));
        images.Apply((asset, _) => uploads.Add(asset));
        var live = images.Live.Count;
        var quads = images.Quads();
        await host.Session.Apply(new UndoCommand());
        await host.Session.Apply(new UndoCommand());
        images.Apply((asset, _) => uploads.Add(asset));

        Assert.Equal(3, live);
        Assert.Single(uploads);
        Assert.Equal(2, quads.Count);
        Assert.All(quads, quad => Assert.Equal(uploads[0], quad.ImageId));
        Assert.Single(images.Live);
        Assert.Single(images.Quads());
    }
}
