using System.Globalization;
using Design.Contracts;
using Design.Contracts.Mechanics;
using Design.Core.Analysis;
using Design.Core.Commands;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Mechanics;
using Design.Mechanics.Ground;
using Design.Mechanics.Motion;
using Design.Values;

namespace Design.Core.Mechanics;

// ADR-0818 (row S7.12): does the machine stand on the floor, with its joints held by their motors and with nothing that pushes it? The first line has the word: it stands, it
// falls, it depends, or nobody knows. The second line has the limits: how much more the floor can lean, and the push that it can take.
//
// A thing that is not known on the way to the word gives "not verified", also when the numbers say that the machine falls: this thing can be what holds it.
internal sealed class StanceCheck
{
    public const string Stands = "the machine at rest";
    public const string Limits = "what it can take";
    public const string Grip = "the grip of the floor";
    public const string Runs = "a small change of the start";
    public const string Loads = "the load on each place that touches, with the typical masses";
    public const string NoFloor = "the project has no floor: add one first";
    public const string InTheFloor = "a part goes into the floor";
    public const string FacesInTheWay = "the faces of a body are in the floor or not more than 1 mm over it, beside its given ball or wheel";
    public const string OverTheFloor = "no part touches the floor";
    public const string SeemsRound = "a body seems round, and its file has only flat faces: say if it is a wheel, a ball or really flat";
    public const string UnknownShape = "nobody knows with which shape a body near the floor touches it";
    public const string Neighbour = "another body is near and is not joined: it can carry the machine or push it";
    public const string LeftOut = "a body near the machine with the role excluded";
    public const string NoHighMass = "the highest mass of a body is not known";
    public const string NoRole = "the mass of a body that does not count can change the balance";
    public const string HasSpring = "a spring acts on a joint, and this check does not calculate it yet";

    // Nobody puts a machine at its place better than this: 0.1 mm and 0.1 degree along each of two directions.
    private const double Move = 1e-4;
    private const double Turn = 0.1 * SineCosine.Degree;

    // The changes of the two directions together.
    private const double Both = 1.4142136;

    // A machine that rocks by less than this onto another place depends on its feet. Above, it falls. It is the tangent of 5 degrees.
    private const double Rocks = 0.0874887;

    // A body that is higher over the floor than this, in m, does not touch it.
    private const double Clear = 1e-3;

    // With more bodies than this, the joints get no "good" word when the masses are not exact: each one doubles the number of the cases.
    private const int MostUnsure = 6;

    private const int MostLoads = 8;

    // The same seed for each check, so the answer has the same bytes each time.
    private const long Seed = 20261226;

    private static readonly string[] AlwaysNotCounted =
    [
        "a push, a shock and a motion of the machine: it is at rest",
        "a loss of the power of the motors",
        "a floor that is soft, has waves or gives way",
        "wear, heat and the bending of the parts",
        "the numbers are calculated and not measured",
    ];

    private readonly Machine machine;
    private readonly StanceReading reading;
    private readonly CancellationToken stop;
    private readonly List<ResultLine> lines = [];
    private readonly List<SelfCheck> checks = [];

    private StanceCheck(Machine machine, StanceReading reading, CancellationToken stop) => (this.machine, this.reading, this.stop) = (machine, reading, stop);

    public static CalculationAnswer Answer(Machine machine, StanceReading reading, CancellationToken stop)
    {
        var check = new StanceCheck(machine, reading, stop);
        var first = check.First();
        return new([first, .. check.lines]) { NotCounted = [.. reading.Excluded.Select(id => Names(LeftOut, [id])), .. reading.FrictionConditions.Select(condition => "a floor that is not as in its sheet: " + condition), .. AlwaysNotCounted], SelfChecks = check.checks };
    }

    private void Add(string name, Verdict word, string reason, params IReadOnlyList<ResultNumber> numbers) => lines.Add(new(name, word, reason, numbers));

    private static string Names(string kind, IEnumerable<Guid> ids) => string.Join(", ", ids) is { Length: > 0 } all ? $"{kind}: {all}" : kind;

