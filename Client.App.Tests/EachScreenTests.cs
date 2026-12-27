using System.Collections;
using System.Globalization;
using System.Numerics;
using System.Reflection;
using Client.App.Ui;
using Client.Core.Input;

namespace Client.App.Tests;

// P0.558 (TASK-1752, ADR-0884): the behaviour that each tool, page and card of the window has in common. The cases are the lines
// that the command field gives, so a new one gets its case with no change here.
[Collection(DearImGui.Collection)]
public sealed class EachScreenTests(EachScreenTests.Screens screens) : IClassFixture<EachScreenTests.Screens>
{
    // The cases that no line of the command field gives: the bars, and each space with a chosen part and its ring.
    private const string Bars = "(bars)";
    private const string Chosen = "(a chosen part) ";

    // Two full projects, and a new document. Each size meets each language.
    private static readonly (string Name, string? Project, bool Phone, string Language)[] Settings =
    [
        ("desktop en", "machine-and-electrics", false, "en"),
        ("phone fr", "sketches-and-sheets", true, "fr"),
        ("desktop fr, empty", null, false, "fr"),
    ];

    // The pieces that no command and no press reaches, each one with its reason.
    private static readonly Dictionary<string, string> NotReached = new(StringComparer.Ordinal)
    {
        [nameof(WindowFrame)] = "no piece: a type or a list",
        [nameof(WindowAction)] = "no piece: a type or a list",
        [nameof(SpaceTools)] = "no piece: a type or a list",
        [nameof(FrameAxes)] = "the harness has no live camera or measure, which the session screen gives",
        [nameof(LinePaper)] = "the harness has no live camera or measure, which the session screen gives",
        [nameof(OuterSizes)] = "the harness has no live camera or measure, which the session screen gives",
        [nameof(SceneMarks)] = "the harness has no live camera or measure, which the session screen gives",
        [nameof(BendingTool)] = "it draws only on a chosen face, hole, joint or place, after more than one press",
        [nameof(HollowTool)] = "it draws only on a chosen face, hole, joint or place, after more than one press",
        [nameof(JointControls)] = "it draws only on a chosen face, hole, joint or place, after more than one press",
        [nameof(PlaceControls)] = "it draws only on a chosen face, hole, joint or place, after more than one press",
        [nameof(RepeatTool)] = "it draws only on a chosen face, hole, joint or place, after more than one press",
        [nameof(StrengthTool)] = "it draws only on a chosen face, hole, joint or place, after more than one press",
        [nameof(FileMessages)] = "it needs a file or a fault of the disk",
        [nameof(ImageControls)] = "it needs a file or a fault of the disk",
        [nameof(KeptWork)] = "it needs a file or a fault of the disk",
        [nameof(SaveNotice)] = "it needs a file or a fault of the disk",
        [nameof(ProposalView)] = "it needs the agent",
        [nameof(FieldKeys)] = "it needs the keyboard of the phone",
    };

    // The way Back leaves a space, the two lists at the side and the details of a part: they are places of work and no cards.
    private static readonly string[] Staying = ["Space ", "PartsList.", "HistoryList.", "PartFold."];

    // The faults of a drawing that are none, each one with its reason.
    private static readonly Dictionary<string, string> Accepted = new(StringComparer.Ordinal)
    {
        ["Making part "] = "a line of a list that scrolls keeps its place out of the list",
        [TopBar.MessageItem] = "a message that passes is read and not pressed",
        ["AnswerCard sentence"] = "a sentence is read and not pressed",
        ["Remove:card "] = "a line of the question is read and not pressed",
        ["Part:kind "] = "the kind of the part is read and not pressed",
        ["Pad "] = "this test writes each key in one field, so its text is longer than each true one",
    };

