using Design.Contracts.Fits;
using Design.Contracts.Geometry;
using Design.Core.Queries;
using Design.Tests.Assembly;

namespace Design.Tests.Scenarios;

// ADR-0244 item 4 (phase P28, TASK-0557): the fixtures of the harness. Each one is a builder and its criteria as data. The
// tables of the bookcase and of the lamp came from the first tests of each case; they stay apart from the builders,
// so a wrong size or place in a builder fails a criterion. The special tests of the SIXpack stay in their own files: the walk and
// the URDF file.
internal static class ScenarioFixtures
{
    // Row K10a: the bookcase of the owner, with the five panels of the open case (the shelf of the review of the owner on the PC).
    // The box of each body, (minimum x, y, z) and (maximum x, y, z) in mm, from the table of
    // e4ded768:docs/proposals/2026-11-21-the-bookcase-case-of-k10.md. Each bound is an integer of millimetres, so each box is exact.
    internal static readonly IReadOnlyDictionary<string, Aabb> BookcaseBoxes = new Dictionary<string, Aabb>(StringComparer.Ordinal)
    {
        ["Module 1 - volume indicatif"] = new(-1700, -200, 0, -900, 200, 1000),
        ["Module 2 - volume indicatif"] = new(900, -200, 0, 1700, 200, 1000),
        ["Module 3 - volume indicatif"] = new(-100, -200, 1400, 300, 200, 2350),
        ["Module 5 - volume indicatif"] = new(1100, -200, 1800, 1500, 200, 2350),
        ["Module 6 - volume indicatif"] = new(-100, -200, 0, 500, 200, 600),
        ["Module 7 - volume indicatif"] = new(-1700, -200, 1000, -900, 200, 1400),
        ["Module 8 - volume indicatif"] = new(-900, -200, 600, -300, 200, 1000),
        ["Module 9 - volume indicatif"] = new(-900, -200, 0, -100, 200, 600),
        ["Module 10 - volume indicatif"] = new(500, -200, 0, 900, 200, 600),
        ["Module 11 - volume indicatif"] = new(1100, -200, 1400, 1500, 200, 1800),
        ["Module 12 - volume indicatif"] = new(-900, -200, 1000, -300, 200, 1400),
        ["Module 14 - volume indicatif"] = new(300, -200, 1400, 1100, 200, 2200),
        ["Module 15 - volume indicatif"] = new(-1700, -200, 1400, -900, 200, 2350),
        ["Module 16 - volume indicatif"] = new(-900, -200, 1400, -100, 200, 2350),
        ["Cote gauche"] = new(-300, -200, 600, -282, 200, 1400),
        ["Cote droit"] = new(882, -200, 600, 900, 200, 1400),
        ["Bas"] = new(-282, -200, 600, 882, 194, 618),
        ["Haut"] = new(-282, -200, 1382, 882, 194, 1400),
        ["Fond"] = new(-282, 194, 600, 882, 200, 1400),
    };

    internal static readonly Scenario Bookcase = new(
        "bookcase",
        "K10a",
        context => BookcaseCase.Build(context.Session),
        [
            new BodiesAre([.. BookcaseBoxes.Keys], DocumentNames: true),
            .. BookcaseBoxes.Select(pair => new BoxIs(pair.Key, pair.Value)),
            new SaveAndOpen(),
        ]);

    // Row K10b: the support of the lamp. The box of each body from the table of
    // e4ded768:docs/proposals/2026-11-25-the-lamp-support-case-of-k10.md, and true for a body with a curved outside face. A curved body
    // gives the box of its facets, so its bounds agree to LampFacets; the bounds of a body of plane outside faces are exact.
    internal static readonly IReadOnlyDictionary<string, (Aabb Box, bool Curved)> LampBoxes = new Dictionary<string, (Aabb, bool)>(StringComparer.Ordinal)
    {
        [LampSupportCase.Crossbar] = (new(-15, -300, 0, 15, 300, 30), false),
        [LampSupportCase.Bracket] = (new(-15, -30, -30, 25, 30, 0), false),
        [LampSupportCase.Arm] = (new(5, -9, -30, 85, -3, -10), false),
        [LampSupportCase.Knob] = (new(3, -15, -32, 27, 9, -8), true),
        [LampSupportCase.Lamp] = (new(85, -41, -55, 185, 29, 15), true),
        [LampSupportCase.Housing] = (new(-20, -40, 30, 20, 40, 55), false),
        [LampSupportCase.Cable] = (new(20, -8.5, 30, 110, -3.5, 35), true),
    };

    // The largest distance of a bound of a curved body from the bound of its true surface, in mm.
    internal const double LampFacets = 0.5;

    // The envelope of the case: the mount stays within 60 mm under the lower face of the crossbar, z = 0.
    internal const double LampEnvelope = -60;

