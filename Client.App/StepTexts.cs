using System.Text;
using Design.Contracts;
using Design.Core.Queries;
using Client.App.Ui;

namespace Client.App;

// ADR-0127 items 1 and 2 (phase R18g, TASK-0354): the count of the entries of the log, and the text of the step that an Undo
// reverses, from the events of the session. Each applied command other than Undo and Redo is a step, as in the history of
// the command bus (ADR-0031 item 2): a new step clears the undone steps, an Undo moves the last step to the undone steps,
// and a Redo moves it back. The engine gives the name of a command only, so the text of a step is the text that the window
// expected for that command (Expect), else the name of the command in words. ADR-0129 item 3 (finding V177 of the codebase
// review of 2026-11-14, TASK-0356): the window expects a text for the identifier of its command, which each event of that
// command carries (CauseCommandId), so a command of another client with the same name does not take it. The texts are presentation (ADR-0007): they
// send nothing. The events come inside the commit of the session, on its thread, so each member takes the lock.
//
// ADR-0188 item 3 (phase P16, TASK-0463): the steps of one group are one step of undo, as in the history of the bus. The log
// gives the group of each entry at the seed. An event gives no group, so the window gives the group of the commands of a
// proposal before it accepts it (ExpectGroup), and the text of that step.
internal sealed class StepTexts
{
    private const string Applied = "command.applied";
    private const string Rejected = "command.rejected";
    private const string Cancelled = "command.cancelled";
    private const string UndoName = "Undo";
    private const string RedoName = "Redo";

    // The number of the expected texts that the class keeps; an older one goes first.
    internal const int ExpectedLimit = 32;

    private readonly Lock _lock = new();
    private readonly List<(string Text, Guid? Group, Guid Command)> _done = [];
    private readonly List<(string Text, Guid? Group, Guid Command)> _undone = [];
    private readonly List<(Guid Command, string Text)> _expected = [];
    private readonly List<(Guid Command, Guid Group, string? Text)> _grouped = [];

    // Finding V182 of the codebase review of 2026-11-14 (c) (TASK-0367): the count of the log right after the applied event of
    // each of the last commands, the newest last, at most ExpectedLimit of them.
    private readonly List<(Guid Command, int Count)> _counts = [];
    private bool _seeded;
    private int _log;

    // The count of the entries of the log, or null before the seed.
    public int? LogCount
    {
        get
        {
            lock (_lock)
                return _seeded ? _log : null;
        }
    }

    // Row B2.18 (TASK-0681): the command of each step in effect, in the order of the log.
    public IReadOnlyList<Guid> Done
    {
        get
        {
            lock (_lock)
                return [.. _done.Select(step => step.Command)];
        }
    }

    // The text of the step that the next Undo reverses, or null when no step is left to undo.
    public string? Undo
    {
        get
        {
            lock (_lock)
                return _done.Count > 0 ? _done[^1].Text : null;
        }
    }

    // The log of the Document at a read: the name of each entry in its order. The host subscribes Take inside the same
    // read of the session (DesignHost.Subscribe), so no event is lost and no event counts two times.
    public void Seed(IReadOnlyList<string> log)
    {
        ArgumentNullException.ThrowIfNull(log);
        Seed([.. log.Select(name => (name, (Guid?)null, Guid.Empty))]);
    }

    // ADR-0188 item 3: the name, the group and the command of each entry of the log.
    public void Seed(IReadOnlyList<(string Name, Guid? Group, Guid Command)> log)
    {
        ArgumentNullException.ThrowIfNull(log);
        lock (_lock)
        {
            (_log, _seeded) = (0, true);
            _counts.Clear();
            _done.Clear();
            _undone.Clear();
            foreach (var (name, group, command) in log)
                Count(name, StepName(name), group, command);
        }
    }

    // ADR-0188 item 3: the window gives the group of the commands of a proposal before it accepts it, and the text of their
    // step, or null for the text of each command.
    public void ExpectGroup(IEnumerable<Guid> commands, Guid group, string? text)
    {
        ArgumentNullException.ThrowIfNull(commands);
        lock (_lock)
        {
            foreach (var command in commands)
                _grouped.Add((command, group, text));
            if (_grouped.Count > ExpectedLimit)
                _grouped.RemoveRange(0, _grouped.Count - ExpectedLimit);
        }
    }

