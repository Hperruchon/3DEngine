using System.Globalization;
using System.Text.Json.Nodes;
using Client.App.Ui;
using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Joints;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Hosting;
using Design.Core.Mechanics;
using Design.Core.Queries;

namespace Client.App;

// Row S3.7 (TASK-1682): what the card of a joint says of its motor, its springs and its transmission, and the commands that it sends. The queries run off the thread of
// the frame, and again after each change of the project.
internal sealed class SessionDrives
{
    private (object Session, long Changes)? _key;
    private Task<Known?>? _reading;
    private Known? _known;
    private Guid? _joint;

    private sealed record Known(IReadOnlyList<JointRecord> Joints, IReadOnlyList<MotorEntry> Motors, IReadOnlyList<SpringEntry> Springs, IReadOnlyList<TransmissionEntry> Transmissions,
        IReadOnlyList<LibrarySheet> Library, IReadOnlyList<DataSheetRecord> Sheets);

    public static string KindOf(string sheet) => JsonNode.Parse(sheet)?["kind"]?.GetValue<string>() ?? string.Empty;

    // One time in each frame. Selected is the joint of the part in the hand. With no part in the hand, the card keeps its joint.
    public void Show(DriveTool tool, DocumentSession session, long changes, JointShown? selected, Guid? part)
    {
        ArgumentNullException.ThrowIfNull(tool);
        if (tool.Open is null)
        {
            _joint = null;
            return;
        }

        if (part is not null)
            _joint = selected?.JointId;
        if (_key != (session, changes) && _reading is not { IsCompleted: false })
        {
            _key = (session, changes);
            _reading = Task.Run(() => Read(session));
        }

        var ended = _key == (session, changes) && _reading is { IsCompleted: true };
        if (ended)
        {
            _ = _reading!.Exception;
            _known = _reading.IsCompletedSuccessfully ? _reading.Result ?? _known : _known;
        }

        var joint = _known?.Joints.FirstOrDefault(joint => joint.Id == _joint && JointKinds.Of(joint.Kind, @fixed: false, pivot: true, slider: true, planar: false, ball: false, turningSlide: false));
        tool.Show(new(!ended, ended && _reading is not { IsCompletedSuccessfully: true, Result: not null }, joint, _known?.Motors.FirstOrDefault(motor => motor.Motor.JointId == joint?.Id),
            _known?.Transmissions.FirstOrDefault(transmission => transmission.Transmission.DrivenJointId == joint?.Id), [.. (_known?.Springs ?? []).Where(spring => spring.Spring.JointId == joint?.Id)],
            _known?.Sheets ?? [], Motors()));
    }

    private static async Task<Known?> Read(DocumentSession session)
    {
        var joints = await Ask<JointsInfo>(new GetJointsQuery()).ConfigureAwait(false);
        var motors = await Ask<MotorsInfo>(new GetMotorsQuery()).ConfigureAwait(false);
        var springs = await Ask<SpringsInfo>(new GetSpringsQuery()).ConfigureAwait(false);
        var transmissions = await Ask<TransmissionsInfo>(new GetTransmissionsQuery()).ConfigureAwait(false);
        var library = await Ask<LibraryInfo>(new GetLibraryQuery()).ConfigureAwait(false);
        var sheets = await Ask<DataSheetsInfo>(new GetDataSheetsQuery()).ConfigureAwait(false);
        return joints is null || motors is null || springs is null || transmissions is null || sheets is null ? null
            : new(joints.Joints, motors.Motors, springs.Springs, transmissions.Transmissions, library?.Sheets ?? [], [.. sheets.Sheets.Select(sheet => sheet.Sheet)]);

        async Task<T?> Ask<T>(Query query)
            where T : class
            => (await session.Query<T>(query).ConfigureAwait(false)).Result;
    }

    // The motors of the project first, then those of the library that the project does not have.
    private List<DriveTool.Choice> Motors()
    {
        var own = (_known?.Sheets ?? []).Where(sheet => IsMotor(sheet.Family, sheet.Text)).ToList();
        return
        [
            .. own.Select(sheet => new DriveTool.Choice(sheet.Name, sheet.Key, sheet.Id)),
            .. (_known?.Library ?? []).Where(sheet => IsMotor(sheet.Family, sheet.Text) && own.All(other => other.Key != sheet.Key)).Select(sheet => new DriveTool.Choice(sheet.Name, sheet.Key, null)),
        ];

        static bool IsMotor(string family, string text) => family == DataSheetRecord.Component && KindOf(text) is ("motor" or "servo" or "stepper");
    }

