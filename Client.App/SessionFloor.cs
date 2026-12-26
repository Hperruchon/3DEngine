using System.Globalization;
using System.Text.Json.Nodes;
using Client.App.Ui;
using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Mechanics;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Values;

namespace Client.App;

// Row S7.13 (TASK-1688): the answer of CheckStance for « Équilibre » and for its line in the list of the checks, and the commands of the floor. The queries run off the
// thread of the frame, and again after each change of the project.
internal sealed class SessionFloor
{
    private (object Session, long Changes, Guid? Body, bool Open)? _key;
    private Task<Known?>? _reading;
    private Known? _known;
    private Guid? _body;

    private sealed record Known(FloorInfo Floor, IReadOnlyList<ContactShapeEntry> Shapes, CalculationAnswer? Answer, StanceMarksInfo? Marks, IReadOnlyList<LibrarySheet> Library, IReadOnlyList<DataSheetEntry> Sheets);

    // One time in each frame. With no part in the hand, the last one stays, and with none the first part that shows.
    public void Show(FloorTool tool, CheckList list, DocumentSession session, long changes, Guid? selection, IReadOnlyList<LiveBody> bodies)
    {
        _body = bodies.Any(body => body.Id == selection) ? selection : bodies.Any(body => body.Id == _body) ? _body : bodies.FirstOrDefault(body => body.Visible)?.Id;
        var key = (session, changes, _body, tool.Open);
        if (_key != key && _reading is not { IsCompleted: false })
        {
            _key = key;
            _reading = Task.Run(() => Read(session, key._body, key.Open));
        }

        var ended = _key == key && _reading is { IsCompleted: true };
        if (ended)
        {
            _ = _reading!.Exception;
            _known = _reading.IsCompletedSuccessfully ? _reading.Result ?? _known : _known;
        }

        var stopped = ended && _reading is not { IsCompletedSuccessfully: true, Result: not null };
        tool.Show(new(!ended, stopped, _body, _known?.Floor.Floor, _known?.Floor.Contacts ?? [], _known?.Shapes ?? [], _known?.Answer, _known?.Marks, bodies));
        // With no floor, nobody asked if the machine stands.
        list.Balance = _known?.Floor.Floor is null || _body is null ? null
            : new(!ended || stopped ? CheckList.Sign.NotVerified : _known.Answer?.Lines[0].Verdict switch { Verdict.Good => CheckList.Sign.Good, Verdict.Refused => CheckList.Sign.Refused, _ => CheckList.Sign.NotVerified },
                !ended ? WindowTexts.Say("floor.line", WindowTexts.Say("making.running")) : stopped || _known.Answer is not { } answer ? WindowTexts.Say("floor.line", WindowTexts.Say("making.not-verified"))
                    : FloorWords.Margin(answer) is { } margin ? WindowTexts.Say("floor.line-margin", tool.Column.Say(answer.Lines[0].Verdict), DriveWords.Number(margin)) : WindowTexts.Say("floor.line", tool.Column.Say(answer.Lines[0].Verdict)),
                new OpenBalanceAction());
    }

    private static async Task<Known?> Read(DocumentSession session, Guid? body, bool open)
    {
        if (await Ask<FloorInfo>(new GetFloorQuery()).ConfigureAwait(false) is not { } floor)
            return null;
        var answer = floor.Floor is not null && body is { } part ? await Ask<CalculationAnswer>(new CheckStanceQuery { BodyId = part }).ConfigureAwait(false) : null;
        if (!open || body is not { } asked)
            return new(floor, [], answer, null, [], []);
        var shapes = await Ask<ContactShapesInfo>(new GetContactShapesQuery()).ConfigureAwait(false);
        var marks = await Ask<StanceMarksInfo>(new GetStanceMarksQuery { BodyId = asked }).ConfigureAwait(false);
        var library = await Ask<LibraryInfo>(new GetLibraryQuery()).ConfigureAwait(false);
        var sheets = await Ask<DataSheetsInfo>(new GetDataSheetsQuery()).ConfigureAwait(false);
        return shapes is null || sheets is null ? null : new(floor, shapes.Shapes, answer, marks, library?.Sheets ?? [], sheets.Sheets);

        async Task<T?> Ask<T>(Query query)
            where T : class
            => (await session.Query<T>(query).ConfigureAwait(false)).Result;
    }

