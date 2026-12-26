using System.Numerics;
using Client.App.Ui;
using Client.Core.Input;
using Design.Contracts;

namespace Client.App.Tests;

// Row B2.10 (TASK-0677): the message of a file and the question before the change of a project, over each page.
[Collection(DearImGui.Collection)]
public sealed class FileMessagesTests
{
    private static void Step(AppWindow ui, Vector2 display, params InputSample[] samples)
    {
        ui.Route(samples);
        ui.Frame(1f / 60f, display, Vector2.One, []);
    }

    public static TheoryData<float, float> Displays => new() { { 1440, 900 }, { 384, 823 } };

    [Theory]
    [MemberData(nameof(Displays))]
    public void A_Message_Of_A_File_Has_Its_Way_On_And_Its_Way_Out(float width, float height)
    {
        var display = new Vector2(width, height);
        using var ui = new AppWindow(Document.Millimetre);
        ui.Pieces.FileMessages.Show(("E-FILE-READ", "Le fichier ne se lit pas."), project: true);
        Step(ui, display);
        Step(ui, display);
        Assert.True(ui.Pieces.FileMessages.Waits);
        BarHand.Press(ui, FileMessages.OtherItem, samples => Step(ui, display, samples));
        Assert.Contains(new OpenProjectAction(), ui.TakeActions());

        ui.Pieces.FileMessages.Show(("E-FILE-READ", "Le fichier ne se lit pas."));
        Step(ui, display);
        Assert.True(ui.Pieces.FileMessages.TakeEscape());
        Assert.False(ui.Pieces.FileMessages.Waits);
        Assert.False(ui.Pieces.FileMessages.TakeEscape());
    }

    [Theory]
    [MemberData(nameof(Displays))]
    public void The_Question_Gives_Each_Answer(float width, float height)
    {
        var display = new Vector2(width, height);
        using var ui = new AppWindow(Document.Millimetre);
        string[][] questions = [[], [.. Enumerable.Range(1, 30).Select(number => $"lampe-Bras du support {number}.stl")]];
        foreach (var (answer, replaces) in Enum.GetValues<ChangeAnswer>().SelectMany(answer => questions.Select(files => (answer, files))))
        {
            ui.Pieces.FileMessages.Ask(true, replaces);
            Step(ui, display);
            Step(ui, display);
            var place = ui.ItemRectangle(FileMessages.AnswerItem(answer)) ?? throw new InvalidOperationException($"No {answer}.");
            Assert.True(place.Y >= 0 && place.W <= height && place.X >= 0 && place.Z <= width && place.W - place.Y >= 44, $"{answer} at {place}");
            BarHand.Press(ui, FileMessages.AnswerItem(answer), samples => Step(ui, display, samples));
            Assert.NotEmpty(ui.TakeActions());
            ui.Pieces.FileMessages.Ask(false);
            Step(ui, display);
        }
    }
}
