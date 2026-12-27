using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Fits;
using Design.Contracts.Joints;
using Design.Contracts.Making;
using Design.Contracts.Sketch;
using Design.Contracts.Strength;
using Design.Core.Analysis;
using Design.Core.Commands;
using Design.Core.Data;
using Design.Core.Mechanics;
using Design.Kernel;
using Design.Values;

namespace Design.Core.Queries;

// ADR-0814 items 4 and 8 (row B5.6, TASK-1639): all that the check of a catch reads in the project, less the two solids: Geometry names them. Lid and Box
// are null for a body that left the project. Fits has each function of a gap in the project: the check of the gaps finds the ones of the two parts. Holders has the bodies
// of each face of a function, because another body can take or lose this face. HasContact is the declared contact of the two parts. WayOut is null when nothing says where the lid goes out.
internal sealed record CatchReading(
    StrengthCheckRecord Check, CatchBody? Lid, CatchBody? Box, BodyDirection? WayOut, bool HasOtherJoint, CatchMatter Matter, LowHigh Friction, bool IsFrictionFromLibrary,
    IReadOnlyList<FitRecord> Fits, IReadOnlyList<string> Holders, bool HasContact)
{
    // The clips of the lid, or null for a lid with no clip (ADR-0864).
    public LidClipReading? Clip { get; init; }

    // The wall of the box carries the force of the catch. This is the reason of CatchWords when its filling is not known or has no value, else null (ADR-0870).
    public string? BoxFilling { get; init; }

    // The number of the method of the calculation: another number makes each kept result out of date.
    private const int Method = 2;

    // The two bodies are live ones.
    public static CatchReading Of(Document document, StrengthCheckRecord check, BodyRecord? lid, BodyRecord? box)
    {
        if (lid is null || box is null)
            return new(check, null, null, null, false, new(null, null, null, null, null, null, null, null), new(null, null, null, ValueState.Unknown), false, [], [], false);
        var (friction, isFromLibrary) = SurfaceFriction.BetweenParts(document, lid, box);
        var ids = new HashSet<Guid> { lid.Handle.Id, box.Handle.Id };
        var joints = document.Joints.Where(joint => joint.ParentBodyId == lid.Handle.Id || joint.ChildBodyId == lid.Handle.Id).ToList();
        var slider = joints.Where(joint => joint.Kind == JointRecord.Slider && ids.Contains(joint.ParentBodyId) && ids.Contains(joint.ChildBodyId)).ToList();
        List<FitRecord> fits = [.. FitResults.All(document).OrderBy(fit => fit.Id)];
        var clip = LidClipReading.Of(document, lid, box);
        return new(check, CatchBody.Of(document, lid), CatchBody.Of(document, box), clip?.Up ?? WayOutOf(document, lid, box, slider), joints.Count > slider.Count || slider.Count > 1,
            CatchMatter.Of(document, lid), friction, isFromLibrary,
            fits, [.. fits.SelectMany(fit => new[] { fit.FaceA, fit.FaceB, fit.OppositeA, fit.OppositeB }).Select(face => face is null ? "" : HoldersOf(document, face))],
            ContactResults.Of(document, GroupResults.Identity(lid), GroupResults.Identity(box)) is not null) { Clip = clip, BoxFilling = BoxFillingOf(document, box) };
    }

    private static string? BoxFillingOf(Document document, BodyRecord box)
    {
        var making = MakingResults.Of(document, box).Making;
        var (condition, missing) = PrintValues.Of(making?.MaterialId is { } id ? DataSheetResults.Find(document, id) : null, making?.Filling);
        return missing == MakingMissing.LowFilling ? CatchWords.LowFilling
            : missing == MakingMissing.OtherFilling || (condition == "part" && making?.Filling is null) ? CatchWords.Filling : null;
    }

    private static string HoldersOf(Document document, DatumReference face)
    {
        var (found, fault) = FitResults.Holders(document, face);
        return string.Join(",", found.Select(id => id.ToString("N"))) + (fault is { } known ? $" fault {known.Body:N}" : "");
    }

    // The step that made the catch knows its way out. For another lid, the slider goes out at its limit that is farther from the place of now.
    private static BodyDirection? WayOutOf(Document document, BodyRecord lid, BodyRecord box, List<JointRecord> sliders)
    {
        if (LidCatch.Of(document, [lid, box]).FirstOrDefault(item => item.LidId == lid.Handle.Id && item.BoxId == box.Handle.Id) is { } made)
        {
            var (x, y, z) = made.Out(Placements.Of(lid)).ToDoubles();
            return new(x, y, z);
        }
        if (sliders is not [{ Limits: { } limits } slider])
            return null;
        var (up, down) = (limits.Upper.Distance - slider.Value.Distance, slider.Value.Distance - limits.Lower.Distance);
        if (up == down)
            return null;
        var isParent = slider.ParentBodyId == lid.Handle.Id;
        var normal = JointTree.Through(Placements.Of(isParent ? lid : box), slider.Parent.Frame).Normal;
        var sign = up > down != isParent ? 1 : -1;
        return new(sign * normal.X, sign * normal.Y, sign * normal.Z);
    }

    // Each member is in the key: a value that the check reads and the key does not have gives an old "good" for a changed box.
    public CalculationInputs Key()
    {
        var key = new CalculationInputs("CheckCatch", Method);
        Add(Check.Id);
        key.Add(Check.Kind);
        Add(Check.BodyId);
        Maybe(Check.OtherBodyId, id => Add(id!.Value));
        Text(Check.ContentsMass);
        Maybe(Lid, Body);
        Maybe(Box, Body);
        Maybe(WayOut, Direction);
        Flag(HasOtherJoint);
        Text(Matter.Missing);
        Text(Matter.Condition);
        Text(Matter.Filling);
        foreach (var range in new[] { Matter.TypedGrams, Matter.Density, Matter.Stiffness, Matter.SideContraction, Matter.StretchLimit, Friction })
            Range(range);
        Flag(IsFrictionFromLibrary);
        List(Fits, fit =>
        {
            Add(fit.Id);
            key.Add(fit.Function);
            Face(fit.FaceA);
            Face(fit.FaceB);
            Maybe(fit.OppositeA, face => Face(face!));
            Maybe(fit.OppositeB, face => Face(face!));
            key.Add(fit.Minimum);
            key.Add(fit.Maximum);
        });
        List(Holders, key.Add);
        Flag(HasContact);
        // Last, and only for a clip, so that the kept result of another catch keeps its key.
        if (Clip is { } clip)
        {
            Text(clip.Fault);
            key.Add(clip.Gap);
            key.Add(clip.OpeningLength);
            Direction(clip.Up);
            Direction(clip.Side);
            foreach (var size in (double[])[clip.Sizes.Plate, clip.Sizes.Thick, clip.Sizes.High, clip.Sizes.Wide, clip.Sizes.Bar, clip.Sizes.Window, clip.Sizes.Bump])
                key.Add(size);
        }

        // Only for a box whose filling takes a word away, so that the kept result of each other catch keeps its key.
        if (BoxFilling is { } filling)
            key.Add("box " + filling);

        return key;

        void Add(Guid id) => key.Add(id.ToString("N"));

        void Flag(bool value) => key.Add(value ? "yes" : "no");

        void Text(string? value) => Maybe(value, text => key.Add(text!));

        // A value that is there has a mark before it, so an absent value is not the one after it.
        void Maybe<T>(T value, Action<T> add)
        {
            Flag(value is not null);
            if (value is not null)
                add(value);
        }

        void List<T>(IReadOnlyList<T> items, Action<T> add)
        {
            key.Add(items.Count);
            foreach (var item in items)
                add(item);
        }

        void Range(LowHigh? range) => Maybe(range, known =>
        {
            key.Add(known!.Low);
            key.Add(known.Value);
            key.Add(known.High);
            key.Add(known.State.ToString());
        });

        void Direction(BodyDirection? direction)
        {
            foreach (var number in new[] { direction!.X, direction.Y, direction.Z })
                key.Add(number);
        }

        void Face(DatumReference face)
        {
            Add(face.FeatureId);
            key.Add(face.Element);
            Maybe(face.ItemId, id => Add(id!.Value));
        }

        void Body(CatchBody? body)
        {
            Add(body!.Id);
            Add(body.Geometry);
            foreach (var number in new[] { body.Placement.Qw, body.Placement.Qx, body.Placement.Qy, body.Placement.Qz, body.Placement.Dx, body.Placement.Dy, body.Placement.Dz })
                key.Add(number);
            Flag(body.HasMaterial);
            Text(body.Role);
            Maybe(body.Down, Direction);
            Maybe(body.Process, sheet =>
            {
                Add(sheet!.Id);
                key.Add(sheet.Text);
                List(sheet.Changes, value =>
                {
                    key.Add(value.Key);
                    foreach (var text in new[] { value.Value, value.Low, value.High, value.Text })
                        Text(text);
                    key.Add(value.Unit);
                    Text(value.Condition);
                    key.Add(value.State);
                });
            });
        }
    }
}

