using System.Globalization;
using Design.Contracts;
using Design.Contracts.Fits;
using Design.Contracts.Joints;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Hosting;
using Design.Core.Queries;
using Design.Values;

namespace Client.App;

// Row B5.3 (TASK-0685, screens.md 2.2, « Card of the lid »): one value that the person types.
internal enum LidField
{
    Length,
    Width,
    Thickness,
    Lip,
    Groove,
    Opening,
    RimDepth,
    Gap,
}

// What the person chose. An extra is the difference between a typed size of the lid and the size that the box gives it.
internal sealed record LidChoice(string Kind, bool Held = false, double Thickness = 2.4, double Lip = 2.4, double Groove = 1.6, double Opening = 110,
    double LengthExtra = 0, double WidthExtra = 0, double RimDepth = 5, double? RimGap = null, double? LipRise = null);

// Row B5.3: the box in the hand, its lid as the document has it, and the commands that make a choice true. Along is the longer side of the
// space, and Across is the shorter one, so a lid slides along the box and a hinge is behind it.
internal sealed partial record LidPlan
{
    public const double NewWall = 1.6, SlideGap = 0.12, SlopeRoom = 0.25, HingeRoom = 10, LeastAngle = 10, MostAngle = 180;

    // The hinge of the row B5.8: a round 1.75 filament has no place here, so the pin is a rod of 3 mm.
    private const double PinDiameter = 3, PinLength = 30, KnuckleDiameter = 7, KnuckleWidth = 8, PinGap = 0.5;

    // The catch of the row B5.5, and the room of its finger notch.
    private const double HookLength = 2, ArmLength = 55, ArmWidth = 5.6, SlitWidth = 1.6, NotchLength = 3.2, NotchDepth = 1.4, BumpHeight = 1, BumpCrest = 0.4;
    private const double LeastWall = 1.2, FingerRoom = 26.4, FingerHalf = 10;

    private const double Same = 0.000001;

    // The live handle of the box, and the name of each step that the commands name.
    public required Guid Body { get; init; }
    public Guid Box { get; init; }
    public Guid Hollow { get; init; }

    // The step that made the face at the rim: the box, when its walls go inwards.
    private Guid RimStep { get; init; }

    // A sentence when the body cannot take a lid.
    public string? Refusal { get; init; }

    // The box in its own frame: the space between the walls, and the outside before the cut.
    public double[] Inside { get; init; } = [0, 0, 0];
    public double[] Outside { get; init; } = [0, 0, 0];
    public double Rim { get; init; }
    public double Wall { get; init; }
    public int Open { get; init; } = 2;
    public int OpenSign { get; init; } = 1;
    public int Along { get; init; }
    public BodyPlacement Steps { get; init; } = BodyPlacement.Identity;
    public BodyPlacement Placement { get; init; } = BodyPlacement.Identity;

    // The lid of the document: its cut, its step, its live body, its choice, and what holds it.
    public Guid? Cut { get; init; }
    public Guid? LidMade { get; init; }
    public Guid? Lid { get; init; }
    public LidChoice? Loaded { get; init; }
    public JointRecord? Joint { get; init; }
    public Guid? Pin { get; init; }
    public BodyPlacement LidPlacement { get; init; } = BodyPlacement.Identity;
    private int WaySign { get; init; } = 1;
    private double WallExtra { get; init; }
    private double HeightExtra { get; init; } = SlideGap;
    private IReadOnlyDictionary<string, double> Values { get; init; } = new Dictionary<string, double>();
    private string? Gap { get; init; }
    private IReadOnlyList<Guid> Fits { get; init; } = [];
    private IReadOnlyList<Guid> Held { get; init; } = [];

    private int Across => 3 - Open - Along;

    public LidChoice Start => Loaded ?? new LidChoice(CutForLidCommand.Slide);

    // The lid is open when its joint is not at the place of the start.
    public bool Opened => Joint?.Value is { } value && (Math.Abs(value.Distance) > Same || value.Cos < 1 - Same);

    // The width of the groove, and the size that the box gives to the lid.
    public double Slot(LidChoice choice) => Inside[Across] + (2 * choice.Groove);

