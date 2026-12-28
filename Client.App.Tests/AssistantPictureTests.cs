using Client.App.Ui;
using Client.Core.Imaging;
using Client.Core.Models;
using Client.Desktop;
using Client.Vulkan;
using Design.Core.Commands;

namespace Client.App.Tests;

// Row B16.12 (TASK-1763), case ACC-P1: what the picture for the assistant shows.
[Collection(DearImGui.Collection)]
public sealed class AssistantPictureTests
{
    private const int Width = 800, Height = 600;

    // The expected numbers come from the box, 100 x 50 x 20: from the front its shape is 100 to 20, and from the right 50 to 20.
    [VulkanImageFact]
    public Task The_Front_Of_A_Box_Has_Its_Proportions_And_A_Proposal_Is_In_Amber() => AcceptConsequenceTests.Hosted(async surface =>
    {
        var messagesBefore = GraphicsDevice.ValidationMessageCount;
        var desk = new HostedSession(surface.Host);
        var light = new ViewPicture.Shown(SunLight.Photo);
        using (var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true))
        {
            byte[] Around(FlatView? view, ViewPicture.Shown shown) => PngReader.Read(ViewPicture.Around(device, desk, null, (Width, Height), shown, view)).Rgba;

            await surface.Host.Session.Apply(new CreateBoxCommand { SizeX = 100, SizeY = 50, SizeZ = 20 });
            var front = Around(FlatView.Front, light);
            foreach (var (view, long_) in new[] { (FlatView.Front, 100), (FlatView.Right, 50) })
            {
                var (width, height) = Extent(view == FlatView.Front ? front : Around(view, light));
                Assert.InRange(height, 40, Height);
                // One pixel more or less on each of the two sides.
                Assert.InRange(width, (height - 2) * long_ / 20.0 - 2, (height + 2) * long_ / 20.0 + 2);
            }

            Assert.Equal(0, Amber(front));
            // The proposed box is outside the present one, so the picture also makes place for it.
            var id = await AcceptConsequenceTests.PostProposal(surface, "{\"summary\":\"A second box\",\"commands\":[{\"name\":\"CreateBox\",\"schemaVersion\":1,\"parameters\":{\"sizeX\":300,\"sizeY\":10,\"sizeZ\":10}}]}");
            var card = desk.Preview(id) ?? throw new InvalidOperationException("No preview.");
            var both = Around(FlatView.Front, light with { Proposal = card });
            Assert.True(Amber(both) > 100, $"{Amber(both)} amber pixels.");
            var columns = Enumerable.Range(0, Width * Height).Where(at => IsAmber(both, at * 4)).Select(at => at % Width).ToList();
            Assert.InRange(columns.Min(), 1, Width / 2);
            Assert.InRange(columns.Max(), Width / 2, Width - 2);
        }

        Assert.Equal(messagesBefore, GraphicsDevice.ValidationMessageCount);
    });

    // The sides of the shape in the middle: the run of pixels, from the middle, that are not the background of their own line or column.
    private static (int Width, int Height) Extent(byte[] rgba)
    {
        int Run(Func<int, int> at, int count)
        {
            int first = count / 2, last = count / 2;
            while (first > 0 && Near(rgba, at(first - 1), at(count / 2)))
                first--;
            while (last < count - 1 && Near(rgba, at(last + 1), at(count / 2)))
                last++;
            return last - first + 1;
        }

        return (Run(x => (Height / 2 * Width + x) * 4, Width), Run(y => (y * Width + Width / 2) * 4, Height));
    }

    private static bool Near(byte[] rgba, int a, int b) => Enumerable.Range(0, 3).All(channel => Math.Abs(rgba[a + channel] - rgba[b + channel]) < 24);

    private static int Amber(byte[] rgba) => Enumerable.Range(0, Width * Height).Count(at => IsAmber(rgba, at * 4));

    private static bool IsAmber(byte[] rgba, int at) => rgba[at] > 150 && rgba[at] - rgba[at + 2] > 80 && rgba[at + 1] < rgba[at] && rgba[at + 1] > rgba[at + 2];
}
