using System.Globalization;
using Client.App.Ui;
using Design.Core.Queries;
using Design.Values;

namespace Client.App;

// Row S5.8 (TASK-1678): the lines of the check of the wiring in plain words. A kind that this table does not know keeps its word and says that the app has no
// sentence for it, so it never reads as good by mistake.
internal sealed class WiringWords(WindowTexts texts, Func<Guid, string?> nameOf, Func<Guid, string, string>? pinOf = null)
{
    public string? NameOf(Guid id) => nameOf(id);

    public WiringTool.Reason Of(ElectricLine line, string? owner = null, Guid? about = null)
    {
        var word = Verdicts.Of(line.Verdict);
        var parts = new List<string> { word != Verdict.Good && Sentence(line, word) is { } sentence ? sentence : Titled(Title(line.Kind), word) };
        if (line.Situation is { } situation && When(situation) is { } when)
            parts.Add(when);
        if (line is { Value: { } value, Unit: { } unit })
            parts.Add(FitCard.With(texts.Get("wiring.value"), Amount(value, unit, line.High is null)));
        if (line is { Unit: { } of } && (line.Low ?? line.High) is not null)
        {
            // What is permitted is never rounded to the good side.
            parts.Add(line is { Low: { } low, High: { } high } ? FitCard.With(texts.Get("wiring.between"), Amount(low, of, false), Amount(high, of, true))
                : line.High is { } most ? FitCard.With(texts.Get("wiring.at-most"), Amount(most, of, true)) : FitCard.With(texts.Get("wiring.at-least"), Amount(line.Low!.Value, of, false)));
        }

        if (line is { Limit: { } limit, LimitOf: { } known })
            parts.Add(FitCard.With(texts.Get("wiring.limit"), Name(known, about), Amount(limit, UnitOf(known.Key), true)));
        else if (word is Verdict.Depends or Verdict.NotVerified && line.Inputs.Count > 0)
            parts.Add(FitCard.With(texts.Get(word == Verdict.Depends ? "wiring.decides" : "wiring.missing"), string.Join(", ", line.Inputs.Select(input => Name(input, about)).Distinct())));
        return new(owner is null ? string.Join(' ', parts) : FitCard.With(texts.Get("wiring.of"), owner, string.Join(' ', parts)), word);
    }

    public WiringTool.Reason Plug(PlugAccessInfo? plug, string connector)
    {
        var text = texts.Get(plug?.Way.Reason switch
        {
            "free" => "wiring.plug.free",
            "blocked" => "wiring.plug.blocked",
            "near" => "wiring.plug.near",
            _ => "wiring.plug.unknown",
        });
        return new(FitCard.With(texts.Get("wiring.of"), connector, text), plug is null ? Verdict.NotVerified : Verdicts.Of(plug.Verdict));
    }

    public IEnumerable<WiringTool.Reason> Path(WirePathCheckInfo? path)
        => path is null ? [new(texts.Get("wiring.path.unknown"), Verdict.NotVerified)]
            : path.Findings.Count == 0 ? [new(texts.Get(Verdicts.Of(path.Verdict) == Verdict.Good ? "wiring.path.free" : "wiring.path.unknown"), Verdicts.Of(path.Verdict))]
            : path.Findings.Select(finding => new WiringTool.Reason(texts.Get(finding.Reason switch
            {
                "blocked" => "wiring.path.blocked",
                "near" => "wiring.path.near",
                "sharp-edge" => "wiring.path.sharp",
                "bend-tight" => "wiring.path.bend",
                "cable-short" => "wiring.path.short",
                "end-unknown" or "not-at-plug" => "wiring.path.end",
                "plug-near" => "wiring.path.plug",
                "wire-then-plug" => "wiring.path.after",
                _ => "wiring.path.unknown",
            }), Verdicts.Of(finding.Verdict)));

    // Row S6.4 (EL-20): the wire along the travel of the joints that it goes through. A wire that no joint moves has no line.
    public IEnumerable<WiringTool.Reason> Motion(WireMotionInfo? motion)
        => motion is null ? [new(texts.Get("wiring.motion.unknown"), Verdict.NotVerified)] : motion.Sections.SelectMany(Section);

