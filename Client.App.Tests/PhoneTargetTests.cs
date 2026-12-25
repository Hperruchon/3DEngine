using System.Numerics;
using Design.Contracts;
using Client.App;
using Client.App.Ui;

namespace Client.App.Tests;

// ADR-0221 (phase R47, TASK-0531): on a phone the units of the window are the points of Android (dp), and each control of
// the home screen, the ring and the pad is at least 48 units in each direction, so at least 48 dp. The layout rule of
// ADR-0113 holds for the interface of a phone at the sizes in points of the S23 Ultra and of the emulator of the pipeline.
// The desktop keeps 44 units. ADR-0221 names this file in its enforced-by field.
[Collection(DearImGui.Collection)]
public sealed class PhoneTargetTests
{
    // ADR-0221 item 1: the S23 Ultra (1440 by 3088 pixels at 3.75) and the emulator (1080 by 2253 at 2.625) in points, in
    // portrait and in landscape, and the smallest phone of ADR-0113 item 1.
    public static TheoryData<int, int> Sizes => new()
    {
        { 384, 823 }, { 411, 858 }, { 823, 384 }, { 858, 411 }, { 360, 640 },
    };

    // ADR-0221 item 1: SDL gives pixels on Android (R-0059), so the scale of the user interface is the scale of the display.
    [Theory]
    [InlineData(1440, 3088, 1440, 3088, 3.75f, 3.75f)]
    [InlineData(1080, 2253, 1080, 2253, 2.625f, 2.625f)]
    [InlineData(384, 823, 1440, 3088, 3.75f, 1f)]
    [InlineData(1440, 3088, 1440, 3088, 1f, 1f)]
    [InlineData(1440, 3088, 1440, 3088, float.NaN, 1f)]
    [InlineData(0, 0, 0, 0, 3.75f, 1f)]
    public void The_Scale_Of_The_User_Interface_Is_The_Scale_Of_The_Display_When_SDL_Gives_Pixels(int width, int height, int pixelWidth, int pixelHeight, float display, float scale)
        => Assert.Equal(scale, PhoneMeasure.UiScale(width, height, pixelWidth, pixelHeight, display));

    // ADR-0221 item 2: a control of a phone is 48 units high (the text of 26 and two frame paddings of 11); the desktop keeps 44.
    [Fact]
    public void A_Control_Of_A_Phone_Is_48_Units_High_And_Of_The_Desktop_44()
    {
        using (var phone = new WindowUi(string.Empty, Document.Millimetre, phone: true))
        {
            Assert.Equal(WindowUi.PhoneControlHeight, WindowUi.FontSize + (2f * phone.StyleSizes().FramePadding.Y));
            Assert.Equal(48f, phone.LeastControlHeight);
            Assert.Equal(48f, phone.TargetSize);
            Assert.Equal(WindowUi.RowDensity.ForTouch, phone.Density);
        }

        using var desktop = new WindowUi(string.Empty, Document.Millimetre);
        Assert.Equal(WindowUi.MinimumControlHeight, WindowUi.FontSize + (2f * desktop.StyleSizes().FramePadding.Y));
        Assert.Equal(44f, desktop.LeastControlHeight);
        Assert.Equal(44f, desktop.TargetSize);
    }

    // ADR-0221 item 3: the atlas draws each letter at the pixels of the display, and a text keeps its size in units.
    [Fact]
    public void The_Atlas_Of_A_Phone_Draws_The_Letters_At_The_Pixels_Of_The_Display()
    {
        float width;
        long atlas;
        using (var desktop = new WindowUi(string.Empty, Document.Millimetre))
        {
            width = desktop.TextWidths("Open project...").Sans;
            var (w, h, _) = desktop.FontAtlas();
            atlas = (long)w * h;
        }

        using var phone = new WindowUi(string.Empty, Document.Millimetre, phone: true, fontDensity: 3.75f);
        Assert.Equal(width, phone.TextWidths("Open project...").Sans, 1f);
        var (pw, ph, _) = phone.FontAtlas();
        Assert.True((long)pw * ph >= 8 * atlas, $"The atlas of the phone is {pw} by {ph} pixels, and the atlas of the desktop {atlas} pixels.");
        Assert.True(pw <= 8192 && ph <= 8192, $"The atlas of the phone is {pw} by {ph} pixels.");
    }

    // ADR-0221 item 2 and ADR-0113 item 1: at each size of a phone and in each state, each control of a phone stays in the
    // display and free for a tap.
    [Theory]
    [MemberData(nameof(Sizes))]
    public void Each_Control_Of_A_Phone_Stays_In_The_Display_And_Free_For_A_Tap(int width, int height)
    {
        var faults = new List<string>();
        foreach (var state in Enum.GetValues<ResponsiveLayoutTests.State>())
            faults.AddRange(ResponsiveLayoutTests.Faults(width, height, state, phone: true).Select(fault => $"{width}x{height} {state}: {fault}"));
        Assert.True(faults.Count == 0, string.Join(Environment.NewLine, faults));
    }

    // ADR-0221 item 2 (the acceptance of row R47): each control of the home screen, each target of a tool of the ring and each
    // field and key of the pad is at least 48 units wide and high on a phone.
    [Theory]
    [MemberData(nameof(Sizes))]
    public void Each_Target_Of_The_Home_Screen_The_Ring_And_The_Pad_Is_At_Least_48_Units(int width, int height)
    {
        var small = new List<string>();
        var counts = new Dictionary<ResponsiveLayoutTests.State, int>();
        foreach (var state in new[] { ResponsiveLayoutTests.State.Home, ResponsiveLayoutTests.State.Nothing, ResponsiveLayoutTests.State.Body, ResponsiveLayoutTests.State.Face, ResponsiveLayoutTests.State.Pad })
        {
            _ = ResponsiveLayoutTests.Faults(width, height, state, phone: true, inspect: ui =>
            {
                var targets = ui.ItemRectangles.Where(item => Target(item.Key)).Select(item => (item.Key, item.Value)).ToList();
                foreach (var label in ui.RingLabels.Where(label => !ui.HiddenTools.Contains(label)))
                {
                    if (ui.RingTarget(label) is { } ring)
                        targets.Add(($"ring {label}", ring));
                }

                counts[state] = targets.Count;
                foreach (var (name, r) in targets)
                {
                    if (r.Z - r.X < WindowUi.PhoneControlHeight - 0.5f || r.W - r.Y < WindowUi.PhoneControlHeight - 0.5f)
                        small.Add($"{width}x{height} {state}: {name} is {r.Z - r.X:0.#} by {r.W - r.Y:0.#} units");
                }
            });
        }

        // Each state shows targets of its kind: the home screen its entries, the pad its keys, and a body its ring. Row B2.7 (TASK-0672): with
        // nothing selected no ring shows, and the controls are in the bars.
        Assert.All(counts.Where(count => count.Key != ResponsiveLayoutTests.State.Nothing), count => Assert.True(count.Value >= 3, $"{width}x{height} {count.Key}: {count.Value} targets."));
        Assert.True(small.Count == 0, string.Join(Environment.NewLine, small));
    }

    // The controls of the home screen, the anchors and the pad, by the names of their items.
    private static bool Target(string name)
        => name is WindowUi.OpenProjectLabel or WindowUi.ImportStlLabel or WindowUi.NewPartLabel or WindowUi.FrameLabel or WindowUi.StartLabel
            || name.StartsWith("Recent:", StringComparison.Ordinal)
            || name.StartsWith(WindowUi.PadName + " ", StringComparison.Ordinal);
}