    public double WallOf(LidChoice choice) => Loaded?.Kind == CutForLidCommand.Slide ? choice.Groove + WallExtra : Math.Max(Wall, choice.Groove + NewWall);

    // How much the first lid that slides makes the box higher: the groove, and the rim above it.
    public static double Rise(LidChoice choice) => choice.Thickness + choice.Lip + (choice.LipRise is { } rise ? SlopeRoom + rise : SlideGap);

    public (double Length, double Width) Given(LidChoice choice)
    {
        if (choice.Kind != CutForLidCommand.Slide)
            return (Outside[Along], Outside[Across]);
        var slot = Slot(choice);
        var gap = FitTable.Range(Gap == FitRecord.SlideFine ? FitTable.SlideFine : FitTable.Wide, slot) is { } range ? (range.Minimum + range.Maximum) / 2 : 0;
        return (Inside[Along] + WallOf(choice) + choice.Groove, slot - gap);
    }

    public double Value(LidChoice choice, LidField field) => field switch
    {
        LidField.Length => Given(choice).Length + choice.LengthExtra,
        LidField.Width => Given(choice).Width + choice.WidthExtra,
        LidField.Thickness => choice.Thickness,
        LidField.Lip => choice.Lip,
        LidField.Groove => choice.Groove,
        LidField.RimDepth => choice.RimDepth,
        LidField.Gap => RimGapOf(choice) ?? 0,
        _ => choice.Opening,
    };

    public LidChoice With(LidChoice choice, LidField field, double value) => field switch
    {
        LidField.Length => choice with { LengthExtra = value - Given(choice).Length },
        LidField.Width => choice with { WidthExtra = value - Given(choice).Width },
        LidField.Thickness => choice with { Thickness = value },
        LidField.Lip => choice with { Lip = value },
        LidField.Groove => choice with { Groove = value, LipRise = choice.LipRise + value - choice.Groove },
        LidField.RimDepth => choice with { RimDepth = value },
        LidField.Gap => choice with { RimGap = value },
        _ => choice with { Opening = value },
    };

    // The fields that a kind has, in the order of the card.
    public static IReadOnlyList<LidField> FieldsOf(string kind) => [LidField.Length, LidField.Width, LidField.Thickness, .. OwnFields(kind)];

    public static IReadOnlyList<LidField> OwnFields(string kind) => kind switch
    {
        CutForLidCommand.Hinge => [LidField.Opening],
        CutForLidCommand.Rim or CutForLidCommand.Clip => [LidField.RimDepth, LidField.Gap],
        _ => [LidField.Lip, LidField.Groove],
    };

    // The sizes that a value can have. A limit that is not a whole hundredth goes inwards, so each value that the sentence permits is possible.
    public (double Low, double High) Range(LidChoice choice, LidField field)
    {
        var hinge = choice.Kind == CutForLidCommand.Hinge;
        var rim = IsRim(choice.Kind);
        var held = choice.Held && !hinge && !rim;
        var given = Given(choice);
        return field switch
        {
            LidField.Thickness when choice.Kind == CutForLidCommand.Clip => (Up(2.5 * RimWall(choice.Kind)), 20),
            LidField.Thickness => (held ? 2 : 0.4, 20),
            LidField.Lip => (0.4, 20),
            LidField.Groove => (held ? Up(Arms.Bump + 0.1) : 0.4, 10),
            LidField.Opening => (LeastAngle, MostAngle),
            LidField.RimDepth => (choice.Kind == CutForLidCommand.Clip ? Math.Max(0.4, Up(ClipDepth - Inside[Open])) : 0.4, MostRimDepth),
            LidField.Gap => (0, Math.Min(MostRimGap, Down(Math.Min(given.Length + choice.LengthExtra - Inside[Along], given.Width + choice.WidthExtra - Inside[Across]) - 0.01))),
            LidField.Length or LidField.Width when rim => field == LidField.Length
                ? (Up(Inside[Along] + (RimGapOf(choice) ?? 0) + 0.01), Down(given.Length + 60))
                : (Up(Inside[Across] + (RimGapOf(choice) ?? 0) + 0.01), Down(given.Width + 60)),
            LidField.Width when hinge => (Up(Inside[Across]), Down(given.Width + 60)),
            LidField.Width => (Math.Max(Up(Inside[Across] + 0.01), held ? HeldWidth : 0), Down(Slot(choice) - 0.01)),
            _ when hinge => (Up(Math.Max(Inside[Along], Pinned("pinLength", PinLength))), Down(given.Length + 60)),
            _ => (Math.Max(Up(given.Length / 2), held ? HeldLength(Value(choice, LidField.Width)) : 0), Down(given.Length + 60)),
        };
    }

