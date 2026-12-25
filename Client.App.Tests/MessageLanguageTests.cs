using System.Numerics;
using Client.App.Ui;
using Client.Desktop;
using Client.Vulkan;
using Design.Api.Http;
using Design.Contracts;
using Design.Core;
using Vortice.Vulkan;

namespace Client.App.Tests;

// Row P0.278 (TASK-1204): the messages, the reasons and the steps in French and in English, on the PC and on the phone. No text is cut; the window of a file grows with its text.
[Collection(DearImGui.Collection)]
public sealed class MessageLanguageTests
{
    private const string Joint = "Joint";
    private const string Selected = "Selected";
    private const string File = "File";
    private const string Pad = "Pad";
    private const string Applying = "Applying";
    private static readonly ProposalCard Card = new(Guid.Parse("00000000-0000-0000-0000-0000000000c1"), "Support", ["CreateBox"], Applying: true);
    private static readonly LiveBody Body = new(Guid.Parse("00000000-0000-0000-0000-0000000000a1"), "Extrude", "Support", true);

    // The message of a scene in the language of the test.
    private static string Text(string scene) => scene switch
    {
        Joint => JointArm.MeshFirstMessage,
        Selected => ReasonTexts.Line(DiagnosticCodes.SketchProfileInvalid, "The profile of the sketch is not one closed contour, so it does not extrude."),
        Applying => AcceptHold.Text,
        File => ProjectFiles.FailureText("support.3de", "The file cannot be held."),
        _ => ReasonTexts.Line(DiagnosticCodes.GeomInvalidParam, "The distance of the extrude must be a finite number that is greater than zero."),
    };

    private static UiDrawData Frames(WindowUi ui, string scene, int width, int height)
    {
        ui.ShowStatus(new SessionStatus(7, false, StepTexts.StepName("SetSketchConstraintValue"), true));
        if (scene == File)
            ui.ShowMessage((DiagnosticCodes.IoLoadFailed, Text(scene)), project: true);
        IReadOnlyList<HistoryStep> history = scene == Selected ? [new HistoryStep(Guid.NewGuid(), "Subtract", HistorySteps.KindText("Subtract"), "correct", null, HistoryTap.None)] : [];
        var data = UiDrawData.Empty;
        for (var frame = 0; frame < 5; frame++)
        {
            data = ui.Frame(1f / 60f, new Vector2(width, height), Vector2.One, [Body], scene is Selected or Pad or Applying ? Body.Id : null,
                new DocumentLine("support.3de", scene is Joint or Selected or Applying ? Text(scene) : null), ringCentre: new Vector2(width / 2f, height / 3f), ringBody: 40f, history: history, proposals: scene == Applying ? [Card] : null);
            if (scene == Pad && frame == 0)
            {
                ui.OpenDistancePad(Body.Id, 12);
                ui.EndPad(Text(scene));
            }
        }

        return data;
    }

    [Theory]
    [InlineData("fr", 1440, 900, false)]
    [InlineData("en", 1440, 900, false)]
    [InlineData("fr", 384, 823, true)]
    [InlineData("en", 384, 823, true)]
    public void No_Message_Is_Cut(string language, int width, int height, bool phone) => TestLanguage.In(language, () =>
    {
        foreach (var scene in new[] { Joint, Selected, Applying })
        {
            using var ui = new WindowUi(string.Empty, Document.Millimetre, phone);
            Frames(ui, scene, width, height);
            var place = ui.ItemRectangle(WindowUi.DocumentMessageLabel) ?? throw new InvalidOperationException($"{scene}: no message.");
            var lines = MathF.Ceiling(ui.TextWidths(Text(scene)).Sans / (place.Z - place.X));
            Assert.True(place.W - place.Y >= lines * 14f && place.Z <= width && place.W <= height, $"{language}, {scene}: the message of {lines} lines has {place} at {width} x {height}.");
        }

        // The keys of the pad are under a message with its lines, and the last one is on the display.
        using var pad = new WindowUi(string.Empty, Document.Millimetre, phone);
        Frames(pad, Pad, width, height);
        var (field, first, apply) = (Place(pad, "distance"), Place(pad, "7"), Place(pad, "Apply"));
        var textLines = MathF.Ceiling(pad.TextWidths(Text(Pad)).Sans / (field.Z - field.X));
        Assert.True(first.Y - field.W >= (textLines + 1f) * 14f && apply.W <= height, $"{language}: the pad has {field}, {first} and {apply} for {textLines} lines at {width} x {height}.");
    });