    // A word that no finding explains gets its own line, so no section is better in the window than in the check.
    private IEnumerable<WiringTool.Reason> Section(WireMotionSection section)
    {
        var word = Verdicts.Of(section.Verdict);
        foreach (var finding in section.Findings)
        {
            var (from, to) = (finding.FromAngle ?? 0, finding.ToAngle ?? 0);
            var text = texts.Get(Verdicts.Of(finding.Verdict) == Verdict.Refused && finding.Reason == "bend" ? "wiring.motion.bend-refused" : Key(finding.Reason));
            yield return new(finding.Reason == "short" ? FitCard.With(text, Said(from), Said(Math.Ceiling(Math.Round((finding.Value ?? 0) * 10, 2)) / 10)) : FitCard.With(text, Said(from), Said(to)),
                Verdicts.Of(finding.Verdict), At: finding is { FromAngle: not null, ToAngle: not null } ? (section.FirstPoint, (from + to) / 2) : null);
        }

        if (section.Findings.Count == 0 || Verdicts.Worst([.. section.Findings.Select(finding => Verdicts.Of(finding.Verdict))]) != word)
            yield return new(texts.Get(word switch { Verdict.Good => "wiring.motion.good", Verdict.Depends => "wiring.motion.supposed", _ => "wiring.motion.unknown" }), word);

        static string Said(double value) => WindowTexts.Number(Math.Round(value, 1).ToString(CultureInfo.InvariantCulture));

        static string Key(string reason) => reason switch
        {
            "short" => "wiring.motion.short",
            "tube" => "wiring.motion.tube",
            "bend" => "wiring.motion.bend",
            "twist" => "wiring.motion.twist",
            "not-flat" => "wiring.motion.not-flat",
            "other-joints" => "wiring.motion.other-joints",
            "clamp-direction" => "wiring.motion.clamp-direction",
            "bend-radius-missing" => "wiring.motion.bend-radius-missing",
            "diameter-unknown" => "wiring.motion.diameter-unknown",
            "body-unread" or "body-missing" => "wiring.motion.body-unread",
            "several-joints" => "wiring.motion.several-joints",
            "joint-kind" => "wiring.motion.joint-kind",
            "limits-missing" => "wiring.motion.limits-missing",
            "joint-loose" => "wiring.motion.joint-loose",
            "joint-loop" => "wiring.motion.joint-loop",
            _ => "wiring.motion.unknown",
        };
    }

    public string Kind(string kind) => texts.Get(kind switch
    {
        "battery" => "wiring.kind.battery",
        "supply" => "wiring.kind.supply",
        "regulator" => "wiring.kind.regulator",
        "motor" => "wiring.kind.motor",
        "servo" => "wiring.kind.servo",
        "stepper" => "wiring.kind.stepper",
        "driver" => "wiring.kind.driver",
        "card" => "wiring.kind.card",
        "sensor" => "wiring.kind.sensor",
        "switch" => "wiring.kind.switch",
        "fuse" => "wiring.kind.fuse",
        "connector" => "wiring.kind.connector",
        _ => "wiring.kind.other",
    });

    public string Role(string role) => texts.Get(role switch
    {
        "plus" => "wiring.role.plus",
        "plusOut" => "wiring.role.plus-out",
        "minus" => "wiring.role.minus",
        "sda" or "scl" => "wiring.role.bus",
        "servoBus" => "wiring.role.servo",
        "uartTx" => "wiring.role.sends",
        "uartRx" => "wiring.role.receives",
        "motorOut" => "wiring.role.motor",
        "digitalIn" or "digitalOut" or "digitalBoth" or "analogIn" or "pwmOut" => "wiring.role.signal",
        _ => "wiring.role.contact",
    });

    private string Titled(string title, Verdict word) => FitCard.With(texts.Get("making.row"), title, texts.Get(word switch
    {
        Verdict.Good => "making.good",
        Verdict.Depends => "making.depends",
        Verdict.Refused => "making.refused",
        _ => "making.not-verified",
    }).ToLower(CultureInfo.CurrentUICulture));

    // The sentence of a line that is not good, or null for the title and the word.
    private string? Sentence(ElectricLine line, Verdict word)
    {
        var refused = word == Verdict.Refused;
        var key = line.Kind switch
        {
            "not-connected" => "wiring.say.not-connected",
            "pin-not-connected" => "wiring.say.pin-not-connected",
            "pin-free" => "wiring.say.pin-free",
            "pin-order" when !refused => "wiring.say.pin-order",
            "values-disagree" => "wiring.say.values-disagree",
            "pin-missing" => "wiring.say.pin-missing",
            "sheet-missing" => "wiring.say.sheet-missing",
            "not-calculated" when !refused => line.Situation switch
            {
                "wrong-circuit" => "wiring.say.wrong-circuit",
                "no-voltage" => "wiring.say.no-voltage",
                _ => "wiring.say.not-calculated",
            },
            "not-powered" => "wiring.say.not-powered",
            "short-circuit" when refused => "wiring.say.short-circuit",
            "two-sources" when refused => "wiring.say.two-sources",
            "reversed" when refused => "wiring.say.reversed",
            "no-return" when refused => "wiring.say.no-return",
            "no-common-minus" when refused => "wiring.say.no-common-minus",
            "source-voltage" when refused => "wiring.say.source-voltage",
            "current" when refused => "wiring.say.current",
            "voltage" when refused => "wiring.say.voltage",
            "wire-heat" when refused => "wiring.say.wire-heat",
            "protection" when refused => line.Situation switch
            {
                "no-fuse" => "wiring.say.no-fuse",
                "fuse-far" => "wiring.say.fuse-far",
                "fuse-cuts" => "wiring.say.fuse-cuts",
                _ => "wiring.say.fuse",
            },
            "wire-fuse" when refused => line.Situation == "fuse-long" ? "wiring.say.fuse-long" : "wiring.say.fuse",
            "wire-fuse" or "protection" when word == Verdict.NotVerified && line.Inputs.Count == 0 => "wiring.say.fuse-unknown",
            "pin-currents" when refused => "wiring.say.pin-currents",
            "fuse-current" when refused => line.Situation == "motors-still" ? "wiring.say.fuse-current-still" : "wiring.say.fuse-current",
            "part-voltage" when refused => "wiring.say.part-voltage",
            "motor-on-signal" when refused => "wiring.say.motor-on-signal",
            "signal-voltage" when refused => "wiring.say.signal-voltage",
            "signal-level" when refused => "wiring.say.signal-level",
            "bus-crossed" when refused => "wiring.say.bus-crossed",
            "two-outputs" when refused => "wiring.say.two-outputs",
            "same-address" when refused => "wiring.say.same-address",
            "address-not-possible" when refused => "wiring.say.address-not-possible",
            _ => null,
        };
        if (key is null)
            return null;
        var text = texts.Get(key);
        return line is { Pin: { } pin, SubjectKind: "component", Subject: { } part } ? FitCard.With(texts.Get("wiring.pin"), pinOf?.Invoke(part, pin) ?? pin, text) : text;
    }

