using System.Text;
using Design.Contracts;
using Design.Contracts.Fasteners;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Geometry.Manifold;
using Design.Tests.Geometry;

namespace Design.Tests.Persistence;

// ADR-0015 (TASK-0091): the document file. Each test works in its own folder under
// the folder of the system for scratch files, and removes it.
public sealed class DocumentFileTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "3de-tests-" + Guid.NewGuid().ToString("N"));

    public DocumentFileTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string FileNamed(string name) => Path.Combine(_folder, name + DocumentFile.Extension);

    private static DocumentSession NewSession(IGeometryBackend? backend = null)
        => new(DesignHosting.CreateDefault(backend ?? new InProcessMeshBackend()));

    private static async Task<Guid> ApplyScene(DocumentSession session)
    {
        var box = await session.Apply(new CreateBoxCommand { SizeX = 2, SizeY = 3, SizeZ = 0.1 });
        var body = (Guid)box.Outputs.Values["bodyId"]!;
        var moved = await session.Apply(new TranslateCommand { BodyId = body, Dx = -0.0, Dy = 1.5, Dz = 1e-310 });
        var cutter = await session.Apply(new CreateBoxCommand { SizeX = 0.5, SizeY = 0.5, SizeZ = 5 });
        var cut = await session.Apply(new SubtractCommand { MinuendBodyId = (Guid)moved.Outputs.Values["bodyId"]!, SubtrahendBodyId = (Guid)cutter.Outputs.Values["bodyId"]! });
        var result = (Guid)cut.Outputs.Values["bodyId"]!;
        await session.Apply(new RenameBodyCommand { BodyId = result, NewName = "plate é 𝄞" });
        await session.Apply(new SetBodyVisibilityCommand { BodyId = result, Visible = false });
        return result;
    }

    // A tuple compares its arrays by reference, so the tests compare each part.
    private static void AssertSameState((long Version, string[] Log, string[] Bodies) expected, (long Version, string[] Log, string[] Bodies) actual)
    {
        Assert.Equal(expected.Version, actual.Version);
        Assert.Equal(expected.Log, actual.Log);
        Assert.Equal(expected.Bodies, actual.Bodies);
    }

    private static Task<(long Version, string[] Log, string[] Bodies)> State(DocumentSession session)
        => session.Read((document, _) => (
            document.Version,
            document.Log.Select(entry => $"{entry.Command} {entry.Backend}").ToArray(),
            document.Bodies.Select(body => $"{body.Handle.Id} {body.Kind} {body.Name} {body.Visible}").OrderBy(text => text, StringComparer.Ordinal).ToArray()));

    // One sample command for each handler of the catalog, with values that test the
    // encoding: a negative zero, a subnormal number, text outside ASCII, and an
    // expected version.
    // A saved view takes the id of its command (ADR-0317). It stands before Samples, which reads it.
    private static readonly Guid ViewId = Guid.NewGuid();

    private static readonly Dictionary<string, Command> Samples = new(StringComparer.Ordinal)
    {
        ["NoOp"] = new NoOpCommand { Echo = "a \"quoted\" line\n𝄞", ExpectedDocumentVersion = 3 },
        ["CreateBox"] = new CreateBoxCommand { SizeX = 0.1, SizeY = double.MaxValue, SizeZ = double.Epsilon },
        ["CreateCylinder"] = new CreateCylinderCommand { Radius = 0.1, Height = double.Epsilon },
        ["CreateCone"] = new CreateConeCommand { Radius = 0.1, Height = double.Epsilon },
        ["CreateSphere"] = new CreateSphereCommand { Radius = 0.1 },
        ["CreateTorus"] = new CreateTorusCommand { Radius = 0.3, TubeRadius = double.Epsilon },
        ["Translate"] = new TranslateCommand { BodyId = Guid.NewGuid(), Dx = -0.0, Dy = -1e-300, Dz = 123456789.125 },
        ["Rotate"] = new RotateCommand { BodyId = Guid.NewGuid(), Qw = -0.0, Qx = 1e-300, Qy = 123456789.125, Qz = double.Epsilon },
        // ADR-0191 item 3 (phase P11.0, TASK-0474): the seven numbers of a placement, each in its shortest form.
        ["PlaceBody"] = new PlaceBodyCommand { BodyId = Guid.NewGuid(), Qw = -0.0, Qx = 1e-300, Qy = 0.1, Qz = double.Epsilon, Dx = -123456789.125, Dy = 5e-324, Dz = 1.0 / 3 },
        // ADR-0262 item 2 (phase P20a, TASK-0578).
        // ADR-0263 item 1 (phase K21, TASK-0579), with each optional field once.
        ["AddPattern"] = new AddPatternCommand { SourceId = Guid.NewGuid(), Kind = "grid", Count = 3, Dx = 1.0 / 3, Dy = -0.0, Dz = 5e-324, Count2 = 2, Ex = 1e-300, Ey = 2, Ez = 3, Qw = 0.5, Qx = 0.5, Qy = 0.5, Qz = 0.5, Cx = 1, Cy = 2, Cz = 3 },
        // ADR-0265 item 1 (phase P20b, TASK-0581).
        ["MakeIndependent"] = new MakeIndependentCommand { BodyId = Guid.NewGuid() },
        ["AddInstance"] = new AddInstanceCommand { SourceId = Guid.NewGuid(), Qw = -0.0, Qx = 1e-300, Qy = 0.1, Qz = double.Epsilon, Dx = -123456789.125, Dy = 5e-324, Dz = 1.0 / 3 },
        // ADR-0193 (phase P11a, TASK-0479): the commands of a joint, with each optional field once.
        ["AddJoint"] = new AddJointCommand
        {
            Kind = "pivot", ParentBodyId = Guid.NewGuid(), ParentFeatureId = Guid.NewGuid(), ParentElement = "+x", ParentItemId = Guid.NewGuid(),
            ChildBodyId = Guid.NewGuid(), ChildDatumId = Guid.NewGuid(), Cos = 0.6, Sin = -0.8, LowerCos = -0.0, LowerSin = 1e-300,
            UpperCos = 1.0 / 3, UpperSin = 5e-324, LowerDistance = -2.5, UpperDistance = 7,
            // ADR-0209 (phase K26, TASK-0515): the mode and the nine numbers of a mesh frame, on each side.
            ParentMesh = "rim", ParentX1 = -0.0, ParentY1 = 1e-300, ParentZ1 = 1.0 / 3, ParentX2 = 5e-324, ParentY2 = -123456789.125, ParentZ2 = 0.1,
            ParentX3 = 7, ParentY3 = -2.5, ParentZ3 = double.Epsilon,
            ChildMesh = "frame", ChildX1 = 0.1, ChildY1 = -0.0, ChildZ1 = 2.0 / 3, ChildX2 = 1e-300, ChildY2 = 5e-324, ChildZ2 = -1,
            ChildX3 = 123456789.125, ChildY3 = 3, ChildZ3 = -7.75,
        },
        ["SetJointValue"] = new SetJointValueCommand { JointId = Guid.NewGuid(), Distance = -123456789.125 },
        ["RemoveJoint"] = new RemoveJointCommand { JointId = Guid.NewGuid() },
        // ADR-0194 (phase P11b, TASK-0489).
        ["SetJointState"] = new SetJointStateCommand { JointId = Guid.NewGuid(), State = "loose" },
        // ADR-0249 (phase K31, TASK-0564): each optional field once, and none.
        ["SetJointLimits"] = new SetJointLimitsCommand { JointId = Guid.NewGuid(), LowerCos = -0.0, LowerSin = 1e-300, UpperCos = 1.0 / 3, UpperSin = 5e-324, LowerDistance = -123456789.125, UpperDistance = 7, None = true },
        // ADR-0226 (phase P13a, TASK-0538): the commands of a requirement, with each optional field once.
        ["AddRequirement"] = new AddRequirementCommand { Text = "a \"gap\" é 𝄞", Value = -0.0, Unit = "mm", References = $"body:{Guid.NewGuid()},face:{Guid.NewGuid()}:+x:{Guid.NewGuid()}", Status = "verified", Date = "2026-12-09", Result = "pass", Note = "", Kind = "assumption", Measure = "wall", Source = "A \"sheet\" é" },
        ["SetRequirementStatus"] = new SetRequirementStatusCommand { RequirementId = Guid.NewGuid(), Status = "verified", Date = "2026-02-28", Result = "fail", Note = "line\none" },
        ["RemoveRequirement"] = new RemoveRequirementCommand { RequirementId = Guid.NewGuid() },
        // ADR-0235 (phase P18, TASK-0547): the commands of a group of bodies.
        ["AddGroup"] = new AddGroupCommand { GroupName = "a \"case\" é 𝄞", MemberIds = $"{Guid.NewGuid()}, {Guid.NewGuid()}", Rigid = false },
        ["RemoveGroup"] = new RemoveGroupCommand { BodyGroupId = Guid.NewGuid() },
        ["AddIntendedContact"] = new AddIntendedContactCommand { BodyIdA = Guid.NewGuid(), BodyIdB = Guid.NewGuid(), Note = "a \"pin\" é 𝄞" }, // ADR-0254 item 2, TASK-0570
        ["RemoveIntendedContact"] = new RemoveIntendedContactCommand { ContactId = Guid.NewGuid() }, // ADR-0254 item 2, TASK-0570
        ["AddScrew"] = new AddScrewCommand { BodyId = Guid.NewGuid(), HoleFeatureId = Guid.NewGuid(), HoleElement = "side", HoleItemId = Guid.NewGuid(), SeatFeatureId = Guid.NewGuid(), SeatElement = "+z", SeatItemId = Guid.NewGuid(), Size = "M2.5", Length = 0.1 + 0.2, Head = "ISO 4762" }, // ADR-0255 item 2, TASK-0571
        ["RemoveScrew"] = new RemoveScrewCommand { ScrewId = Guid.NewGuid() }, // ADR-0255 item 2, TASK-0571
        ["AddHardware"] = new AddHardwareCommand { CommandId = new Guid("7f0c8a52-11d4-4c39-9a57-0b6f2d1e7a76"), Hardware = new HardwareRecord(new Guid("7f0c8a52-11d4-4c39-9a57-0b6f2d1e7a76"), "nut", Guid.NewGuid(), "M2.5", 0.1 + 0.2, Guid.NewGuid(), new DatumReference(Guid.NewGuid(), "side", Guid.NewGuid()), new DatumReference(Guid.NewGuid(), "+z", Guid.NewGuid()), -0.7, new DatumAxis(0.1, 0.2, 0.3), true) }, // ADR-0876 item 2, TASK-1737
        ["AddFastening"] = new AddFasteningCommand { Hold = "through", HeadBodyId = Guid.NewGuid(), HoldBodyId = Guid.NewGuid(), HardwareIds = $"{Guid.NewGuid()}, {Guid.NewGuid()}", CutIds = $"{Guid.NewGuid()}" }, // ADR-0881 item 3, TASK-1743
        ["SetFastening"] = new SetFasteningCommand { FasteningId = Guid.NewGuid(), Size = "M2.5", Length = 0.1 + 0.2 }, // ADR-0881 item 4, TASK-1743
        ["RemoveFastening"] = new RemoveFasteningCommand { FasteningId = Guid.NewGuid() }, // ADR-0881 item 5, TASK-1743
        ["SetHole"] = new SetHoleCommand { HoleId = Guid.NewGuid(), Diameter = 0.1 + 0.2, Depth = 1.0 / 3 }, // ADR-0881 item 2, TASK-1743
        ["SetHardware"] = new SetHardwareCommand { Hardware = new HardwareRecord(Guid.NewGuid(), "nut", Guid.NewGuid(), "M2.5", null, Guid.NewGuid(), new DatumReference(Guid.NewGuid(), "side", null), new DatumReference(Guid.NewGuid(), "+z", null)) }, // ADR-0876 item 2, TASK-1737
        ["RemoveHardware"] = new RemoveHardwareCommand { HardwareId = Guid.NewGuid() }, // ADR-0876 item 2, TASK-1737
        // ADR-0298 item 2 (TASK-0659).
        ["AddFit"] = new AddFitCommand { Function = "press", Faces = $"face:{Guid.NewGuid()}:+x,face:{Guid.NewGuid()}:side:{Guid.NewGuid()}", Minimum = -0.1 - 0.2, Maximum = 0.1 + 0.2, Source = "a \"sheet\" é 𝄞" },
        ["SetFit"] = new SetFitCommand { FitId = Guid.NewGuid(), Function = "slide-wide", Faces = $"face:{Guid.NewGuid()}:+x,face:{Guid.NewGuid()}:-x", Minimum = 0.14, Maximum = 0.52, Source = "s" },
        ["RemoveFit"] = new RemoveFitCommand { FitId = Guid.NewGuid() },
        // ADR-0604 items 3 and 6 (TASK-1205).
        ["AddDataSheet"] = new AddDataSheetCommand { Sheet = "{\n  \"name\": \"é \\u0001 𝄞\"\r\n}" },
        ["SetDataValue"] = new SetDataValueCommand { SheetId = Guid.NewGuid(), Key = "density", Value = "1.10", Low = "1.00", High = "1.20", Text = "t", Unit = "g/cm3", Condition = "full", State = "typed", Source = "s", Date = "2026-12-25" },
        ["RemoveDataValue"] = new RemoveDataValueCommand { SheetId = Guid.NewGuid(), Key = "density", Condition = "full" },
        ["RemoveDataSheet"] = new RemoveDataSheetCommand { SheetId = Guid.NewGuid() },
        ["SetBodyLook"] = new SetBodyLookCommand { BodyId = Guid.NewGuid(), Colour = "#4f7fe8", Texture = "dots" },
        ["SetBodyMaterial"] = new SetBodyMaterialCommand { BodyId = Guid.NewGuid(), MaterialId = Guid.NewGuid(), Filling = "15" },
        // ADR-0805 item 1 (TASK-1622).
        ["AddMotor"] = new AddMotorCommand { JointId = Guid.NewGuid(), SheetId = Guid.NewGuid(), Reverse = true, ComponentId = Guid.NewGuid() },
        ["SetMotor"] = new SetMotorCommand { MotorId = Guid.NewGuid(), JointId = Guid.NewGuid(), SheetId = Guid.NewGuid(), Reverse = true, ComponentId = Guid.NewGuid() },
        ["RemoveMotor"] = new RemoveMotorCommand { MotorId = Guid.NewGuid() },
        ["AddSpring"] = new AddSpringCommand { SheetId = Guid.NewGuid(), JointId = Guid.NewGuid(), FreePlace = "-400.50" },
        ["SetSpring"] = new SetSpringCommand { SpringId = Guid.NewGuid(), SheetId = Guid.NewGuid(), JointId = Guid.NewGuid(), FreePlace = "1e-3" },
        ["RemoveSpring"] = new RemoveSpringCommand { SpringId = Guid.NewGuid() },
        ["AddTransmission"] = new AddTransmissionCommand { SheetId = Guid.NewGuid(), DriverJointId = Guid.NewGuid(), DrivenJointId = Guid.NewGuid(), RatioTop = "-1.0", RatioBottom = "345" },
        ["SetTransmission"] = new SetTransmissionCommand { TransmissionId = Guid.NewGuid(), SheetId = Guid.NewGuid(), DriverJointId = Guid.NewGuid(), DrivenJointId = Guid.NewGuid(), Lead = "8.00" },
        ["RemoveTransmission"] = new RemoveTransmissionCommand { TransmissionId = Guid.NewGuid() },
        ["AddMotion"] = new AddMotionCommand { MotionName = "Walk", Orders = "[{\"do\":\"wait\",\"for\":\"1.50\"}]", HeldBodyIds = Guid.NewGuid().ToString(), WeightX = 0, WeightY = 0.5, WeightZ = -1, AcceptedDelay = 0.25, AllowedGap = 0.1, AllowedTurn = "0.50" },
        ["SetMotion"] = new SetMotionCommand { MotionId = Guid.NewGuid(), MotionName = "Marche", Orders = "[]", HeldBodyIds = "a,b", WeightX = 1, WeightY = 0, WeightZ = 0 },
        ["SetMotionConditions"] = new SetMotionConditionsCommand { Gravity = 1.62, FrictionLow = 0.5, FrictionHigh = 2, AcceptedDelay = 0.2 },
        ["AddMotionTrial"] = new AddMotionTrialCommand { TrialName = "T", MotionId = Guid.NewGuid(), ResultKey = "k" },
        ["AddNamedSize"] = new AddNamedSizeCommand { SizeName = "paroi", Kind = "length", Formula = "3,20" },
        ["SetNamedSize"] = new SetNamedSizeCommand { NamedSizeId = Guid.NewGuid(), SizeName = "p", Formula = "{q} / 3" },
        ["RemoveNamedSize"] = new RemoveNamedSizeCommand { NamedSizeId = Guid.NewGuid(), Users = "keep" },
        ["SetSizeFormula"] = new SetSizeFormulaCommand { TargetId = Guid.NewGuid(), Field = "distance", Formula = "{p}" },
        ["RemoveMotionTrial"] = new RemoveMotionTrialCommand { TrialId = Guid.NewGuid() },
        ["RemoveMotion"] = new RemoveMotionCommand { MotionId = Guid.NewGuid() },
        ["SetFloor"] = new SetFloorCommand { Height = -0.1 - 0.2, NormalX = 0.5, NormalY = 0, NormalZ = 1, Surface = "steel" }, // ADR-0810, TASK-1632
        ["RemoveFloor"] = new RemoveFloorCommand(),
        ["SetContactShape"] = new SetContactShapeCommand { BodyId = Guid.NewGuid(), Kind = "wheel", CentreX = 0.1 + 0.2, CentreY = 1, CentreZ = 2, AxisX = 1, AxisY = 0, AxisZ = 0, Radius = 20.5, Width = 8, Surface = "rubber" },
        ["RemoveContactShape"] = new RemoveContactShapeCommand { BodyId = Guid.NewGuid() },
        ["AddComponent"] = new AddComponentCommand { ComponentName = "Battery", SheetId = Guid.NewGuid(), BodyId = Guid.NewGuid() },
        ["RenameComponent"] = new RenameComponentCommand { ComponentId = Guid.NewGuid(), ComponentName = "Card" },
        ["SetComponentSheet"] = new SetComponentSheetCommand { ComponentId = Guid.NewGuid(), SheetId = Guid.NewGuid() },
        ["SetComponentBody"] = new SetComponentBodyCommand { ComponentId = Guid.NewGuid(), BodyId = Guid.NewGuid() },
        ["SetComponentSetting"] = new SetComponentSettingCommand { ComponentId = Guid.NewGuid(), Key = "address", Value = "1" },
        ["RemoveComponent"] = new RemoveComponentCommand { ComponentId = Guid.NewGuid() },
        ["ConnectPins"] = new ConnectPinsCommand { ComponentA = Guid.NewGuid(), PinA = "p1", ComponentB = Guid.NewGuid(), PinB = "p2", Carrier = "wire", WireSheetId = Guid.NewGuid(), LengthMillimetres = "150.0", ConnectionName = "é", Color = "red" },
        ["ConnectPlugs"] = new ConnectPlugsCommand { ComponentA = Guid.NewGuid(), ConnectorA = "j1", ComponentB = Guid.NewGuid(), ConnectorB = "j2", CableSheetId = Guid.NewGuid(), LengthMillimetres = "200", ConnectionName = "C", PinMap = "1-3, 2-2" },
        ["SetConnection"] = new SetConnectionCommand { ConnectionId = Guid.NewGuid(), Carrier = "wire", WireSheetId = Guid.NewGuid(), LengthMillimetres = "10", ConnectionName = "N", Color = "black" },
        ["DisconnectPins"] = new DisconnectPinsCommand { ConnectionId = Guid.NewGuid() },
        ["SetWirePath"] = new SetWirePathCommand { ConnectionIds = $"{Guid.NewGuid()},{Guid.NewGuid()}", Points = $"{Guid.NewGuid()}:0:1.50:-2:false|{Guid.NewGuid()}:3:4:5:true", BendRadius = "17.0", Slack = "0" },
        ["RemoveWirePath"] = new RemoveWirePathCommand { WirePathId = Guid.NewGuid() },
        ["ConfirmPinOrder"] = new ConfirmPinOrderCommand { OwnerId = Guid.NewGuid(), ConnectorId = "j1", Method = "meter", Date = "2026-12-26", Note = "à la main" },
        ["SetElectricConditions"] = new SetElectricConditionsCommand { AmbientCelsius = "25", WantedMinutes = "10" },
        ["AddStrengthCheck"] = new AddStrengthCheckCommand { CheckName = "Couvercle", Kind = "catch", BodyId = Guid.NewGuid(), OtherBodyId = Guid.NewGuid(), ContentsMass = "12.50" },
        ["SetStrengthCheck"] = new SetStrengthCheckCommand { StrengthCheckId = Guid.NewGuid(), CheckName = "Lid", Kind = "catch", BodyId = Guid.NewGuid(), OtherBodyId = Guid.NewGuid(), ContentsMass = "0" },
        ["RemoveStrengthCheck"] = new RemoveStrengthCheckCommand { StrengthCheckId = Guid.NewGuid() },
        ["AddSavedView"] = new AddSavedViewCommand { CommandId = ViewId, View = new(ViewId, "Côté", new(0.1, -400, 200), new(0, 0, 0), new(0, 0, 1), 50, null, new(1, -1, 2), 0.8, 0.5) },
        ["SetSavedView"] = new SetSavedViewCommand { View = new(Guid.NewGuid(), "Top", new(0, 0, 200), new(0, 0, 0), new(0, 1, 0), null, 80.5, new(1, -1, 2), 0, 1) },
        ["RemoveSavedView"] = new RemoveSavedViewCommand { SavedViewId = Guid.NewGuid() },
        ["SetBodyMass"] = new SetBodyMassCommand { BodyId = Guid.NewGuid(), Mass = "50.0", MassLow = "49", MassHigh = "51.10", State = "measured", Source = "é" },
        ["SetBodyProcess"] = new SetBodyProcessCommand { BodyId = Guid.NewGuid(), ProcessId = Guid.NewGuid(), DownX = 0.1, DownY = -2, DownZ = 0 },
        // ADR-0197 (phase P14, TASK-0494).
        ["SetBodyRole"] = new SetBodyRoleCommand { BodyId = Guid.NewGuid(), Role = "context" },
        ["PlaceByConnectors"] = new PlaceByConnectorsCommand
        {
            ParentBodyId = Guid.NewGuid(), ParentDatumId = Guid.NewGuid(),
            ChildBodyId = Guid.NewGuid(), ChildFeatureId = Guid.NewGuid(), ChildElement = "-z", ChildItemId = Guid.NewGuid(),
            ParentMesh = "frame", ParentX1 = 1, ParentY1 = -0.0, ParentZ1 = 1e-300, ParentX2 = 0, ParentY2 = 0, ParentZ2 = 1, ParentX3 = 2, ParentY3 = 5e-324, ParentZ3 = 1.0 / 3,
            ChildMesh = "rim", ChildX1 = 1, ChildY1 = 0, ChildZ1 = 0, ChildX2 = 0, ChildY2 = 1, ChildZ2 = 0, ChildX3 = -1, ChildY3 = 0, ChildZ3 = -123456789.125,
        },
        ["Subtract"] = new SubtractCommand { MinuendBodyId = Guid.NewGuid(), SubtrahendBodyId = Guid.NewGuid() },
        ["Union"] = new UnionCommand { FirstBodyId = Guid.NewGuid(), SecondBodyId = Guid.NewGuid(), ExpectedDocumentVersion = 0 },
        ["Intersect"] = new IntersectCommand { FirstBodyId = Guid.NewGuid(), SecondBodyId = Guid.NewGuid() },
        // ADR-0198 item 1 (TASK-0496): the optional item and depth with a value.
        ["Hole"] = new HoleCommand { BodyId = Guid.NewGuid(), FeatureId = Guid.NewGuid(), Element = "side", ItemId = Guid.NewGuid(), X = 1.5, Y = -2.25, Z = 3, Diameter = 6.5, Depth = 4.75 },
        // ADR-0301 item 1 (TASK-0662).
        ["ChamferEdges"] = new ChamferEdgesCommand { BodyId = Guid.NewGuid(), Edges = $"face:{Guid.NewGuid()}:+y,face:{Guid.NewGuid()}:side:{Guid.NewGuid()}|face:{Guid.NewGuid()}:+x,face:{Guid.NewGuid()}:+z", Size = 0.1 + 0.2 },
        // ADR-0304 item 1 (TASK-0666).
        ["RoundEdges"] = new RoundEdgesCommand { BodyId = Guid.NewGuid(), Edges = $"face:{Guid.NewGuid()}:+y,face:{Guid.NewGuid()}:side:{Guid.NewGuid()}|face:{Guid.NewGuid()}:+x,face:{Guid.NewGuid()}:+z", Radius = 0.1 + 0.2 },
        // ADR-0606 item 1 (TASK-1209).
        ["RepeatShape"] = new RepeatShapeCommand
        {
            BodyId = Guid.NewGuid(), FeatureId = Guid.NewGuid(), Element = "side", ItemId = Guid.NewGuid(), Shape = "rib", Section = "rectangle", Width = 1.2, Height = 0.8,
            DirectionX = 0.1 + 0.2, DirectionY = -2, DirectionZ = 3.5, Mode = "fixed", Pitch = 4.8, Count = 7, Margin = 3.2, MarginLow = 0.5, MarginHigh = 0.25, Clearance = 1.5,
        },
        // ADR-0607 item 1 (TASK-1210).
        ["CutForLid"] = new CutForLidCommand
        {
            BodyId = Guid.NewGuid(), Kind = "slide", OpenFace = "+z", DirectionX = 0.1, DirectionY = 0.2, DirectionZ = 0.3, WallSide = 3.2, GrooveDepth = 1.6, GrooveHeight = 2.52,
            LidThickness = 2.4, LipThickness = 0.1 + 0.2, GapFunction = "slide-wide", LidLengthExtra = -0.5, LidWidthExtra = 0.7,
            Catch = "arms", ArmLength = 55, ArmWidth = 0.1 + 5.5, SlitWidth = 1.6, HookLength = 2, NotchLength = 3.2, NotchDepth = 1.4, BumpHeight = 1, BumpCrest = 0.4,
            PinDiameter = 3, PinLength = 30, KnuckleDiameter = 7, KnuckleWidth = 0.1 + 7.9, KnuckleCount = 3, LidHeight = 17.4, Wall = 2.4, RimDepth = 5, RimThickness = 1.6, Gap = 0.1 + 0.2,
        },
        ["CreateLid"] = new CreateLidCommand { CutId = Guid.NewGuid(), BodyName = "lid" },
        ["SetLid"] = new SetLidCommand
        {
            CutId = Guid.NewGuid(), Kind = "slide", OpenFace = "+z", DirectionX = 0.1, DirectionY = 0.2, DirectionZ = 0.3, WallSide = 3.2, GrooveDepth = 1.6, GrooveHeight = 2.52,
            LidThickness = 2.4, LipThickness = 0.1 + 0.2, GapFunction = "slide-fine", LidLengthExtra = 0.5, LidWidthExtra = -0.7,
            Catch = "arms", ArmLength = 55, ArmWidth = 0.1 + 5.5, SlitWidth = 1.6, HookLength = 2, NotchLength = 3.2, NotchDepth = 1.4, BumpHeight = 1, BumpCrest = 0.4,
            PinDiameter = 3, PinLength = 30, KnuckleDiameter = 7, KnuckleWidth = 0.1 + 7.9, KnuckleCount = 3, LidHeight = 17.4, Wall = 2.4, RimDepth = 5, RimThickness = 1.6, Gap = 0.1 + 0.2,
        },
        ["AddTongue"] = new AddTongueCommand { BodyId = Guid.NewGuid(), Edges = "face:a", Thickness = 0.1 + 0.2, Height = 2 },
        ["CutTongueGroove"] = new CutTongueGrooveCommand { TongueId = Guid.NewGuid(), BodyId = Guid.NewGuid(), GapFunction = "drop-in" },
        ["SetTongue"] = new SetTongueCommand { TongueId = Guid.NewGuid(), Thickness = 1.6, Height = 0.1 + 0.2 },
        ["HollowBody"] = new HollowBodyCommand { BodyId = Guid.NewGuid(), Thickness = 0.1 + 0.2, OpenFaces = "+z|-x", Keep = "inside" },
        ["RenameBody"] = new RenameBodyCommand { BodyId = Guid.NewGuid(), NewName = "" },
        ["SetBodyVisibility"] = new SetBodyVisibilityCommand { BodyId = Guid.NewGuid(), Visible = false },
        ["Undo"] = new UndoCommand { ExpectedDocumentVersion = 4 },
        ["Redo"] = new RedoCommand(),
        ["CreateSketch"] = new CreateSketchCommand { DatumId = Design.Contracts.Sketch.Datums.XZ.Id, SketchName = "plate é 𝄞" },
        ["AddSketchPoint"] = new AddSketchPointCommand { SketchId = Guid.NewGuid(), X = -0.0, Y = 1e-310 },
        ["AddSketchLine"] = new AddSketchLineCommand { SketchId = Guid.NewGuid(), StartPointId = Guid.NewGuid(), EndPointId = Guid.NewGuid() },
        ["AddSketchCircle"] = new AddSketchCircleCommand { SketchId = Guid.NewGuid(), CenterPointId = Guid.NewGuid(), Radius = 2.5 },
        ["AddSketchArc"] = new AddSketchArcCommand { SketchId = Guid.NewGuid(), CenterPointId = Guid.NewGuid(), StartPointId = Guid.NewGuid(), EndPointId = Guid.NewGuid() },
        ["AddSketchConstraint"] = new AddSketchConstraintCommand { SketchId = Guid.NewGuid(), Kind = "fixed", First = Guid.NewGuid(), Value = 0.1, SecondValue = -0.0 },
        ["SetSketchConstraintValue"] = new SetSketchConstraintValueCommand { SketchId = Guid.NewGuid(), ConstraintId = Guid.NewGuid(), Value = double.MaxValue },
        ["MoveSketchPoint"] = new MoveSketchPointCommand { SketchId = Guid.NewGuid(), PointId = Guid.NewGuid(), X = 123456789.125, Y = -1e-300 },
        ["DeleteSketchItem"] = new DeleteSketchItemCommand { SketchId = Guid.NewGuid(), ItemId = Guid.NewGuid() },
        ["Extrude"] = new ExtrudeCommand { SketchId = Guid.NewGuid(), Distance = -2.5 },
        ["PlaceImage"] = new PlaceImageCommand
        {
            Asset = new string('a', 64), DatumId = Design.Contracts.Sketch.Datums.XZ.Id, Width = 640, Height = 480, OriginU = -1.5, OriginV = 2.25, Scale = 0.125,
        },
        ["CalibrateImage"] = new CalibrateImageCommand { ImageId = Guid.NewGuid(), X1 = 1, Y1 = 2.5, X2 = -3, Y2 = 4, Distance = 12.75 },
        ["SetExtrudeDistance"] = new SetExtrudeDistanceCommand { ExtrudeId = Guid.NewGuid(), Distance = -7.25 },
        ["SetBoxSize"] = new SetBoxSizeCommand { BoxId = Guid.NewGuid(), SizeX = 1.5, SizeY = 2.25, SizeZ = 3.125 },
        ["FreeBase"] = new FreeBaseCommand { FeatureId = Guid.NewGuid(), CellsX = 2, CellsY = 3, CellsZ = 4 },
        ["MoveCagePoints"] = new MoveCagePointsCommand { FeatureId = Guid.NewGuid(), Points = "3,8", Dx = 0.1, Dy = -2.5, Dz = 3, Mirror = "xy" },
        ["SetCageCrease"] = new SetCageCreaseCommand { FeatureId = Guid.NewGuid(), Edges = "3:8,8:9", Crease = 255 },
        ["KeepMatter"] = new KeepMatterCommand { FeatureId = Guid.NewGuid(), StepId = Guid.NewGuid(), Thickness = 1.6 },
        ["UnfreeBase"] = new UnfreeBaseCommand { FeatureId = Guid.NewGuid() },
        ["SetCylinderSize"] = new SetCylinderSizeCommand { CylinderId = Guid.NewGuid(), Radius = 4.5, Height = 6.75 },
        ["SetConeSize"] = new SetConeSizeCommand { ConeId = Guid.NewGuid(), Radius = 0.1 + 0.2, Height = 6.75 },
        ["SetSphereSize"] = new SetSphereSizeCommand { SphereId = Guid.NewGuid(), Radius = 1.0 / 3 },
        ["SetChamfer"] = new SetChamferCommand { ChamferId = Guid.NewGuid(), Edges = $"face:{Guid.NewGuid()}:+x,face:{Guid.NewGuid()}:+y", Size = 0.1 + 0.2 },
        ["SetRound"] = new SetRoundCommand { RoundId = Guid.NewGuid(), Edges = $"face:{Guid.NewGuid()}:side:{Guid.NewGuid()},face:{Guid.NewGuid()}:-z", Radius = 1.0 / 3 },
        ["SetRepeat"] = new SetRepeatCommand
        {
            RepeatId = Guid.NewGuid(), Shape = "rib", Section = "rectangle", Width = 0.1 + 0.2, Height = 1.0 / 3, DirectionX = 0.5, DirectionY = -1, DirectionZ = 0.25,
            Mode = "fixed", Pitch = 2.2, Count = 7, Margin = 3.2, MarginLow = 1.1, MarginHigh = 0.7, Clearance = 1.3,
        },
        ["SetHollow"] = new SetHollowCommand { HollowId = Guid.NewGuid(), Thickness = 0.1 + 0.2, OpenFaces = "+z|-x", Keep = "inside" },
        // ADR-0617 item 1 (TASK-1227).
        ["MirrorBody"] = new MirrorBodyCommand { BodyId = Guid.NewGuid(), Mode = "joined", Plane = "yz", DatumId = Guid.NewGuid(), FeatureId = Guid.NewGuid(), Element = "side", ItemId = Guid.NewGuid() },
        ["SetMirror"] = new SetMirrorCommand { MirrorId = Guid.NewGuid(), Plane = "xz", DatumId = Guid.NewGuid(), FeatureId = Guid.NewGuid(), Element = "side", ItemId = Guid.NewGuid() },
        ["RemoveFeature"] = new RemoveFeatureCommand { FeatureId = Guid.NewGuid() },
        ["RemoveBody"] = new RemoveBodyCommand { BodyId = Guid.NewGuid() },
        ["CreateDatum"] = new CreateDatumCommand { FeatureId = Guid.NewGuid(), Element = "side", ItemId = Guid.NewGuid(), DatumName = "Wall" },
        ["AddSketchReference"] = new AddSketchReferenceCommand { SketchId = Guid.NewGuid(), FeatureId = Guid.NewGuid(), Element = "sideEdge", ItemId = Guid.NewGuid() },
        ["AddPartReference"] = new AddPartReferenceCommand { Part = new string('b', 64), Version = 7, X = -2.5, Y = 0.125, Z = 1e-3 },
        ["ImportStl"] = new ImportStlCommand { Asset = new string('c', 64), BodyName = "bracket.stl" },
        ["CreateSheet"] = new CreateSheetCommand { SheetName = "Sheet 1", Paper = "A3", Landscape = false, ThirdAngle = true },
        ["RenameSheet"] = new RenameSheetCommand { SheetId = Guid.NewGuid(), SheetName = "Bracket" },
        ["RemoveSheet"] = new RemoveSheetCommand { SheetId = Guid.NewGuid() },
        ["AddSheetView"] = new AddSheetViewCommand { SheetId = Guid.NewGuid(), RightX = 1, RightY = 0, RightZ = 0, UpX = 0, UpY = 0, UpZ = 1, EyeX = 0, EyeY = -1, EyeZ = 0.5, ScaleNumerator = 1, ScaleDenominator = 2, X = 100.5, Y = 80 },
        ["MoveSheetView"] = new MoveSheetViewCommand { SheetId = Guid.NewGuid(), ViewId = Guid.NewGuid(), X = 50, Y = 60.25 },
        ["SetSheetViewLines"] = new SetSheetViewLinesCommand { SheetId = Guid.NewGuid(), ViewId = Guid.NewGuid(), HiddenLines = false, CentreLines = true },
        ["RemoveSheetView"] = new RemoveSheetViewCommand { SheetId = Guid.NewGuid(), ViewId = Guid.NewGuid() },
        ["MoveSheetViews"] = new MoveSheetViewsCommand { SheetId = Guid.NewGuid(), ViewId = Guid.NewGuid(), X = 120.5, Y = 90, Aligned = true },
        ["AddSheetSection"] = new AddSheetSectionCommand { SheetId = Guid.NewGuid(), ViewId = Guid.NewGuid(), Look = "left", PointX = 1.5, PointY = -2, PointZ = 30, X = 120.5, Y = 90, Letter = "B" },
        ["SetSheetTitle"] = new SetSheetTitleCommand { SheetId = Guid.NewGuid(), Title = "Bracket é 𝄞", IdentificationNumber = "DWG-0042", IssueDate = "2026-11-21", DocumentType = "" },
        ["ScaleSheetView"] = new ScaleSheetViewCommand { SheetId = Guid.NewGuid(), ViewId = Guid.NewGuid(), ScaleNumerator = 2, ScaleDenominator = 5 },
        ["PlaceSheetDimension"] = new PlaceSheetDimensionCommand { SheetId = Guid.NewGuid(), ViewId = Guid.NewGuid(), Source = Guid.NewGuid(), SourceKind = "distance", X = 120.5, Y = 33.25, DimensionId = Guid.NewGuid() },
        ["RemoveSheetDimension"] = new RemoveSheetDimensionCommand { SheetId = Guid.NewGuid(), DimensionId = Guid.NewGuid() },
    };

    // ADR-0015 item 11: each handler has an encoder, and Create(Encode(c)) gives c.
    [Fact]
    public void Each_Handler_Of_The_Catalog_Reads_Back_Its_Own_Command()
    {
        var registry = new CommandRegistry();
        foreach (var handler in HandlerCatalog.CommandHandlers())
            registry.Register(handler);

        foreach (var handler in HandlerCatalog.CommandHandlers())
        {
            Assert.True(handler is ICommandEncoder, $"The handler of {handler.CommandName} has no encoder (ADR-0015 item 11).");
            Assert.True(Samples.TryGetValue(handler.CommandName, out var sample), $"The test has no sample command of {handler.CommandName}.");

            var line = EntryCodec.Entry(7, new BackendIdentity("managed", "1"), sample, ((ICommandEncoder)handler).Encode(sample), null, out var refusal);
            Assert.True(line is not null, refusal);
            var entry = EntryCodec.ReadEntry(line, registry);

            Assert.Equal(7, entry.Version);
            Assert.Equal(new BackendIdentity("managed", "1"), entry.Backend);
            Assert.Equal(sample, entry.Command);
        }
    }

    // ADR-0015 item 12: the bits of each edge value survive a write and a read.
    [Theory]
    [InlineData(-0.0)]
    [InlineData(double.Epsilon)]
    [InlineData(0.1)]
    [InlineData(double.MaxValue)]
    [InlineData(-2.2250738585072014E-308)]
    public void A_Number_Keeps_Its_Bits_Through_A_Line(double value)
    {
        var registry = new CommandRegistry();
        var handler = new TranslateCommandHandler();
        registry.Register(handler);
        var command = new TranslateCommand { BodyId = Guid.NewGuid(), Dx = value, Dy = value, Dz = value };

        var line = EntryCodec.Entry(1, new BackendIdentity("managed", "1"), command, handler.Encode(command), null, out _)!;
        var read = (TranslateCommand)EntryCodec.ReadEntry(line, registry).Command;

        Assert.Equal(BitConverter.DoubleToInt64Bits(value), BitConverter.DoubleToInt64Bits(read.Dx));
    }

    // Each command of the catalog, on the native backend, in a real file.
    [NativeManifoldFact]
    public async Task A_File_That_A_Session_Wrote_Opens_To_The_Same_Document()
    {
        var path = FileNamed("scene");
        using var firstBackend = new ManifoldGeometryBackend();
        using var secondBackend = new ManifoldGeometryBackend();
        var first = NewSession(firstBackend);
        DocumentFile.Create(first, path);
        await ApplyScene(first);
        var expected = await State(first);
        first.Close();

        var second = NewSession(secondBackend);
        var warnings = await DocumentFile.Open(second, path);

        Assert.Empty(warnings);
        AssertSameState(expected, await State(second));
        Assert.NotEqual(first.DocumentId, second.DocumentId);
        Assert.Equal(path, second.FilePath);
        second.Close();
        Assert.Equal(7, File.ReadAllLines(path).Length);
    }

    [Fact]
    public async Task A_Session_That_Opened_A_File_Writes_Its_Later_Commands_To_It()
    {
        var path = FileNamed("later");
        var first = NewSession();
        DocumentFile.Create(first, path);
        await first.Apply(new NoOpCommand { Echo = "one" });
        first.Close();

        var second = NewSession();
        await DocumentFile.Open(second, path);
        await second.Apply(new NoOpCommand { Echo = "two" });
        var expected = await State(second);
        second.Close();

        var third = NewSession();
        await DocumentFile.Open(third, path);
        Assert.Equal(expected.Log, (await State(third)).Log);
        Assert.Equal(2, (await State(third)).Version);
        third.Close();
    }

    // ADR-0031 item 3: an open rebuilds the history from the entries, so an undo and a
    // redo continue after a stop. Each command of the catalog, on the native backend.
    [NativeManifoldFact]
    public async Task An_Undo_And_A_Redo_Continue_After_An_Open_Of_The_File()
    {
        var path = FileNamed("history");
        using var firstBackend = new ManifoldGeometryBackend();
        using var secondBackend = new ManifoldGeometryBackend();
        var first = NewSession(firstBackend);
        DocumentFile.Create(first, path);
        await ApplyScene(first);
        await first.Apply(new UndoCommand());
        var afterFourSteps = await State(first);
        await first.Apply(new UndoCommand());
        await first.Apply(new UndoCommand());
        await first.Apply(new RedoCommand());
        var expected = await State(first);
        first.Close();

        var second = NewSession(secondBackend);
        await DocumentFile.Open(second, path);
        AssertSameState(expected, await State(second));

        var redo = await second.Apply(new RedoCommand());
        Assert.Equal(CommandStatus.Applied, redo.Status);
        Assert.Equal(afterFourSteps.Bodies, (await State(second)).Bodies);
        var undo = await second.Apply(new UndoCommand());
        Assert.Equal(CommandStatus.Applied, undo.Status);
        second.Close();
        Assert.Equal(1 + 6 + 4 + 2, File.ReadAllLines(path).Length);
    }

    // ADR-0015 item 4: a failed write rejects the command, the Document does not
    // change, and the session refuses each later command before its handler runs.
    [Fact]
    public async Task A_Failed_Write_Rejects_The_Command_And_Each_Later_Command()
    {
        var session = NewSession();
        var stream = new FailingStream();
        session.Attach(DocumentJournal.ForTest(FileNamed("failing"), Document.Millimetre, stream));

        var first = await session.Apply(new CreateBoxCommand { SizeX = 1, SizeY = 1, SizeZ = 1 });
        // A stale version shows that the refusal comes before each other check.
        var second = await session.Apply(new NoOpCommand { Echo = "after", ExpectedDocumentVersion = 99 });

        Assert.Equal(CommandStatus.Rejected, first.Status);
        Assert.Equal(DiagnosticCodes.IoWriteFailed, first.Error!.Code);
        Assert.Equal(CommandStatus.Rejected, second.Status);
        Assert.Equal(DiagnosticCodes.IoWriteFailed, second.Error!.Code);
        var state = await State(session);
        Assert.Equal(0, state.Version);
        Assert.Empty(state.Bodies);
        Assert.Equal(1, stream.Writes);
    }

    [Fact]
    public async Task A_Command_That_The_File_Cannot_Hold_Is_Rejected_Before_The_Write()
    {
        var path = FileNamed("text");
        var session = NewSession();
        DocumentFile.Create(session, path);

        var result = await session.Apply(new NoOpCommand { Echo = "a\uD800b" });
        var infinite = new TranslateCommand { BodyId = Guid.NewGuid(), Dx = double.PositiveInfinity, Dy = 0, Dz = 0 };
        session.Close();

        Assert.Equal(DiagnosticCodes.IoNotEncodable, result.Error!.Code);
        Assert.Equal(0, result.DocumentVersion);
        Assert.Null(EntryCodec.Entry(1, new BackendIdentity("managed", "1"), infinite, new TranslateCommandHandler().Encode(infinite), null, out _));
        Assert.Single(File.ReadAllLines(path));
    }

    // ADR-0015 item 8: a torn last line is cut off with a warning, and the file then
    // takes the next entry at the right place. A torn line is a tail with no line feed, or
    // a complete last line that is not JSON.
    [Theory]
    [InlineData("{\"version\":2,\"backend\"")]
    [InlineData("{\"version\":2,\"backend\"\n")]
    public async Task A_Torn_Last_Line_Is_Cut_Off_With_A_Warning(string tail)
    {
        var path = FileNamed("torn");
        var first = NewSession();
        DocumentFile.Create(first, path);
        await first.Apply(new NoOpCommand { Echo = "one" });
        first.Close();
        var length = new FileInfo(path).Length;
        File.AppendAllText(path, tail);

        var second = NewSession();
        var warnings = await DocumentFile.Open(second, path);
        await second.Apply(new NoOpCommand { Echo = "two" });
        second.Close();

        Assert.Equal(DiagnosticCodes.IoTruncated, Assert.Single(warnings).Code);
        var third = NewSession();
        await DocumentFile.Open(third, path);
        Assert.Equal(2, (await State(third)).Version);
        third.Close();
        Assert.True(new FileInfo(path).Length > length);
    }

    // E76 of the second codebase review of 2026-10-28: a complete last line that is JSON and
    // does not bind refuses the open, and the file keeps it. The open cut it, so a file of a
    // newer engine lost its last command when an older engine opened it.
    [Theory]
    [InlineData("\"name\":\"NoOp\"", "\"name\":\"Fillet\"")]
    [InlineData("\"schemaVersion\":1", "\"schemaVersion\":99")]
    [InlineData("\"echo\":\"two\"", "\"echo\":2")]
    [InlineData("\"backend\":", "\"engine\":")]
    public async Task A_Complete_Last_Line_That_Does_Not_Bind_Refuses_The_Open_And_Stays(string from, string to)
    {
        var path = FileNamed("newer");
        var first = NewSession();
        DocumentFile.Create(first, path);
        await first.Apply(new NoOpCommand { Echo = "one" });
        await first.Apply(new NoOpCommand { Echo = "two" });
        first.Close();
        var lines = File.ReadAllText(path).Split('\n');
        var last = lines.Length - 2;
        Assert.Contains(from, lines[last], StringComparison.Ordinal);
        lines[last] = lines[last].Replace(from, to, StringComparison.Ordinal);
        File.WriteAllText(path, string.Join("\n", lines));
        var bytes = File.ReadAllBytes(path);

        var second = NewSession();
        var error = await Assert.ThrowsAsync<DocumentFileException>(() => DocumentFile.Open(second, path));

        Assert.Equal(DiagnosticCodes.IoLoadFailed, error.Code);
        Assert.Equal(bytes, File.ReadAllBytes(path));
    }

    [Fact]
    public async Task A_Bad_Line_Before_The_Last_Line_Refuses_The_Open()
    {
        var path = FileNamed("bad");
        var first = NewSession();
        DocumentFile.Create(first, path);
        await first.Apply(new NoOpCommand { Echo = "one" });
        await first.Apply(new NoOpCommand { Echo = "two" });
        first.Close();
        var lines = File.ReadAllLines(path);
        lines[1] = "{not json";
        File.WriteAllText(path, string.Join("\n", lines) + "\n");

        var error = await Assert.ThrowsAsync<DocumentFileException>(() => DocumentFile.Open(NewSession(), path));

        Assert.Equal(DiagnosticCodes.IoLoadFailed, error.Code);
    }

    [Theory]
    [InlineData("\"version\":1,", "\"version\":2,")]
    [InlineData("\"name\":\"NoOp\"", "\"name\":\"NoSuchCommand\"")]
    [InlineData("\"echo\":\"one\"", "\"echo\":null")]
    public async Task An_Entry_That_Does_Not_Agree_Refuses_The_Open(string from, string to)
    {
        var path = FileNamed("disagree");
        var first = NewSession();
        DocumentFile.Create(first, path);
        await first.Apply(new NoOpCommand { Echo = "one" });
        await first.Apply(new NoOpCommand { Echo = "two" });
        first.Close();
        var text = File.ReadAllText(path);
        Assert.Contains(from, text, StringComparison.Ordinal);
        var index = text.IndexOf(from, StringComparison.Ordinal);
        File.WriteAllText(path, text[..index] + to + text[(index + from.Length)..]);

        var error = await Assert.ThrowsAsync<DocumentFileException>(() => DocumentFile.Open(NewSession(), path));

        Assert.Equal(DiagnosticCodes.IoLoadFailed, error.Code);
    }

    // ADR-0015 item 6: a replay uses the recorded backend.
    [Fact]
    public async Task An_Entry_Of_Another_Backend_Refuses_The_Open()
    {
        var path = FileNamed("backend");
        var first = NewSession();
        DocumentFile.Create(first, path);
        await first.Apply(new NoOpCommand { Echo = "one" });
        first.Close();

        var error = await Assert.ThrowsAsync<DocumentFileException>(() => DocumentFile.Open(NewSession(NullGeometryBackend.Instance), path));

        Assert.Equal(DiagnosticCodes.IoBackendMismatch, error.Code);
    }

    [Fact]
    public async Task Another_Version_Of_The_Backend_Gives_One_Warning_And_The_Open_Continues()
    {
        var path = FileNamed("version");
        var first = NewSession();
        DocumentFile.Create(first, path);
        await first.Apply(new NoOpCommand { Echo = "one" });
        await first.Apply(new NoOpCommand { Echo = "two" });
        first.Close();
        File.WriteAllText(path, File.ReadAllText(path).Replace("\"version\":\"1\"", "\"version\":\"0\"", StringComparison.Ordinal));

        var second = NewSession();
        var warnings = await DocumentFile.Open(second, path);

        Assert.Equal(DiagnosticCodes.IoBackendVersion, Assert.Single(warnings).Code);
        Assert.Equal(2, (await State(second)).Version);
        second.Close();
    }

    [Theory]
    [InlineData("\"lengthUnit\":\"mm\"", "\"lengthUnit\":\"m\"")]
    [InlineData("\"formatVersion\":1", "\"formatVersion\":2")]
    [InlineData("3dengine-document", "another-document")]
    public void A_Header_That_This_Engine_Does_Not_Read_Refuses_The_Open(string from, string to)
    {
        var path = FileNamed("header");
        File.WriteAllText(path, EntryCodec.Header(Document.Millimetre).Replace(from, to, StringComparison.Ordinal) + "\n");

        var error = Assert.Throws<DocumentFileException>(() => DocumentFile.ReadLengthUnit(path));

        Assert.Equal(DiagnosticCodes.IoLoadFailed, error.Code);
    }

    // ADR-0015 item 9: a document with no name has no file before its first command,
    // and a save moves the file to the name; later entries go there.
    [Fact]
    public async Task A_Document_With_No_Name_Writes_From_Its_First_Command_And_A_Save_Moves_It()
    {
        var unsaved = Path.Combine(_folder, "unsaved");
        var session = NewSession();
        DocumentFile.Unsaved(session, unsaved);
        var unsavedPath = session.FilePath!;
        Assert.False(File.Exists(unsavedPath));

        await session.Apply(new NoOpCommand { Echo = "one" });
        Assert.True(File.Exists(Path.Combine(unsaved, session.DocumentId.ToString("D") + DocumentFile.Extension)));

        var target = FileNamed("saved");
        Assert.Null(await session.SaveAs(target));
        await session.Apply(new NoOpCommand { Echo = "two" });
        var expected = await State(session);
        session.Close();

        Assert.False(File.Exists(unsavedPath));
        var reopened = NewSession();
        await DocumentFile.Open(reopened, target);
        AssertSameState(expected, await State(reopened));
        reopened.Close();
    }

    [Fact]
    public async Task A_Save_To_A_File_That_Exists_Fails_And_The_File_Stays()
    {
        var path = FileNamed("first");
        var other = FileNamed("other");
        File.WriteAllText(other, "keep");
        var session = NewSession();
        DocumentFile.Create(session, path);
        await session.Apply(new NoOpCommand { Echo = "one" });

        var error = await session.SaveAs(other);
        await session.Apply(new NoOpCommand { Echo = "two" });
        session.Close();

        Assert.Equal(DiagnosticCodes.IoSaveFailed, error!.Code);
        Assert.Equal("keep", File.ReadAllText(other));
        Assert.Equal(3, File.ReadAllLines(path).Length);
    }

    // Finding E75 of the second codebase review of 2026-10-28: the live bus applies a
    // CommandId again after the cache forgot it (E17), so the file holds it two times.
    // The open looked in the cache, skipped the second entry with no error, and gave
    // another Document; the next command then made the file impossible to open.
    [Fact]
    public async Task An_Open_Applies_An_Entry_Whose_CommandId_Came_Before()
    {
        var path = FileNamed("again");
        var live = NewSession();
        DocumentFile.Create(live, path);
        var box = await live.Apply(new CreateBoxCommand { SizeX = 1, SizeY = 1, SizeZ = 1 });
        var body = (Guid)box.Outputs.Values["bodyId"]!;
        var hide = new SetBodyVisibilityCommand { BodyId = body, Visible = false };
        await live.Apply(hide);
        await live.Apply(new SetBodyVisibilityCommand { BodyId = body, Visible = true });
        for (var index = 0; index < IdempotencyCache.DefaultCapacity; index++)
            await live.Apply(new RedoCommand());
        var again = await live.Apply(hide with { });
        var expected = await State(live);
        live.Close();

        var opened = NewSession();
        await DocumentFile.Open(opened, path);
        var actual = await State(opened);
        var next = await opened.Apply(new NoOpCommand { Echo = "next" });
        opened.Close();
        var third = NewSession();
        await DocumentFile.Open(third, path);
        var reopened = await State(third);
        third.Close();

        Assert.Equal((CommandStatus.Applied, 4L), (again.Status, again.DocumentVersion));
        Assert.Contains(expected.Bodies, text => text.StartsWith(body.ToString(), StringComparison.Ordinal) && text.EndsWith(" False", StringComparison.Ordinal));
        AssertSameState(expected, actual);
        Assert.Equal(5, next.DocumentVersion);
        Assert.Equal(5, reopened.Version);
    }

    // Finding E100 of the codebase review of 2026-10-30 (b) (TASK-0123, answer Q1 A): up to v0.117
    // a move that a client sent again after the cache forgot it entered the log two times, and the
    // guard of E95 refused the second entry at the open, so the file did not open. The file here is
    // the file of v0.117: the line of the move again, with the next version. A move sent again to a
    // live session is still refused (SketchGapTests).
    [Fact]
    public async Task An_Open_Applies_A_Move_That_A_Client_Sent_Again()
    {
        var path = FileNamed("move-again");
        var live = NewSession();
        DocumentFile.Create(live, path);
        var sketch = (Guid)(await live.Apply(new CreateSketchCommand { DatumId = Design.Contracts.Sketch.Datums.XY.Id })).Outputs.Values["sketchId"]!;
        var point = (Guid)(await live.Apply(new AddSketchPointCommand { SketchId = sketch, X = 1, Y = 1 })).Outputs.Values["pointId"]!;
        await live.Apply(new MoveSketchPointCommand { SketchId = sketch, PointId = point, X = 2, Y = 2 });
        live.Close();
        var lines = File.ReadAllLines(path).ToList();
        var again = System.Text.Json.Nodes.JsonNode.Parse(lines[^1])!.AsObject();
        again["version"] = lines.Count;
        lines.Add(again.ToJsonString());
        File.WriteAllLines(path, lines);

        var opened = NewSession();
        var warnings = await DocumentFile.Open(opened, path);
        var (version, moved) = await opened.Read((document, _) => (document.Version, document.Sketches.Single().Points.Single(p => p.Id == point)));
        opened.Close();

        Assert.Empty(warnings);
        Assert.Equal(4, version);
        Assert.Equal((2.0, 2.0), (moved.X, moved.Y));
    }

    // ADR-0015 item 8: the versions of the entries count from 1, so an open needs a new
    // session. An open into a session with a command wrote a file that did not open
    // again (E75).
    [Fact]
    public async Task An_Open_Refuses_A_Session_That_Has_A_Command()
    {
        var path = FileNamed("source");
        var writer = NewSession();
        DocumentFile.Create(writer, path);
        await writer.Apply(new NoOpCommand { Echo = "one" });
        writer.Close();
        var session = NewSession();
        await session.Apply(new NoOpCommand { Echo = "before" });

        var refusal = await Assert.ThrowsAsync<DocumentFileException>(() => DocumentFile.Open(session, path));
        var version = await session.Read((document, _) => document.Version);
        session.Close();

        Assert.Equal(DiagnosticCodes.IoLoadFailed, refusal.Code);
        Assert.Equal(1, version);
        Assert.Equal(2, File.ReadAllLines(path).Length);
    }

    // E78 of the second codebase review of 2026-10-28: the writer refuses a number that
    // is not finite, so the reader refuses it too. 1e400 read as an infinity.
    [Fact]
    public async Task A_Number_That_Is_Not_Finite_Refuses_The_Open()
    {
        var path = FileNamed("infinite");
        var first = NewSession();
        DocumentFile.Create(first, path);
        await first.Apply(new CreateBoxCommand { SizeX = 2, SizeY = 3, SizeZ = 4 });
        await first.Apply(new NoOpCommand { Echo = "after" });
        first.Close();
        var text = File.ReadAllText(path);
        Assert.Contains("\"sizeX\":2", text, StringComparison.Ordinal);
        File.WriteAllText(path, text.Replace("\"sizeX\":2", "\"sizeX\":1e400", StringComparison.Ordinal));

        var second = NewSession();
        var error = await Assert.ThrowsAsync<DocumentFileException>(() => DocumentFile.Open(second, path));

        Assert.Equal(DiagnosticCodes.IoLoadFailed, error.Code);
        Assert.Equal(0, (await State(second)).Version);
    }

    // E82: each failure of the file and of an open gives a DocumentFileException with its
    // code. A path of a folder gave an UnauthorizedAccessException or a plain IOException.
    [Fact]
    public void A_File_That_Cannot_Be_Made_Gives_The_Code_Of_An_Open()
    {
        var error = Assert.Throws<DocumentFileException>(() => DocumentFile.Create(NewSession(), _folder));

        Assert.Equal(DiagnosticCodes.IoLoadFailed, error.Code);
    }

    // E82, and E28 of the review of 2026-10-08 for an open: an exception of a handler left
    // the open with no code.
    [Fact]
    public async Task An_Exception_Of_A_Handler_During_An_Open_Gives_The_Code_Of_An_Open()
    {
        var path = FileNamed("throws");
        var first = NewSession();
        DocumentFile.Create(first, path);
        await first.Apply(new CreateBoxCommand { SizeX = 1, SizeY = 1, SizeZ = 1 });
        first.Close();

        var error = await Assert.ThrowsAsync<DocumentFileException>(() => DocumentFile.Open(NewSession(new ThrowingBackend()), path));

        Assert.Equal(DiagnosticCodes.IoLoadFailed, error.Code);
        Assert.Contains(nameof(InvalidCastException), error.Message, StringComparison.Ordinal);
    }

    // E83: an open holds the file before the entries apply. A file that another session
    // holds applied each entry, and then failed with no code. On Linux and macOS .NET takes
    // no lock for a write with the share of a read, so only Windows refuses the hold
    // (ADR-0015 item 13: the lock is advisory there).
    [Fact]
    public async Task An_Open_Of_A_File_That_Another_Session_Holds_Applies_No_Entry()
    {
        if (!OperatingSystem.IsWindows())
            return;

        var path = FileNamed("held");
        var holder = NewSession();
        DocumentFile.Create(holder, path);
        await holder.Apply(new NoOpCommand { Echo = "one" });
        try
        {
            var second = NewSession();
            var error = await Assert.ThrowsAsync<DocumentFileException>(() => DocumentFile.Open(second, path));

            Assert.Equal(DiagnosticCodes.IoLoadFailed, error.Code);
            Assert.Equal(0, (await State(second)).Version);
        }
        finally
        {
            holder.Close();
        }
    }

    // E84: a failure of the first open of a document with no name breaks the journal, as a
    // failed write does. The journal stayed whole and wrote again at the next command.
    [Fact]
    public async Task A_Failed_First_Open_Breaks_The_Journal()
    {
        var blocker = Path.Combine(_folder, "unsaved");
        File.WriteAllText(blocker, "a file where the folder must be");
        var session = NewSession();
        DocumentFile.Unsaved(session, blocker);

        var first = await session.Apply(new NoOpCommand { Echo = "one" });
        File.Delete(blocker);
        var second = await session.Apply(new NoOpCommand { Echo = "two" });
        session.Close();

        Assert.Equal(DiagnosticCodes.IoWriteFailed, first.Error!.Code);
        Assert.Equal(DiagnosticCodes.IoWriteFailed, second.Error!.Code);
        Assert.False(Directory.Exists(blocker));
    }

    // Finding E158 of the codebase review of 2026-11-06 (d) (TASK-0242): a path with a NUL character gives the code of a load
    // that fails from each reader of a file, not an ArgumentException.
    [Fact]
    public async Task Each_Reader_Of_A_File_Gives_A_Code_For_A_Path_That_Is_Not_Valid()
    {
        const string path = "a\0b.3de";

        Assert.Equal(DiagnosticCodes.IoLoadFailed, Assert.Throws<DocumentFileException>(() => DocumentFile.ReadKind(path)).Code);
        Assert.Equal(DiagnosticCodes.IoLoadFailed, Assert.Throws<DocumentFileException>(() => DocumentFile.ReadLengthUnit(path)).Code);
        Assert.Equal(DiagnosticCodes.IoLoadFailed, (await DocumentFile.Check(path, new InProcessMeshBackend(), hold: false))?.Code);
    }

    // Finding E163 of the codebase review of 2026-11-06 (d) (TASK-0242): a command with a null value of a required field is
    // refused before the handler, so the file holds no entry that an open refuses, and the document opens again.
    [Fact]
    public async Task A_Null_Required_Field_Is_Refused_And_The_Document_Opens_Again()
    {
        var path = FileNamed("null");
        var session = NewSession();
        DocumentFile.Create(session, path);

        var refused = await session.Apply(new NoOpCommand { Echo = null! });
        await session.Apply(new NoOpCommand { Echo = "kept" });
        session.Close();

        Assert.Equal((CommandStatus.Rejected, DiagnosticCodes.CommandFieldMissing), (refused.Status, refused.Error?.Code));
        var reopened = NewSession();
        await DocumentFile.Open(reopened, path);
        Assert.Equal(1, (await State(reopened)).Version);
        reopened.Close();
    }

    // E84 and finding E162 of the codebase review of 2026-11-06 (d) (TASK-0241): until TASK-0241 a save closed the file
    // before the new open, so an open that failed left no stream, and E84 broke the journal. Now the old file stays open
    // until the new file holds each line, so a new file that does not open fails the save only: the journal stays whole
    // at its old name, the next command goes there, and a later save moves it.
    [Fact]
    public async Task A_New_Name_That_Does_Not_Open_Fails_The_Save_And_The_Journal_Stays_At_Its_Old_Name()
    {
        var path = FileNamed("before");
        var opens = 0;
        Stream FailOnce(string file, FileMode mode)
            => opens++ == 1
                ? throw new IOException("The disk went away.")
                : new FileStream(file, mode, FileAccess.ReadWrite, FileShare.Read);
        var session = NewSession();
        session.Attach(DocumentJournal.ForTest(path, Document.Millimetre, null, FailOnce));
        await session.Apply(new NoOpCommand { Echo = "one" });

        var move = await session.SaveAs(FileNamed("after"));
        var command = await session.Apply(new NoOpCommand { Echo = "two" });
        var save = await session.SaveAs(FileNamed("third"));
        var expected = await State(session);
        session.Close();

        Assert.Equal(DiagnosticCodes.IoSaveFailed, move!.Code);
        Assert.Equal(CommandStatus.Applied, command.Status);
        Assert.Null(save);
        Assert.False(File.Exists(FileNamed("after")));
        Assert.False(File.Exists(path));
        var reopened = NewSession();
        await DocumentFile.Open(reopened, FileNamed("third"));
        AssertSameState(expected, await State(reopened));
        reopened.Close();
    }

    // E162 (TASK-0241): a save to a new name holds a handle on the document at each moment, so no second host can append
    // a line between the old name and the new one. Each stream of the journal counts the live handles; until TASK-0241
    // the close of the old file came before the open of the new one, and the count fell to zero.
    [Fact]
    public async Task A_Save_To_A_New_Name_Holds_A_Handle_On_The_Document_At_Each_Moment()
    {
        var live = new int[1];
        var lows = new List<int>();
        Stream Counted(string file, FileMode mode)
        {
            var stream = new CountedStream(new FileStream(file, mode, FileAccess.ReadWrite, FileShare.Read), live, lows);
            live[0]++;
            return stream;
        }
        var path = FileNamed("held");
        var session = NewSession();
        session.Attach(DocumentJournal.ForTest(path, Document.Millimetre, null, Counted));
        await session.Apply(new NoOpCommand { Echo = "one" });

        Assert.Null(await session.SaveAs(FileNamed("moved")));
        var during = lows.ToArray();
        await session.Apply(new NoOpCommand { Echo = "two" });
        var expected = await State(session);
        session.Close();

        Assert.Equal([1], during);
        Assert.False(File.Exists(path));
        var reopened = NewSession();
        await DocumentFile.Open(reopened, FileNamed("moved"));
        AssertSameState(expected, await State(reopened));
        reopened.Close();
    }

    // Finding E164 of the codebase review of 2026-11-06 (e) (TASK-0251): until TASK-0251 a save whose delete of the old file
    // failed left that file with no report, and it opens as a second document. Now the save gives W-IO-OLD-FILE-KEPT.
    [Fact]
    public async Task A_Save_That_Cannot_Delete_The_Old_File_Gives_A_Warning()
    {
        var path = FileNamed("kept");
        static Stream Open(string file, FileMode mode) => new FileStream(file, mode, FileAccess.ReadWrite, FileShare.Read);
        static void Delete(string file) => throw new IOException("Another program holds the file.");
        var session = NewSession();
        session.Attach(DocumentJournal.ForTest(path, Document.Millimetre, null, Open, Delete));
        await session.Apply(new NoOpCommand { Echo = "one" });

        var warnings = new List<Diagnostic>();
        var error = await session.SaveAs(FileNamed("new"), warnings);
        session.Close();

        Assert.Null(error);
        var warning = Assert.Single(warnings);
        Assert.Equal((Severity.Warning, DiagnosticCodes.IoOldFileKept, path), (warning.Severity, warning.Code, warning.Path));
        Assert.True(File.Exists(path));
    }

    // E164 (TASK-0251): a copy that fails, with a delete of the new file that fails too, leaves a new file of length 0, which
    // does not open; until TASK-0251 it held the lines that the copy wrote, and it opened as a second document.
    [Fact]
    public async Task A_Failed_Copy_That_Cannot_Delete_The_New_File_Leaves_No_Part_Of_The_Document()
    {
        var path = FileNamed("source");
        var target = Path.GetFullPath(FileNamed("partial"));
        var opens = 0;
        Stream Open(string file, FileMode mode)
        {
            var stream = new FileStream(file, mode, FileAccess.ReadWrite, FileShare.Read);
            return opens++ == 1 ? new FlushFailsStream(stream) : stream;
        }
        void Delete(string file)
        {
            if (file == target)
                throw new IOException("Another program holds the file.");
            File.Delete(file);
        }
        var session = NewSession();
        session.Attach(DocumentJournal.ForTest(path, Document.Millimetre, null, Open, Delete));
        await session.Apply(new NoOpCommand { Echo = "one" });

        var error = await session.SaveAs(target);
        var command = await session.Apply(new NoOpCommand { Echo = "two" });
        session.Close();

        Assert.Equal(DiagnosticCodes.IoSaveFailed, error!.Code);
        Assert.Equal(CommandStatus.Applied, command.Status);
        Assert.Equal(0, new FileInfo(target).Length);
        var reopened = NewSession();
        Assert.Equal(DiagnosticCodes.IoLoadFailed, (await Assert.ThrowsAsync<DocumentFileException>(() => DocumentFile.Open(reopened, target))).Code);
        reopened.Close();
    }

    // Finding E168 of the codebase review of 2026-11-07 (TASK-0263): a copy that fails, with a cut and a delete of the new
    // file that fail too, leaves a new file that opens as a second document. Until TASK-0263 the error of the save named
    // only the first failure; now it names the new file that stays.
    [Fact]
    public async Task A_Failed_Copy_Whose_Cut_And_Delete_Fail_Names_The_New_File_In_The_Error()
    {
        var path = FileNamed("source");
        var target = Path.GetFullPath(FileNamed("kept"));
        var opens = 0;
        Stream Open(string file, FileMode mode)
        {
            var stream = new FileStream(file, mode, FileAccess.ReadWrite, FileShare.Read);
            return opens++ == 1 ? new FlushFailsStream(stream, cutFails: true) : stream;
        }
        void Delete(string file)
        {
            if (file == target)
                throw new IOException("Another program holds the file.");
            File.Delete(file);
        }
        var session = NewSession();
        session.Attach(DocumentJournal.ForTest(path, Document.Millimetre, null, Open, Delete));
        await session.Apply(new NoOpCommand { Echo = "one" });

        var error = await session.SaveAs(target);
        session.Close();

        Assert.Equal(DiagnosticCodes.IoSaveFailed, error!.Code);
        Assert.Contains($"The new file {target} stays", error.Message, StringComparison.Ordinal);
        Assert.True(new FileInfo(target).Length > 0);
    }

    // A stream whose flush fails, for a copy that fails after its writes, and whose cut fails too when cutFails is true.
    private sealed class FlushFailsStream(Stream inner, bool cutFails = false) : Stream
    {
        public override bool CanRead => inner.CanRead;
        public override bool CanSeek => inner.CanSeek;
        public override bool CanWrite => inner.CanWrite;
        public override long Length => inner.Length;

        public override long Position
        {
            get => inner.Position;
            set => inner.Position = value;
        }

        public override void Flush() => throw new IOException("The disk is full.");
        public override int Read(byte[] buffer, int offset, int count) => inner.Read(buffer, offset, count);
        public override long Seek(long offset, SeekOrigin origin) => inner.Seek(offset, origin);
        public override void SetLength(long value)
        {
            if (cutFails)
                throw new IOException("The drive is gone.");
            inner.SetLength(value);
        }

        public override void Write(byte[] buffer, int offset, int count) => inner.Write(buffer, offset, count);

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                inner.Dispose();
            base.Dispose(disposing);
        }
    }

    // A stream that counts the live handles of a test, and keeps the count after each close.
    private sealed class CountedStream(Stream inner, int[] live, List<int> lows) : Stream
    {
        private bool _closed;

        public override bool CanRead => inner.CanRead;
        public override bool CanSeek => inner.CanSeek;
        public override bool CanWrite => inner.CanWrite;
        public override long Length => inner.Length;

        public override long Position
        {
            get => inner.Position;
            set => inner.Position = value;
        }

        public override void Flush() => inner.Flush();
        public override int Read(byte[] buffer, int offset, int count) => inner.Read(buffer, offset, count);
        public override long Seek(long offset, SeekOrigin origin) => inner.Seek(offset, origin);
        public override void SetLength(long value) => inner.SetLength(value);
        public override void Write(byte[] buffer, int offset, int count) => inner.Write(buffer, offset, count);

        protected override void Dispose(bool disposing)
        {
            if (disposing && !_closed)
            {
                _closed = true;
                inner.Dispose();
                live[0]--;
                lows.Add(live[0]);
            }

            base.Dispose(disposing);
        }
    }

    // E84: when the flush and the cut both fail, the file can keep the complete line of a
    // command that its client saw rejected. The rejection says so. Answer 2 of the owner on
    // 2026-12-20 (TASK-0627): the journal is broken in this case too, so the next command and a
    // save are refused before they write.
    [Fact]
    public async Task A_Failed_Cut_Says_That_The_File_Can_Keep_The_Line()
    {
        var session = NewSession();
        var journal = DocumentJournal.ForTest(FileNamed("cut"), Document.Millimetre, new CutFailingStream());
        session.Attach(journal);

        var result = await session.Apply(new NoOpCommand { Echo = "one" });
        var next = await session.Apply(new NoOpCommand { Echo = "two" });
        var save = await session.SaveAs(FileNamed("cut-copy"));
        session.Close();

        Assert.Equal(DiagnosticCodes.IoWriteFailed, result.Error!.Code);
        Assert.Contains("can keep the line of this command", result.Error.Message, StringComparison.Ordinal);
        Assert.True(journal.Broken);
        Assert.Equal(DiagnosticCodes.IoWriteFailed, next.Error!.Code);
        Assert.Contains("refuses each command", next.Error.Message, StringComparison.Ordinal);
        Assert.Equal(DiagnosticCodes.IoSaveFailed, save?.Code);
    }

    // A stream that takes each write and fails each flush and each cut.
    private sealed class CutFailingStream : MemoryStream
    {
        public override void Flush() => throw new IOException("The flush failed.");

        public override void SetLength(long value) => throw new IOException("The cut failed.");
    }

    // A backend whose look-up of an operation throws, as a defect of a handler does. Its
    // identity is the identity of the managed backend, so an open reaches the handler.
    private sealed class ThrowingBackend : IGeometryBackend
    {
        // This test backend keeps each solid until the end of its test.
        public void Release(BodyHandle handle)
        {
        }

        public BackendIdentity Identity { get; } = new InProcessMeshBackend().Identity;

        public BackendCapabilities Capabilities => BackendCapabilities.Mesh;

        public T? TryGet<T>() where T : class => throw new InvalidCastException("The backend is broken.");
    }

    // A stream that fails each write, for a write that fails.
    private sealed class FailingStream : MemoryStream
    {
        public int Writes { get; private set; }

        public override void Write(ReadOnlySpan<byte> buffer)
        {
            Writes++;
            throw new IOException("The disk is full.");
        }

        public override void Write(byte[] buffer, int offset, int count) => Write(buffer.AsSpan(offset, count));
    }
}
