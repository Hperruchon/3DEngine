using Client.Core.Input;

namespace Client.App.Ui;

// Row B2.7 (TASK-0672, screens.md 2.2 and annex 6, part B): the place of each command of the window. A command has one home: a space, or
// one of the fixed controls. A tool that does not exist is not here, so no bar draws it.
internal sealed class SpaceTools(WindowTexts texts)
{
    // The command of the window: its key, its space, its icon, its place in the bar (0: "Plus" only) and its text. Row B2.8 (TASK-0673,
    // ADR-0309 items 2 and 3): its direction in the ring, in eighths of a turn from the top with the clock, and its letter.
    private sealed record Entry(string Command, Space Space, string Icon, int Slot, string Text, int? Ring = null, InputKey? Letter = null);

    // « Cacher » acts on the part in the hand in each space that has a ring, and always at the same direction.
    private static readonly Space[] HideIn = [Space.Draw, Space.Assemble, Space.Check];

    // "Cercle" and "Extruder" keep the places 2 and 3 of the mock-up, and so on: a tool that comes later takes its own place.
    private static readonly Entry[] Table =
    [
        new("rectangle", Space.Draw, "rectangle", 1, "tool.rectangle", 0, InputKey.R),
        new("circle", Space.Draw, "circle", 2, "tool.circle", 2, InputKey.O),
        new("extrude", Space.Draw, "extrude", 3, "tool.extrude", 0, InputKey.E),
        new("line", Space.Draw, "line", 0, "tool.line"),
        new("arc", Space.Draw, "arc", 0, "tool.arc"),
        new("constraint", Space.Draw, "joints", 0, "tool.constraint", 2),
        new("finish", Space.Draw, "finish", 0, "tool.finish"),
        new("end-line", Space.Draw, "line", 0, "tool.end-line"),
        new("close-contour", Space.Draw, "finish", 0, "tool.close-contour"),
        new(DrillCircle, Space.Draw, "drill", 0, "tool.drill-circle", 4),
        new("select", Space.Draw, "choose", 0, "tool.select"),
        new("next-point", Space.Draw, "point", 0, "tool.next-point"),
        new("set-distance", Space.Draw, "pull", 0, "tool.set-distance"),
        new("set-size", Space.Draw, "sizes", 0, "tool.set-size"),
        new("sketch-face", Space.Draw, "plane", 0, "tool.sketch-face"),
        new("sketch-xy", Space.Draw, "plane", 0, "tool.sketch-xy"),
        new("sketch-xz", Space.Draw, "plane", 0, "tool.sketch-xz"),
        new("sketch-yz", Space.Draw, "plane", 0, "tool.sketch-yz"),
        new("edit-sketch", Space.Draw, "draw", 0, "tool.edit-sketch"),
        new("new-box", Space.Draw, "shape", 0, "tool.new-box"),
        new("new-cylinder", Space.Draw, "cylinder", 0, "tool.new-cylinder"),
        new("new-cone", Space.Draw, "cone", 0, "tool.new-cone"),
        new("new-sphere", Space.Draw, "sphere", 0, "tool.new-sphere"),
        new("new-torus", Space.Draw, "torus", 0, "tool.new-torus"),
        new("hole", Space.Draw, "drill", 6, "tool.hole", 3, InputKey.T),
        new("repeat", Space.Draw, "repeat", 7, "tool.repeat", 6, InputKey.G),
        new("named-sizes", Space.Draw, "sizes", 8, "tool.sizes"),
        new("join", Space.Draw, "join", 0, "tool.join"),
        new("tongue", Space.Draw, "tongue", 0, "tool.tongue"),
        new("round", Space.Draw, "round", 4, "tool.round", 1, InputKey.A),
        new("hollow", Space.Draw, "hollow", 5, "tool.hollow", 5, InputKey.V),
        new(LidInDraw, Space.Draw, "lid", 5, "tool.lid", 5),
        new("images", Space.Draw, "picture", 0, "tool.images"),
        new("import-stl", Space.Draw, "import", 0, "tool.import-stl"),
        new("rename", Space.Draw, "name", 0, "tool.rename"),
        new("remove", Space.Draw, "remove", 0, "tool.remove"),
        new("snap", Space.Assemble, "place", 1, "tool.snap", 0, InputKey.P),
        new("function", Space.Assemble, "function", 2, "fit.open", 1, InputKey.N),
        new("joint", Space.Assemble, "pivot", 3, "tool.joint", 2, InputKey.L),
        new("lid", Space.Assemble, "lid", 4, "tool.lid", 4),
        new("fix-here", Space.Assemble, "fix", 5, "tool.fix-here", 3),
        new("wire", Space.Assemble, "plug", 6, "tool.wire", 5),
        new("motor", Space.Assemble, "motor", 0, "tool.motor", 6),
        new("spring", Space.Assemble, "spring", 0, "tool.spring"),
        new("transmission", Space.Assemble, "gear", 0, "tool.transmission"),
        new("fixed", Space.Assemble, "fix", 0, "tool.fixed"),
        new("pivot", Space.Assemble, "pivot", 0, "tool.pivot"),
        new("slider", Space.Assemble, "pull", 0, "tool.slider"),
        new("turning-slide", Space.Assemble, "turning-slide", 0, "tool.turning-slide"),
        new("ball", Space.Assemble, "ball", 0, "tool.ball"),
        new("face-on-face", Space.Assemble, "place", 0, "tool.face-on-face"),
        new("move", Space.Assemble, "place", 0, "tool.move"),
        new("turn", Space.Assemble, "turn", 0, "tool.turn"),
        new("slide", Space.Assemble, "pull", 0, "tool.slide"),
        new("joint-limits", Space.Assemble, "sizes", 0, "tool.joint-limits", 2),
        new("slide-limits", Space.Assemble, "sizes", 0, "tool.slide-limits"),
        new("hide", Space.Assemble, "hide", 0, "tool.hide", 7),
        new("show", Space.Assemble, "views", 0, "tool.show", 7),
        new("show-all", Space.Assemble, "views", 0, "tool.show-all"),
        new("colour", Space.Assemble, "palette", 0, "tool.colour"),
        new("status", Space.Assemble, "joints", 0, "tool.status"),
        new("stop-at-contact", Space.Assemble, "joints", 0, "tool.stop-at-contact"),
        new("balance", Space.Check, "balance", 2, "tool.balance"),
        new("strength", Space.Check, "strength", 3, "strength.open"),
        new("export-stl", Space.Make, "export", 1, "tool.export-stl"),
        new("sheet-page", Space.Make, "sheet", 2, "tool.sheet-page"),
        new("standard-views", Space.Make, "views", 3, "tool.standard-views"),
        new("materials", Space.Make, "sphere", 4, "tool.materials"),
        new("shopping", Space.Make, "sheet", 0, "tool.shopping"),
        new("export-step", Space.Make, "export", 0, "tool.export-step"),
        new("complete-project", Space.Make, "export", 0, "tool.complete-project"),
        new("add-view-to-sheet", Space.Make, "sheet", 0, "tool.add-view-to-sheet"),
        new("scale-the-sheet-views", Space.Make, "sizes", 0, "tool.scale-the-sheet-views"),
        new("export-pdf", Space.Make, "export", 0, "tool.export-pdf"),
        new("export-svg", Space.Make, "export", 0, "tool.export-svg"),
        new("export-dxf", Space.Make, "export", 0, "tool.export-dxf"),
    ];