    private string Title(string kind) => texts.Get(kind switch
    {
        "pin-order" => "wiring.why.pin-order",
        "not-calculated" => "wiring.why.not-calculated",
        "source-voltage" or "voltage" or "part-voltage" => "wiring.why.voltage",
        "short-circuit" => "wiring.why.short-circuit",
        "two-sources" => "wiring.why.two-sources",
        "reversed" => "wiring.why.reversed",
        "no-return" or "no-common-minus" => "wiring.why.return",
        "current" => "wiring.why.current",
        "motion" => "wiring.why.motion",
        "regulator-heat" => "wiring.why.regulator-heat",
        "wire-heat" => "wiring.why.wire-heat",
        "fuse-current" or "protection" or "wire-fuse" => "wiring.why.protection",
        "pin-currents" => "wiring.why.pin-currents",
        "switch-low-current" => "wiring.why.switch",
        "battery-time" => "wiring.why.battery-time",
        "motor-on-signal" or "signal-voltage" or "signal-level" or "two-outputs" => "wiring.why.signal",
        "bus-crossed" or "pull-up" or "same-address" or "address-not-possible" => "wiring.why.bus",
        "not-connected" => "wiring.why.not-connected",
        "pin-missing" => "wiring.why.pin-missing",
        "sheet-missing" => "wiring.why.sheet-missing",
        "values-disagree" => "wiring.why.values-disagree",
        _ => "wiring.why.other",
    });

    private string? When(string situation) => situation switch
    {
        "full-source" => texts.Get("wiring.when.full"),
        "all-blocked" => texts.Get("wiring.when.blocked"),
        "all-on" => texts.Get("wiring.when.on"),
        _ => null,
    };

    private string Name(ElectricInput input, Guid? about)
    {
        var name = texts.Get(input.Key switch
        {
            "length" when input.Subject is null => "wiring.input.each-length",
            "length" => "wiring.input.length",
            "wireSheet" => "wiring.input.sheet",
            "wireHeat" => "wiring.input.heat",
            "minus" => "wiring.input.minus",
            "motor" => "wiring.input.motor",
            "model" => "wiring.input.model",
            "pinMap" => "wiring.input.pin-order",
            "address" => "wiring.input.address",
            _ when input.Key.StartsWith("pin ", StringComparison.Ordinal) => "wiring.input.pin",
            _ when input.Key.StartsWith("connector ", StringComparison.Ordinal) => "wiring.input.plug",
            _ when input.Key.Contains("ohm", StringComparison.OrdinalIgnoreCase) => "wiring.input.ohm",
            _ when input.Key.Contains("amp", StringComparison.OrdinalIgnoreCase) => "wiring.input.amps",
            _ when input.Key.StartsWith("volt", StringComparison.Ordinal) => "wiring.input.volts",
            "watts" => "wiring.input.watts",
            _ => "wiring.input.other",
        });
        return input.Subject is { } subject && subject != about && nameOf(subject) is { } owner ? $"{name} ({owner})" : name;
    }

    private string UnitOf(string key) => key switch
    {
        "length" => "m",
        _ when key.Contains("ohm", StringComparison.OrdinalIgnoreCase) => texts.Get("wiring.ohm"),
        _ when key.Contains("amp", StringComparison.OrdinalIgnoreCase) => "A",
        _ when key.StartsWith("volt", StringComparison.Ordinal) => "V",
        _ => string.Empty,
    };

    private string Amount(double value, string unit, bool down)
    {
        var digits = Math.Abs(value) >= 100 ? 1 : 100;
        var shown = (down ? Math.Floor(Math.Round(value * digits, 5)) : Math.Ceiling(Math.Round(value * digits, 5))) / digits;
        return $"{shown.ToString("0.##", CultureInfo.CurrentUICulture)} {(unit switch { "C" => "°C", "min" => texts.Get("wiring.minutes"), _ => unit })}".TrimEnd();
    }
}
