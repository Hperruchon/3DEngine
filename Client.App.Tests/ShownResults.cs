using System.Collections;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using Client.App.Ui;
using Client.Vulkan;
using Design.Contracts;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core;
using Design.Core.Analysis;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Values;
using ImGuiNET;

namespace Client.App.Tests;

// The texts that a frame draws, read back from the letters of its triangles. So no piece of the window can draw a text that the check does not see.
internal static unsafe class DrawnTexts
{
    private readonly record struct Letter(char Sign, float X0, float Y0, float X1, float Advance, float Space, nint Font);

    // The library of the tests reads the letter itself: the wrapper of ImGui.NET has another layout.
    private const int LetterSize = 40;

    private static readonly ConditionalWeakTable<LibraryContext, Dictionary<Vector2, Letter>> Letters = [];

    public static List<string> Of(LibraryContext library, UiDrawData data)
    {
        var letters = Letters.GetValue(library, Read);
        var texts = new List<string>();
        var text = new StringBuilder();
        var (pen, line, font0) = (0f, 0f, (nint)0);
        void End()
        {
            if (text.Length > 0)
                texts.Add(text.ToString());
            text.Clear();
        }

        foreach (var command in data.Commands)
        {
            for (var i = command.FirstIndex; i + 5 < command.FirstIndex + command.IndexCount; i += 3)
            {
                var a = data.Vertices[data.Indices[i] + command.VertexOffset];
                if (!letters.TryGetValue(a.TextureCoordinate, out var letter))
                    continue;
                var c = data.Vertices[data.Indices[i + 2] + command.VertexOffset];
                var scale = (c.Position.X - a.Position.X) / (letter.X1 - letter.X0);
                var middle = (a.Position + c.Position) / 2f;
                i += 3;
                var clip = command.ClipRectangle;
                if (!(scale > 0.1f) || middle.X < clip.X || middle.X > clip.Z || middle.Y < clip.Y || middle.Y > clip.W)
                    continue;
                var (x, y) = (a.Position.X - letter.X0 * scale, a.Position.Y - letter.Y0 * scale);
                var spaces = (x - pen) / (letter.Space * scale);
                if (letter.Font != font0 || Math.Abs(y - line) > 1f || spaces is < -0.3f or > 2.3f)
                    End();
                else if (spaces > 0.6f)
                    text.Append(' ');
                text.Append(letter.Sign);
                (pen, line, font0) = (x + letter.Advance * scale, y, letter.Font);
            }
        }

        End();
        return texts;
    }

    private static Dictionary<Vector2, Letter> Read(LibraryContext library)
    {
        library.MakeCurrent();
        var letters = new Dictionary<Vector2, Letter>();
        var fonts = ImGui.GetIO().Fonts.Fonts;
        for (var f = 0; f < fonts.Size; f++)
        {
            var font = (ImFontPtr)((nint*)fonts.Data)[f];
            var glyphs = font.NativePtr->Glyphs;
            for (var i = 0; i < glyphs.Size; i++)
            {
                var at = (float*)((byte*)glyphs.Data + i * LetterSize);
                letters[new(at[6], at[7])] = new((char)(*(uint*)at >> 2), at[2], at[3], at[4], at[1], font.GetCharAdvance(' '), (nint)font.NativePtr);
            }
        }

        return letters;
    }
}

// The answers that the queries gave to the window, with the version of the design of each one.
internal sealed class GivenAnswers
{
    public ConcurrentQueue<(long Version, string Query, object Answer)> All { get; } = new();

    private int _running;
    private int _count;

    public (int Running, int Count) State => (_running, _count);

    // The verdict that each verdict of each answer becomes: null keeps the answers as they are.
    public Verdict? Forced { get; set; }