    // The first value that is not possible, with its range, or null. The changed value is the first one that it reads.
    public string? Fault(LidChoice choice, LidField? changed = null)
    {
        if (Refusal is not null)
            return Refusal;
        if (choice.Kind == CutForLidCommand.Hinge && (Outside[Along] < PinLength || Outside[Open] < 9))
            return WindowTexts.Say("lid.no-hinge");
        if (IsRim(choice.Kind) && RimFault(choice, changed) is { } refused)
            return refused;
        if (choice.Kind == CutForLidCommand.Slide && Inside[Across] < 12)
            return WindowTexts.Say("lid.narrow");
        if (choice is { Held: true, Kind: CutForLidCommand.Slide } && Inside[Across] < 20)
            return WindowTexts.Say("lid.no-catch");
        foreach (var field in FieldsOf(choice.Kind).OrderBy(field => field == changed ? 0 : 1))
        {
            var (low, high) = Range(choice, field);
            var value = Value(choice, field);
            if (!(value >= low - Same && value <= high + Same))
                return Sentence(choice, field);
        }

        return null;
    }

    public string Sentence(LidChoice choice, LidField field)
    {
        var (low, high) = Range(choice, field);
        var why = field is not (LidField.Length or LidField.Width) ? ""
            : choice.Kind != CutForLidCommand.Slide ? WindowTexts.Say("lid.for-opening", Shown(Inside[field == LidField.Length ? Along : Across]))
            : field == LidField.Length ? WindowTexts.Say("lid.for-box", Shown(Inside[Along]))
            : WindowTexts.Say("lid.for-groove", Shown(Slot(choice)));
        return WindowTexts.Say(field switch
        {
            LidField.Length => "lid.range-length",
            LidField.Width => "lid.range-width",
            LidField.Thickness => "lid.range-thickness",
            LidField.Lip => "lid.range-lip",
            LidField.Groove => "lid.range-groove",
            LidField.RimDepth => "lid.range-rim",
            LidField.Gap => "lid.range-gap",
            _ => "lid.range-opening",
        }, Shown(low), Shown(high), why);
    }

    public static string Shown(double value) => WindowTexts.Number(Math.Round(value, 2, MidpointRounding.AwayFromZero).ToString("0.##", CultureInfo.InvariantCulture));

    private static double Up(double value) => Math.Ceiling((value * 100) - 0.0001) / 100;

    private static double Down(double value) => Math.Floor((value * 100) + 0.0001) / 100;

    private double Pinned(string name, double other) => Loaded?.Kind == CutForLidCommand.Hinge && Values.TryGetValue(name, out var value) ? value : other;

    // A size of the catch: the one of the lid, or the one of the example that the row B5.5 calculates.
    private double Caught(string name, double other) => Loaded is { Kind: CutForLidCommand.Slide, Held: true } && Values.TryGetValue(name, out var value) ? value : other;

    private (double Hook, double Arm, double Width, double Bump) Arms
        => (Caught("hookLength", HookLength), Caught("armLength", ArmLength), Caught("armWidth", ArmWidth), Caught("bumpHeight", BumpHeight));

    // The least length and width of a lid that has its two arms, their slits and the notch of the finger, with 1.2 mm around each one.
    private double HeldWidth => Up((4 * Arms.Width) + LeastWall);

    private double HeldLength(double width)
    {
        var arms = Arms.Hook + Arms.Arm + (Arms.Width / 2) + LeastWall;
        var beside = (width / 2) - (2 * Arms.Width) - FingerHalf >= LeastWall - Same;
        return Up(Math.Max(beside ? arms : arms + FingerRoom, FingerRoom + Arms.Hook + LeastWall));
    }

