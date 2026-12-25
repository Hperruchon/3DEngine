using Design.Contracts;
using Design.Contracts.Images;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Assets;
using Design.Core.Commands;
using Client.Core.Imaging;
using Client.Core.Input;
using Client.Core.Models;
using Client.Core.Picking;

namespace Client.App;

// ADR-0046 items 3 and 4: the commands of the window of the images. A place reads a PNG file,
// decodes it for its width and its height, puts its bytes in the store, and sends PlaceImage with
// the name that the store gives. A calibration takes two taps on the image, each as a pixel of the
// image, and then a real distance, and sends CalibrateImage. The desktop changes nothing itself.
internal sealed class ImageActions(DocumentSession session, AssetStore? store)
{
    private readonly List<(double X, double Y)> _points = [];

    // The image of the calibration, or null.
    public Guid? Calibrating { get; private set; }

    // The pixels of the taps of the calibration, at most two.
    public IReadOnlyList<(double X, double Y)> Points => _points;

    // The result of the last action, or null.
    public string? Message { get; private set; }

    // ADR-0047 item 3: the image of the proposal and the vertices of its contour in pixels, or null.
    public (Guid Image, IReadOnlyList<(double X, double Y)> Pixels)? Proposal { get; private set; }

    // ADR-0047 items 1 and 3: the contour of the largest region of the image, from the bytes of its asset.
    public void Propose(Guid image, IReadOnlyCollection<ImageRecord> live)
    {
        Proposal = null;
        if (live.FirstOrDefault(candidate => candidate.Id == image) is not { } record)
        {
            Message = WindowTexts.Say("image.not-live");
            return;
        }

        if (store is null)
        {
            Message = WindowTexts.Say("image.no-store");
            return;
        }

        var (content, error) = store.Read(record.Asset).GetAwaiter().GetResult();
        if (content is null)
        {
            Message = ReasonTexts.Line(error);
            return;
        }

        try
        {
            var picture = PngReader.Read(content);
            Proposal = Client.Core.Vision.ContourProposal.Propose(picture.Width, picture.Height, picture.Rgba, out var reason) is { } pixels
                ? (image, pixels)
                : null;
            Message = reason switch
            {
                Client.Core.Vision.ContourProposal.NoRegion => WindowTexts.Say("image.no-contour"),
                Client.Core.Vision.ContourProposal.NotSimple => WindowTexts.Say("image.contour-crosses"),
                _ => reason,
            };
        }
        catch (InvalidDataException ex)
        {
            Message = WindowTexts.Say("image.unreadable", ex.Message);
        }
    }

    public void Reject()
    {
        (Proposal, Message) = (null, null);
    }

    // ADR-0047 item 4: a new sketch on the datum of the image, a point at each vertex and a line along each
    // side, with the commands that exist. The sketch and its datum, or null with the reason in Message.
    public (Guid Sketch, Guid Datum)? Accept(IReadOnlyCollection<ImageRecord> live)
    {
        if (Proposal is not { } proposal || live.FirstOrDefault(candidate => candidate.Id == proposal.Image) is not { } image)
        {
            (Proposal, Message) = (null, WindowTexts.Say("image.no-proposal"));
            return null;
        }

        // Finding V73 of the codebase review of 2026-11-01 (TASK-0162): an accept that stops after its first
        // command says which items exist and how many steps of undo remove them (ADR-0047 item 4).
        string Stopped(string refused, int points, int lines)
            => WindowTexts.Say("image.accept-stopped", refused, points, proposal.Pixels.Count, lines, 1 + points + lines);

        Proposal = null;
        var created = session.Apply(new CreateSketchCommand { DatumId = image.DatumId }).GetAwaiter().GetResult();
        if (!created.Outputs.TryGet<Guid>("sketchId", out var sketch))
        {
            Message = Rejected(created) ?? WindowTexts.Say("image.no-id");
            return null;
        }

        var points = new List<Guid>();
        foreach (var pixel in proposal.Pixels)
        {
            var (u, v) = ImagePlacement.At(image, pixel);
            var point = session.Apply(new AddSketchPointCommand { SketchId = sketch, X = u, Y = v }).GetAwaiter().GetResult();
            if (!point.Outputs.TryGet<Guid>("pointId", out var id))
            {
                Message = Stopped(Rejected(point) ?? WindowTexts.Say("image.no-point-id"), points.Count, 0);
                return (sketch, image.DatumId);
            }

            points.Add(id);
        }

        for (var i = 0; i < points.Count; i++)
        {
            var line = session.Apply(new AddSketchLineCommand { SketchId = sketch, StartPointId = points[i], EndPointId = points[(i + 1) % points.Count] })
                .GetAwaiter().GetResult();
            if (Rejected(line) is { } refused)
            {
                Message = Stopped(refused, points.Count, i);
                return (sketch, image.DatumId);
            }
        }

        Message = WindowTexts.Say("image.accepted", points.Count);
        return (sketch, image.DatumId);
    }

    private static string? Rejected(CommandResult result)
        => result.Status == CommandStatus.Applied ? null : ReasonTexts.Line(result.Error);