    public GivenAnswers(QueryRegistry registry)
    {
        var handlers = (IDictionary)typeof(QueryRegistry).GetField("_handlers", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(registry)!;
        foreach (var key in handlers.Keys.Cast<object>().ToList())
        {
            var handler = (IQueryHandler)handlers[key]!;
            handlers[key] = handler is ICalculationHandler run ? new Run(this, handler, run) : new Heard(this, handler);
        }
    }

    private T Keep<T>(long version, string query, Func<T> work, Func<T, object?> answer)
    {
        Interlocked.Increment(ref _running);
        try
        {
            var result = work();
            if (answer(result) is { } given)
            {
                if (Forced is { } verdict)
                    Force(given, verdict);
                All.Enqueue((version, query, given));
            }

            return result;
        }
        finally
        {
            Interlocked.Increment(ref _count);
            Interlocked.Decrement(ref _running);
        }
    }

    private class Heard(GivenAnswers all, IQueryHandler own) : IQueryHandler
    {
        public string QueryName => own.QueryName;

        public int SchemaVersion => own.SchemaVersion;

        public IReadOnlyDictionary<string, FieldSchema> Parameters => own.Parameters;

        public IReadOnlyDictionary<string, FieldSchema> Result => own.Result;

        public Query Create(QueryInput input) => own.Create(input);

        public Task<QueryHandlerResult> Handle(Query query, Document document, Design.Contracts.Geometry.IGeometryBackend backend, CancellationToken ct)
        {
            var version = document.Version;
            return Task.FromResult(all.Keep(version, own.QueryName, () => own.Handle(query, document, backend, ct).GetAwaiter().GetResult(), one => one.Result));
        }
    }

    private sealed class Run(GivenAnswers all, IQueryHandler own, ICalculationHandler run) : Heard(all, own), ICalculationHandler
    {
        private readonly GivenAnswers _all = all;

        public CalculationStart Begin(Query query, Document document, Design.Contracts.Geometry.IGeometryBackend backend, CancellationToken ct)
        {
            var version = document.Version;
            var start = run.Begin(query, document, backend, ct);
            return start.Plan is { } plan
                ? start with { Plan = plan with { Work = (progress, stop) => _all.Keep(version, QueryName, () => plan.Work(progress, stop), one => one) } }
                : start;
        }
    }

    // The window reads the numbers of a good line of a catch: a line with no numbers was not calculated, and it stays as it is.
    private static void Force(object answer, Verdict verdict) => Walk.Each(answer, (owner, field, value) =>
    {
        if (verdict == Verdict.Good && owner is CatchLine { Numbers.Count: 0 })
            return;
        if (field is not null && value is Verdict)
            field.SetValue(owner, verdict);
        else if (field is not null && value is "good" or "depends" or "refused" or "not-verified")
            field!.SetValue(owner, verdict == Verdict.Good ? "good" : "not-verified");
    });
}

// Each number, text and word of an object of the design, through its fields.
internal static class Walk
{
    private static readonly ConcurrentDictionary<Type, FieldInfo[]> Fields = new();

    // A list that is longer is a shape or a curve: with thousands of numbers, each wrong number would find its equal.
    private const int Longest = 400;

    public static void Each(object root, Action<object, FieldInfo?, object> see)
    {
        var seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
        void Go(object owner, FieldInfo? field, object? value)
        {
            switch (value)
            {
                case null or Delegate or Type or Pointer:
                    return;
                case string or Enum or double or float or decimal or int or long or bool:
                    see(owner, field, value);
                    return;
                case Array { Length: > Longest } many when many.GetType().GetElementType()!.IsPrimitive:
                    return;
            }

            var type = value.GetType();
            if (type.IsPrimitive || value is Guid or DateTime or DateTimeOffset or CancellationToken || (!type.IsValueType && !seen.Add(value)))
                return;
            if (value is IEnumerable many2 && type.Namespace?.StartsWith("Design", StringComparison.Ordinal) != true)
            {
                foreach (var one in many2)
                    Go(value, null, one);
                return;
            }

            foreach (var one in Of(value))
                Go(value, one, one.GetValue(value));
        }

        Go(root, null, root);
    }

    public static FieldInfo[] Of(object value) => Fields.GetOrAdd(value.GetType(), Declared);