    private static double[] Axis(int axis, int sign) => [axis == 0 ? sign : 0, axis == 1 ? sign : 0, axis == 2 ? sign : 0];

    // Row B5.7: the way up of the opening and the way out of the lid, in the space of the scene.
    public ((double X, double Y, double Z) Up, (double X, double Y, double Z) Out) Ways
    {
        get
        {
            var (axis, sign) = WayOf(CutForLidCommand.Slide);
            var (up, way) = (Axis(Open, OpenSign), Axis(axis, sign));
            return (Placements.Direction(Steps, up[0], up[1], up[2]), Placements.Direction(Steps, way[0], way[1], way[2]));
        }
    }

    // The width of the two slits of the arms, or null for a lid with no catch.
    public double? Slit => Loaded is { Kind: CutForLidCommand.Slide, Held: true } ? Caught("slitWidth", SlitWidth) : null;

    private static string Face(int axis, int sign) => (sign < 0 ? "-" : "+") + "xyz"[axis];

    // The way of a lid that slides, and the side of a hinge, in the frame of the box.
    private (int Axis, int Sign) WayOf(string kind) => (kind == CutForLidCommand.Hinge ? Across : Along, Loaded?.Kind == kind ? WaySign : 1);

    // The whole cut of a choice. A size that the card does not show keeps its value.
    private SetLidCommand CutOf(LidChoice choice)
    {
        var way = Axis(WayOf(choice.Kind).Axis, WayOf(choice.Kind).Sign);
        var (x, y, z) = Placements.Direction(Steps, way[0], way[1], way[2]);
        var hinge = choice.Kind == CutForLidCommand.Hinge;
        var cut = new SetLidCommand
        {
            CutId = Cut ?? Guid.Empty,
            Kind = choice.Kind,
            OpenFace = Face(Open, OpenSign),
            DirectionX = x,
            DirectionY = y,
            DirectionZ = z,
            GapFunction = Loaded?.Kind == choice.Kind && Gap is { } gap ? gap
                : hinge ? FitRecord.TurnWide : IsRim(choice.Kind) ? FitRecord.DropIn : FitRecord.SlideWide,
        };
        if (IsRim(choice.Kind))
        {
            var clip = choice.Kind == CutForLidCommand.Clip;
            return cut with
            {
                LidLengthExtra = Extra(choice.LengthExtra),
                LidWidthExtra = Extra(choice.WidthExtra),
                LidThickness = choice.Thickness,
                RimDepth = choice.RimDepth,
                RimThickness = RimWall(choice.Kind),
                Gap = choice.RimGap,
                Catch = clip ? null : choice.Held ? CutForLidCommand.Arms : CutForLidCommand.NoCatch,
                ArmLength = clip ? Clip.Arm : null,
                ArmWidth = clip ? Clip.Width : null,
                SlitWidth = clip ? Clip.Slit : null,
                HookLength = clip ? Clip.Hook : null,
                NotchLength = clip ? Clip.Window : null,
                BumpHeight = clip ? Clip.Bump : null,
                BumpCrest = clip ? Clip.Crest : null,
            };
        }

        // Along a hinge the engine calls the size « width », and on a lid that slides it calls it « length ».
        return hinge
            ? cut with
            {
                LidLengthExtra = Extra(choice.WidthExtra),
                LidWidthExtra = Extra(choice.LengthExtra),
                PinDiameter = Pinned("pinDiameter", PinDiameter),
                PinLength = Pinned("pinLength", PinLength),
                KnuckleDiameter = Pinned("knuckleDiameter", KnuckleDiameter),
                KnuckleWidth = Pinned("knuckleWidth", KnuckleWidth),
                KnuckleCount = (long)Pinned("knuckleCount", 3),
                LidHeight = choice.Thickness + (Loaded?.Kind == CutForLidCommand.Hinge ? HeightExtra : HingeRoom),
                Wall = choice.Thickness,
            }
            : cut with
            {
                LidLengthExtra = Extra(choice.LengthExtra),
                LidWidthExtra = Extra(choice.WidthExtra),
                WallSide = WallOf(choice),
                GrooveDepth = choice.Groove,
                GrooveHeight = choice.Thickness + (!SlopeOnly(choice) && Loaded?.Kind == CutForLidCommand.Slide ? HeightExtra : choice.LipRise is null ? SlideGap : SlopeRoom),
                LidThickness = choice.Thickness,
                LipThickness = choice.Lip,
                LipRise = choice.LipRise,
                Catch = choice.Held ? CutForLidCommand.Arms : CutForLidCommand.NoCatch,
                ArmLength = choice.Held ? Arms.Arm : null,
                ArmWidth = choice.Held ? Arms.Width : null,
                SlitWidth = choice.Held ? Caught("slitWidth", SlitWidth) : null,
                HookLength = choice.Held ? Arms.Hook : null,
                NotchLength = choice.Held ? Caught("notchLength", NotchLength) : null,
                NotchDepth = choice.Held ? Caught("notchDepth", NotchDepth) : null,
                BumpHeight = choice.Held ? Arms.Bump : null,
                BumpCrest = choice.Held ? Caught("bumpCrest", BumpCrest) : null,
            };
    }