    private ResultLine First()
    {
        // The role of a body has one line of its own, so the answer is the same from each body of the machine.
        foreach (var finding in machine.Findings.Where(finding => finding.Kind != MachineWords.NotCounted))
            Add(Names(finding.Kind, finding.Ids), finding.Best, finding.Reasons.Count > 0 ? $"{finding.Kind}: {string.Join("; ", finding.Reasons)}" : finding.Kind);
        foreach (var body in reading.Bodies.Where(body => !body.CountsInTheMass))
            Add(Names(MachineWords.NotCounted, [body.Id]), Verdict.Depends, NoRole);
        if (machine.Parts.Where(part => part.High is null).Select(part => part.BodyId).OfType<Guid>().ToList() is { Count: > 0 } heavy)
            Add(Names(NoHighMass, heavy), Verdict.Depends, NoHighMass);
        if (reading.Near.Count > 0)
            Add(Names(Neighbour, reading.Near), Verdict.NotVerified, Neighbour);

        (string Text, Verdict Word)? said = null;
        if (reading.Machine.Floor is not { } floor)
            Add(NoFloor, Verdict.NotVerified, NoFloor);
        else
            said = On(floor);

        var word = Verdicts.Worst([.. lines.Select(line => line.Verdict), .. said is { } one ? new[] { one.Word } : []]);
        var cause = lines.FirstOrDefault(line => line.Verdict == word);
        var text = word switch
        {
            Verdict.Good => said!.Value.Text,
            Verdict.NotVerified => "Not known: " + cause!.Reason,
            _ => said is { } own && own.Word == word ? own.Text + Also(own.Text, word) : (word == Verdict.Refused ? "It does not hold: " : "It depends: ") + cause!.Reason,
        };
        return new(Stands, word, text, []);
    }

    // The first reason that comes from outside of the calculation, when the sentence does not have it.
    private string Also(string text, Verdict word)
        => lines.TakeWhile(line => line.Name != Limits && line.Name != Runs).FirstOrDefault(line => line.Verdict == word && !text.Contains(line.Reason!, StringComparison.Ordinal)) is { } more
            ? $". It also depends on this: {more.Reason}" : string.Empty;

    // Null: the machine has no word on this floor, and a line says why.
    private (string Text, Verdict Word)? On(FloorRecord floor)
    {
        var up = new Vector3D(floor.NormalX, floor.NormalY, floor.NormalZ).Unit();
        var plane = new GroundPlane(null, new(0, 0, floor.Height * 1e-3), up);

        // The shapes that can touch the floor.
        var (solids, others, hidden, inTheWay) = (new List<StandSolid>(), new List<Vector3D>(), new List<StanceBody>(), new List<StanceBody>());
        foreach (var body in reading.Bodies)
        {
            var grip = body.Friction!;
            var isOver = body.Corners.Count > 0 && body.Corners.All(corner => up.Dot(corner - plane.Point) > Clear);

            // The machine can also rock onto the faces beside a given ball or wheel.
            if (body.Beside is { } beside)
            {
                if (beside.Places?.All(place => place.Lowest(up) - up.Dot(plane.Point) > Clear) ?? isOver)
                    others.AddRange(beside.Places?.Where(place => place.Radius == 0).Select(place => place.Centre) ?? body.Corners);
                else
                    inTheWay.Add(body);
            }
            if (body.Shape is { } shape)
                solids.Add(new(shape, machine.Parts.ToList().FindIndex(part => part.BodyId == body.Id), body.Id.ToString(), body.Turn, body.Position, grip.Low ?? 0,

                    // A floor that nobody knows gives "it depends" with the friction that the machine needs, and never "not verified" (K46).
                    grip.High is { } most && most < 1 ? most : null, grip.State <= ValueState.Unconfirmed ? ValueState.Supposed : grip.State));
            else if (isOver)
                others.AddRange(body.Corners);
            else
                hidden.Add(body);
        }
        if (hidden.Count > 0)
        {
            Add(Names(UnknownShape, hidden.Select(body => body.Id)), Verdict.NotVerified, $"{UnknownShape}: {string.Join("; ", hidden.Select(body => body.Word).Distinct())}");
            return null;
        }
        if (inTheWay.Count > 0)
        {
            Add(Names(FacesInTheWay, inTheWay.Select(body => body.Id)), Verdict.NotVerified, inTheWay.Any(body => body.Beside!.Places is null)
                ? $"{UnknownShape}: {string.Join("; ", inTheWay.Select(body => body.Beside!.Word).OfType<string>().Distinct())}" : FacesInTheWay);
            return null;
        }
        if (solids.Count == 0)
        {
            Add(OverTheFloor, Verdict.NotVerified, OverTheFloor);
            return null;
        }

        var places = new StandPlaces(solids, others, plane);
        if (places.LooksRound is { } round)
            Add(Names(SeemsRound, [reading.Bodies.Single(body => body.Id.ToString() == solids[round].Name).Id]), Verdict.NotVerified, SeemsRound);
        if (Math.Abs(places.Lowest) > StandPlaces.Touch)
        {
            var (fault, word) = places.Lowest < 0 ? (InTheFloor, "deep in the floor") : (OverTheFloor, "over the floor");
            Add(fault, Verdict.NotVerified, $"{fault}: the lowest place is {Text(Math.Abs(places.Lowest) * 1e3, 3)} mm {word}", new ResultNumber("the lowest place over the floor", places.Lowest * 1e3, "mm"));
            return null;
        }
        if (machine.Linked(part => part.Value ?? part.High ?? part.Low) is not { } typical)
            return null;
        return Judge(places, typical, up, solids);
    }