    // The class of each pair at 0 degrees, by the pair check of K11: the six intended contacts touch, and each other pair
    // is apart, so no pair overlaps and no pair is a fault. The shaft of the knob is 0.25 mm from the wall of the hole of the
    // pivot. A curved body gives the answer of its facets. Since K24 each of the 21 pairs gets its class.
    internal static readonly IReadOnlyList<(string A, string B, PairClass Class)> LampPairs =
    [
        (LampSupportCase.Crossbar, LampSupportCase.Bracket, PairClass.Touching),
        (LampSupportCase.Crossbar, LampSupportCase.Arm, PairClass.Apart),
        (LampSupportCase.Crossbar, LampSupportCase.Knob, PairClass.Apart),
        (LampSupportCase.Crossbar, LampSupportCase.Lamp, PairClass.Apart),
        (LampSupportCase.Crossbar, LampSupportCase.Housing, PairClass.Touching),
        (LampSupportCase.Crossbar, LampSupportCase.Cable, PairClass.Apart),
        (LampSupportCase.Bracket, LampSupportCase.Arm, PairClass.Touching),
        (LampSupportCase.Bracket, LampSupportCase.Knob, PairClass.Apart),
        (LampSupportCase.Bracket, LampSupportCase.Lamp, PairClass.Apart),
        (LampSupportCase.Bracket, LampSupportCase.Housing, PairClass.Apart),
        (LampSupportCase.Bracket, LampSupportCase.Cable, PairClass.Apart),
        (LampSupportCase.Arm, LampSupportCase.Knob, PairClass.Touching),
        (LampSupportCase.Arm, LampSupportCase.Lamp, PairClass.Touching),
        (LampSupportCase.Arm, LampSupportCase.Housing, PairClass.Apart),
        (LampSupportCase.Arm, LampSupportCase.Cable, PairClass.Apart),
        (LampSupportCase.Knob, LampSupportCase.Lamp, PairClass.Apart),
        (LampSupportCase.Knob, LampSupportCase.Housing, PairClass.Apart),
        (LampSupportCase.Knob, LampSupportCase.Cable, PairClass.Apart),
        (LampSupportCase.Lamp, LampSupportCase.Housing, PairClass.Apart),
        (LampSupportCase.Lamp, LampSupportCase.Cable, PairClass.Apart),
        (LampSupportCase.Housing, LampSupportCase.Cable, PairClass.Touching),
    ];

    // A pair is intended when LampSupportCase names it as a contact, in either order.
    internal static bool LampIntended(string a, string b)
        => LampSupportCase.IntendedContacts.Any(pair => (pair.A == a && pair.B == b) || (pair.A == b && pair.B == a));

    internal static readonly Scenario Lamp = new(
        "lamp",
        "K10b",
        context => LampSupportCase.Build(context.Session),
        [
            new BodiesAre([.. LampBoxes.Keys], DocumentNames: true),
            .. LampBoxes.Select(pair => new BoxIs(pair.Key, pair.Value.Box, pair.Value.Curved ? LampFacets : 0)),
            .. LampSupportCase.Mount.Select(name => new LowestAt(name, LampEnvelope)),
            .. LampPairs.Select(pair => new PairIs(pair.A, pair.B, pair.Class, LampIntended(pair.A, pair.B))),
            new SaveAndOpen(),
        ]);

    // Row R37: the SIXpack, from the STL files of the owner in the folder SIXpack of the robot files. Its 28 bodies are the four
    // parts of the body, and for each leg a bracket, a leg and two servo boxes; its 24 joints are a hip pivot, a knee pivot and two
    // fixed joints of servo boxes for each leg. At the zero of each joint no pair overlaps, apart from the lid in the body and each
    // cap around its front hip servo, whose box is an estimate. The margin is 5 mm, as in the walk of R37.
    internal static readonly Scenario Sixpack = new(
        "sixpack",
        "R37",
        async context =>
        {
            var folder = Path.Combine(context.RobotFiles ?? throw new InvalidOperationException($"The setting {ScenarioHarness.RobotFilesSetting} names no folder."), "SIXpack");
            return SixpackCase.Named(await SixpackCase.Build(context.Session, context.Assets, folder));
        },
        [
            new BodiesAre(
                [
                    "Body", "Lid", "CapLeft", "CapRight",
                    .. Enumerable.Range(0, 6).Select(i => $"U{i}"), .. Enumerable.Range(0, 6).Select(i => $"Leg{i}"),
                    .. Enumerable.Range(0, 6).Select(i => $"HipServo{i}"), .. Enumerable.Range(0, 6).Select(i => $"KneeServo{i}"),
                ],
                DocumentNames: false),
            new JointCountIs(24),
            new NoFault([("Body", "Lid"), ("CapLeft", "HipServo0"), ("CapRight", "HipServo1")], Margin: 5),
        ],
        NeedsRobotFiles: true);