    // The lip goes from flat to slanted or back, so other faces make the gap in height.
    private bool SlopeOnly(LidChoice choice) => Loaded?.Kind == choice.Kind && Loaded.LipRise is null != choice.LipRise is null;

    // The functions and the joint start again: another kind, another lip, or a new size under a slanted lip, whose joint keeps the place of the lid.
    private bool Anew(LidChoice choice) => Loaded?.Kind != choice.Kind || SlopeOnly(choice) || (choice.LipRise is not null && Loaded != choice);

    // Row B8.4 (ADR-0869): the same lid under a slanted lip, or null when the lid does not slide, is slanted already or has no room. The slope goes
    // 0.1 mm higher than the groove is deep, so it is steeper than 45 degrees, and the free edge of the lip keeps 1.4 mm.
    public LidChoice? Slanted => Lid is not null && Loaded is { Kind: CutForLidCommand.Slide, LipRise: null } flat
        && flat with { Lip = 1.4, LipRise = flat.Groove + 0.1 } is var choice && Fault(choice) is null ? choice : null;

    private static double? Extra(double value) => Math.Abs(value) < Same ? null : value;

    // The commands of a choice: a new lid, or the change of the one of the document. Each list is one group, which is one step of Undo.
    public IReadOnlyList<Command> Commands(LidChoice choice, Guid group)
    {
        var list = new List<Command>();
        var set = CutOf(choice);
        var (cut, step, lid) = (Cut, LidMade, Lid);
        var box = Body;
        if (cut is null)
        {
            var made = new CutForLidCommand
            {
                BodyId = Body, Kind = set.Kind, OpenFace = set.OpenFace, DirectionX = set.DirectionX, DirectionY = set.DirectionY, DirectionZ = set.DirectionZ, GapFunction = set.GapFunction,
                LidLengthExtra = set.LidLengthExtra, LidWidthExtra = set.LidWidthExtra, WallSide = set.WallSide, GrooveDepth = set.GrooveDepth, GrooveHeight = set.GrooveHeight,
                LidThickness = set.LidThickness, LipThickness = set.LipThickness, LipRise = set.LipRise, Catch = set.Catch, ArmLength = set.ArmLength, ArmWidth = set.ArmWidth, SlitWidth = set.SlitWidth, HookLength = set.HookLength,
                NotchLength = set.NotchLength, NotchDepth = set.NotchDepth, BumpHeight = set.BumpHeight, BumpCrest = set.BumpCrest, PinDiameter = set.PinDiameter, PinLength = set.PinLength,
                KnuckleDiameter = set.KnuckleDiameter, KnuckleWidth = set.KnuckleWidth, KnuckleCount = set.KnuckleCount, LidHeight = set.LidHeight, Wall = set.Wall,
                RimDepth = set.RimDepth, RimThickness = set.RimThickness, Gap = set.Gap,
            };
            list.Add(made);
            (cut, box) = (made.CommandId, made.CommandId);
        }
        else if (Loaded != choice with { Opening = Loaded!.Opening })
        {
            if (Anew(choice))
                list.AddRange(Loose());
            list.Add(set);
        }

        if (lid is null)
        {
            var made = new CreateLidCommand { CutId = cut.Value, BodyName = WindowTexts.Say("lid.name") };
            list.Add(made);
            (step, lid) = (made.CommandId, made.CommandId);
        }

        if (Lid is null || Anew(choice))
        {
            if (Lid is not null)
                list.Add(Place(lid.Value, Placement));
            list.AddRange(choice.Kind switch
            {
                CutForLidCommand.Hinge => Hinged(choice, cut.Value, box, step!.Value, lid.Value),
                CutForLidCommand.Rim or CutForLidCommand.Clip => Rimmed(choice, box, step!.Value, lid.Value),
                _ => Slid(choice, cut.Value, box, step!.Value, lid.Value),
            });
        }
        else if (Joint is { Limits: not null } joint && (Limits(choice), LimitsOf(joint)) is var (now, before) && now != before)
        {
            if (Opened)
                list.Add(Rest(joint.Id));
            list.Add(now with { CommandId = Guid.NewGuid(), JointId = joint.Id });
        }

        return Grouped(list, group);
    }