    private const string DrillCircle = "drill-circle";

    // Row B5.3: « Couvercle » has the place of « Vider » in Dessiner, only while the hollow part in the hand has no lid. « Vider » is in « Plus » then.
    public const string LidInDraw = "lid-in-draw";

    // Row B2.12 (TASK-0678, screens.md 2.2): the bar with a sketch in the hand, on a computer, on a phone, and on a phone while a contour is
    // open. Each other tool of the sketch is in « Plus ».
    private static readonly string[] SketchBar = ["rectangle", "circle", "line", "arc", "constraint", "extrude", "finish"];
    private static readonly string[] PhoneSketchBar = ["extrude", "constraint", "rectangle", "finish"];
    private static readonly string[] PhoneContourBar = ["line", "arc", "constraint", "finish"];

    // The frames in which a tool that opened a sketch waits for it.
    private const int Patience = 120;

    private string? _waiting;
    private int _left;

    // The commands of the placing and joint pieces have the words of the person too.
    private static readonly string[] Named = ["turn", "snap", "joint", "fixed", "pivot", "slider", "turning-slide", "ball", "slide", "joint-limits", "slide-limits", "fix-here", "face-on-face", "remove", "hole", "join", "repeat", "lid", "hollow", "round", "tongue", "wire", "motor", "spring", "transmission", "balance", "materials", "shopping", "colour", "named-sizes"];

    // The text of a tool for the person, or null for a command that is not a tool.
    public static string? TextOf(string key)
    {
        foreach (var entry in Table)
        {
            if (entry.Command == key)
                return entry.Text;
        }

        return null;
    }

    // The key of a command: its name in small letters, with "-" between two words. The tools of the pieces have the texts of the person.
    public string KeyOf(string command)
    {
        if (command == texts.Get("fit.open"))
            return "function";
        if (command == texts.Get("strength.open"))
            return "strength";
        if (command == texts.Get("status.open"))
            return "status";
        if (Table.FirstOrDefault(entry => Named.Contains(entry.Command) && texts.Get(entry.Text) == command) is { } named)
            return named.Command;
        var key = string.Join('-', new string([.. command.ToLowerInvariant().Select(sign => char.IsAsciiLetterOrDigit(sign) ? sign : ' ')]).Split(' ', StringSplitOptions.RemoveEmptyEntries));
        return key;
    }

