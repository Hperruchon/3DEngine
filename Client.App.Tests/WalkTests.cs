using System.Globalization;
using System.Numerics;
using Client.App.Ui;
using Client.Core.Models;
using Client.Vulkan;
using Design.Contracts.Joints;
using Design.Contracts.Mechanics;
using Design.Core.Commands;
using Design.Core.Mechanics;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Mechanics;
using Design.Values;
using static Client.App.Tests.OrdersToolTests;

namespace Client.App.Tests;

// Row S7.15 (TASK-0834): the motion of a machine on its floor, its numbers, the marks of its feet and two kept runs.
[Collection(DearImGui.Collection)]
public sealed class WalkTests
{
    public static TheoryData<uint, uint, bool> Sizes => new() { { 1440, 900, false }, { 384, 823, true }, { 360, 640, true } };

    // The block slides down its slope: « Jouer » asks, and then the bar shows the calculated motion with its marks. Two kept runs stay for the comparison. The project does not change.
    // The other sizes are in the test of the pictures, because each run takes about one second.
    [Fact]
    public void The_Window_Plays_The_Walk_And_Keeps_Two_Runs() => TestLanguage.In("fr", () => Play(384, 823, true, null));

    private static void Play(uint width, uint height, bool phone, GraphicsDevice? device)
    {
        using var screen = Machine(width, height, phone, out var block, out var orders);
        var (steps, pieces) = (screen.Log().Count, screen.Ui.Pieces);
        Press(screen, PlayBar.RunItem);
        screen.SettleMotion();
        pieces.PlayBar.Rewind();
        Settle(screen);
        var card = screen.Motion.Card!;
        Assert.StartsWith("Se déplace de 5", card.Rows[0].Text);
        Assert.Contains("Le moteur le plus chargé donne", card.Rows[0].Text);
        Look("answer");
        Assert.False(MotionCardTests.Crosses(screen.Ui.ItemRectangle(nameof(AnswerCard))!.Value, screen.Around(block)), $"{width}: the card {screen.Ui.ItemRectangle(nameof(AnswerCard))} hides the block {screen.Around(block)}.");

        var rail = screen.Ui.ItemRectangle(PlayBar.RailItem)!.Value;
        screen.Tap(new Vector2(rail.X + ((rail.Z - rail.X) * 0.7f), (rail.Y + rail.W) / 2f));
        Settle(screen);
        Assert.InRange(pieces.PlayBar.Time, 0.06, 0.08);
        Assert.Equal((1, 1, 0), (pieces.FloorMarks.Drawn.Feet, pieces.FloorMarks.Drawn.Arrows, pieces.FloorMarks.Played.InAir));
        Assert.Single(pieces.FloorMarks.Played.Slips);
        Look("plays");
        Assert.Equal(steps, screen.Log().Count);
        if (width != 384)
            return;

        Keep("Garder l’essai", 1);
        Change(0.4);
        Keep("Garder l’essai", 2);
        Look("kept");
        if (device is not null)
            return;
        Change(0.42);
        Keep("Remplacer le plus ancien", 2);

        // The two runs are files beside the project, so they are there after an open.
        var folder = Directory.CreateTempSubdirectory("walk-").FullName;
        screen.Session.Results.MoveTo(folder);
        Assert.Equal(2, Directory.GetFiles(folder, "trial-*.json").Select(file => ResultText.Read(File.ReadAllBytes(file))).Count(result => result is not null && WalkCard.Has(result.Answer)));
        Directory.Delete(folder, recursive: true);

        void Change(double lean)
        {
            screen.Send(orders with { CommandId = Guid.NewGuid(), WeightX = lean });
            screen.SettleMotion();
            Settle(screen);
            Press(screen, PlayBar.RunItem);
            screen.SettleMotion();
            pieces.PlayBar.Rewind();
            Settle(screen);
        }

        void Keep(string label, int count)
        {
            var foot = screen.Motion.Card!.Foot;
            Assert.True(foot.Count > 0 && foot[^1].Label == label, $"{label}: {string.Join(", ", foot.Select(button => button.Label))}, {screen.Motion.Card.Sentence} {string.Join(" / ", screen.Motion.Card.Rows.Select(row => row.Text))}");
            // A low window shows the card folded.
            if (!pieces.AnswerCard.ItemRectangles.ContainsKey(AnswerCard.FootItem(foot.Count - 1)))
                Tap(AnswerCard.FoldButton);
            Tap(AnswerCard.FootItem(foot.Count - 1));
            Assert.DoesNotContain(screen.Motion.Card!.Foot, button => button.Action is KeepRunAction);
            Assert.Equal(count, screen.Motion.Card.Rows[1].Text.Split('\n').Count(line => line.StartsWith("Essai gardé", StringComparison.Ordinal)));

            // Row S6.1: the project has the name of each kept trial, and no name of a run that the third one replaced.
            Settle(screen);
            Assert.True(screen.Line.Text is null, screen.Line.Text);
            Assert.Equal(count, screen.Query<Design.Core.Queries.MotionTrialsInfo>(new Design.Core.Queries.GetMotionTrialsQuery()).Trials.Count);
            Assert.Equal(count, pieces.OrdersTool.Program.State.Trials.Count(trial => pieces.OrdersTool.Program.State.Kept.Contains(trial.ResultKey)));
            Assert.False(pieces.OrdersTool.Program.MayKeep);
        }

        void Tap(string item)
        {
            var place = pieces.AnswerCard.ItemRectangles[item];
            screen.Tap(new Vector2(place.X + place.Z, place.Y + place.W) / 2f);
            Settle(screen);
        }

        void Look(string state)
        {
            if (device is not null)
                screen.Picture(device, $"walk-{state}");
            var box = screen.Ui.ItemRectangle(nameof(AnswerCard))!.Value;
            Assert.True(box.X >= 0 && box.Y >= 0 && box.Z <= width && box.W <= height, $"{state}: the card {box} is outside the window.");
            Assert.False(MotionCardTests.Crosses(box, screen.Ui.ItemRectangle(PlayBar.RunItem)!.Value), $"{state}: the card {box} hides the key.");
        }
    }

