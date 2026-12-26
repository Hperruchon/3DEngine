using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Client.App;

// A joint that an order can move: its name is the name of its part. The places are in mm, or in degrees for a joint that turns.
internal sealed record OrderJoint(Guid Id, string Name, bool Turns, double Now, double? Low, double? High)
{
    // The place of a pull by hand, with one decimal and inside the limits. A turn is the way nearest to the last place, so 350° after 10° is -10°.
    public double Pulled(double place, double last)
    {
        if (Turns)
        {
            place += 360 * Math.Round((last - place) / 360);
            place += place < Low - 1e-7 ? 360 : place > High + 1e-7 ? -360 : 0;
        }

        var near = Math.Round(place, 1);
        return near < Low ? Math.Ceiling(Low.Value * 10) / 10 : near > High ? Math.Floor(High.Value * 10) / 10 : near;
    }
}

// One line of the list. The order is List[At]. In an « En même temps », List holds the lines, and an item is a list of orders.
// A component that an order names: a sensor that a list waits for, or a part of the circuit that it switches (ADR-0854).
// Touch is the instant that the person gave to a sensor, and Follows says that it watches a joint (ADR-0855).
internal sealed record OrderPart(Guid Id, string Name, string? Touch = null, bool Follows = false);

internal sealed record OrderRow(string Text, int Depth, JsonArray List, int At, bool Line);

internal sealed record OrderChoice(string Name, string Line);

// Why a line of a text gives no order. A choice is the whole line, with the doubt taken away.
internal sealed record OrderFault(int Line, string Text, IReadOnlyList<OrderChoice> Choices);

internal sealed record OrdersRead(JsonArray Orders, IReadOnlyList<OrderFault> Faults);

// Row S3.8 (TASK-1687, ordres.txt, C20 and C21): the lines of the list « Ordres », in the words of the person, and the stored orders of ADR-0808 item 2. The reader takes the
// French words and the English words, whatever the language of the window. A doubt is a question, never a guess.
internal static class OrderWords
{
    private const string Digits = @"[-+]?\d+(?:[.,]\d+)*", Unit = @"(?!(?:en|in|a|at)\b)[a-z°/%]+", Tail = $@"(?<tail>(?: (?:en|in|a|at) {Digits} ?(?:{Unit})?)*)";

    private static readonly Regex Move = Of($@"(?<name>.+?) (?:(?<to>va a|goes to|go to)|(?<by>avance de|tourne de|moves by|turns by)|(?<turn>tourne a|turns at)) (?<n>{Digits}) ?(?<u>{Unit})?{Tail}");
    private static readonly Regex Next = Of($@"(?:(?<to>a|to)|(?<by>de|by)) (?<n>{Digits}) ?(?<u>{Unit})?{Tail}");
    private static readonly Regex Stop = Of($@"(?:arrete|stop) (?<name>.+?)(?: (?:en|in) (?<n>{Digits}) ?(?<u>{Unit})?)?(?<free>,? (?:relache|release))?");
    private static readonly Regex Wait = Of($@"(?:attends|attendre|wait)(?: (?:pendant|for))? (?<n>{Digits}) ?(?<u>{Unit})?");
    private static readonly Regex WaitFor = Of($@"(?:attends|attendre|wait for|wait) (?<name>.+?)(?:,? (?:au plus|at most) (?<n>{Digits}) ?(?<u>{Unit})?)?");
    private static readonly Regex Switch = Of(@"(?:mets|mettre|switch|turn) (?<name>.+?) (?:(?<on>en marche|on)|a l'arret|off)");
    private static readonly Regex Place = Of($@"(?<name>.+) (?:a|at) (?<n>{Digits}) ?(?<u>{Unit})?");
    private static readonly Regex Start = Of(@"(?:depart|start) ?: ?(?<rest>.+)");
    private static readonly Regex Block = Of(@"(?:(?:repete|repeat) (?<times>\d{1,9}) (?:fois|times)|(?<together>en meme temps|at the same time)|(?<sequence>l'un apres l'autre|one after the other)) ?:(?: (?<rest>.+))?");
    private static readonly Regex Part = new($@"(?:(?<in>en|in)|a|at) (?<n>{Digits}) ?(?<u>{Unit})?", RegexOptions.CultureInvariant);
    private static readonly Regex Then = new(",? (?:puis|then) ", RegexOptions.CultureInvariant);