    // ADR-0047 item 3: the sides of the proposal in pixels of the window, for the overlay.
    public IReadOnlyList<SketchOverlay.Stroke> ProposalLines(IReadOnlyCollection<ImageRecord> live, Camera camera, double width, double height)
    {
        if (Proposal is not { } proposal || live.FirstOrDefault(candidate => candidate.Id == proposal.Image) is not { } image)
            return [];
        var pixels = proposal.Pixels
            .Select(pixel => SketchOverlay.Pixel(image.DatumId, camera, width, height, ImagePlacement.At(image, pixel)))
            .ToList();
        var lines = new List<SketchOverlay.Stroke>();
        for (var i = 0; i < pixels.Count; i++)
        {
            if (pixels[i] is { } a && pixels[(i + 1) % pixels.Count] is { } b)
                lines.Add(new SketchOverlay.Stroke(a, b, SketchOverlay.Mark.Selected));
        }

        return lines;
    }

    public void Place(string path, Guid datum)
    {
        Message = PlaceFile(path.Trim().Trim('"'), datum);
    }

    private string PlaceFile(string path, Guid datum)
    {
        if (store is null)
            return WindowTexts.Say("image.no-store");
        if (path.Length == 0 || !File.Exists(path))
            return WindowTexts.Say("image.no-file", path);
        if (new FileInfo(path).Length > AssetStore.MaximumBytes)
            return WindowTexts.Say("image.too-large", AssetStore.MaximumBytes);

        byte[] bytes;
        PngPicture picture;
        try
        {
            bytes = File.ReadAllBytes(path);
            picture = PngReader.Read(bytes);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            return WindowTexts.Say("image.unreadable", ex.Message);
        }

        var (name, _, error) = store.Put(new MemoryStream(bytes)).GetAwaiter().GetResult();
        if (name is null)
            return ReasonTexts.Line(error);

        var result = session.Apply(new PlaceImageCommand { Asset = name, DatumId = datum, Width = picture.Width, Height = picture.Height })
            .GetAwaiter().GetResult();
        return result.Status == CommandStatus.Applied
            ? WindowTexts.Say("image.placed", Path.GetFileName(path), picture.Width, picture.Height, Datums.Find(datum)?.Name)
            : ReasonTexts.Line(result.Error);
    }

    public void StartCalibration(Guid image)
    {
        (Calibrating, Message) = (image, null);
        _points.Clear();
    }

    public void Cancel()
    {
        (Calibrating, Message) = (null, null);
        _points.Clear();
    }

    // ADR-0046 item 4: the point intents of a tap, a select in the mode Scene and a point in the mode
    // Sketch. Finding V70 of the codebase review of 2026-11-01 (TASK-0162): until TASK-0162 the desktop
    // gave only a select to the calibration, so with an active sketch the taps went to the sketch tool.
    public bool Tap(Intent intent, Camera camera, double width, double height, IReadOnlyCollection<ImageRecord> live)
        => intent switch
        {
            SelectIntent select => Tap(camera, select.X, select.Y, width, height, live),
            SketchPointIntent point => Tap(camera, point.X, point.Y, width, height, live),
            _ => false,
        };

    // A tap of the scene during a calibration: the pixel of the image under it, on the plane of
    // the datum of the image. True when the calibration takes the tap, so the selection does not.
    public bool Tap(Camera camera, double x, double y, double width, double height, IReadOnlyCollection<ImageRecord> live)
    {
        if (Calibrating is not { } id)
            return false;
        if (live.FirstOrDefault(image => image.Id == id) is not { } image || Datums.Find(image.DatumId) is not { } datum)
        {
            Cancel();
            return false;
        }

        if (_points.Count == 2 || width <= 0 || height <= 0)
            return true;
        var (u, v) = ((datum.U.X, datum.U.Y, datum.U.Z), (datum.V.X, datum.V.Y, datum.V.Z));
        if (Picker.OnPlane(Picker.RayThrough(camera, x, y, width, height), (0.0, 0.0, 0.0), u, v) is { } at)
            _points.Add(ImagePlacement.Pixel(image, at));
        return true;
    }

    public void Calibrate(double distance)
    {
        if (Calibrating is not { } id || _points.Count != 2)
        {
            Message = WindowTexts.Say("image.two-taps");
            return;
        }

        var result = session.Apply(new CalibrateImageCommand
        {
            ImageId = id, X1 = _points[0].X, Y1 = _points[0].Y, X2 = _points[1].X, Y2 = _points[1].Y, Distance = distance,
        }).GetAwaiter().GetResult();
        // Finding V71 of the codebase review of 2026-11-01 (TASK-0162): the desktop kept the two points of a
        // refused calibration, so each next tap went nowhere. The next two taps are the points again.
        if (result.Status != CommandStatus.Applied)
        {
            _points.Clear();
            Message = WindowTexts.Say("image.again", ReasonTexts.Line(result.Error));
            return;
        }

        Cancel();
        Message = result.Outputs.TryGet<double>("scale", out var scale)
            ? WindowTexts.Say("image.calibrated-scale", WindowTexts.Number(scale.ToString("G6", System.Globalization.CultureInfo.InvariantCulture)))
            : WindowTexts.Say("image.calibrated");
    }
}