    // « Ouvrir » goes to the end of the travel, and « Fermer » goes to its start. A lid that an agent moved away from its hinge comes back first.
    public IReadOnlyList<Command> Turn(bool open, Guid group)
    {
        if (Joint is not { } joint || Loaded is not { } choice)
            return [];
        var list = new List<Command>();
        var id = joint.Id;
        if (Stale)
        {
            list.AddRange(Again(joint));
            id = list[^1].CommandId;
        }

        var limits = Limits(choice) with { JointId = id };
        if (open && limits with { CommandId = Guid.Empty } != LimitsOf(joint) with { JointId = id })
            list.Add(limits with { CommandId = Guid.NewGuid() });
        list.Add(!open ? Rest(id) : new SetJointValueCommand { JointId = id, Distance = limits.UpperDistance, Cos = limits.UpperCos, Sin = limits.UpperSin });
        return Grouped(list, group);
    }

    // The box has a new size, and a lid on a hinge or with a slanted lip follows it: its shape moves with the box, and its joint starts again there.
    // A lid that was open is closed after it.
    public IReadOnlyList<Command> Follow(Guid group) => Joint is { } joint && (Loaded is { LipRise: not null } || (Loaded?.Kind == CutForLidCommand.Hinge && Pin is not null)) ? Grouped(Again(joint), group) : [];

    // True when the lid is not on its hinge.
    public bool Stale
    {
        get
        {
            if (Joint is null || Pin is null || Loaded?.Kind != CutForLidCommand.Hinge)
                return false;
            var at = Placements.Compose(Steps, BoxPin());
            var (box, lid) = (Placements.Apply(Placement, at.Dx, at.Dy, at.Dz), Placements.Apply(LidPlacement, at.Dx, at.Dy, at.Dz));
            return Math.Abs(box.X - lid.X) + Math.Abs(box.Y - lid.Y) + Math.Abs(box.Z - lid.Z) > 0.01;
        }
    }

    private static IReadOnlyList<Command> Grouped(List<Command> list, Guid group) => [.. list.Select(command => command with { GroupId = group })];

    private static PlaceBodyCommand Place(Guid body, BodyPlacement at) => new() { BodyId = body, Qw = at.Qw, Qx = at.Qx, Qy = at.Qy, Qz = at.Qz, Dx = at.Dx, Dy = at.Dy, Dz = at.Dz };

    private SetJointValueCommand Rest(Guid joint) => Joint is null || JointKinds.Of(Joint.Kind, @fixed: false, pivot: true, slider: false, planar: false, ball: false, turningSlide: false) ? new() { JointId = joint, Cos = 1, Sin = 0 } : new() { JointId = joint, Distance = 0 };

    private List<Command> Again(JointRecord joint)
        => [new RemoveJointCommand { JointId = joint.Id }, Place(Lid!.Value, Placement),
            Loaded!.LipRise is null ? Pivot(Loaded, Pin!.Value, Lid.Value) : Rail(Loaded, Cut!.Value, Body, LidMade!.Value, Lid.Value)];

