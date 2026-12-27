using System.Globalization;
using System.Numerics;
using Client.App.Ui;
using Client.Core.Input;
using Client.Vulkan;
using Design.Contracts.Joints;
using Design.Contracts.Mechanics;
using Design.Core.Commands;
using Design.Core.Mechanics;
using Design.Core.Queries;

namespace Client.App.Tests;

// Row S3.7 (TASK-1682, screens.md 2.2 and 2.4): the motor, the springs and the transmission of a joint, with the mouse on the PC and by touch on the phone.
[Collection(DearImGui.Collection)]
public sealed class DriveToolTests
{
    private const string Main = "Drive main", Back = "Drive back";

    // Each kind with its joint, its default sizes and what one turn of the motor gives, calculated by hand: q = G z + g0.
    public static TheoryData<string, string, double, double, double> Kinds => new()
    {
        { "screw", "slider", 8, 0, -8 }, { "rack", "slider", 20, 0, 62.8318530718 }, { "worm", "pivot", 1, 30, -12 }, { "gear", "pivot", 20, 40, -180 }, { "belt", "pivot", 20, 40, 180 },
    };

    // The numbers of the record are those of the query, and the sizes come back from them, in the two senses.
    [Theory]
    [MemberData(nameof(Kinds))]
    public void Each_Kind_Has_Its_Joint_And_The_Numbers_Of_The_One_Formula(string kind, string joint, double first, double second, double perTurn)
    {
        Assert.Contains(kind, TransmissionKinds.For(joint));
        foreach (var opposite in new[] { false, true })
        {
            var numbers = TransmissionKinds.Of(kind, first, second, opposite)!;
            var record = new TransmissionRecord(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), numbers.Top, numbers.Bottom, numbers.Lead);
            var moved = record.Lead is { } lead ? Read(lead) : 360 * Read(record.RatioTop!) / Read(record.RatioBottom!);
            Assert.Equal(opposite ? -perTurn : perTurn, moved, 6);
            Assert.Equal(moved, TransmissionKinds.PerTurn(kind, first, second, opposite), 6);
            Assert.Equal((first, second, opposite), TransmissionKinds.Sizes(kind, record));
        }

