using System.Globalization;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Commands;
using Design.Core.Data;
using Design.Core.Persistence;

namespace Design.Core.Queries;

// ADR-0409 items 2 to 4 (row S5.11, TASK-0825): the commands of the body of an electric part. The query makes nothing, so a person can see a proposal first.
public sealed class GetComponentBodyStepsQueryHandler : IQueryHandler
{
    // A hole goes through all the part, and its tool is longer than the part by this length at each end, in mm.
    private const double ToolEnd = 1;

    public string QueryName => "GetComponentBodySteps";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema> { ["componentId"] = new("guid", Required: true), ["bodyId"] = new("guid") };

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema> { ["bodyId"] = new("guid"), ["oldBodyId"] = new("guid"), ["steps"] = new("array") };

    public Query Create(QueryInput input) => new GetComponentBodyStepsQuery
    {
        QueryId = input.QueryId,
        ComponentId = (Guid)input.Parameters["componentId"]!,
        BodyId = input.Parameters.GetValueOrDefault("bodyId") as Guid?,
    };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var asked = (GetComponentBodyStepsQuery)query;
        if (ComponentResults.Find(document, asked.ComponentId) is not { } component)
            return Refused(ComponentResults.NotFound(asked.ComponentId));
        var (origin, refusal) = ComponentResults.Body(document, asked.BodyId);
        if (refusal is not null)
            return Refused(refusal);

        var steps = new StepList(query.QueryId);
        Guid body;
        if (asked.BodyId is { } given)
        {
            body = given;
        }
        else
        {
            var shape = DataSheetText.Read(DataSheetResults.Find(document, component.SheetId)!.Text).Sheet!.Parts.Shape;
            if (shape.Count == 0)
                return Refused(ComponentResults.Invalid($"The sheet of the component '{component.Id}' has no shape, and no size takes its place. Draw a body and give its 'bodyId' (ADR-0409 item 3)."));
            body = Shape(steps, shape);
            steps.Add(new RenameBodyCommandHandler(), id => new RenameBodyCommand { CommandId = id, BodyId = body, NewName = component.Name });
        }

        steps.Add(new SetBodyRoleCommandHandler(), id => new SetBodyRoleCommand { CommandId = id, BodyId = body, Role = BodyRecord.Context });
        // A body that the part has already needs its role only.
        if (origin is null || origin != component.BodyId)
            steps.Add(new SetComponentBodyCommandHandler(), id => new SetComponentBodyCommand { CommandId = id, ComponentId = component.Id, BodyId = body });
        var old = component.BodyId is { } before ? MotionResults.BodyOf(document, before)?.Handle.Id : null;
        return Task.FromResult(QueryHandlerResult.Success(new ComponentBodyStepsInfo(body, old == body ? null : old, steps.All)));
    }

    // The boxes and the cylinders make one solid, and then each hole goes through it.
    private static Guid Shape(StepList steps, IReadOnlyList<SheetForm> shape)
    {
        var solids = shape.Where(form => form.Form != SheetForm.Hole).ToList();
        Guid? body = null;
        foreach (var form in solids)
        {
            var next = form.Form == SheetForm.Box
                ? Moved(steps, steps.Add(new CreateBoxCommandHandler(), id => new CreateBoxCommand { CommandId = id, SizeX = Number(form.SizeX), SizeY = Number(form.SizeY), SizeZ = Number(form.SizeZ) }),
                    Number(form.X), Number(form.Y), Number(form.Z))
                : Round(steps, form, Number(form.Height), Number(form.X), Number(form.Y), Number(form.Z));
            body = body is { } first ? steps.Add(new UnionCommandHandler(), id => new UnionCommand { CommandId = id, FirstBodyId = first, SecondBodyId = next }) : next;
        }

        foreach (var hole in shape.Where(form => form.Form == SheetForm.Hole))
        {
            var ends = solids.Select(form => Along(form, hole.Axis!)).ToList();
            var (low, high) = (ends.Min(end => end.Low) - ToolEnd, ends.Max(end => end.High) + ToolEnd);
            double At(string? place, string axis) => hole.Axis == axis ? (low + high) / 2 : Number(place);
            var tool = Round(steps, hole, high - low, At(hole.X, "x"), At(hole.Y, "y"), At(hole.Z, "z"));
            var part = body!.Value;
            body = steps.Add(new SubtractCommandHandler(), id => new SubtractCommand { CommandId = id, MinuendBodyId = part, SubtrahendBodyId = tool });
        }

        return body!.Value;
    }

    private static Guid Round(StepList steps, SheetForm form, double height, double x, double y, double z)
    {
        var made = steps.Add(new CreateCylinderCommandHandler(), id => new CreateCylinderCommand { CommandId = id, Radius = Number(form.Diameter) / 2, Height = height });
        // A cylinder starts along Z. A third of a turn about the diagonal of the three axes puts Z on X, or on Y, with exact numbers.
        if (form.Axis != "z")
        {
            var (upright, side) = (made, form.Axis == "x" ? 0.5 : -0.5);
            made = steps.Add(new RotateCommandHandler(), id => new RotateCommand { CommandId = id, BodyId = upright, Qw = 0.5, Qx = side, Qy = side, Qz = side });
        }

        return Moved(steps, made, x, y, z);
    }

    private static Guid Moved(StepList steps, Guid body, double x, double y, double z)
        => x == 0 && y == 0 && z == 0 ? body : steps.Add(new TranslateCommandHandler(), id => new TranslateCommand { CommandId = id, BodyId = body, Dx = x, Dy = y, Dz = z });

    // The two ends of a box or a cylinder along one axis.
    private static (double Low, double High) Along(SheetForm form, string axis)
    {
        var (centre, side) = axis switch { "x" => (form.X, form.SizeX), "y" => (form.Y, form.SizeY), _ => (form.Z, form.SizeZ) };
        var half = Number(form.Form == SheetForm.Box ? side : form.Axis == axis ? form.Height : form.Diameter) / 2;
        return (Number(centre) - half, Number(centre) + half);
    }

    private static double Number(string? text) => double.Parse(text!, NumberStyles.Float, CultureInfo.InvariantCulture);

    private static Task<QueryHandlerResult> Refused(CommandHandlerResult refusal) => Task.FromResult(QueryHandlerResult.Failure(refusal.Error!));

    // The identifiers come from the one of the query, so two answers never share one, and the steps can name each other.
    private sealed class StepList(Guid query)
    {
        private readonly List<CommandStep> _all = [];

        public IReadOnlyList<CommandStep> All => _all;

        public Guid Add<T>(T handler, Func<Guid, Command> make)
            where T : ICommandHandler, ICommandEncoder
        {
            var command = make(GeometryKeys.Derive(query, new Guid(_all.Count, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0)));
            _all.Add(new(handler.CommandName, handler.SchemaVersion, command.CommandId, handler.Encode(command)));
            return command.CommandId;
        }
    }
}