    public static TheoryData<string, string> Each()
    {
        var data = new TheoryData<string, string>();
        foreach (var setting in Settings)
        {
            data.Add(setting.Name, Bars);
            foreach (var space in setting.Project is null ? [] : Enum.GetNames<Space>())
                data.Add(setting.Name, Chosen + space);
            foreach (var name in Screens.Names(setting.Name))
                data.Add(setting.Name, name);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Each), DisableDiscoveryEnumeration = true)]
    public void Each_Screen_Opens_Closes_And_Answers(string setting, string command) => Assert.Empty(screens.Faults(setting, command));

    [Fact]
    public void Each_Piece_Of_The_Window_Is_Reached()
    {
        foreach (var one in Each())
            screens.Faults((string)one[0], (string)one[1]);
        var folder = Path.Combine(HomeStateCollectionTests.RepositoryRoot(), "Client.App", "Window");
        var files = Directory.GetFiles(folder, "*.cs").Select(file => Path.GetFileNameWithoutExtension(file)!).ToList();
        Assert.Equal(NotReached.Keys.Order(StringComparer.Ordinal), files.Where(file => !screens.Reached.Contains(file)).Order(StringComparer.Ordinal));
    }

    public sealed class Screens : IDisposable
    {
        private static readonly Dictionary<string, StartScreen> Shown = [];
        private static readonly HashSet<string> Asked = new(StringComparer.Ordinal);
        private static readonly Dictionary<string, WindowTexts> Texts = [];
        private static readonly Lazy<Dictionary<string, string>> Fresh = new(() =>
        {
            using var screen = new StartScreen(phone: false);
            return Pieces(screen.Ui.Pieces).ToDictionary(piece => piece.GetType().Name, Print);
        });

        private static readonly string[] Closing = [" close", " cross", ":cancel"];
        private static readonly string Folder = Directory.CreateTempSubdirectory("each-screen-").FullName;
        private readonly Dictionary<(string, string), List<string>> _faults = [];
        private readonly HashSet<(string, string)> _pressed = [];
        private readonly HashSet<(string, string)> _said = [];
        private readonly List<string> _refused = [];

        internal HashSet<string> Reached { get; } = new(StringComparer.Ordinal);

        // Two lines can have one text, so the name of a case has the number of its line among them.
        internal static IReadOnlyList<string> Names(string setting) => [.. Lines(Screen(setting)).Keys];

        private static Dictionary<string, FieldCommand> Lines(StartScreen screen)
            => (screen.Ui.Pieces.InField ?? []).GroupBy(line => line.Name).SelectMany(same => same.Select((line, i) => (Name: i == 0 ? line.Name : $"{line.Name} {i + 1}", line)))
                .ToDictionary(line => line.Name, line => line.line);

        // A case runs one time, so the check of the pieces can ask for each one in each order of the tests.
        public IReadOnlyList<string> Faults(string setting, string command)
        {
            if (_faults.TryGetValue((setting, command), out var known))
                return known;
            var faults = _faults[(setting, command)] = [];
            var screen = Screen(setting);
            var before = Look(screen);
            try
            {
                Visit(screen, setting, command, before, faults);
            }
            catch (Exception e)
            {
                faults.Add($"{e.GetType().Name}: {e.Message} {e.StackTrace?.Split('\n').FirstOrDefault(line => line.Contains("Client.App.", StringComparison.Ordinal))?.Trim()}");
            }

            if (faults.Count > 0 || !Same(before, Look(screen)))
            {
                screen.Dispose();
                Shown.Remove(setting);
            }

            return faults;
        }

        public void Dispose()
        {
            foreach (var screen in Shown.Values)
                screen.Dispose();
            Shown.Clear();
        }

        private static StartScreen Screen(string setting)
        {
            var (_, project, phone, language) = Settings.Single(one => one.Name == setting);
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
            if (Shown.TryGetValue(setting, out var shown))
                return shown;
            _ = Fresh.Value;
            var screen = project is null ? new StartScreen(phone, language: language) : OldProjectWindowTests.OpenedAt(Folder, project, phone, language);
            Listen(screen, language);
            screen.Frames(3);
            // The start and the first selection close: each case begins at the empty space « Dessiner ».
            for (var i = 0; i < 4; i++)
                screen.Key(InputKey.Escape);
            return Shown[setting] = screen;
        }

        private void Visit(StartScreen screen, string setting, string command, Seen before, List<string> faults)
        {
            using var refusals = screen.Refusals(_refused.Add);
            void Open()
            {
                if (command.StartsWith(Chosen, StringComparison.Ordinal))
                {
                    var body = screen.Live[0].Id;
                    screen.Do(new SelectBodyAction(body));
                    Tap(screen, SpaceBar.SpaceItem(Enum.Parse<Space>(command[Chosen.Length..])));
                    screen.Ui.Pieces.ToolRing.Open(screen.Width / 2, screen.Height / 2);
                    screen.Frames(1);
                    Reach(screen);
                    screen.Ui.Pieces.ToolRing.Close();
                }
                else if (command != Bars && Lines(screen).TryGetValue(command, out var line))
                {
                    line.Run();
                }

                screen.Frames(4);
            }

            void Watch(string where)
            {
                foreach (var fault in Common(screen))
                {
                    if (_said.Add((setting, fault)))
                        faults.Add($"{where}: {fault}");
                }

            }

            _refused.Clear();
            Open();
            Watch("open");
            var items = Look(screen).Items;
            if (command != Bars)
            {
                items.ExceptWith(before.Items);
                var open = Look(screen);
                if (open.Open.Except(before.Open).Any(one => !one.StartsWith("Space ", StringComparison.Ordinal)) && open.Log != before.Log)
                    faults.Add("the open screen wrote to the document");
                if (open.Log == before.Log)
                {
                    faults.AddRange(Close(screen, Open, before).Select(one => $"the way Back leaves {one}"));
                    if (!Same(before, Look(screen)))
                        faults.Add($"does not close: {Differs(before, Look(screen))}");
                    Open();
                }
            }

            foreach (var item in items.Where(item => _pressed.Add((setting, item))).ToList())
            {
                if (screen.Ui.ItemRectangle(item) is null)
                {
                    Close(screen, Open, before);
                    Open();
                }

                Tap(screen, item);
                Watch($"after {item}");
            }

            Close(screen, Open, before);
        }

        private static void Tap(StartScreen screen, string item)
        {
            if (screen.Ui.ItemRectangle(item) is { } box && !Outside(screen, box))
                screen.Tap(new Vector2(box.X + box.Z, box.Y + box.W) / 2f);
        }

        // As a person closes it: the way Back, then the button that closes, then the same command again. The answer is each card that the way Back leaves.
        private static List<string> Close(StartScreen screen, Action open, Seen before)
        {
            bool Back() => Same(before, Look(screen));
            void Escape()
            {
                for (var i = 0; i < 4 && !Back(); i++)
                    screen.Key(InputKey.Escape);
            }

            // The space « Dessiner » is the one that has no page.
            void Leave()
            {
                Escape();
                if (!Back() && Look(screen).Items.Except(before.Items).FirstOrDefault(item => Closing.Any(end => item.EndsWith(end, StringComparison.Ordinal))) is { } close)
                {
                    Tap(screen, close);
                    Escape();
                }

                if (!Back())
                    Tap(screen, SpaceBar.SpaceItem(Space.Draw));
                Escape();
            }

            Escape();
            var stays = OpenOf(screen).Except(before.Open).Where(one => !Staying.Any(name => one.StartsWith(name, StringComparison.Ordinal))).ToList();
            Leave();
            if (!Back() && !Look(screen).Open.SetEquals(before.Open))
            {
                open();
                Leave();
            }

            return stays;
        }

        private void Reach(StartScreen screen) => Reached.UnionWith(Pieces(screen.Ui.Pieces).Where(Touched).Select(piece => piece.GetType().Name));

        // What each screen must keep on each frame that it draws.
        private IEnumerable<string> Common(StartScreen screen)
        {
            Reach(screen);
            foreach (var code in _refused)
            {
                if (code == Design.Core.DiagnosticCodes.CommandUnknown)
                    yield return "sent a command that the catalog does not have";
                if (string.IsNullOrEmpty(screen.Line.Text) && !screen.Ui.ItemRectangles.ContainsKey(TopBar.MessageItem))
                    yield return $"the refusal {code} has no text";
            }

            _refused.Clear();
            foreach (var key in Asked.Where(key => !Texts.Values.Any(texts => Of(texts).ContainsKey(key))).ToList())
                yield return $"the text {key} is absent";
            Asked.Clear();
            foreach (var fault in ResponsiveLayoutTests.Measure(screen.Ui, screen.Width, screen.Height, menu: true).Concat(Small(screen)))
            {
                if (!Accepted.Keys.Any(name => fault.StartsWith(name, StringComparison.Ordinal)))
                    yield return fault;
            }
        }

        private static IEnumerable<string> Small(StartScreen screen)
            => screen.Ui.ItemRectangles.Where(item => screen.Width < 1000 && !Outside(screen, item.Value) && (item.Value.Z - item.Value.X < 47.5f || item.Value.W - item.Value.Y < 47.5f))
                .Select(item => $"{item.Key} is too small for a finger: {item.Value.Z - item.Value.X:0.#} by {item.Value.W - item.Value.Y:0.#}");

        private static bool Outside(StartScreen screen, Vector4 box) => box.X < 0 || box.Y < 0 || box.Z > screen.Width || box.W > screen.Height;

        // The pieces that the window holds, and the parts that a piece holds.
        private static IEnumerable<object> Pieces(object owner) => Properties(owner).Where(one => one.PropertyType.IsClass && one.PropertyType.Namespace == typeof(WindowFrame).Namespace)
            .Select(one => one.GetValue(owner)).OfType<object>().Where(one => one is not (IEnumerable or Delegate or WindowTexts));

        private static IEnumerable<PropertyInfo> Properties(object owner)
            => owner.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Where(one => one.GetIndexParameters().Length == 0);

        // An open piece says so itself. The others keep something of their first drawing.
        private static bool Touched(object piece)
        {
            var says = Properties(piece).Where(one => one.Name is "Open" or "Shown" or "MenuOpen" or "Asking" or "Waits" or "Box" or "Drawn" or "Rectangle" or "Body" or "Joint").ToList();
            return says.Count > 0 ? says.Any(one => one.GetValue(piece) is not (null or false or 0)) : Print(piece) != Fresh.Value.GetValueOrDefault(piece.GetType().Name);
        }

        private static string Print(object piece)
            => string.Join('|', piece.GetType().GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).Select(field => field.GetValue(piece) switch
            {
                null => "null",
                string text => text,
                ICollection many => $"{many.Count}",
                ValueType value => value.ToString(),
                _ => "one",
            }));

        // The window asks each text by its key: the set of a language keeps the keys that it receives.
        private static void Listen(StartScreen screen, string language)
        {
            var languages = (IDictionary)typeof(WindowTexts).GetField("Languages", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
            var held = Pieces(screen.Ui.Pieces).SelectMany(piece => piece.GetType().GetFields(BindingFlags.Instance | BindingFlags.NonPublic).Select(field => field.GetValue(piece))).OfType<WindowTexts>().Distinct().ToList();
            Assert.NotEmpty(held);
            foreach (var texts in held)
                typeof(WindowTexts).GetField("_texts", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(texts, new Dictionary<string, string>(Of(texts), new Ear()));
            languages[language] = Texts[language] = held[0];
            Asked.Clear();
        }

        private static Dictionary<string, string> Of(WindowTexts texts) => (Dictionary<string, string>)typeof(WindowTexts).GetField("_texts", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(texts)!;

        private sealed class Ear : IEqualityComparer<string>
        {
            public bool Equals(string? x, string? y) => string.Equals(x, y, StringComparison.Ordinal);

            public int GetHashCode(string obj)
            {
                Asked.Add(obj);
                return obj.GetHashCode(StringComparison.Ordinal);
            }
        }

        private static HashSet<string> OpenOf(StartScreen screen)
            => [$"Space {screen.Ui.Pieces.SpaceBar.Current}", .. Pieces(screen.Ui.Pieces).SelectMany(piece => Properties(piece).Where(one => one.Name is "Open" or "Shown" or "MenuOpen" or "Asking" or "Waits")
                .Where(one => one.GetValue(piece) is true && piece is not CheckList).Select(one => $"{piece.GetType().Name}.{one.Name}"))];

        private static Seen Look(StartScreen screen) => new(OpenOf(screen), [.. screen.Ui.ItemRectangles.Keys.Where(item => item != TopBar.MessageItem && !item.StartsWith("Value:", StringComparison.Ordinal))], screen.Log().Count);

        private static List<string> Stays(Seen a, Seen b) => [.. b.Items.Except(a.Items).Where(item => !item.StartsWith("Tool ", StringComparison.Ordinal))];

        // A command can end a selection: its lines go, and the row of the tools changes. Each other line that stays is a screen that stays.
        private static bool Same(Seen a, Seen b) => a.Log == b.Log && a.Open.SetEquals(b.Open) && Stays(a, b).Count == 0;

        private static string Differs(Seen a, Seen b)
            => $"+[{string.Join(", ", b.Open.Except(a.Open).Concat(Stays(a, b)).Take(8))}] -[{string.Join(", ", a.Open.Except(b.Open))}] log {b.Log - a.Log}";
    }

    private sealed record Seen(HashSet<string> Open, HashSet<string> Items, int Log);
}