    // Finding V182: the count of the log right after the newest applied command of the list, or null when none of them
    // applied since the seed. The host gives it to the line after an accept, so a command of another client that commits
    // after the last command of the proposal, and before the frame that sees the end of the accept, takes Undo away.
    public int? CountAfter(IEnumerable<Guid> commands)
    {
        ArgumentNullException.ThrowIfNull(commands);
        var wanted = commands.ToHashSet();
        lock (_lock)
        {
            for (var i = _counts.Count - 1; i >= 0; i--)
            {
                if (wanted.Contains(_counts[i].Command))
                    return _counts[i].Count;
            }
        }

        return null;
    }

    // The window gives the text of the command with this identifier, before it sends the command.
    public void Expect(Guid command, string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        lock (_lock)
        {
            _expected.Add((command, text));
            if (_expected.Count > ExpectedLimit)
                _expected.RemoveAt(0);
        }
    }

    // Row B5.3: the step of this command has more commands, so its text is the text of their group.
    public void ExpectWith(Guid command, IReadOnlyList<Guid> commands, Guid group)
    {
        lock (_lock)
        {
            if (_expected.Find(expected => expected.Command == command).Text is { } text)
                ExpectGroup(commands, group, text);
        }
    }

    // The window sent its commands, so a text that no command took goes.
    public void Forget()
    {
        lock (_lock)
        {
            _expected.Clear();
            _grouped.Clear();
        }
    }

    // Each event of the session after the seed, in the order of the commits.
    public void Take(EventRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        lock (_lock)
            Apply(record);
    }

    // Row P0.278 (TASK-1204): the text of a step whose sender gave none, or the words of the name for a command with no text.
    internal static string StepName(string name) => Key(name) is { } key ? WindowTexts.Say(key) : Readable(name);

