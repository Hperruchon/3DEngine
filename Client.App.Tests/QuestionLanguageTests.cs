using System.Globalization;
using System.Numerics;
using Client.App.Ui;
using Client.Desktop;
using Client.Vulkan;
using Design.Api.Http;
using Vortice.Vulkan;

namespace Client.App.Tests;

// ADR-0800 (row P0.277, TASK-1603): the question before a change of project is the first screen whose texts are in the language
// files. It draws them in French and in English, on the PC and on the phone, and no text is cut.
[Collection(DearImGui.Collection)]
public sealed class QuestionLanguageTests
{
    [VulkanImageFact]
    public void The_Question_Shows_Each_Complete_Text_In_Each_Language()
    {
        var messagesBefore = GraphicsDevice.ValidationMessageCount;
        foreach (var (width, height, phone) in new[] { (1440, 900, false), (360, 640, true) })
        {
            var french = Picture("fr", width, height, phone);
            var english = Picture("en", width, height, phone);
            Assert.False(french.AsSpan().SequenceEqual(english), $"The question has one picture for two languages at {width} x {height}.");
        }

        Assert.Equal(messagesBefore, GraphicsDevice.ValidationMessageCount);
    }

    [Fact]
    public void The_Setting_Of_The_Language_Gives_The_Language_Of_The_Window()
    {
        var before = CultureInfo.CurrentUICulture;
        var folder = Path.Combine(Path.GetTempPath(), $"language-{Guid.NewGuid():N}");
        string[] Arguments(string language) =>
        [
            "--port", "0",
            $"--{DesktopSurface.DocumentFolderSetting}={Path.Combine(folder, "documents")}",
            $"--{DesktopSurface.UnsavedFolderSetting}={Path.Combine(folder, "unsaved")}",
            $"--Design:AssetFolder={Path.Combine(folder, "assets")}",
            $"--{DesktopSurface.LanguageSetting}={language}",
        ];
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr-FR");
            var (refused, code, message) = DesktopSurface.Start(Arguments("de"));
            Assert.Null(refused);
            Assert.Equal(DesktopSurface.ExitSettingInvalid, code);
            Assert.Contains(DesktopSurface.LanguageSetting, message);
            Assert.Equal("fr-FR", CultureInfo.CurrentUICulture.Name);

            var (surface, _, reason) = DesktopSurface.Start(Arguments("en"));
            Assert.True(surface is not null, reason);
            using (surface.Session)
            using (surface)
                Assert.Equal("en", CultureInfo.CurrentUICulture.Name);
        }
        finally
        {
            CultureInfo.CurrentUICulture = before;
            if (Directory.Exists(folder))
                Directory.Delete(folder, recursive: true);
        }
    }

    private static byte[] Picture(string language, int width, int height, bool phone)
    {
        using var ui = InLanguage(language, phone);
        ui.Pieces.FileMessages.Ask(true);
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
        var data = UiDrawData.Empty;
        for (var frame = 0; frame < 3; frame++)
            data = ui.Frame(1f / 60f, new Vector2(width, height), Vector2.One, renderer.LiveBodies);

        var texts = WindowTexts.Of(CultureInfo.GetCultureInfo(language));
        foreach (var (key, answer) in new[] { ("unsaved.save-as", ChangeAnswer.SaveAs), ("unsaved.continue", ChangeAnswer.Discard), ("unsaved.back", ChangeAnswer.Cancel) })
        {
            var button = ui.ItemRectangle(FileMessages.AnswerItem(answer)) ?? throw new InvalidOperationException($"No answer {answer}.");
            Assert.True(ui.TextWidths(texts.Get(key)).Sans <= button.Z - button.X - 24f, $"{language}: \"{texts.Get(key)}\" is cut at {width} x {height}.");
            Assert.InRange(button.W, 0f, height);
        }

        // The title is on one line of the window, which has the width of its answers.
        var row = ui.ItemRectangle(FileMessages.AnswerItem(ChangeAnswer.Cancel))!.Value;
        Assert.True(ui.TextWidths(texts.Get("unsaved.title")).Sans <= row.Z - row.X, $"{language}: the title is cut at {width} x {height}.");

        var pixels = target.Render((commandBuffer, framebuffer, frameExtent) =>
            renderer.Record(commandBuffer, framebuffer, frameExtent, scene, camera, overlay => panelRenderer.Record(overlay, frameExtent, data, 0), null));
        var folder = Environment.GetEnvironmentVariable("IMAGE_TEST_OUTPUT") is { Length: > 0 } output ? output : Path.Combine(AppContext.BaseDirectory, "pictures");
        Directory.CreateDirectory(folder);
        Png.Write(Path.Combine(folder, $"question-{language}-{width}x{height}.png"), width, height, pixels);
        return pixels;
    }

    private static WindowUi InLanguage(string language, bool phone)
    {
        var before = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
        try
        {
            return new WindowUi(string.Empty, Design.Contracts.Document.Millimetre, phone);
        }
        finally
        {
            CultureInfo.CurrentUICulture = before;
        }
    }
}