    // What goes before a change of kind: the joint of the lid, its functions and the pin.
    private IEnumerable<Command> Loose()
        => [.. Fits.Select(fit => new RemoveFitCommand { FitId = fit }), .. Held.Select(joint => new RemoveJointCommand { JointId = joint }),
            .. Pin is { } pin ? [new RemoveBodyCommand { BodyId = pin }] : Array.Empty<Command>()];

    // The client gives the numbers of the angle (determinism rule 2).
    private SetJointLimitsCommand Limits(LidChoice choice) => choice.Kind == CutForLidCommand.Hinge
        ? new() { CommandId = Guid.Empty, JointId = Guid.Empty, LowerCos = 1, LowerSin = 0, UpperCos = Cos(choice.Opening), UpperSin = Sin(choice.Opening) }
        : new() { CommandId = Guid.Empty, JointId = Guid.Empty, LowerDistance = 0, UpperDistance = IsRim(choice.Kind) ? choice.RimDepth + RimOut : Value(choice, LidField.Length) };

    private static SetJointLimitsCommand LimitsOf(JointRecord joint) => JointKinds.Of(joint.Kind, @fixed: false, pivot: true, slider: false, planar: false, ball: false, turningSlide: false)
        ? new() { CommandId = Guid.Empty, JointId = Guid.Empty, LowerCos = joint.Limits?.Lower.Cos, LowerSin = joint.Limits?.Lower.Sin, UpperCos = joint.Limits?.Upper.Cos, UpperSin = joint.Limits?.Upper.Sin }
        : new() { CommandId = Guid.Empty, JointId = Guid.Empty, LowerDistance = joint.Limits?.Lower.Distance, UpperDistance = joint.Limits?.Upper.Distance };

    private static double Cos(double degrees) => degrees == 90 ? 0 : degrees == 180 ? -1 : Math.Cos(degrees * Math.PI / 180);

    private static double Sin(double degrees) => degrees == 180 ? 0 : Math.Sin(degrees * Math.PI / 180);

    // The rail of a lid that slides: three functions, and the joint from the end of the groove.
    private IEnumerable<Command> Slid(LidChoice choice, Guid cut, Guid box, Guid step, Guid lid)
    {
        var (axis, sign) = WayOf(CutForLidCommand.Slide);
        var (side, open, back) = ("xyz"[Across], "xyz"[Open], Face(axis, -sign));
        var gap = CutOf(choice).GapFunction;
        string Of(Guid feature, string face) => $"face:{feature}:{face}";
        yield return new AddFitCommand { Function = gap, Faces = $"{Of(step, "-" + side)},{Of(cut, "groove-" + side)},{Of(step, "+" + side)},{Of(cut, "groove+" + side)}" };
        yield return new AddFitCommand
        {
            Function = gap,
            Faces = choice.LipRise is null ? $"{Of(step, "+" + open)},{Of(cut, "groove+" + open)},{Of(step, "-" + open)},{Of(cut, "groove-" + open)}"
                : $"{Of(step, $"rib-{side}/slope")},{Of(cut, "grooveslope-" + side)},{Of(step, $"rib+{side}/slope")},{Of(cut, "grooveslope+" + side)}",
        };
        yield return new AddFitCommand { Function = FitRecord.Rest, Faces = $"{Of(step, back)},{Of(cut, "groove" + back)}" };

        // A slanted lip measures its gap from the slope, so the floor and the ends of the two ribs are contacts of their own.
        if (choice.LipRise is not null)
        {
            yield return new AddFitCommand { Function = FitRecord.Rest, Faces = $"{Of(step, "-" + open)},{Of(cut, "groove-" + open)}" };
            foreach (var rib in new[] { "-", "+" })
                yield return new AddFitCommand { Function = FitRecord.Rest, Faces = $"{Of(step, $"rib{rib}{side}/{back}")},{Of(cut, "groove" + back)}" };
        }

        yield return Rail(choice, cut, box, step, lid);
    }