    private (string Text, Verdict Word)? Judge(StandPlaces places, LinkedParts typical, Vector3D up, List<StandSolid> solids)
    {
        var weight = machine.Gravity.Unit();
        MachinePart[] parts = [.. machine.Parts];
        BodyMass[] low = [.. parts.Select(part => part.Low ?? default)], middle = [.. parts.Select(part => part.Value ?? part.High ?? part.Low!.Value)],
            high = [.. parts.Select((part, i) => part.High ?? middle[i])];
        Vector3D Centre(IReadOnlyList<BodyMass> masses)
        {
            var (whole, sum) = (0.0, default(Vector3D));
            foreach (var mass in masses)
                (whole, sum) = (whole + mass.Mass, sum + mass.Centre * mass.Mass);
            return sum * (1 / whole);
        }
        LinkedParts With(IReadOnlyList<BodyMass> masses) => machine.Linked(part => masses[Array.IndexOf(parts, part)])!;
        if (!(middle.Sum(mass => mass.Mass) > 0))
        {
            Add(MachineWords.NoMass, Verdict.NotVerified, MachineWords.NoMass);
            return null;
        }

        int[] unsure = [.. Enumerable.Range(0, parts.Length).Where(i => high[i].Mass > low[i].Mass)];
        var centre = Centre(middle);

        // No masses between their sides move the mass centre by more than this.
        var shift = unsure.Length == 0 ? 0 : low.Sum(mass => mass.Mass) is > 0 and var least
            ? unsure.Sum(i => high[i].Mass - low[i].Mass) / least * parts.Where((_, i) => high[i].Mass > 0).Max(part => ((part.High ?? part.Value ?? part.Low)!.Value.Centre - centre).Length())
            : double.PositiveInfinity;

        // The worst and the best masses for one side: the bodies that are the most on one hand are heavy, and the others are light. One of these groups is the end of the range.
        (double Inside, BodyMass[] Masses) End(int side, int sign)
        {
            double Value(Vector3D place) => sign * places.Inside(side, place, weight);
            int[] order = [.. unsure.OrderBy(i => Value(high[i].Centre))];
            var (best, found) = (Value(centre), middle);
            for (var count = 0; count <= order.Length; count++)
            {
                BodyMass[] some = [.. low];
                foreach (var i in order.Take(count))
                    some[i] = high[i];
                if (some.Sum(mass => mass.Mass) > 0 && Value(Centre(some)) is var value && value < best)
                    (best, found) = (value, some);
            }
            return (sign * best, found);
        }
        int[] sides = [.. Enumerable.Range(0, places.SideCount)];
        var worst = sides.Select(side => End(side, 1)).ToArray();

        // The turn that tips the machine over one side changes with the masses, and it is the smallest at a corner of their ranges: the places of the mass centre with one
        // turn are on one flat face. The largest arm is also at a corner. With too many corners, the bound from the shift is lower and is as true.
        BodyMass[] Corner(int corner) => [.. low.Select((mass, i) => Array.IndexOf(unsure, i) is >= 0 and var bit && (corner >> bit & 1) == 1 ? high[i] : mass)];
        var manyMasses = unsure.Length > MostUnsure || !(low.Sum(mass => mass.Mass) > 0);
        Vector3D[] centres = manyMasses ? [] : [.. Enumerable.Range(0, 1 << unsure.Length).Select(corner => Centre(Corner(corner)))];
        double[] arms = [.. sides.Select(side => manyMasses ? places.Arm(side, centre) + shift : centres.Max(one => places.Arm(side, one)))], slack = [.. arms.Select(arm => Both * (Turn * arm + Move))];
        var stands = places.HasArea && sides.All(side => worst[side].Inside > slack[side]);
        var outside = sides.Length == 0 ? unsure.Length == 0 : sides.Any(side => End(side, -1).Inside < (places.HasArea ? -slack[side] : 0));

        var lowest = manyMasses ? up.Dot(centre) - shift : centres.Min(up.Dot);
        var settles = places.CanRollBack(lowest, centre, weight);
        var falls = outside && !settles;

        // The joints: what holds each one.
        var motors = new List<StandMotor>();
        var held = new Dictionary<int, string>();
        for (var joint = 0; joint < machine.Joints.Count; joint++)
        {
            if (!JointKinds.Of(machine.Joints[joint].Link.Kind, @fixed: false, pivot: true, slider: true) || machine.Joints[joint].JointId is not { } id)
                continue;
            var (effort, reason) = MotionCheck.HeldAtJoint(machine, joint);
            var name = Names("the hold of a joint", [id]);
            if (machine.Springs.Any(spring => spring.Joint == joint))
                Add(name, Verdict.NotVerified, HasSpring);
            else if (effort is null)
                Add(name, Verdict.NotVerified, reason!);
            else
                held[joint] = name;
            motors.Add(new(joint, effort ?? new(null, null, null, ValueState.Unknown)));
        }

        // Each case has other masses. The bound of an effort (Joint) needs the middle of the ranges first, and then all their corners.
        var values = machine.Joints.Select(joint => joint.Now).ToArray();
        var cases = new List<LinkedParts> { typical };
        if (unsure.Length > 0 && sides.Length > 0)
            cases.Add(With(worst.MinBy(one => one.Inside).Masses));
        var corners = new List<LinkedParts>();
        if (held.Count > 0 && unsure.Length > 0 && !manyMasses)
        {
            corners.Add(With([.. low.Select((mass, i) => mass with { Mass = (mass.Mass + high[i].Mass) / 2 })]));
            for (var corner = 0; corner < 1 << unsure.Length; corner++)
                corners.Add(With(Corner(corner)));
        }
        StandAnswer Of(LinkedParts one)
        {
            stop.ThrowIfCancellationRequested();
            return MachineStand.Of(one, values, places.Points, motors, []);
        }
        StandAnswer[] answers = [.. cases.Concat(corners).Select(Of)];
        Verdict? Common(Func<(Verdict Word, StandLimit Limit, int? Place), bool> which)
        {
            var words = answers.SelectMany(answer => answer.Items.Where(which).Select(item => item.Word)).ToList();
            return words.Count == 0 ? null : words.Contains(Verdict.NotVerified) ? Verdict.NotVerified
                : words.Distinct().Count() == 1 ? words[0] : Verdict.Depends;
        }

        // A thing that nobody knows, or a body whose mass does not count, can also be what holds the machine.
        var unknown = lines.Any(line => line.Verdict == Verdict.NotVerified);
        var unsaid = lines.Any(line => line.Verdict == Verdict.Depends);
        Verdict Said(Verdict word) => word != Verdict.Refused ? word : unknown ? Verdict.NotVerified : unsaid ? Verdict.Depends : word;

        if (Common(item => item.Limit == StandLimit.UnknownMass) is not null)
        {
            Add(MachineWords.NoMass, Verdict.NotVerified, MachineWords.NoMass);
            return null;
        }
        if (Common(item => item.Limit is StandLimit.Touches or StandLimit.Lifted or StandLimit.UnknownPoint) is { } touches and not Verdict.Good)
            Add("the places that touch", Said(touches), "a place is so near to the floor that nobody can say if it touches");

        // It tips, or not.
        var tips = Common(item => item.Limit == StandLimit.Tips) ?? Verdict.NotVerified;
        var rocks = tips == Verdict.Refused && places.RocksBy(centre, weight) is { } tangent && tangent < Rocks ? tangent : (double?)null;
        RepeatedRuns? runs = null;
        if (places.HasArea && tips != Verdict.NotVerified && !stands && !outside)
        {
            runs = Repeat(places, weight, up, low, high, middle, unsure);
            var (fallen, all) = (runs.Refused.Count, runs.Words.Count);
            Add(Runs, Said(runs.Word), string.Create(CultureInfo.InvariantCulture,
                $"{all} runs, {fallen} falls{(runs.WithoutAnswer.Count > 0 ? $", {runs.WithoutAnswer.Count} with no answer" : string.Empty)}. The true risk of a fall is from {Text(runs.LowestRisk * 100, 1)} % to {Text(runs.HighestRisk * 100, 1, true)} %, when each run has another start (0.1 mm, 0.1 deg) and other masses in their ranges"),
                new ResultNumber("runs", all, "1"), new("falls", fallen, "1"), new("lowest risk", Round(runs.LowestRisk * 100, 1), "%"), new("highest risk", Round(runs.HighestRisk * 100, 1, true), "%"));
            tips = runs.Word;
        }
        else if (rocks is not null || tips == Verdict.Refused && !falls || tips == Verdict.Good && !stands)
            tips = Verdict.Depends;
        if (settles && tips == Verdict.Refused)
            tips = Verdict.Depends;
        var isOutside = tips == Verdict.Refused;
        tips = Said(tips);

        var typicalAnswer = answers[0];
        if (typicalAnswer.Margin is { } margin && places.HasArea && margin > 0)
            checks.Add(new("the margin of the machine agrees with a second calculation", Math.Abs(margin - places.Margin(centre, weight)) <= 1e-7));

        // What it can take.
        var slope = Angle(-weight.Dot(up), (weight - up * up.Dot(weight)).Length());
        var numbers = new List<ResultNumber> { new("the slope of the floor", Round(slope, 2), "deg") };
        var (grip, most, isKnown) = Friction(places, solids);
        string? limit = null;
        if (stands && tips is Verdict.Good or Verdict.Depends)
        {
            var sine = sides.Min(side => manyMasses ? worst[side].Inside / arms[side] : centres.Min(one => places.Inside(side, one, weight) / places.Arm(side, one)));
            var lean = Angle(Math.Sqrt(1 - sine * sine), sine);
            var newtons = machine.Gravity.Length() * low.Sum(mass => mass.Mass);
            var push = newtons * sine / Math.Sqrt(1 - sine * sine);
            limit = $"it tips when the floor leans {Text(lean, 1)} deg more";
            numbers.Add(new("the floor can lean more by", Round(lean, 1), "deg"));
            if (places.TipsAt(centre, weight) is { } steep)
                numbers.Add(new("the slope at which it tips", Round(unsure.Length == 0 ? Angle(1, steep) : slope + lean, 1), "deg"));
            numbers.Add(new("the margin to the nearest side", Round(sides.Min(side => worst[side].Inside) / -weight.Dot(up) * 1e3, 1), "mm"));
            numbers.Add(new("the push at the mass centre that tips it", Round(push, 2), "N"));
            if (isKnown && Angle(1, grip) > slope)
            {
                var (sin, cos) = ((weight - up * up.Dot(weight)).Length(), -weight.Dot(up));
                var slides = newtons * (grip * cos - sin) / (cos + grip * sin);
                numbers.Add(new("the slope at which it slides", Round(Angle(1, grip), 1), "deg"));
                numbers.Add(new("the push at the mass centre that makes it slide", Round(slides, 2), "N"));
                limit += $", and it slides at a slope of {Text(Angle(1, grip), 1)} deg. A push of {Text(Math.Min(push, slides), 2)} N moves it";
            }
            else
                limit += $". A push of {Text(push, 2)} N tips it";
        }

        var (text, sentence) = tips switch
        {
            Verdict.Good => ("It stands", limit!),
            Verdict.Refused => ("It falls", places.HasArea ? "its mass centre is outside of the places that touch" : "it touches the floor on one line or at one point, and its mass centre is not over it"),
            Verdict.NotVerified => ("Not known", unknown ? "a thing that is not known can hold it: see the other lines" : MachineWords.NoMass),
            _ => ("It depends", rocks is { } by ? $"it rocks by {Text(Angle(1, by), 1, true)} deg onto another place"
                : runs is not null ? "a small change of its place or of its masses can make it fall"
                : settles && outside ? "it can roll on its round face and stay in another place"
                : limit is not null ? $"one of the values is only supposed. With it, {limit}"
                : !places.HasArea ? "it touches the floor on one line or at one point, so a small push makes it tip or roll"
                : isOutside ? "its mass centre is outside of the places that touch, and another line can change this" : "its mass centre is too near to the edge of the places that touch"),
        };
        Add(Limits, tips, sentence, numbers);
        var slips = Said(Common(item => item.Limit == StandLimit.Slips) ?? Verdict.NotVerified);
        Slides(typicalAnswer, slips, grip, most, isKnown);
        foreach (var (joint, name) in held)
            Joint(joint, name, motors.Single(motor => motor.Joint == joint).Rated, answers[0], answers[cases.Count..], manyMasses,
                Common(item => item.Limit == StandLimit.Motor && item.Place == joint), Said);
        if (typicalAnswer.Feet.Count is > 0 and <= MostLoads)
            Add(Loads, tips, Loads, [.. places.Points.Select((point, i) => (point, Load: typicalAnswer.Feet[i])).Where(one => one.point.IsFoot).SelectMany(one => new ResultNumber[]
            {
                new(one.point.Point.Id + ", least", Round(one.Load.Low!.Value, 3), "N"), new(one.point.Point.Id + ", most", Round(one.Load.High!.Value, 3, true), "N"),
            })]);
        if (checks.Any(check => !check.Passed))
            Add("the second calculation", Verdict.NotVerified, "two calculations of the margin do not agree");

        return tips == Verdict.Good && slips == Verdict.Refused ? ("It slides: the floor does not grip enough", Verdict.Refused)
            : tips == Verdict.Good && slips == Verdict.Depends ? ($"It stands if the floor grips at {Text(typicalAnswer.FrictionToType ?? 0, 2, true)} or more: {sentence}", Verdict.Depends)
            : ($"{text}: {sentence}", tips);
    }