    // The key of the text of a command, or null. ReasonTextsTests refuses a command that the log holds and that has no text.
    internal static string? Key(string name) => name switch
    {
        "AddFit" => "step.add-fit",
        "AddGroup" => "step.add-group",
        "AddInstance" => "step.add-instance",
        "AddIntendedContact" => "step.add-intended-contact",
        "AddJoint" => "step.add-joint",
        "AddPartReference" => "step.add-part-reference",
        "AddPattern" => "step.add-pattern",
        "AddRequirement" => "step.add-requirement",
        "AddScrew" => "step.add-screw",
        "AddSheetSection" => "step.add-sheet-section",
        "AddSheetView" => "step.add-sheet-view",
        "AddSketchArc" => "step.add-sketch-arc",
        "AddSketchCircle" => "step.add-sketch-circle",
        "AddSketchConstraint" => "step.add-sketch-constraint",
        "AddSketchLine" => "step.add-sketch-line",
        "AddSketchPoint" => "step.add-sketch-point",
        "AddSketchReference" => "step.add-sketch-reference",
        "CalibrateImage" => "step.calibrate-image",
        "ChamferEdges" => "step.chamfer-edges",
        "RepeatShape" => "step.repeat-shape",
        "HollowBody" => "step.hollow-body",
        "SetHollow" => "step.set-hollow",
        "CutForLid" => "step.cut-for-lid",
        "CreateLid" => "step.create-lid",
        "SetLid" => "step.set-lid",
        "AddTongue" => "step.add-tongue",
        "CutTongueGroove" => "step.cut-tongue-groove",
        "SetTongue" => "step.set-tongue",
        "CreateBox" => "step.create-box",
        "CreateCone" => "step.create-cone",
        "CreateCylinder" => "step.create-cylinder",
        "CreateDatum" => "step.create-datum",
        "CreateSheet" => "step.create-sheet",
        "CreateSketch" => "step.create-sketch",
        "CreateSphere" => "step.create-sphere",
        "CreateTorus" => "step.create-torus",
        "DeleteSketchItem" => "step.delete-sketch-item",
        "Extrude" => "step.extrude",
        "Hole" => "step.hole",
        "NoOp" => "step.no-op",
        "ImportStl" => "step.import-stl",
        "Intersect" => "step.intersect",
        "MakeIndependent" => "step.make-independent",
        "MirrorBody" => "step.mirror-body",
        "MoveSheetView" => "step.move-sheet-view",
        "MoveSheetViews" => "step.move-sheet-views",
        "MoveSketchPoint" => "step.move-sketch-point",
        "PlaceBody" => "step.place-body",
        "PlaceByConnectors" => "step.place-by-connectors",
        "PlaceImage" => "step.place-image",
        "PlaceSheetDimension" => "step.place-sheet-dimension",
        "RemoveBody" => "step.remove-body",
        "RemoveFeature" => "step.remove-feature",
        "RemoveFit" => "step.remove-fit",
        "AddDataSheet" => "step.add-data-sheet",
        "RemoveDataSheet" => "step.remove-data-sheet",
        "SetDataValue" => "step.set-data-value",
        "RemoveDataValue" => "step.remove-data-value",
        "SetBodyMaterial" => "step.set-body-material",
        "SetBodyLook" => "step.set-body-look",
        "SetBodyMass" => "step.set-body-mass",
        "AddMotor" => "step.add-motor",
        "SetMotor" => "step.set-motor",
        "RemoveMotor" => "step.remove-motor",
        "AddSpring" => "step.add-spring",
        "SetSpring" => "step.set-spring",
        "RemoveSpring" => "step.remove-spring",
        "AddHardware" => "step.add-hardware",
        "SetHardware" => "step.set-hardware",
        "RemoveHardware" => "step.remove-hardware",
        "AddFastening" => "step.add-fastening",
        "SetFastening" => "step.set-fastening",
        "RemoveFastening" => "step.remove-fastening",
        "SetHole" => "step.set-hole",
        "AddTransmission" => "step.add-transmission",
        "SetSphereSize" => "step.set-sphere-size",
        "SetTransmission" => "step.set-transmission",
        "RemoveTransmission" => "step.remove-transmission",
        "AddMotion" => "step.add-motion",
        "SetMotion" => "step.set-motion",
        "RemoveMotion" => "step.remove-motion",
        "SetMotionConditions" => "step.set-motion-conditions",
        "AddMotionTrial" => "step.add-motion-trial",
        "RemoveMotionTrial" => "step.remove-motion-trial",
        "SetFloor" => "step.set-floor",
        "RemoveFloor" => "step.remove-floor",
        "SetContactShape" => "step.set-contact-shape",
        "RemoveContactShape" => "step.remove-contact-shape",
        "AddComponent" => "step.add-component",
        "RenameComponent" => "step.rename-component",
        "SetComponentSheet" => "step.set-component-sheet",
        "SetComponentBody" => "step.set-component-body",
        "SetComponentSetting" => "step.set-component-setting",
        "RemoveComponent" => "step.remove-component",
        "ConnectPins" => "step.connect-pins",
        "ConnectPlugs" => "step.connect-plugs",
        "SetConnection" => "step.set-connection",
        "DisconnectPins" => "step.disconnect-pins",
        "SetWirePath" => "step.set-wire-path",
        "RemoveWirePath" => "step.remove-wire-path",
        "ConfirmPinOrder" => "step.confirm-pin-order",
        "SetElectricConditions" => "step.set-electric-conditions",
        "AddSavedView" => "step.add-saved-view",
        "SetSavedView" => "step.set-saved-view",
        "RemoveSavedView" => "step.remove-saved-view",
        "AddStrengthCheck" => "step.add-strength-check",
        "FreeBase" => "step.free-base",
        "MoveCagePoints" => "step.move-cage-points",
        "SetStrengthCheck" => "step.set-strength-check",
        "RemoveStrengthCheck" => "step.remove-strength-check",
        "SetBodyProcess" => "step.set-body-process",
        "RemoveGroup" => "step.remove-group",
        "RemoveIntendedContact" => "step.remove-intended-contact",
        "RemoveJoint" => "step.remove-joint",
        "RemoveRequirement" => "step.remove-requirement",
        "RemoveScrew" => "step.remove-screw",
        "RemoveSheet" => "step.remove-sheet",
        "RemoveSheetDimension" => "step.remove-sheet-dimension",
        "RemoveSheetView" => "step.remove-sheet-view",
        "RenameBody" => "step.rename-body",
        "RenameSheet" => "step.rename-sheet",
        "Rotate" => "step.rotate",
        "RoundEdges" => "step.round-edges",
        "ScaleSheetView" => "step.scale-sheet-view",
        "SetBodyRole" => "step.set-body-role",
        "SetBodyVisibility" => "step.set-body-visibility",
        "SetBoxSize" => "step.set-box-size",
        "SetCageCrease" => "step.set-cage-crease",
        "KeepMatter" => "step.keep-matter",
        "SetChamfer" => "step.set-chamfer",
        "SetConeSize" => "step.set-cone-size",
        "SetCylinderSize" => "step.set-cylinder-size",
        "SetExtrudeDistance" => "step.set-extrude-distance",
        "SetFit" => "step.set-fit",
        "AddNamedSize" => "step.add-named-size",
        "SetNamedSize" => "step.set-named-size",
        "RemoveNamedSize" => "step.remove-named-size",
        "SetSizeFormula" => "step.set-size-formula",
        "SetJointLimits" => "step.set-joint-limits",
        "SetJointState" => "step.set-joint-state",
        "SetJointValue" => "step.set-joint-value",
        "SetMirror" => "step.set-mirror",
        "SetRepeat" => "step.set-repeat",
        "SetRequirementStatus" => "step.set-requirement-status",
        "SetRound" => "step.set-round",
        "SetSheetTitle" => "step.set-sheet-title",
        "SetSheetViewLines" => "step.set-sheet-view-lines",
        "SetSketchConstraintValue" => "step.set-sketch-constraint-value",
        "Subtract" => "step.subtract",
        "Translate" => "step.translate",
        "UnfreeBase" => "step.unfree-base",
        "Union" => "step.union",
        _ => null,
    };