    // The commands of an action, as one group, or the text of the reason why there is none.
    public (IReadOnlyList<Command> Commands, string? Refusal) Commands(DriveAction action, Guid group)
    {
        if (_known is not { } known)
            return ([], "drive.cannot");
        var commands = new List<Command>();
        switch (action)
        {
            case UseMotorAction use:
                var before = known.Motors.FirstOrDefault(motor => motor.Motor.JointId == use.Joint)?.Motor;
                if ((use.Sheet ?? (use.Typed is { } typed ? NewSheet(Typed(typed, use.Origin, use.Model)) : known.Library.FirstOrDefault(sheet => sheet.Family == DataSheetRecord.Component && sheet.Key == use.Key) is { } library
                    ? NewSheet(library.Text) : null)) is not { } chosen)
                    break;
                // The sheet of the old motor stays in the project with its numbers.
                commands.Add(before is null ? new AddMotorCommand { CommandId = Guid.NewGuid(), GroupId = group, JointId = use.Joint, SheetId = chosen }
                    : new SetMotorCommand { CommandId = Guid.NewGuid(), GroupId = group, MotorId = before.Id, JointId = use.Joint, SheetId = chosen, Reverse = before.Reverse });
                break;
            case TurnMotorAction turn when known.Motors.FirstOrDefault(motor => motor.Motor.Id == turn.Motor)?.Motor is { } now:
                commands.Add(new SetMotorCommand { CommandId = Guid.NewGuid(), GroupId = group, MotorId = now.Id, JointId = now.JointId, SheetId = now.SheetId, ComponentId = now.ComponentId, Reverse = !now.Reverse });
                break;
            case UseTransmissionAction use:
                if (TransmissionKinds.Of(use.Kind, use.First, use.Second, use.Opposite) is not { } numbers)
                    return ([], "drive.bad-size");
                var old = known.Transmissions.FirstOrDefault(entry => entry.Transmission.DrivenJointId == use.Joint)?.Transmission;
                // The losses of one kind say nothing of another kind, so a new kind has a new sheet.
                var sheet = old is not null && known.Sheets.FirstOrDefault(sheet => sheet.Id == old.SheetId) is { } same && KindOf(same.Text) == use.Kind ? same.Id
                    : NewSheet(NewText(DataSheetRecord.Transmission, use.Kind, use.Name, []));
                commands.Add(old is null
                    ? new AddTransmissionCommand
                    {
                        CommandId = Guid.NewGuid(), GroupId = group, SheetId = sheet, DriverJointId = use.Joint, DrivenJointId = use.Joint, RatioTop = numbers.Top, RatioBottom = numbers.Bottom, Lead = numbers.Lead,
                    }
                    : new SetTransmissionCommand
                    {
                        CommandId = Guid.NewGuid(), GroupId = group, TransmissionId = old.Id, SheetId = sheet, DriverJointId = old.DriverJointId, DrivenJointId = use.Joint, RatioTop = numbers.Top,
                        RatioBottom = numbers.Bottom, Lead = numbers.Lead,
                    });
                break;
            case AddSpringAction { Stiffness: null } or FreePlaceAction { Place: null } or SetDriveValueAction { Value: null }:
                return ([], "drive.no-number");
            case AddSpringAction add:
                var (key, unit) = DriveWords.SpringValues(add.Turns)[0];
                var values = new[] { Value(key, add.Stiffness!.Value, unit, null, add.Origin) };
                var made = NewSheet(NewText(DataSheetRecord.Spring, "spring", WindowTexts.Say("tool.spring"), values));
                commands.Add(new AddSpringCommand { CommandId = add.Id, GroupId = group, SheetId = made, JointId = add.Joint, FreePlace = "0" });
                break;
            case FreePlaceAction place when known.Springs.FirstOrDefault(spring => spring.Spring.Id == place.Spring)?.Spring is { } now:
                commands.Add(new SetSpringCommand { CommandId = Guid.NewGuid(), GroupId = group, SpringId = now.Id, SheetId = now.SheetId, JointId = now.JointId, FreePlace = Text(place.Place!.Value) });
                break;
            case SetDriveValueAction set:
                commands.Add(new SetDataValueCommand
                {
                    CommandId = Guid.NewGuid(), GroupId = group, SheetId = set.Sheet, Key = set.Key, Value = Text(set.Value!.Value), Low = Side(set.Value.Value, -set.Spread), High = Side(set.Value.Value, set.Spread), Unit = set.Unit, Condition = set.Condition, State = set.Origin,
                    Source = Source(set.Origin), Date = Today(),
                });
                break;
            case RemoveDriveAction remove when known.Motors.Any(motor => motor.Motor.Id == remove.Id):
                commands.Add(new RemoveMotorCommand { CommandId = Guid.NewGuid(), GroupId = group, MotorId = remove.Id });
                break;
            case RemoveDriveAction remove when known.Springs.Any(spring => spring.Spring.Id == remove.Id):
                commands.Add(new RemoveSpringCommand { CommandId = Guid.NewGuid(), GroupId = group, SpringId = remove.Id });
                break;
            case RemoveDriveAction remove when known.Transmissions.Any(entry => entry.Transmission.Id == remove.Id):
                commands.Add(new RemoveTransmissionCommand { CommandId = Guid.NewGuid(), GroupId = group, TransmissionId = remove.Id });
                break;
            default:
                break;
        }

        return (commands, commands.Count == 0 ? "drive.cannot" : null);

        Guid NewSheet(string text)
        {
            commands.Add(new AddDataSheetCommand { CommandId = Guid.NewGuid(), GroupId = group, Sheet = text });
            return commands[^1].CommandId;
        }
    }