    // The names of the parts, each with one place in the text: two parts « Roue » are « Roue 1 » and « Roue 2 ».
    public static IReadOnlyList<string> Names(IReadOnlyList<string> names)
    {
        var plain = names.Select(name => Plain(Clean(name))).ToList();
        var used = plain.Where(name => plain.Count(other => other == name) == 1).ToHashSet();
        return [.. names.Select((name, index) =>
        {
            if (used.Contains(plain[index]) && plain.IndexOf(plain[index]) == index && plain.LastIndexOf(plain[index]) == index)
                return Clean(name);
            for (var number = 1; ; number++)
            {
                if (used.Add($"{plain[index]} {number}"))
                    return $"{Clean(name)} {number}";
            }
        })];
    }

    public static JsonArray Parse(string? orders) => orders is null ? [] : JsonNode.Parse(orders)!.AsArray();

    public static string? Member(JsonObject order, string name) => order[name] is JsonValue value && value.TryGetValue(out string? text) ? text : null;

    public static Guid? JointOf(JsonObject order) => Member(order, "axis") is { } axis && Guid.TryParse(axis[(axis.IndexOf(':', StringComparison.Ordinal) + 1)..], out var id) ? id : null;

    public static Guid? PartOf(JsonObject order) => Member(order, "component") is { } part && Guid.TryParse(part[(part.IndexOf(':', StringComparison.Ordinal) + 1)..], out var id) ? id : null;

    // Parts are the components of the project. An order whose component is not there says that it is gone.
    public static IReadOnlyList<OrderRow> Rows(JsonArray orders, IReadOnlyList<OrderJoint> joints, IReadOnlyList<OrderPart>? parts = null)
    {
        var rows = new List<OrderRow>();
        Add(orders, 0);
        return rows;

        void Add(JsonArray list, int depth)
        {
            for (var at = 0; at < list.Count; at++)
                One(list[at]!.AsObject(), depth, list, at, false);
        }

        void One(JsonObject order, int depth, JsonArray list, int at, bool line)
        {
            var what = Member(order, "do");
            rows.Add(new(what == "repeat" ? WindowTexts.Say("orders.repeat", Member(order, "times")) : what == "together" ? WindowTexts.Say("orders.together") : Sentence(order, joints, parts ?? []), depth, list, at, line));
            if (what == "repeat")
                Add(order["orders"]!.AsArray(), depth + 1);
            if (what != "together")
                return;
            var lines = order["lines"]!.AsArray();
            for (var index = 0; index < lines.Count; index++)
            {
                var own = lines[index]!.AsArray();
                if (own.Count == 1)
                {
                    One(own[0]!.AsObject(), depth + 1, lines, index, true);
                    continue;
                }

                rows.Add(new(WindowTexts.Say("orders.sequence"), depth + 1, lines, index, true));
                Add(own, depth + 2);
            }
        }
    }

    public static string Text(IReadOnlyList<OrderRow> rows) => string.Join('\n', rows.Select(row => new string(' ', 2 * row.Depth) + row.Text));

    // A place in the words of the list: « 140 mm » or « 30° ».
    public static string Amount(string value, string unit) => WindowTexts.Say(unit switch { "mm" => "orders.mm", "deg" => "orders.deg", "s" => "orders.s", "mm/s" => "orders.mm-s", "deg/s" => "orders.deg-s", _ => "orders.rpm" }, WindowTexts.Number(value));

    // « Chariot va à 140 mm en 1 s »: the line of a place, with a time that the person changes in the field.
    public static string Go(OrderJoint joint, double place)
        => $"{WindowTexts.Say("orders.move-to", joint.Name, Amount(Math.Round(place, 1).ToString("0.#", CultureInfo.InvariantCulture), joint.Turns ? "deg" : "mm"))} {WindowTexts.Say("orders.in", Amount("1", "s"))}";

