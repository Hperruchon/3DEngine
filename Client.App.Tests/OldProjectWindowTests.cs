using System.Numerics;
using Client.App.Ui;
using Client.Vulkan;
using Design.Core.Assets;

namespace Client.App.Tests;

// Row B2.15 (TASK-0683): each kept old project opens in the new window, on the PC and on the reference phone. OldProjectTests of
// Design.Tests holds the design itself; this test holds what the person sees.
[Collection(DearImGui.Collection)]
public sealed class OldProjectWindowTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("old-project-window-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static readonly string Projects = Path.Combine(HomeStateCollectionTests.RepositoryRoot(), "testdata", "projects");

    public static TheoryData<string, bool> Each()
    {
        var data = new TheoryData<string, bool>();
        foreach (var file in Directory.GetFiles(Projects, "*.3de").Order(StringComparer.Ordinal))
        {
            data.Add(Path.GetFileNameWithoutExtension(file), false);
            data.Add(Path.GetFileNameWithoutExtension(file), true);
        }

        return data;
    }

    private StartScreen Opened(string project, bool phone) => OpenedAt(_folder, project, phone);

    internal static StartScreen OpenedAt(string folder, string project, bool phone, string language = "fr")
    {
        var copy = Path.Combine(folder, $"{project}-{phone}.3de");
        File.Copy(Path.Combine(Projects, project + ".3de"), copy, overwrite: true);
        var assets = new AssetBytes();
        foreach (var stl in Directory.GetFiles(Path.Combine(Projects, "..", "stl"), "*.stl"))
            assets.Add(File.ReadAllBytes(stl));
        var screen = new StartScreen(phone, copy, assets, language);
        if (screen.Live.FirstOrDefault(body => body.Visible) is { } first)
        {
            var boxes = screen.Live.Where(body => body.Visible).Select(body => screen.Box(body.Id)).ToList();
            var (width, height) = (screen.Width, screen.Height);
            screen.Camera.Frame((boxes.Min(box => box.Min.X), boxes.Min(box => box.Min.Y), boxes.Min(box => box.Min.Z)), (boxes.Max(box => box.Max.X), boxes.Max(box => box.Max.Y), boxes.Max(box => box.Max.Z)), (float)width / height, screen.Ui.FreePart());
            screen.Actions.Select(first.Id);
        }

        screen.Frames(3);
        return screen;
    }

    // The project has its steps, the first screen of an empty project does not show, the log does not change, and the fold and the bars
    // of a selected part are on the display.
    [Theory]
    [MemberData(nameof(Each))]
    public void A_Kept_Project_Opens(string project, bool phone)
    {
        using var screen = Opened(project, phone);
        var steps = screen.Log().Count;
        Assert.True(steps > 0, $"{project} is empty.");
        Assert.False(screen.Start.Shown, $"{project}: the first screen of an empty project covers the parts.");
        if (screen.Actions.Selection is { } selected)
        {
            screen.Press(PartFold.OpenItem);
            Assert.True(screen.Ui.Pieces.PartFold.Open, $"{project}: the fold of {selected} does not open.");
        }

        foreach (var box in screen.Ui.FixedRectangles.Concat(screen.Ui.PanelRectangles).Concat(screen.Ui.Pieces.PartFold.Box is { } fold ? [fold] : Array.Empty<Vector4>()))
            Assert.True(box.X >= 0f && box.Y >= 0f && box.Z <= screen.Width && box.W <= screen.Height, $"{project}: {box} leaves the display.");
        Assert.Equal(steps, screen.Log().Count);
    }

    [VulkanImageFact]
    public void The_Pictures_Of_Two_Old_Projects()
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        foreach (var phone in new[] { false, true })
        {
            foreach (var project in new[] { "bookcase", "lamp" })
            {
                using var screen = Opened(project, phone);
                screen.Picture(device, $"old-{project}");
                screen.Press(PartFold.OpenItem);
                screen.Picture(device, $"old-{project}-fold");
            }
        }
    }
}