    private static FieldInfo[] Declared(Type type)
    {
        var all = new List<FieldInfo>();
        for (var one = type; one is not null && one != typeof(object); one = one.BaseType)
            all.AddRange(one.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly));
        return [.. all];
    }
}

// The numbers and the words of a verdict that a screen shows, against the answers that the window received for the present design.
internal sealed partial class ShownResults(StartScreen screen, IReadOnlyDictionary<string, string> words)
{
    // What an answer or a command holds. It never changes, so it is read one time.
    private sealed record Held(HashSet<double> Numbers, HashSet<string> Texts)
    {
        public bool Has((string Text, string Shown, double Value, double Half) one)
            => Numbers.Any(number => Math.Abs(number - one.Value) <= one.Half) || Texts.Any(text => Regex.IsMatch(text, $@"(?<![\d.,]){Regex.Escape(one.Shown)}"));
    }

    private static readonly ConditionalWeakTable<object, Held> Known = [];

    private readonly GivenAnswers _answers = new(screen.Session.QueryRegistry);

    [GeneratedRegex(@"(?<![\p{L}\d.,])([-−+]?\d[\d   ]*(?:[.,]\d+)?)[   ]?(%|°C|°|(?:mm|cm|m|kg|g|N|kN|MPa|GPa|Pa|V|mV|A|mA|mAh|Ah|W|Wh|Hz|kHz|rpm|tr/min|s|ms|min|h|L|K)(?:[²³]|[·/][\p{L}]+[²³0-9]?)?)(?![\p{L}\d])")]
    private static partial Regex Number();

    // The keys of the texts that say « good ».
    [GeneratedRegex(@"(^|[.-])good($|[.-])")]
    private static partial Regex GoodKey();

    private readonly List<Regex> _good = [.. words.Where(one => GoodKey().IsMatch(one.Key)).Select(one => new Regex($"^{Regex.Replace(Regex.Escape(one.Value), @"\\\{\d}", ".*")}"))];

    // The list of the checks draws a count and then its word: the word after « 0 », « … » or « ? » says that no line is good.
    public List<string> Good
    {
        get
        {
            var texts = screen.Texts;
            return [.. texts.Where((text, i) => _good.Any(good => good.IsMatch(text)) && !(text == words["gaps.good"] && i > 0 && texts[i - 1] is ("0" or "…" or "?"))).Distinct()];
        }
    }

    // Draws until no query and no trial of a tool runs, and each frame asks the same as the frame before. Some pieces ask on each frame.
    private void Settle()
    {
        var clock = Stopwatch.StartNew();
        for (var (last, asked, same) = (_answers.State, -1, 0); same < 3;)
        {
            if (clock.Elapsed > TimeSpan.FromSeconds(60))
                throw new TimeoutException("The window asks without an end.");
            screen.Frame();
            var now = _answers.State;
            same = now.Running == 0 && !screen.Tries && now.Count - last.Count == asked ? same + 1 : 0;
            (asked, last) = (now.Count - last.Count, now);
            if (now.Running > 0 || screen.Tries)
                Thread.Sleep(1);
        }
    }

    // The numbers that no answer has, each one with the item that shows it and its reason.
    private static readonly (string Item, string Text, string Reason)[] NoAnswer =
    [
        ("Play ", @"^0[.,]0 s$", "the play bar begins at the time zero"),
        ("FunctionTool ", @"^[\d.,]+ mm$", "a size that the tool proposes for a part that is not made yet: no answer has it"),
        ("", @"^((Outside:|Dehors :) .*|(Inside|Dedans) [\d.,]+( × [\d.,]+)* \w+)$", "a size of the hollow part that is not made yet: no answer has it"),
        ("CameraLight ", @"^(Lens|Objectif|Strength|Force) ?:", "the lens and the light are settings of the view, not of the design"),
        ("Play ", @"^(E\.g\.|P\. ex\.|Ex\.)", "an example in the text of the window"),
    ];

    private readonly string[] _verdicts = [words["making.good"], words["making.depends"], words["making.refused"], words["making.not-verified"]];

    public bool IsVerdict(string text) => _verdicts.Any(word => text.StartsWith(word, StringComparison.OrdinalIgnoreCase));