    // The tools of each space, in the order of the table. A tool of a bar stays when it cannot act, and then it says what it waits for.
    public IReadOnlyList<SpaceTool> Of(IReadOnlyList<(string Name, Action Run)> commands, IReadOnlyList<string> on, bool sketching, bool parts = false, bool small = false, bool contour = false)
    {
        var known = commands.Select(command => (Key: KeyOf(command.Name), command.Run)).ToList();
        if (_waiting is { } waiting && known.FirstOrDefault(command => command.Key == waiting) is { Run: { } now })
        {
            _waiting = null;
            now();
        }
        else if (_waiting is not null && --_left <= 0)
        {
            _waiting = null;
        }

        var bar = !sketching ? null : !small ? SketchBar : contour ? PhoneContourBar : PhoneSketchBar;
        var tools = new List<SpaceTool>();
        // « Couvercle » takes the place of « Vider », which is in « Plus » then.
        var closes = known.Any(command => command.Key == LidInDraw);
        foreach (var line in Table)
        {
            var entry = bar is null || line.Space != Space.Draw ? closes && line.Command == "hollow" ? line with { Slot = 0, Ring = null } : line : line with { Slot = Array.IndexOf(bar, line.Command) + 1 };
            var found = known.Where(command => command.Key == entry.Command).Select(command => command.Run).ToList();
            foreach (var run in found)
                tools.Add(new SpaceTool(entry.Space, entry.Command, texts.Get(entry.Text), entry.Icon, entry.Slot, () => Start(run), on.Contains(entry.Command), "", entry.Ring, entry.Letter));

            if (found.Count > 0 || entry.Command == LidInDraw || (entry.Slot == 0 && !(sketching && entry.Command == DrillCircle)))
                continue;
            // On the empty sheet the rectangle is in the hand already, and its first drag makes the sketch.
            if (entry.Command == "rectangle" && on.Contains(entry.Command))
            {
                tools.Add(new SpaceTool(entry.Space, entry.Command, texts.Get(entry.Text), entry.Icon, entry.Slot, () => _waiting = null, true, "", entry.Ring, entry.Letter));
                continue;
            }

            // A shape with no sketch opens one: on the face in the hand, or on the ground.
            var open = entry.Command is "rectangle" or "circle" ? known.FirstOrDefault(command => command.Key == "circle-here").Run ?? known.FirstOrDefault(command => command.Key == "sketch-xy").Run : null;
            tools.Add(new SpaceTool(entry.Space, entry.Command, texts.Get(entry.Text), entry.Icon, entry.Slot, open is null ? null : () => OpenThen(open, entry.Command), false, Hint(entry.Command, sketching, parts), entry.Ring, entry.Letter));
        }

        // The two share the direction up: « Rectangle » until a drawing can become a part, and then « Extruder ». In a sketch
        // « Contrainte » has the direction of « Cercle ».
        var other = tools.Any(tool => tool.Key == "extrude" && tool.Run is not null) ? "rectangle" : "extrude";
        return [.. tools.Select(tool => tool.Key == other || (sketching && tool.Key == "circle") ? tool with { Ring = null } : tool)];
    }

    // The tools of the ring of a space. « Cacher » is in the ring of each space that has one.
    public static IEnumerable<SpaceTool> RingOf(IEnumerable<SpaceTool> tools, Space space)
        => tools.Where(tool => tool.Ring is not null && (tool.Space == space || (tool.Key is "hide" or "show" && HideIn.Contains(space))));

    private void Start(Action run)
    {
        _waiting = null;
        run();
    }

    private void OpenThen(Action open, string tool)
    {
        (_waiting, _left) = (tool, Patience);
        open();
    }

    private string Hint(string tool, bool sketching, bool parts) => tool switch
    {
        "extrude" => texts.Get("hint.extrude"),
        DrillCircle => texts.Get("hint.drill-circle"),
        "rectangle" or "circle" => texts.Get("hint.wait"),
        "export-stl" or "sheet-page" or "standard-views" when !parts => texts.Get("hint.make"),
        _ when sketching => texts.Get("hint.finish"),
        "sheet-page" => texts.Get("hint.sheet"),
        "export-stl" or "standard-views" => texts.Get("hint.wait"),
        "snap" => texts.Get("hint.snap"),
        "lid" => texts.Get("hint.lid"),
        "motor" or "spring" or "transmission" => texts.Get("hint.drives"),
        "fix-here" or "joint" => texts.Get("hint.free-part"),
        _ => texts.Get("hint.part"),
    };
}