    private static Vector4 Place(WindowUi ui, string label) => ui.ItemRectangle(WindowUi.PadItem(label)) ?? throw new InvalidOperationException($"The pad has no {label}.");

    // The step beside the button of the undo shows on the PC. Each one fits there in each language.
    [Theory]
    [InlineData("fr")]
    [InlineData("en")]
    public void No_Step_Is_Cut(string language) => TestLanguage.In(language, () =>
    {
        using var ui = new WindowUi(string.Empty, Document.Millimetre, false);
        foreach (var name in Design.Core.Hosting.HandlerCatalog.CommandHandlers().Select(handler => handler.CommandName))
        {
            var width = ui.TextWidths($"{WindowUi.UndoStepWord} {StepTexts.StepName(name)}").Sans;
            Assert.True(width <= 1440f * WindowUi.UndoStepShare, $"{language}: the step of {name} has a width of {width}.");
        }
    });

    [VulkanImageFact]
    public void The_Messages_Show_In_Each_Language()
    {
        foreach (var scene in new[] { Joint, Selected, File, Pad, Applying })
        {
            var frenchText = string.Empty;
            TestLanguage.In("fr", () => frenchText = Text(scene));
            Assert.NotEqual(Text(scene), frenchText);
            foreach (var (width, height, phone) in new[] { (1440, 900, false), (384, 823, true) })
            {
                var (french, english) = (Picture("fr", scene, width, height, phone), Picture("en", scene, width, height, phone));
                Assert.False(french.AsSpan().SequenceEqual(english), $"{scene} has one picture for two languages at {width} x {height}.");
            }
        }
    }

    private static byte[] Picture(string language, string name, int width, int height, bool phone)
    {
        byte[] pixels = [];
        TestLanguage.In(language, () =>
        {
            using var ui = new WindowUi(string.Empty, Document.Millimetre, phone);
            using var host = new DesignHost(new Design.Geometry.Manifold.ManifoldGeometryBackend());
            var scene = SessionScene.Create();
            var camera = scene.Cameras[0];
            using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
            using var target = new OffscreenTarget(device, new VkExtent2D((uint)width, (uint)height));
            using var renderer = new SceneRenderer(device, target.RenderPass, new HostedSession(host));
            using var panelRenderer = new UiRenderer(device, target.RenderPass);
            var (atlasWidth, atlasHeight, rgba) = ui.FontAtlas();
            ui.SetFontTexture(panelRenderer.CreateTexture(atlasWidth, atlasHeight, rgba));
            renderer.Update(scene, camera, (float)width / height);
            var data = Frames(ui, name, width, height);
            pixels = target.Render((commandBuffer, framebuffer, frameExtent) =>
                renderer.Record(commandBuffer, framebuffer, frameExtent, scene, camera, overlay => panelRenderer.Record(overlay, frameExtent, data, 0), null));
        });
        var folder = Environment.GetEnvironmentVariable("IMAGE_TEST_OUTPUT") is { Length: > 0 } output ? output : Path.Combine(AppContext.BaseDirectory, "pictures");
        Directory.CreateDirectory(folder);
        Png.Write(Path.Combine(folder, $"message-{name.ToLowerInvariant()}-{language}-{width}x{height}.png"), width, height, pixels);
        return pixels;
    }
}