    private static string Sentence(JsonObject order, IReadOnlyList<OrderJoint> joints, IReadOnlyList<OrderPart> parts)
    {
        var what = Member(order, "do");
        var part = PartOf(order) is not { } component ? null : parts.FirstOrDefault(one => one.Id == component)?.Name ?? WindowTexts.Say("orders.gone");
        if (what == "switch")
            return WindowTexts.Say(Member(order, "state") == "on" ? "orders.switch-on" : "orders.switch-off", part);
        if (what == "wait" && part is not null)
            return WindowTexts.Say("orders.wait-for", part, Amount(Member(order, "atMost")!, "s"));
        if (what == "wait")
            return WindowTexts.Say("orders.wait", Amount(Member(order, "for")!, "s"));
        var id = JointOf(order);
        var name = joints.FirstOrDefault(joint => joint.Id == id)?.Name ?? WindowTexts.Say("orders.gone");
        var unit = Member(order, "unit") ?? "mm";
        var speed = Member(order, "speed") is { } value ? Amount(value, Member(order, "speedUnit")!) : null;
        var text = new StringBuilder(what switch
        {
            "start" => WindowTexts.Say("orders.start", name, Amount(Member(order, "at")!, unit)),
            "moveTo" => WindowTexts.Say("orders.move-to", name, Amount(Member(order, "to")!, unit)),
            "moveBy" => WindowTexts.Say(unit == "mm" ? "orders.move-by" : "orders.turn-by", name, Amount(Member(order, "by")!, unit)),
            "turnAt" => WindowTexts.Say("orders.turn-at", name, speed),
            _ => WindowTexts.Say("orders.stop", name),
        });
        if (Member(order, "in") is { } time)
            text.Append(' ').Append(WindowTexts.Say("orders.in", Amount(time, "s")));
        if (speed is not null && what != "turnAt")
            text.Append(' ').Append(WindowTexts.Say("orders.at-speed", speed));
        if (Member(order, "then") is not null)
            text.Append(", ").Append(WindowTexts.Say("orders.release"));
        return text.ToString();
    }

    private static Regex Of(string pattern) => new($"^(?:{pattern})$", RegexOptions.CultureInvariant);

    // One space between the words, and one form of each sign, so a text that a phone or another program writes reads the same.
    private static string Clean(string text)
        => Regex.Replace(text.Normalize(NormalizationForm.FormC).Replace('’', '\'').Replace('−', '-').Replace("º", "°", StringComparison.Ordinal), @"\s+", " ").Trim();

    // Small letters with no accent. The text keeps its length, so a place in it is a place in the text of the person.
    private static string Plain(string text)
        => string.Concat(text.Select(letter => char.IsSurrogate(letter) ? letter : char.ToLowerInvariant(letter.ToString().Normalize(NormalizationForm.FormD)[0])));