    // The commands of an action, as one group, or the key of the reason why there is none.
    public (IReadOnlyList<Command> Commands, string? Refusal) Commands(FloorAction action, Guid group)
    {
        if (_known is not { } known)
            return ([], "drive.cannot");
        var commands = new List<Command>();
        switch (action)
        {
            case SetFloorAction { Floor: var floor }:
                foreach (var contact in known.Floor.Contacts)
                    FromLibrary(contact.Surface, floor.Surface);
                commands.Add(new SetFloorCommand
                {
                    CommandId = Guid.NewGuid(), GroupId = group, Height = floor.Height, NormalX = floor.NormalX, NormalY = floor.NormalY, NormalZ = floor.NormalZ, Surface = floor.Surface,
                });
                break;
            case RemoveFloorAction:
                commands.Add(new RemoveFloorCommand { CommandId = Guid.NewGuid(), GroupId = group });
                break;
            case TouchAction { Shape: var shape }:
                FromLibrary(shape.Surface, known.Floor.Floor?.Surface);
                commands.Add(new SetContactShapeCommand
                {
                    CommandId = Guid.NewGuid(), GroupId = group, BodyId = shape.BodyId, Kind = shape.Kind, CentreX = shape.Centre?.X, CentreY = shape.Centre?.Y, CentreZ = shape.Centre?.Z,
                    AxisX = shape.Axis?.X, AxisY = shape.Axis?.Y, AxisZ = shape.Axis?.Z, Radius = shape.Radius, Width = shape.Width, Surface = shape.Surface,
                });
                break;
            case GripAction { Low: null, Value: null, High: null }:
                return ([], "drive.no-number");
            case GripAction grip when known.Floor.Floor is { } floor:
                foreach (var surface in grip.Surfaces)
                    Write(PairOf(surface, floor.Surface), grip);
                break;
            default:
                break;
        }

        return (commands, commands.Count == 0 ? "drive.cannot" : null);

        // The floor reads the sheets of the project only, so a pair that the library knows comes with the choice of the surface.
        void FromLibrary(string? body, string? floor)
        {
            if (body is null || floor is null || PairOf(body, floor) is var pair && known.Sheets.Any(entry => IsPair(entry.Sheet.Family, entry.Sheet.Key, pair)))
                return;
            if (known.Library.FirstOrDefault(sheet => IsPair(sheet.Family, sheet.Key, pair)) is { } found && !commands.OfType<AddDataSheetCommand>().Any(command => command.Sheet == found.Text))
                commands.Add(new AddDataSheetCommand { CommandId = Guid.NewGuid(), GroupId = group, Sheet = found.Text });
        }

        void Write(string pair, GripAction grip)
        {
            if (known.Sheets.Where(entry => IsPair(entry.Sheet.Family, entry.Sheet.Key, pair)).MaxBy(entry => entry.Sheet.Version) is not { } own)
            {
                var value = new JsonObject { ["key"] = grip.Key, ["unit"] = "1", ["state"] = "typed", ["source"] = WindowTexts.Say("floor.grips"), ["date"] = SessionDrives.Today() };
                foreach (var (name, number) in new[] { ("low", grip.Low), ("value", grip.Value), ("high", grip.High) })
                    if (number is { } typed)
                        value[name] = SessionDrives.Text(typed);
                commands.Add(new AddDataSheetCommand
                {
                    CommandId = Guid.NewGuid(), GroupId = group,
                    Sheet = new JsonObject { ["format"] = 1, ["family"] = DataSheetRecord.SurfacePair, ["key"] = pair, ["version"] = 1, ["name"] = pair, ["values"] = new JsonArray(value) }.ToJsonString(),
                });
                return;
            }

            // The start and the slide have their own numbers, and the lowest one counts. So the words of the person go to each of them.
            // A tap gives only a lowest number, and it never lowers a number that the person already knows.
            var before = own.Values.Where(value => value.Key == grip.Key).ToArray();
            var open = before.Where(value => grip.Value is not null || grip.High is not null || value.State == "supposed" || !(decimal.TryParse(value.Low, NumberStyles.Float, CultureInfo.InvariantCulture, out var low) && low >= (decimal)grip.Low!.Value));
            foreach (var condition in before.Length == 0 ? [null] : open.Select(value => value.Condition).Distinct())
                commands.Add(new SetDataValueCommand
                {
                    CommandId = Guid.NewGuid(), GroupId = group, SheetId = own.Sheet.Id, Key = grip.Key, Low = Say(grip.Low), Value = Say(grip.Value), High = Say(grip.High), Unit = "1", Condition = condition,
                    State = "typed", Source = WindowTexts.Say("floor.grips"), Date = SessionDrives.Today(),
                });
        }

        static string? Say(double? number) => number is { } typed ? SessionDrives.Text(typed) : null;
    }

    private static bool IsPair(string family, string key, string pair) => family == DataSheetRecord.SurfacePair && key == pair;

    private static string PairOf(string a, string b) => string.CompareOrdinal(a, b) <= 0 ? $"{a}+{b}" : $"{b}+{a}";
}