    // The lowest and the highest friction of the bodies that touch, and if a sheet gives it for each one.
    private (double Low, double? High, bool IsKnown) Friction(StandPlaces places, List<StandSolid> solids)
    {
        var touching = places.Points.Where(point => point.IsFoot).Select(point => point.Point.Of.Part).ToHashSet();
        var bodies = solids.Where(solid => touching.Contains(solid.Part)).ToList();
        return (bodies.Min(solid => solid.Friction), bodies.Any(solid => solid.MostFriction is null) ? null : bodies.Max(solid => solid.MostFriction), bodies.All(solid => reading.Bodies.Single(body => body.Id.ToString() == solid.Name).Friction!.State > ValueState.Unconfirmed));
    }

    private void Slides(StandAnswer answer, Verdict word, double grip, double? most, bool isKnown)
    {
        var need = answer.FrictionToType is { } card ? $"the floor must grip at {Text(card, 2, true)} or more" : "no number says how much the floor must grip";
        var numbers = new List<ResultNumber>();
        if (answer.FrictionToType is { } typed)
            numbers.Add(new("the friction that it needs", typed, "1"));
        if (isKnown)
            numbers.Add(new("the lowest friction of the floor", grip, "1"));
        Add(Grip, word, isKnown ? $"{need}, and its {(word == Verdict.Refused && most is not null ? "highest" : "lowest")} friction is {Text(word == Verdict.Refused && most is { } high ? high : grip, 2)}" : $"{need}, and the project does not know the friction of this floor with each body that touches it",
            numbers);
    }