    // A text of one line or of many. A line that is not read stays in the text of the person, with its reason.
    public static OrdersRead Read(string text, IReadOnlyList<OrderJoint> joints, IReadOnlyList<OrderPart>? parts = null)
    {
        var lines = new List<Reader>();
        var number = 0;
        foreach (var typed in text.Replace("\r", string.Empty, StringComparison.Ordinal).Split('\n'))
        {
            var indent = typed.TakeWhile(char.IsWhiteSpace).Sum(letter => letter == '\t' ? 4 : 1);
            var clean = Clean(typed);
            // « Répète 3 fois : A ; B » on one line is the block with its lines.
            if (clean.Length > 0 && Block.Match(Plain(clean)) is { Success: true } block && block.Groups["rest"] is { Success: true } rest)
            {
                lines.Add(new(clean[..rest.Index].Trim(), 2 * indent, number, joints, parts ?? [], string.Empty, string.Empty));
                for (var from = rest.Index; from < clean.Length;)
                {
                    var end = clean.IndexOf(';', from) is var found and >= 0 ? found : clean.Length;
                    lines.Add(new(clean[from..end].Trim(), (2 * indent) + 1, number, joints, parts ?? [], clean[..from] + (from > rest.Index ? " " : string.Empty), clean[end..], true));
                    from = end + 1;
                }
            }
            else if (clean.Length > 0)
                lines.Add(new(clean, 2 * indent, number, joints, parts ?? [], string.Empty, string.Empty));
            number++;
        }

        var faults = new List<OrderFault>();
        var (at, moved) = (0, false);
        var starts = new HashSet<Guid?>();
        var orders = new JsonArray();
        while (at < lines.Count)
            Take(List(lines[at].Indent, false, true), orders);
        return new(orders, faults);

        JsonArray List(int indent, bool together, bool top)
        {
            var list = new JsonArray();
            while (at < lines.Count && lines[at].Indent >= indent)
            {
                var line = lines[at++];
                try
                {
                    if (line.Indent > indent)
                        throw line.Fault("orders.indent");
                    var found = line.Block is { } block ? OfBlock(line, block) : line.Orders();
                    foreach (var order in found.Select(order => order!.AsObject()))
                    {
                        if (Member(order, "do") != "start")
                            moved = true;
                        else if (moved || !top)
                            throw line.Fault("orders.start-first");
                        else if (!starts.Add(JointOf(order)))
                            throw line.Fault("orders.start-twice");
                    }

                    if (together && found.Count > 0)
                        list.Add(found);
                    else
                        Take(found, list);
                }
                catch (NotReadException fault)
                {
                    faults.Add(new(line.Number, fault.Message, fault.Choices));
                    while (at < lines.Count && lines[at].Indent > line.Indent)
                        at++;
                }
            }

            return list;
        }

        JsonArray OfBlock(Reader line, Match block)
        {
            if (line.Inline)
                throw line.Fault("orders.own-line");
            var before = faults.Count;
            var together = block.Groups["together"].Success;
            var inside = at < lines.Count && lines[at].Indent > line.Indent ? List(lines[at].Indent, together, false) : [];
            if (inside.Count == 0 && faults.Count == before)
                throw line.Fault("orders.empty");
            return inside.Count == 0 || block.Groups["sequence"].Success ? inside
                : together ? [new JsonObject { ["do"] = "together", ["lines"] = inside }]
                : [new JsonObject { ["do"] = "repeat", ["times"] = line.Times(block), ["orders"] = inside }];
        }
    }

    // Moves each item of a list to the end of the other.
    public static void Take(JsonArray from, JsonArray to)
    {
        while (from.Count > 0)
        {
            var item = from[0];
            from.RemoveAt(0);
            to.Add(item);
        }
    }

    private sealed class NotReadException(string reason, IReadOnlyList<OrderChoice> choices) : Exception(reason)
    {
        public IReadOnlyList<OrderChoice> Choices => choices;
    }

    // One line. Before and after are the parts of the typed line beside it, for the text of a choice.
    private sealed class Reader(string text, int indent, int number, IReadOnlyList<OrderJoint> joints, IReadOnlyList<OrderPart> parts, string before, string after, bool inline = false)
    {
        private const int MostTimes = 10000;

        private readonly string _plain = Plain(text);

        public int Indent => indent;
        public int Number => number;
        public bool Inline => inline;
        public Match? Block => OrderWords.Block.Match(_plain) is { Success: true } block ? block : null;

        public NotReadException Fault(string key, params object?[] values) => new(WindowTexts.Say(key, values), []);

        public string Times(Match block)
            => int.TryParse(block.Groups["times"].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var times) && times is >= 1 and <= MostTimes
                ? times.ToString(CultureInfo.InvariantCulture) : throw Fault("orders.times", MostTimes);