        Assert.Null(TransmissionKinds.Of(kind, 0, second, false));
        Assert.Equal(kind is "worm" or "gear", TransmissionKinds.Of(kind, 1.5, 30, false) is null);
        static double Read(string text) => double.Parse(text, CultureInfo.InvariantCulture);
    }

    public static TheoryData<uint, uint, bool> Sizes => new() { { 1440, 900, false }, { 384, 823, true }, { 360, 640, true } };

    [Theory]
    [MemberData(nameof(Sizes))]
    public void A_Joint_Gets_Its_Transmission_And_A_Loss_With_No_Value_Is_Not_Verified(uint width, uint height, bool phone) => TestLanguage.In("fr", () =>
    {
        using var screen = Open(width, height, phone, JointRecord.Pivot, "transmission");
        foreach (var kind in TransmissionKinds.For(JointRecord.Pivot))
        {
            Press(screen, DriveTool.KindItem(kind));
            Keys(screen, string.Empty);
            Settle(screen);
            Assert.Equal(MechanicsWords.NotVerified, Shown(screen).Transmission!.Word);
            Assert.Contains(MechanicsWords.NoEfficiency, Shown(screen).Transmission!.Reasons);
            Press(screen, Main);
        }

        // An empty pad is no number. It is not the number 0, which says « no play ».
        screen.Press(Back);
        Press(screen, DriveTool.ValueItem("turnPlay"));
        Keys(screen, string.Empty);
        Assert.NotNull(screen.Ui.Pieces.NumberPad.Pad);
        Keys(screen, "0");
        foreach (var (key, number) in new[] { ("eta", "90"), ("etaBack", "80") })
        {
            // A new value moves the rows below it, so the next press waits for the new list.
            Settle(screen);
            Press(screen, DriveTool.ValueItem(key));
            Keys(screen, number);
        }

        Settle(screen);
        Assert.Equal((MechanicsWords.Depends, "80"), (Shown(screen).Transmission!.Word, Shown(screen).Transmission!.Values.Single(value => value.Key == "etaBack").Value));
        Assert.All(Shown(screen).Transmission!.Values, value => Assert.Equal("supposed", value.State));
        Press(screen, DriveTool.RemoveItem);
        Settle(screen);
        Assert.Null(Shown(screen).Transmission);
        screen.Do(new UndoAction());
        Settle(screen);
        Assert.NotNull(Shown(screen).Transmission);
    });

    [Theory]
    [MemberData(nameof(Sizes))]
    public void A_Motor_And_A_Spring_Keep_The_Numbers_Of_The_Person(uint width, uint height, bool phone) => TestLanguage.In("fr", () =>
    {
        using var screen = Open(width, height, phone, JointRecord.Pivot, "motor");
        TypeMotor(screen, "6");
        var motor = Shown(screen).Motor!;
        Assert.Equal(MechanicsWords.NotVerified, motor.Word);
        Assert.Contains(MechanicsWords.NoExactModel, motor.Reasons);
        Assert.Contains(MechanicsWords.NoVoltage, motor.Reasons);
        Assert.Equal(("2", "N.m", "6 V"), motor.Values.Where(value => value.Key == "stallTorque").Select(value => (value.Value, value.Unit, value.Condition)).Single());
        Assert.DoesNotContain(motor.Values, value => value.Key is "stallAmps" or "freeAmps");
        Press(screen, DriveTool.SenseItem);
        Settle(screen);
        Assert.True(Shown(screen).Motor!.Motor.Reverse);

        // Another motor takes the place, and Undo gives the numbers of the first one back.
        Press(screen, Main);
        TypeMotor(screen, "7");
        Assert.Equal("Force et vitesse remplacées. Annuler les ramène.", screen.Line.Text);
        screen.Do(new UndoAction());
        Settle(screen);
        Assert.Equal("6 V", Shown(screen).Motor!.Values.Single(value => value.Key == "stallTorque").Condition);

        Press(screen, Back);
        Press(screen, DriveTool.AddSpringItem);
        Keys(screen, "1.5");
        Settle(screen);
        var spring = Shown(screen).Springs.Single();
        Assert.Equal((MechanicsWords.Depends, "1.5"), (spring.Word, spring.Values.Single(value => value.Key == "turnStiffness").Value));
        Press(screen, DriveTool.FreeItem);
        Keys(screen, "30");
        Settle(screen);
        Assert.Equal("30", Shown(screen).Springs.Single().Spring.FreePlace);
    });

    // The person types a whole motor, and the calculation gives its word. A value that is not there is named, and never invented.
    [Theory]
    [InlineData(1440, 900, false, "0.4", null, "Bon. Les moteurs suivent les ordres.")]
    [InlineData(360, 640, true, "0.4", null, "Bon. Les moteurs suivent les ordres.")]
    [InlineData(360, 640, true, "0.00001", null, "Refusé. Le moteur de Roue ne suit pas son ordre.")]
    [InlineData(360, 640, true, "0.4", "rotorInertia", "Pas vérifié. Il manque dans la fiche du moteur de Roue : inertie du rotor.")]
    [InlineData(1440, 900, false, "0.4", "Drive model", "Pas vérifié. Il manque dans la fiche du moteur de Roue : modèle exact.")]
    [InlineData(360, 640, true, "0.4", "Drive spread", "Ça dépend. Une valeur de la fiche d’un moteur")]
    [InlineData(360, 640, true, "0.00005", null, "Ça dépend. Pour Roue, la réponse change avec une valeur qui n’est pas connue exactement.")]
    public void A_Typed_Motor_Gets_Its_Word(int width, int height, bool phone, string stall, string? missing, string sentence) => TestLanguage.In("fr", () => TypeWhole((uint)width, (uint)height, phone, stall, missing, sentence, null));

    [VulkanImageFact]
    public void A_Typed_Motor_Has_Its_Pictures() => TestLanguage.In("fr", () =>
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        foreach (var (width, height, phone) in ((uint, uint, bool)[])[(1440, 900, false), (360, 640, true)])
            TypeWhole(width, height, phone, "0.4", null, "Bon.", device);
    });

    private static void TypeWhole(uint width, uint height, bool phone, string stall, string? missing, string sentence, GraphicsDevice? device)
    {
        using var screen = MotionCardTests.Machine(width, height, phone, out var wheel, out _);
        var joint = screen.Query<JointsInfo>(new GetJointsQuery()).Joints.Single();
        screen.Actions.Select(wheel);
        screen.Ui.Pieces.JointControls.Show(new JointShown(wheel, joint.Id, JointRecord.Pivot, JointValue.None));
        screen.Press(SpaceBar.SpaceItem(Space.Assemble));
        screen.Ui.Pieces.DriveTool.Toggle("motor");
        Settle(screen);
        Press(screen, Main);
        Press(screen, Main);
        if (missing != DriveTool.ModelItem)
        {
            Press(screen, DriveTool.ModelItem);
            screen.Frames(4);
            screen.Frame(new TextSample("ST-3215", 0));
            screen.Frames(2);
        }

        Press(screen, DriveTool.OriginItem);
        foreach (var (item, number) in new[] { (DriveTool.VoltsItem, "7.4"), (DriveTool.SpreadItem, "5") }.Concat(new[] { ("stallTorque", stall), ("stallAmps", "3"), ("freeSpeed", "750"), ("freeAmps", "0.1"), ("ratedTorque", "0.3"),
            ("gearRatio", "1"), ("gearLimit", "100"), ("rotorInertia", "1"), ("holdFriction", "0"), ("slideFriction", "0"), ("play", "0.1") }.Where(value => value.Item1 != missing).Select(value => (DriveTool.ValueItem(value.Item1), value.Item2))).Where(value => value.Item1 != missing))
        {
            Press(screen, item);
            Keys(screen, number);
        }

        Look("typed");
        Press(screen, Main);
        Settle(screen);
        Look("motor");
        Press(screen, Back);
        screen.Press(SpaceBar.SpaceItem(Space.Animate));
        Settle(screen);
        screen.SettleMotion();
        screen.Press(PlayBar.RunItem);
        screen.SettleMotion();
        Look("motion");
        Assert.StartsWith(sentence, screen.Motion.Card!.Sentence.Replace('\u00a0', ' '));

        void Look(string state)
        {
            if (device is not null)
                screen.Picture(device, $"whole-{state}");
        }
    }

    // The pictures of the row: each state on each size.
    [VulkanImageFact]
    public void Each_State_Has_Its_Picture() => TestLanguage.In("fr", () =>
    {
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
        foreach (var (width, height, phone) in ((uint, uint, bool)[])[(1440, 900, false), (384, 823, true), (360, 640, true)])
        {
            using var screen = Open(width, height, phone, JointRecord.Slider, "motor");
            screen.Picture(device, "drive-1-motors");
            Press(screen, Main);
            screen.Picture(device, "drive-2-typed");
            Press(screen, DriveTool.VoltsItem);
            screen.Picture(device, "drive-3-pad");
            Keys(screen, "6");
            foreach (var key in new[] { "stallTorque", "freeSpeed" })
            {
                Press(screen, DriveTool.ValueItem(key));
                Keys(screen, "2");
            }

            Press(screen, Main);
            Settle(screen);
            screen.Picture(device, "drive-4-motor");
            Press(screen, Back);
            screen.Picture(device, "drive-5-joint");
            Press(screen, DriveTool.TransmissionItem);
            screen.Picture(device, "drive-6-kinds");
            Press(screen, DriveTool.KindItem("screw"));
            screen.Picture(device, "drive-7-size");
            Keys(screen, string.Empty);
            Settle(screen);
            screen.Picture(device, "drive-8-transmission");
            Press(screen, Back);
            Press(screen, DriveTool.AddSpringItem);
            Keys(screen, "3");
            Settle(screen);
            screen.Picture(device, "drive-9-spring");
            Press(screen, Back);
            screen.Picture(device, "drive-a-all");
        }
    });

    internal static StartScreen Open(uint width, uint height, bool phone, string kind, string command)
    {
        var screen = new StartScreen(phone);
        screen.Size(width, height);
        var (parent, child) = (Box(100, 100, 20), Box(60, 20, 20));
        var joint = screen.Sent(new AddJointCommand
        {
            Kind = kind, ParentBodyId = parent, ParentFeatureId = parent, ParentElement = "+z", ChildBodyId = child, ChildFeatureId = child, ChildElement = "-z", Cos = kind == JointRecord.Pivot ? 1 : null, Sin = kind == JointRecord.Pivot ? 0 : null, Distance = kind == JointRecord.Slider ? 0 : null,
        }, "jointId");
        screen.Actions.Select(child);
        screen.Ui.Pieces.JointControls.Show(new JointShown(child, joint, kind, JointValue.None));
        screen.Press(SpaceBar.SpaceItem(Space.Assemble));
        screen.Ui.Pieces.DriveTool.Toggle(command);
        Settle(screen);
        return screen;

        Guid Box(double x, double y, double z) => screen.Sent(new CreateBoxCommand { SizeX = x, SizeY = y, SizeZ = z }, "bodyId");
    }

    private static void TypeMotor(StartScreen screen, string volts)
    {
        Press(screen, Main);
        foreach (var (item, number) in new[] { (DriveTool.VoltsItem, volts), (DriveTool.ValueItem("stallTorque"), "2"), (DriveTool.ValueItem("freeSpeed"), "100") })
        {
            Press(screen, item);
            Keys(screen, number);
        }

        Press(screen, Main);
        Settle(screen);
    }

    internal static void Keys(StartScreen screen, string number)
    {
        foreach (var key in number)
            screen.Press(NumberPad.Item(key.ToString()));
        screen.Press(NumberPad.Item("Apply"));
        screen.Frames(3);
    }

    private static DriveTool.State Shown(StartScreen screen) => screen.Ui.Pieces.DriveTool.Shown;

    // The finger moves the list until the row is in sight, then up again for a row above.
    internal static void Press(StartScreen screen, string item, ToolLines? column = null)
    {
        // An answer that comes between the look and the tap moves the rows of the card.
        for (var i = 0; i < 4000 && (column is null ? Shown(screen).Running : screen.Ui.Pieces.FloorTool.Shown.Running); i++)
        {
            Thread.Sleep(5);
            screen.Frame();
        }

        for (var i = 0; i < 40 && screen.Ui.ItemRectangle(item) is null && (column ?? screen.Ui.Pieces.DriveTool.Column).Box is { } box; i++)
        {
            var (at, step) = (new Vector2(box.X + 60f, (box.Y + box.W) / 2f), i < 16 ? 40f : -40f);
            foreach (var (phase, up) in new[] { (PointerPhase.Down, -step), (PointerPhase.Move, 0f), (PointerPhase.Move, step), (PointerPhase.Up, step) })
                screen.Finger(phase, at - new Vector2(0f, up));
            screen.Frames(2);
        }

        // Each target of the card has 48 units on a phone, and 30 on a PC.
        var least = Theme.Small(new Vector2(screen.Width, screen.Height)) ? Theme.Finger : Theme.Pointer;
        Assert.All(screen.Ui.ItemRectangles.Where(shown => shown.Key.StartsWith(column is null ? "Drive " : "Balance ", StringComparison.Ordinal)),
            shown => Assert.True(shown.Value.Z - shown.Value.X >= least - 1f && shown.Value.W - shown.Value.Y >= least - 1f, $"{item}: {shown}"));
        screen.Press(item);
    }

    // The queries run off the thread of the frame.
    internal static void Settle(StartScreen screen)
    {
        screen.Frames(2);
        for (var i = 0; i < 4000 && Shown(screen).Running; i++)
        {
            Thread.Sleep(5);
            screen.Frame();
        }

        Assert.False(Shown(screen).Running || Shown(screen).Stopped);
        screen.Frames(2);
    }
}