    // The effort is a bent curve of the masses with its highest value inside of their ranges, and no line through two of its places goes above it. So twice its value at the
    // middle, less its lowest value at a corner, is above each value.
    private void Joint(int joint, string name, LowHigh rated, StandAnswer typical, StandAnswer[] corners, bool manyMasses, Verdict? found, Func<Verdict, Verdict> said)
    {
        if (found is not { } own || corners.Append(typical).Any(answer => joint >= answer.Efforts.Count))
        {
            Add(name, found ?? Verdict.Depends, "the machine does not surely stand, so nobody knows the load of this joint");
            return;
        }
        var unit = JointKinds.Of(machine.Joints[joint].Link.Kind, @fixed: "N", pivot: "N.m", slider: "N");
        var (low, high) = (typical.Efforts[joint].Low!.Value, typical.Efforts[joint].High!.Value);
        if (corners.Length > 0)
        {
            low = Math.Min(low, 2 * corners[0].Efforts[joint].Low!.Value - corners[1..].Max(answer => answer.Efforts[joint].Low!.Value));
            high = Math.Max(high, 2 * corners[0].Efforts[joint].High!.Value - corners[1..].Min(answer => answer.Efforts[joint].High!.Value));
        }
        var need = Math.Max(Math.Abs(low), Math.Abs(high));
        if (own != Verdict.NotVerified && (manyMasses || own == Verdict.Good && !(need <= rated.Low) || own == Verdict.Refused && !(Math.Max(low, -high) > rated.High)))
            own = Verdict.Depends;
        var (isChanged, word) = (said(own) != own, said(own));
        var numbers = new List<ResultNumber> { new("the lowest effort of the joint", low, unit), new("the highest effort of the joint", high, unit) };
        if (rated.Low is { } sure)
            numbers.Add(new("the effort that the motor surely gives", sure, unit));
        Add(name, word, manyMasses ? MotionCheck.TooManyValues : word switch
        {
            Verdict.Good => $"the motor holds the joint: it needs {Text(need, 4, true)} {unit} at most, and it can give {Text(rated.Low!.Value, 4)} {unit} with no end",
            Verdict.Refused => $"the motor cannot hold the joint: it needs up to {Text(need, 4, true)} {unit}, and it can give {Text(rated.High!.Value, 4)} {unit} with no end",
            Verdict.NotVerified => $"it needs up to {Text(need, 4, true)} {unit}, and a thing that is not known can change this",
            _ when isChanged => $"the motor cannot hold the joint: it needs up to {Text(need, 4, true)} {unit}, and another line can change this",
            _ => $"the motor holds the joint in some cases only: it needs up to {Text(need, 4, true)} {unit}",
        }, numbers);
    }