        public JsonArray Orders()
        {
            var orders = new JsonArray();
            if (Start.Match(_plain) is { Success: true } start)
            {
                var from = start.Groups["rest"].Index;
                foreach (var part in _plain[from..].Split(", "))
                {
                    if (Place.Match(_plain, from, part.Length) is not { Success: true } place)
                        throw Fault("orders.not-read");
                    var joint = Joint(place.Groups["name"]);
                    var at = Amount(place, joint, "place");
                    orders.Add(new JsonObject { ["do"] = "start", ["axis"] = Axis(joint), ["at"] = at.Value, ["unit"] = at.Unit });
                    from += part.Length + 2;
                }

                return orders;
            }

            OrderJoint? last = null;
            var begin = 0;
            foreach (var then in Then.Matches(_plain).Append(null))
            {
                var length = (then?.Index ?? _plain.Length) - begin;
                orders.Add(One(begin, length, ref last));
                begin += length + (then?.Length ?? 0);
            }

            return orders;
        }

        private JsonObject One(int begin, int length, ref OrderJoint? last)
        {
            if (last is not null && Next.Match(_plain, begin, length) is { Success: true } next)
                return OfMove(next, last);
            if (Move.Match(_plain, begin, length) is { Success: true } move)
                return OfMove(move, last = Joint(move.Groups["name"]));
            if (Wait.Match(_plain, begin, length) is { Success: true } wait)
                return new() { ["do"] = "wait", ["for"] = Amount(wait, null, "time").Value };
            if (Stop.Match(_plain, begin, length) is { Success: true } stop)
            {
                var order = new JsonObject { ["do"] = "stop", ["axis"] = Axis(last = Joint(stop.Groups["name"])) };
                if (stop.Groups["n"].Success)
                    order["in"] = Amount(stop, null, "time").Value;
                if (stop.Groups["free"].Success)
                    order["then"] = "release";
                return order;
            }

            if (WaitFor.Match(_plain, begin, length) is { Success: true } sensor)
            {
                var part = Waited(sensor.Groups["name"]);
                // The person gives the longest wait. The button writes 2 s, and the person sees it in the line.
                if (!sensor.Groups["n"].Success)
                    throw new NotReadException(WindowTexts.Say("orders.no-most"), [Choice(sensor.Groups["name"], WindowTexts.Say("orders.at-most", part.Name, OrderWords.Amount("2", "s")))]);
                return new() { ["do"] = "wait", ["component"] = $"component:{part.Id:D}", ["atMost"] = Amount(sensor, null, "time").Value };
            }

            if (Switch.Match(_plain, begin, length) is { Success: true } put)
                return new() { ["do"] = "switch", ["component"] = $"component:{Waited(put.Groups["name"]).Id:D}", ["state"] = put.Groups["on"].Success ? "on" : "off" };
            throw Fault("orders.not-read");
        }

        private JsonObject OfMove(Match move, OrderJoint joint)
        {
            var turn = move.Groups["turn"].Success;
            if (turn && !joint.Turns)
                throw Fault("orders.no-turn", joint.Name);
            var (value, unit) = Amount(move, joint, turn ? "turn" : "place");
            var order = new JsonObject { ["do"] = turn ? "turnAt" : move.Groups["by"].Success ? "moveBy" : "moveTo", ["axis"] = Axis(joint) };
            if (turn)
                (order["speed"], order["speedUnit"]) = (value, unit);
            else
                (order[move.Groups["by"].Success ? "by" : "to"], order["unit"]) = (value, unit);
            var tail = move.Groups["tail"];
            foreach (Match part in Part.Matches(_plain[..(tail.Index + tail.Length)], tail.Index))
            {
                if (order.ContainsKey("in") || order.ContainsKey("speed") && (!turn || !part.Groups["in"].Success))
                    throw Fault("orders.time-or-speed");
                if (part.Groups["in"].Success)
                    order["in"] = Amount(part, null, "time").Value;
                else
                {
                    var speed = Amount(part, joint, "speed");
                    (order["speed"], order["speedUnit"]) = speed;
                }
            }

            return order;
        }