    // Under a slanted lip the two end faces have their centres at two heights, so face on face lifts the lid into the lip: the lid stays as it is placed.
    private AddJointCommand Rail(LidChoice choice, Guid cut, Guid box, Guid step, Guid lid)
    {
        var (axis, sign) = WayOf(CutForLidCommand.Slide);
        var back = Face(axis, -sign);
        var rail = new AddJointCommand
        {
            Kind = JointRecord.Slider,
            ParentBodyId = box, ParentFeatureId = cut, ParentElement = "groove" + back, ChildBodyId = lid,
            LowerDistance = 0, UpperDistance = Limits(choice).UpperDistance,
        };
        return choice.LipRise is null ? rail with { ChildFeatureId = step, ChildElement = back, Distance = 0 } : rail with { AsPlaced = true };
    }

    // The hinge: the pin in the knuckles of the box, four functions, and the joint of the lid on the pin.
    private IEnumerable<Command> Hinged(LidChoice choice, Guid cut, Guid box, Guid step, Guid lid)
    {
        var made = CutOf(choice);
        var pin = new CreateCylinderCommand { Radius = made.PinDiameter!.Value / 2, Height = made.PinLength!.Value };
        yield return pin;
        yield return new RenameBodyCommand { BodyId = pin.CommandId, NewName = WindowTexts.Say("lid.pin") };
        yield return Place(pin.CommandId, Placements.Compose(Placement, Placements.Compose(Steps, BoxPin())));
        yield return new AddJointCommand { Kind = JointRecord.Fixed, AsPlaced = true, ParentBodyId = box, ParentFeatureId = cut, ParentElement = "knuckle1+", ChildBodyId = pin.CommandId };
        var rod = $"face:{pin.CommandId}:side";
        yield return new AddFitCommand { Function = FitRecord.Press, Faces = $"{rod},face:{cut}:hole" };
        yield return new AddFitCommand { Function = made.GapFunction, Faces = $"{rod},face:{step}:hole" };
        yield return new AddFitCommand { Function = made.GapFunction, Faces = $"face:{step}:knuckle2-,face:{cut}:knuckle1+,face:{step}:knuckle2+,face:{cut}:knuckle3-" };
        yield return new AddFitCommand { Function = FitRecord.Rest, Faces = $"face:{step}:{Face(Open, -OpenSign)},face:{RimStep}:{Face(Open, OpenSign)}" };
        yield return Pivot(choice, pin.CommandId, lid);
    }

    private AddJointCommand Pivot(LidChoice choice, Guid pin, Guid lid)
    {
        var limits = Limits(choice);
        return new AddJointCommand
        {
            Kind = JointRecord.Pivot, AsPlaced = true,
            ParentBodyId = pin, ParentFeatureId = pin, ParentElement = "side", ChildBodyId = lid,
            LowerCos = limits.LowerCos, LowerSin = limits.LowerSin, UpperCos = limits.UpperCos, UpperSin = limits.UpperSin,
        };
    }

    // The place of the pin in the frame of the box: at the height of the rim, behind the side. Its axis is « up » times « side », so a
    // positive angle opens the lid.
    private BodyPlacement BoxPin()
    {
        var (side, sign) = WayOf(CutForLidCommand.Hinge);
        var at = Axis(side, sign);
        var far = (Outside[side] / 2) + (Pinned("knuckleDiameter", KnuckleDiameter) / 2) + PinGap;
        for (var i = 0; i < 3; i++)
            at[i] = (at[i] * far) + (i == Open ? OpenSign * Rim : 0);
        var (axis, way) = (3 - Open - side, OpenSign * sign * ((side - Open + 3) % 3 == 1 ? 1 : -1));
        var (w, x, y, z) = (axis, way) switch
        {
            (0, 1) => (1d, 0d, 1d, 0d),
            (0, _) => (1d, 0d, -1d, 0d),
            (1, 1) => (1d, -1d, 0d, 0d),
            (1, _) => (1d, 1d, 0d, 0d),
            (_, 1) => (1d, 0d, 0d, 0d),
            _ => (0d, 1d, 0d, 0d),
        };
        return new BodyPlacement(w, x, y, z, at[0], at[1], at[2]);
    }
}