    // How many times each text with a verdict or with a number and its unit is on the screen.
    public Dictionary<string, int> Drawn => screen.Texts.Where(text => IsVerdict(text) || Numbers([text]).Count > 0)
        .GroupBy(text => text).ToDictionary(group => group.Key, group => group.Count());

    // The faults of the results on the screen. A question can wait in the pool, so a fault must stay.
    public List<string> Faults() => Stays(Strange);

    // The design changes, and each verdict of its answers is good. A screen that opens now receives a good answer.
    public void AllGood()
    {
        Change(Verdict.Good);
        Settle();
    }

    // After AllGood: the design changes again, and no verdict is good. A « good » or a number that stays is an old answer, or it comes from no answer.
    public List<string> FaultsOfNewDesign()
    {
        var faults = Stays(Strange);
        Change(Verdict.NotVerified);
        faults.AddRange(Stays(() => [.. Good.Select(text => $"« {text} » stays when the design changes and no answer is good"), .. Strange()]));
        return [.. faults.Select(fault => $"in the changed design, {fault}")];
    }

    // One named size comes, and at the next change it leaves: the design does not grow.
    private void Change(Verdict verdict)
    {
        _answers.Forced = verdict;
        screen.Send(_added ? new UndoCommand() : new AddNamedSizeCommand { SizeName = "zz", Kind = "length", Formula = "3" });
        _added = !_added;
    }

    private bool _added;

    private List<string> Stays(Func<List<string>> look)
    {
        for (var i = 0; ; i++)
        {
            Settle();
            if (look() is var faults && (faults.Count == 0 || i == 40))
                return faults;
            Thread.Sleep(25);
        }
    }

    // The numbers with a unit that no answer for the present design gives, and no command of the design.
    private List<string> Strange()
    {
        var numbers = Numbers(screen.Texts);
        if (numbers.Count == 0)
            return [];
        var version = screen.Session.Read((document, _) => document.Version).GetAwaiter().GetResult();
        var given = _answers.All.Where(one => one.Version == version).Select(one => one.Answer).Concat(screen.Log()).Select(one => Known.GetValue(one, Read)).ToList();
        if (screen.Ui.Pieces.NumberPad.Pad is { } pad)
            given.Add(Read(new object[] { pad.Preview, pad.Fields.SelectMany(field => Regex.Split(field.Text, "[^0-9.]+")).ToArray() }));
        return [.. numbers.Where(one => !given.Any(held => held.Has(one)))
            .Where(one => !NoAnswer.Any(known => Regex.IsMatch(one.Text, known.Text) && screen.Ui.ItemRectangles.Keys.Any(item => item.StartsWith(known.Item, StringComparison.Ordinal))))
            .Select(one => $"no answer gives {one.Shown} of « {one.Text} »").Distinct()];
    }

    private static List<(string Text, string Shown, double Value, double Half)> Numbers(IEnumerable<string> texts)
    {
        var numbers = new List<(string, string, double, double)>();
        foreach (var text in texts.Distinct())
        foreach (Match match in Number().Matches(text))
        {
            var sign = Regex.Replace(match.Groups[1].Value, @"[\s+-]|−", "").Replace(',', '.');
            var digits = sign.Contains('.') ? sign.Length - sign.IndexOf('.') - 1 : 0;
            numbers.Add((text, match.Value, double.Parse(sign, CultureInfo.InvariantCulture), 0.5000001 * Math.Pow(10, -digits)));
        }

        return numbers;
    }

    private static Held Read(object answer)
    {
        var held = new Held([], new(StringComparer.Ordinal));
        Walk.Each(answer, (_, _, value) =>
        {
            if (value is string text)
            {
                if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
                    held.Numbers.Add(Math.Abs(number));
                else if (text.Any(char.IsDigit))
                    held.Texts.Add(text);
            }
            else if (value is double or float or decimal or int or long)
            {
                held.Numbers.Add(Math.Abs(Convert.ToDouble(value, CultureInfo.InvariantCulture)));
            }
        });
        return held;
    }
}