    // "SetSketchConstraintValue" gives "Set sketch constraint value".
    internal static string Readable(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        var text = new StringBuilder(name.Length + 8);
        for (var i = 0; i < name.Length; i++)
        {
            var letter = name[i];
            if (i > 0 && char.IsUpper(letter) && char.IsLower(name[i - 1]))
                text.Append(' ').Append(char.ToLowerInvariant(letter));
            else
                text.Append(letter);
        }

        return text.ToString();
    }

    // The text of a new value of a constraint, with its label in its sketch (ADR-0034 item 8): "C3 = 75", "C4 = 10, 20" for
    // two values, and "C1 = 45 °"
    // for an angle, which holds its cosine and its sine (ADR-0033 item 3). Null when no live sketch holds the constraint.
    // Presentation: nothing of it enters the log (determinism rule 1 covers code that writes to the log only).
    internal static string? ValueText(IEnumerable<SketchInfo> sketches, Guid constraint, IReadOnlyList<double> values)
    {
        ArgumentNullException.ThrowIfNull(sketches);
        ArgumentNullException.ThrowIfNull(values);
        foreach (var sketch in sketches)
        {
            // Row B2.11: a line between two edges gets its first size.
            if (values.Count > 0 && StickEdges.Held(sketch, constraint) is not null)
                return $"{SketchText.Labels(sketch)[constraint]} = {SketchText.Short(values[0])}";
            if (sketch.Constraints.FirstOrDefault(candidate => candidate.Id == constraint) is not { } found)
                continue;
            var label = SketchText.Labels(sketch)[constraint];
            return found.Kind == "angle" && values is [var cosine, var sine]
                ? $"{label} = {SketchText.Short(Math.Atan2(sine, cosine) * 180 / Math.PI)} {SketchControls.AngleUnit}"
                : values.Count > 0 ? $"{label} = {string.Join(", ", values.Select(SketchText.Short))}" : null;
        }

        return null;
    }

    // The text of a new distance of an extrude: "distance = 30", with the word of the lines of a proposal.
    internal static string DistanceText(double distance) => $"{WindowTexts.Say("proposal.distance")} = {SketchText.Short(distance)}";

    // ADR-0245 item 7 (phase P12, TASK-0558): the text of the step of a new size, as "Size = 12 x 22 x 32" and "Diameter = 20,
    // height = 5".
    internal static string BoxSizeText(double sizeX, double sizeY, double sizeZ)
        => WindowTexts.Say("step.box-size", WindowTexts.Number(SketchText.Short(sizeX)), WindowTexts.Number(SketchText.Short(sizeY)), WindowTexts.Number(SketchText.Short(sizeZ)));