    // ADR-0267 (row R28, TASK-0583): the three modules of the bookcase that the agent builds by connectors, with a screw and a
    // pattern of each panel. The box of each panel, in mm: the shelf about x = 700 k, the sides on its ends, the back on its rear.
    internal static readonly IReadOnlyDictionary<string, Aabb> ModuleBoxes = Enumerable.Range(0, 3)
        .SelectMany(k => new (string Role, Aabb Box)[]
        {
            ("Shelf", new(700 * k - 300, -150, -9, 700 * k + 300, 150, 9)),
            ("Left", new(700 * k - 318, -150, -350, 700 * k - 300, 150, 350)),
            ("Right", new(700 * k + 300, -150, -350, 700 * k + 318, 150, 350)),
            ("Back", new(700 * k - 318, 150, -350, 700 * k + 318, 156, 350)),
        }.Select(panel => ($"{panel.Role} {k + 1}", panel.Box)))
        .ToDictionary(pair => pair.Item1, pair => pair.Box, StringComparer.Ordinal);

    internal static readonly Scenario BookcaseModules = new(
        "bookcase-modules",
        "R28",
        context => BookcaseModuleCase.Named(context.Session, new BookcaseModuleCase.Brief()),
        [
            new BodiesAre([.. ModuleBoxes.Keys], DocumentNames: false),
            .. ModuleBoxes.Select(pair => new BoxIs(pair.Key, pair.Value)),
            new NoFault([], Margin: 0),
            new SaveAndOpen(),
        ]);

    // Row B1.7: the three lids of annex 4 of the plan in one slot of 63.2: a lid that slides, a lid that rubs, and a pair with no function. The range of
    // slide-wide at 63.2 is 0.14 to 0.52 mm, and each expected gap is 63.2 less the width of the lid.
    internal static readonly Scenario GoodLid = Lid("lid-good", LidCase.Good, "good", (FitRecord.SlideWide, "good", null, 0.33), (FitRecord.Rest, "good", null, 0));

    internal static readonly Scenario RubbingLid = Lid("lid-rubs", LidCase.Rubs, "refused", (FitRecord.SlideWide, "refused", FitReason.TooTight, 0.10), (FitRecord.Rest, "good", null, 0));

    internal static readonly Scenario LidWithNoFunction = Lid("lid-no-function", LidCase.NoFunction, "not-verified", (null, "not-verified", FitReason.Contact, null));

    private static Scenario Lid(string name, LidCase.Kept kept, string verdict, params (string? Function, string Verdict, string? Reason, double? Gap)[] lines) => new(
        name,
        "B1.7",
        context => LidCase.Build(context.Session, kept),
        [new BodiesAre([LidCase.Box, LidCase.Lid], DocumentNames: true), new FitsAre(verdict, lines), new SaveAndOpen()]);

    // Row B2.10: task 1 with a second box. StartSheetTests of Client.App.Tests does the same task with a finger and a mouse in the window.
    internal static readonly Scenario HollowBox = new(
        "box-cut-out",
        "B2.10",
        context => LidCase.Hollow(context.Session),
        [new BodiesAre([LidCase.Box], DocumentNames: true), new BoxIs(LidCase.Box, new Aabb(0, 0, 0, 104, 64, 32)), new SaveAndOpen()]);

    // Row B2.12: SketchControlsTests of Client.App.Tests does the same drill with a finger and a mouse in the window.
    internal static readonly Scenario DrilledPlate = new(
        "circle-drilled",
        "B2.12",
        context => LidCase.Drilled(context.Session),
        [new BodiesAre([LidCase.Box], DocumentNames: true), new BoxIs(LidCase.Box, new Aabb(0, 0, 0, 60, 40, 10)), new SaveAndOpen()]);

    // Row B2.11: StickEdgesTests of Client.App.Tests draws the same outline with a finger and a mouse in the window.
    internal static readonly Scenario StuckOutline = new(
        "outline-sticks",
        "B2.11",
        context => LidCase.Stuck(context.Session),
        [new BodiesAre([LidCase.Box, LidCase.Lid], DocumentNames: true), new BoxIs(LidCase.Box, new Aabb(-72, -32, -16, 72, 32, 16)),
            new BoxIs(LidCase.Lid, new Aabb(-72, -32, 16, 72, -30, 21)), new SaveAndOpen()]);

    internal static readonly IReadOnlyList<Scenario> All = [Bookcase, Lamp, BookcaseModules, Sixpack, GoodLid, RubbingLid, LidWithNoFunction, HollowBox, DrilledPlate, StuckOutline];
}