    private RepeatedRuns Repeat(StandPlaces places, Vector3D weight, Vector3D up, BodyMass[] low, BodyMass[] high, BodyMass[] middle, int[] unsure)
    {
        var x = (Math.Abs(up.X) < 0.5 ? new Vector3D(1, 0, 0) - up * up.X : new Vector3D(0, 1, 0) - up * up.Y).Unit();
        var y = up.Cross(x);
        return RepeatedRuns.Of(Seed, 4 + unsure.Length, machine.Parts.Min(part => part.Status), 1, numbers =>
        {
            stop.ThrowIfCancellationRequested();
            double Side(int number) => 2 * numbers[number] - 1;
            var (whole, sum) = (0.0, default(Vector3D));
            for (var i = 0; i < middle.Length; i++)
            {
                var at = Array.IndexOf(unsure, i);
                var mass = at < 0 ? middle[i].Mass : low[i].Mass + numbers[4 + at] * (high[i].Mass - low[i].Mass);
                (whole, sum) = (whole + mass, sum + middle[i].Centre * mass);
            }
            var centre = sum * (1 / whole) + (x * Side(0) + y * Side(1)) * Move;
            var turned = (weight + (x * Side(2) + y * Side(3)) * Turn).Unit();
            return places.Margin(centre, turned) > 0 ? Verdict.Good : Verdict.Refused;
        });
    }

    // The angle in degrees of a place on a circle.
    private static double Angle(double cosine, double sine) => MeasureCurve.Angle(cosine, sine) / SineCosine.Degree;

    // A supply is rounded down, and a need is rounded up.
    private static double Round(double value, int digits, bool isNeed = false)
    {
        var scale = 1.0;
        for (var i = 0; i < digits; i++)
            scale *= 10;
        return isNeed ? Math.Ceiling(value * scale - 1e-9) / scale : Math.Floor(value * scale + 1e-9) / scale;
    }

    private static string Text(double value, int digits, bool isNeed = false) => Round(value, digits, isNeed).ToString(CultureInfo.InvariantCulture);
}