    internal static string CylinderSizeText(double radius, double height)
        => WindowTexts.Say("step.cylinder-size", WindowTexts.Number(SketchText.Short(2 * radius)), WindowTexts.Number(SketchText.Short(height)));

    internal static string SphereSizeText(double radius) => WindowTexts.Say("step.sphere-size", WindowTexts.Number(SketchText.Short(2 * radius)));

    // R45 run of 2026-12-17 (TASK-0561): the text of the one step of the button "Remove with its joints", as "Remove Fond
    // with its joints", or "Remove with its joints" when the window has no name of the body.
    internal static string RemoveWithJointsText(string? body)
        => body is null ? WindowTexts.Say("step.remove-one-with-joints") : WindowTexts.Say("step.remove-with-joints", body);

    // The identifier and the text of each command of a proposal whose value the frame names (ProposedValues.Named).
    internal static IEnumerable<(Guid Command, string Text)> ProposalTexts(ProposalCard card)
    {
        ArgumentNullException.ThrowIfNull(card);
        for (var i = 0; i < card.Commands.Count; i++)
        {
            if (card.Values is not { } values || i >= values.Count || values[i] is not { Label: { } label } value
                || card.CommandIds is not { } ids || i >= ids.Count)
                continue;
            var command = ids[i];
            yield return (command, $"{label} = {SketchText.Short(value.Shown ?? value.Number)}{(value.Unit is { } unit ? $" {unit}" : string.Empty)}");
        }
    }

    private void Apply(EventRecord record)
    {
        if (Name(record) is not { } name)
            return;
        if (record.Kind == Applied)
        {
            var at = _expected.FindIndex(expected => expected.Command == record.CauseCommandId);
            var text = at < 0 ? StepName(name) : _expected[at].Text;
            if (at >= 0)
                _expected.RemoveAt(at);
            Guid? group = null;
            if (_grouped.FindIndex(grouped => grouped.Command == record.CauseCommandId) is var member and >= 0)
            {
                (group, text) = (_grouped[member].Group, _grouped[member].Text ?? text);
                _grouped.RemoveAt(member);
            }

            Count(name, text, group, record.CauseCommandId ?? Guid.Empty);
            if (record.CauseCommandId is { } cause)
            {
                _counts.Add((cause, _log));
                if (_counts.Count > ExpectedLimit)
                    _counts.RemoveAt(0);
            }
        }
        else if (record.Kind is Rejected or Cancelled && _expected.FindIndex(expected => expected.Command == record.CauseCommandId) is var gone and >= 0)
        {
            _expected.RemoveAt(gone);
        }
    }

    // ADR-0031 item 2: an applied command adds one entry to the log and moves the history. ADR-0188 item 3: an Undo and a Redo
    // move the last unit, the run of consecutive steps of one group at the end of the list, or the last step with no group.
    private void Count(string name, string text, Guid? group, Guid command)
    {
        _log++;
        switch (name)
        {
            case UndoName when _done.Count > 0:
                // ADR-0190 item 3 (TASK-0473): the reversal of a failed group, which the log marks with its group, puts nothing on
                // the undone list. An event gives no group, so a live reversal moves the unit there; the bus then refuses the next
                // Redo, so no event moves it back, and the text of the next Undo is the same.
                MoveUnit(_done, group is null ? _undone : []);
                break;
            case RedoName when _undone.Count > 0:
                MoveUnit(_undone, _done);
                break;
            case UndoName or RedoName:
                break;
            default:
                _done.Add((text, group, command));
                _undone.Clear();
                break;
        }
    }

    private static void MoveUnit(List<(string Text, Guid? Group, Guid Command)> from, List<(string Text, Guid? Group, Guid Command)> to)
    {
        var count = 1;
        if (from[^1].Group is { } last)
        {
            while (count < from.Count && from[^(count + 1)].Group == last)
                count++;
        }

        to.AddRange(from.GetRange(from.Count - count, count));
        from.RemoveRange(from.Count - count, count);
    }

    private static string? Name(EventRecord record)
        => record.Payload is IReadOnlyDictionary<string, object?> payload && payload.TryGetValue("name", out var value) && value is string name ? name : null;
}