        // A number with its unit. With no unit, the unit of the joint is taken, and the list writes it.
        private (string Value, string Unit) Amount(Match match, OrderJoint? joint, string kind)
        {
            var (number, typed) = (match.Groups["n"], match.Groups["u"]);
            var value = Digit(number);
            var unit = typed.Value switch
            {
                "mm" => "mm",
                "°" or "deg" or "degre" or "degres" or "degree" or "degrees" => "deg",
                "s" or "sec" or "seconde" or "secondes" or "second" or "seconds" => "s",
                "mm/s" => "mm/s",
                "°/s" or "deg/s" or "degres/s" or "degrees/s" => "deg/s",
                "tr/min" or "t/min" or "tour/min" or "tours/min" or "rpm" or "rev/min" => "1/min",
                "" => kind switch { "time" => "s", "place" => joint!.Turns ? "deg" : "mm", _ => joint!.Turns ? string.Empty : "mm/s" },
                _ => null,
            };
            if (unit?.Length == 0)
                throw new NotReadException(WindowTexts.Say("orders.which-speed"), [.. new[] { "1/min", "deg/s" }.Select(one => Choice(number, OrderWords.Amount(value, one)))]);
            if (!(kind switch { "time" => unit == "s", "place" => unit == (joint!.Turns ? "deg" : "mm"), _ => joint!.Turns ? unit is "deg/s" or "1/min" : unit == "mm/s" }))
                throw Fault(kind switch { "time" => "orders.unit-time", "place" => joint!.Turns ? "orders.unit-turn" : "orders.unit-move", _ => joint!.Turns ? "orders.unit-turn-speed" : "orders.unit-move-speed" }, joint?.Name);
            if (kind is not "place" && (value.All(letter => letter is '0' or '.' or '-') || (kind != "turn" && value[0] == '-')))
                throw Fault("orders.above-zero");
            return (value, unit!);
        }

        // « 1.234 » in French is 1,234 or 1234: the person says which one. A mark of the language itself is the decimal mark.
        private string Digit(Group number)
        {
            var typed = text.Substring(number.Index, number.Length).TrimStart('+');
            var at = typed.IndexOfAny([',', '.']);
            if (at < 0)
                return typed;
            var (whole, rest) = (typed[..at], typed[(at + 1)..]);
            if (rest.IndexOfAny([',', '.']) >= 0)
                throw Fault("orders.number", typed);
            var mark = CultureInfo.CurrentUICulture.NumberFormat.NumberDecimalSeparator;
            if (typed[at] != mark[0] && rest.Length == 3 && whole.TrimStart('-') is { Length: <= 3 } digits && digits[0] != '0')
                throw new NotReadException(WindowTexts.Say("orders.which-number"), [Choice(number, whole + mark + rest), Choice(number, whole + rest)]);
            return $"{whole}.{rest}";
        }

        private OrderJoint Joint(Group name) => Named(name, joints, joint => joint.Name, "orders.no-joint");

        private OrderPart Waited(Group name) => Named(name, parts, part => part.Name, "orders.no-component");

        private T Named<T>(Group name, IReadOnlyList<T> all, Func<T, string> nameOf, string none) where T : class
        {
            var typed = text.Substring(name.Index, name.Length);
            var found = Exact(name.Value) ?? Exact(Regex.Replace(name.Value, "^(?:le |la |les |l'|the )", string.Empty));
            if (found is not null)
                return found;
            var near = all.Where(one => Plain(nameOf(one)).Contains(name.Value, StringComparison.Ordinal)).ToList();
            return near.Count switch
            {
                0 => throw Fault(none, typed),
                1 => near[0],
                _ => throw new NotReadException(WindowTexts.Say("orders.which"), [.. near.Select(one => Choice(name, nameOf(one)))]),
            };

            T? Exact(string plain) => all.FirstOrDefault(one => Plain(nameOf(one)) == plain);
        }

        private OrderChoice Choice(Group part, string name) => new(name, before + text[..part.Index] + name + text[(part.Index + part.Length)..] + after);

        private static string Axis(OrderJoint joint) => $"joint:{joint.Id:D}";
    }
}