    // A block of 200 g that nobody holds. Its weight leans by 0.41 and its friction is 0.31, so it slides. Its motor turns an arm around the mass centre of this arm.
    private static StartScreen Machine(uint width, uint height, bool phone, out Guid block, out SetMotionCommand orders)
    {
        var screen = new StartScreen(phone);
        screen.Size(width, height);
        screen.Send(new SetFloorCommand { Height = 0, NormalX = 0, NormalY = 0, NormalZ = 1, Surface = "steel" });
        var pair = screen.Sent(new AddDataSheetCommand { Sheet = screen.Query<LibraryInfo>(new GetLibraryQuery()).Sheets.Single(one => one.Key == "pla+steel").Text }, "sheetId");
        foreach (var (key, value) in new[] { ("bounce", "0"), ("friction", "0.31") })
            screen.Send(new SetDataValueCommand { SheetId = pair, Key = key, Value = value, Low = value, High = value, Unit = "1", State = "measured", Source = "Written for the test." });
        block = Box("Bloc", (80, 60, 20), 10, "200");
        var arm = Box("Bras", (60, 10, 10), 25, "20");
        var pivot = screen.Sent(new AddJointCommand { Kind = JointRecord.Pivot, ParentBodyId = block, ParentFeatureId = block, ParentElement = "+z", ChildBodyId = arm, AsPlaced = true }, "jointId");
        screen.Send(new AddMotorCommand { JointId = pivot, SheetId = screen.Sent(new AddDataSheetCommand { Sheet = MotionCardTests.Servo }, "sheetId") });
        var motion = new AddMotionCommand
        {
            MotionName = "Marche", HeldBodyIds = "", WeightX = 0.41, WeightY = 0, WeightZ = -1, AllowedGap = 1, AllowedTurn = "1",
            Orders = $$"""[{"do":"moveTo","axis":"joint:{{pivot}}","to":"3","unit":"deg","in":"0.1"}]""",
        };
        orders = new SetMotionCommand
        {
            MotionId = screen.Sent(motion, "motionId"), MotionName = motion.MotionName, HeldBodyIds = "", WeightX = 0.41, WeightY = 0, WeightZ = -1, AllowedGap = 1, AllowedTurn = "1", Orders = motion.Orders,
        };
        screen.Press(SpaceBar.SpaceItem(Space.Animate));
        Settle(screen);
        screen.Do(new FrameAction());
        Settle(screen);
        screen.SettleMotion();
        return screen;

        Guid Box(string name, (double X, double Y, double Z) size, double height, string mass)
        {
            var body = screen.Sent(new CreateBoxCommand { SizeX = size.X, SizeY = size.Y, SizeZ = size.Z }, "bodyId");
            screen.Send(new RenameBodyCommand { BodyId = body, NewName = name });
            screen.Send(new PlaceBodyCommand { BodyId = body, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 0, Dy = 0, Dz = height });
            screen.Send(new SetBodyMaterialCommand { BodyId = body, Filling = "full" });
            screen.Send(new SetBodyMassCommand { BodyId = body, Mass = mass, MassLow = mass, MassHigh = mass, State = "measured", Source = "Written for the test." });
            screen.Send(new SetContactShapeCommand { BodyId = body, Kind = ContactShapeRecord.Faces, Surface = "pla" });
            return body;
        }
    }
}
