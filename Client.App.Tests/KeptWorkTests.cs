using System.Numerics;
using Design.Contracts;
using Client.App.Ui;
using Client.Core.Input;
using Client.Vulkan;

namespace Client.App.Tests;

// Row P0.502 (TASK-0665, ADR-0205 item 4): the start screen offers the work that is not saved, on the reference phone.
[Collection(DearImGui.Collection)]
public sealed class KeptWorkTests
{
    internal static readonly Vector2 Phone = new(384, 823);

    internal static WindowUi Window(string language)
    {
        WindowUi? ui = null;
        TestLanguage.In(language, () => ui = new WindowUi(string.Empty, Document.Millimetre, phone: true));
        return ui!;
    }

    internal static UiDrawData Step(WindowUi ui, params InputSample[] frame)
    {
        ui.Route(frame);
        return ui.Frame(1f / 60f, Phone, Vector2.One, [], null, new DocumentLine(null, null));
    }

    internal static void Tap(WindowUi ui, Vector4 box)
    {
        var (x, y) = ((box.X + box.Z) / 2, (box.Y + box.W) / 2);
        Step(ui, new PointerSample(DeviceKind.Touch, 1, 3, x, y, 1, PointerButtons.None, KeyModifiers.None, PointerPhase.Down, 0));
        Step(ui, new PointerSample(DeviceKind.Touch, 1, 3, x, y, 1, PointerButtons.None, KeyModifiers.None, PointerPhase.Up, 0));
        Step(ui);
        Step(ui);
    }

    private static IEnumerable<KeyValuePair<string, Vector4>> Drawn(WindowUi ui) => ui.ItemRectangles.Where(item => item.Key.StartsWith(nameof(KeptWork), StringComparison.Ordinal));

    [Fact]
    public void A_Touch_Opens_The_Work_And_A_Delete_Asks_First()
    {
        using var ui = Window("fr");
        var kept = ui.Pieces.KeptWork;
        KeptFile[] files = [new("a.3de", "shelf.3de", new DateTime(2026, 12, 25, 14, 3, 0)), new("b.3de", null, new DateTime(2026, 12, 24, 9, 12, 0))];
        kept.Show(files);
        ui.Pieces.StartSheet.Show([], projects: true);
        Step(ui);
        Step(ui);
        Assert.All(Drawn(ui), item => Assert.True(item.Value.W - item.Value.Y >= 48f && item.Value.X >= 8f && item.Value.Z <= Phone.X - 8f, $"{item}"));

        Tap(ui, ui.ItemRectangles[KeptWork.Open + "b.3de"]);
        Assert.Equal([new OpenKeptAction("b.3de")], ui.TakeActions());

        // A second touch at the same place, as after a slow answer, deletes nothing.
        var cross = ui.ItemRectangles[KeptWork.DeleteButton + "a.3de"];
        Tap(ui, cross);
        Assert.True(ui.ItemRectangles.ContainsKey(KeptWork.Confirm + "a.3de"));
        Tap(ui, cross);
        Assert.Empty(ui.TakeActions());
        if (ui.ItemRectangles.TryGetValue(KeptWork.Keep + "a.3de", out var keep))
            Tap(ui, keep);
        Tap(ui, ui.ItemRectangles[KeptWork.DeleteButton + "a.3de"]);
        Assert.Empty(ui.TakeActions());
        Tap(ui, ui.ItemRectangles[KeptWork.Confirm + "a.3de"]);
        Assert.Equal([new DeleteKeptAction("a.3de")], ui.TakeActions());

        // The sheet shows one row at a time, so the room to draw stays, and « Voir les autres » goes round.
        (ui.Pieces.StartSheet.Empty, ui.Pieces.StartSheet.InHand) = (true, true);
        kept.Show([.. Enumerable.Range(0, 3).Select(at => new KeptFile($"{at}.3de", null, default))]);
        for (var page = 0; page < 4; page++)
        {
            Step(ui);
            Step(ui);
            Assert.Equal([$"{KeptWork.Open}{page % 3}.3de"],
                Drawn(ui).Select(item => item.Key).Where(key => key.StartsWith(KeptWork.Open, StringComparison.Ordinal)));
            Assert.All(Drawn(ui), item => Assert.True(item.Value.W <= Phone.Y - 16f, $"{item}"));
            Tap(ui, ui.ItemRectangles[KeptWork.More]);
        }

        kept.Show([]);
        Step(ui);
        Assert.Empty(Drawn(ui));
    }
}