    // The four numbers of a voltage have its condition, so the calculation knows that they go together. A number that the person did not type is not there,
    // and with no spread between two motors of the series a value has no sides.
    private static string Typed(IReadOnlyDictionary<string, double> typed, string origin, string? model)
    {
        var volts = typed["volts"];
        double? spread = typed.TryGetValue(DriveWords.Spread, out var percent) ? percent : null;
        return NewText(DataSheetRecord.Component, "motor", WindowTexts.Say("drive.typed-motor", DriveWords.Number(volts)),
        [
            Value("voltsLow", volts, "V", null, origin, 0), Value("voltsHigh", volts, "V", null, origin, 0),
            .. DriveWords.MotorValues.Concat(DriveWords.RareMotorValues).Where(line => typed.ContainsKey(line.Key))
                .Select(line => Value(line.Key, typed[line.Key], line.Unit, $"{Text(volts)} V", origin, spread)),
        ], string.IsNullOrWhiteSpace(model) ? null : model.Trim());
    }

    internal static string NewText(string family, string kind, string name, JsonObject[] values, string? model = null)
    {
        var sheet = new JsonObject
        {
            ["format"] = 1, ["family"] = family, ["kind"] = kind, ["key"] = $"typed-{Guid.NewGuid():n}", ["version"] = 1, ["name"] = name, ["values"] = new JsonArray([.. values]),
        };
        if (model is not null)
            sheet["reference"] = model;
        return sheet.ToJsonString();
    }

    internal static JsonObject Value(string key, double number, string unit, string? condition, string origin, double? spread = null)
    {
        var value = new JsonObject { ["key"] = key, ["value"] = Text(number), ["unit"] = unit, ["state"] = origin, ["source"] = Source(origin), ["date"] = Today() };
        if (condition is not null)
            value["condition"] = condition;
        if (spread is not null)
            (value["low"], value["high"]) = (Side(number, -spread), Side(number, spread));
        return value;
    }

    private static string? Side(double number, double? percent) => percent is { } part ? Text(number * (1 + (part / 100))) : null;

    private static string Source(string origin) => WindowTexts.Say(origin switch { "sheet" => "drive.source.sheet", "measured" => "drive.source.measured", _ => "drive.source.supposed" });

    internal static string Today() => DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    internal static string Text(double number) => number.ToString("0.############", CultureInfo.InvariantCulture);
}
