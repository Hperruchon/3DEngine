using Design.Contracts;
using Design.Core.Commands;

namespace Design.Core.ShapeSteps;

// ADR-0602 item 2: the list of the steps that make a shape. A new step needs its class and its line here; ShapeStepTests fails when a
// class or a command that makes a body has no line.
internal static class ShapeStepList
{
    // A line: the command of the step and its class, and the command that changes its size with the identifier that it holds, or null.
    internal sealed record Line(Type Command, Func<Command, ShapeStep> Make, Type? SizeCommand, Func<Command, Guid>? Target);

    public static IReadOnlyList<Line> All { get; } =
    [
        Of<CreateBoxCommand, SetBoxSizeCommand>(box => new BoxStep(box), size => size.BoxId),
        Of<CreateCylinderCommand, SetCylinderSizeCommand>(cylinder => new CylinderStep(cylinder), size => size.CylinderId),
        Of<CreateConeCommand, SetConeSizeCommand>(cone => new ConeStep(cone), size => size.ConeId),
        Of<CreateSphereCommand, SetSphereSizeCommand>(sphere => new SphereStep(sphere), size => size.SphereId),
        Of<CreateTorusCommand>(torus => new TorusStep(torus)),
        Of<ImportStlCommand>(import => new MeshFileStep(import)),
        Of<ExtrudeCommand>(extrude => new ExtrudeStep(extrude)),
        Of<TranslateCommand>(translate => new TranslateStep(translate)),
        Of<RotateCommand>(rotate => new RotateStep(rotate)),
        Of<SubtractCommand>(subtract => new SubtractStep(subtract)),
        Of<UnionCommand>(union => new UnionStep(union)),
        Of<IntersectCommand>(intersect => new IntersectStep(intersect)),
        Of<HoleCommand, SetHoleCommand>(hole => new HoleStep(hole), set => set.HoleId),
        Of<ChamferEdgesCommand, SetChamferCommand>(chamfer => new ChamferStep(chamfer), set => set.ChamferId),
        Of<RoundEdgesCommand, SetRoundCommand>(round => new RoundStep(round), set => set.RoundId),
        Of<RepeatShapeCommand, SetRepeatCommand>(repeat => new RepeatStep(repeat), set => set.RepeatId),
        Of<HollowBodyCommand, SetHollowCommand>(hollow => new HollowStep(hollow), set => set.HollowId),
        Of<CutForLidCommand, SetLidCommand>(cut => new LidCutStep(cut), set => set.CutId),
        Of<CreateLidCommand>(lid => new LidStep(lid)),
        Of<AddTongueCommand, SetTongueCommand>(tongue => new TongueStep(tongue), set => set.TongueId),
        Of<CutTongueGrooveCommand>(groove => new GrooveStep(groove)),
        Of<AddInstanceCommand>(add => new InstanceStep(add)),
        Of<MirrorBodyCommand, SetMirrorCommand>(mirror => mirror.Mode == MirrorBodyCommand.Joined ? new JoinedMirrorStep(mirror) : new MirrorCopyStep(mirror), set => set.MirrorId),
        Of<AddPatternCommand>(pattern => new PatternStep(pattern)),
        Of<MakeIndependentCommand>(make => new IndependentStep(make)),
    ];

    private static readonly Dictionary<Type, Line> ByCommand = All.ToDictionary(line => line.Command);

    private static readonly Dictionary<Type, Line> BySize = All.Where(line => line.SizeCommand is not null).ToDictionary(line => line.SizeCommand!);

    // The step of a command, or null for a command that makes no shape, and for no command.
    // ADR-0609 item 3: a step that a RemoveFeature takes out has no line of its own: its command is in no log.
    public static ShapeStep? Of(Command? command)
        => command is RemovedFeature removed ? new RemovedStep(removed) : command is FreedBase free ? new FreedStep(free) : command is not null && ByCommand.TryGetValue(command.GetType(), out var line) ? line.Make(command) : null;

    // ADR-0245 item 3 and ADR-0609 item 1: the step that the command changes or takes out, or null.
    public static Guid? EditTarget(Command command)
        => command switch
        {
            RemoveFeatureCommand remove => remove.FeatureId,
            FreeBaseCommand free => free.FeatureId,
            UnfreeBaseCommand unfree => unfree.FeatureId,
            MoveCagePointsCommand move => move.FeatureId,
            SetCageCreaseCommand crease => crease.FeatureId,
            KeepMatterCommand keep => keep.FeatureId,
            _ => BySize.TryGetValue(command.GetType(), out var line) ? line.Target!(command) : null,
        };

    private static Line Of<T>(Func<T, ShapeStep> make)
        where T : Command
        => new(typeof(T), command => make((T)command), null, null);

    private static Line Of<T, TSize>(Func<T, ShapeStep> make, Func<TSize, Guid> target)
        where T : Command
        where TSize : Command
        => new(typeof(T), command => make((T)command), typeof(TSize), size => target((TSize)size));
}