// Down is in the frame of the shape of the body. The check of the made gap asks for a material of each part.
internal sealed record CatchBody(Guid Id, Guid Geometry, BodyPlacement Placement, bool HasMaterial, string? Role, BodyDirection? Down, DataSheetRecord? Process)
{
    public static CatchBody Of(Document document, BodyRecord body)
    {
        var making = MakingResults.Of(document, body).Making;
        return new(body.Handle.Id, body.GeometryKey, Placements.Of(body), making?.MaterialId is { } material && DataSheetResults.Find(document, material) is not null,
            body.Role, making?.Down, making?.ProcessId is { } id ? DataSheetResults.Find(document, id) : null);
    }
}

// The values of the lid. Missing is a word of CatchWords, and null when each value is known. Condition is null for a material that nobody prints.
internal sealed record CatchMatter(
    string? Missing, string? Condition, string? Filling, LowHigh? TypedGrams, LowHigh? Density, LowHigh? Stiffness, LowHigh? SideContraction, LowHigh? StretchLimit)
{
    public static CatchMatter Of(Document document, BodyRecord lid)
    {
        var making = MakingResults.Of(document, lid).Making;
        var sheet = making?.MaterialId is { } id ? DataSheetResults.Find(document, id) : null;
        var (condition, missing) = PrintValues.Of(sheet, making?.Filling);
        if (missing is not null)
        {
            var word = missing switch { MakingMissing.NoMaterial => CatchWords.NoMaterial, MakingMissing.LowFilling => CatchWords.LowFilling, _ => CatchWords.MissingValue };
            return new(word, null, making?.Filling, null, null, null, null, null);
        }

        // A typed mass is for the shape that the person weighed.
        var typed = making!.Mass is { } mass && making.MassGeometry == lid.GeometryKey && lid.OwnFault() is null ? DataValues.Numbers(mass, "g") : null;
        // The value of this print comes before a value with no condition.
        var values = DataValues.InEffect(sheet!).Where(value => value.Condition is null || value.Condition == condition).OrderBy(value => value.Condition is null).ToList();
        LowHigh? Of(string key, string unit) => values.FirstOrDefault(value => value.Key == key) is { } value ? DataValues.Numbers(value, unit) : null;
        var (stiffness, contraction, density) = (Of("stiffnessBending", "MPa"), Of("sideContraction", "1"), Of("density", "kg/m3"));
        var (many, breaks) = (Of("strainMany", "1"), Of("strainBreak", "1"));

        // A missing side proves nothing, and the low side of a density helps nothing: a heavier lid is the worse one.
        if (stiffness is not { Low: > 0, High: not null, State: > ValueState.Unconfirmed } || contraction is not { Low: >= 0, High: <= 0.5, State: > ValueState.Unconfirmed }
            || many is not { Low: > 0 and var least, State: > ValueState.Unconfirmed } || typed is null && density is not { High: not null, State: > ValueState.Unconfirmed })
            return new(CatchWords.MissingValue, condition, making.Filling, typed, density, stiffness, contraction, many);
        return new(null, condition, making.Filling, typed, density, stiffness, contraction,
            new(least, null, breaks?.High >= least && breaks.State > ValueState.Supposed ? breaks.High : null, many.State));
    }
}
