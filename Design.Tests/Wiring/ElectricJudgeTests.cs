using System.Globalization;
using Design.Core.Queries;

namespace Design.Tests.Wiring;

// ADR-0813, item 9 (row S5.6, TASK-1635): a second way to the words of random small projects. The loads stand on a tree of plugs, so the voltage of each
// one is a sum over its path, with no solver. It is done at each corner of the loads, of the source and of the contacts.
public sealed class ElectricJudgeTests
{
    private sealed record Part(int From, double Least, double Most, double Ohm, double Needs, double Permits, double Carries);

    private static string N(double number) => number.ToString("0.######", CultureInfo.InvariantCulture);

    [Fact]
    public async Task The_words_of_random_trees_agree_with_the_sum_over_the_path()
    {
        Random random = new(5);
        double Any(double low, double high) => Math.Round(low + random.NextDouble() * (high - low), 3);
        Dictionary<string, int> words = [];
        for (var turn = 0; turn < 20; turn++)
        {
            // The three faults: a load loses its minus, one number leaves, and the pins of a load are turned.
            var fault = turn % 5;
            var (low, high, ohmLow, ohmHigh) = (Any(5, 6), Any(6, 7), Any(0.01, 0.05), Any(0.05, 0.3));
            var parts = Enumerable.Range(0, random.Next(1, 5)).Select(i =>
            {
                var least = Any(0.01, 1);
                return new Part(random.Next(-1, i), least, least + Any(0, 1), Any(0, 0.2), Any(3, 5.5), Any(6.2, 8), Any(1, 6));
            }).ToList();
            var hurt = random.Next(parts.Count);

            WiringProject project = new();
            var battery = await project.Part("battery", "q plus, n minus", $"voltsFull {N(high)} V, voltsEmpty {N(low)} V, ohmLow {N(ohmLow)} ohm, ohmHigh {N(ohmHigh)} ohm, ampsLong 5 A");
            List<Guid> ids = [];
            foreach (var (part, i) in parts.Select((part, i) => (part, i)))
            {
                var isUnknown = fault == 2 && i == hurt;
                var id = await project.Part("sensor", $"p plus voltsMin={N(part.Needs)} voltsMax={N(part.Permits)}, q plus, m minus, n minus", isUnknown ? "" : $"amps {N(part.Least)}..{N(part.Most)} A",
                    $"a p contactOhmMax={N(part.Ohm)} contactAmpMax={N(part.Carries)}, b m contactOhmMax={N(part.Ohm)} contactAmpMax={N(part.Carries)}", "p-q ohm=0, m-n ohm=0");
                var from = part.From < 0 ? battery : ids[part.From];
                var isTurned = fault == 3 && i == hurt;
                await project.Plug(from, "q", id, isTurned ? "m" : "p");
                if (fault != 1 || i != hurt)
                    await project.Plug(from, "n", id, isTurned ? "p" : "m");
                ids.Add(id);
            }

            var report = await project.Check();
            foreach (var line in report.Lines.Where(line => line.Kind == "voltage"))
                words[line.Verdict] = words.GetValueOrDefault(line.Verdict) + 1;
            // A part with no return, or with its two pins turned, takes the parts behind it with it.
            bool Behind(int i) => i == hurt || (parts[i].From >= 0 && Behind(parts[i].From));
            if (fault is 1 or 2 or 3)
            {
                if (fault != 2)
                    Assert.Contains(report.Lines, line => line.Verdict == "refused" && line.Subject == ids[hurt] && line.Kind is "no-return" or "reversed" or "short-circuit");
                foreach (var (id, i) in ids.Select((id, i) => (id, i)))
                    Assert.DoesNotContain(report.Lines, line => line.Subject == id && line.Verdict == "good" && line.Kind is "voltage" && (fault == 2 || Behind(i)));
                continue;
            }

            // Each load at its least and at its most current, the battery full and empty, and each contact at 0 and at its limit.
            var corners = from loads in Enumerable.Range(0, 1 << parts.Count) from full in new[] { false, true } from bad in new[] { false, true } select (loads, full, bad);
            double Takes(int i, int loads) => (loads >> i & 1) == 1 ? parts[i].Most : parts[i].Least;
            double Through(int i, int loads) => Takes(i, loads) + Enumerable.Range(0, parts.Count).Where(next => parts[next].From == i).Sum(next => Through(next, loads));
            double Lost(int i, int loads) => i < 0 ? 0 : 2 * parts[i].Ohm * Through(i, loads) + Lost(parts[i].From, loads);
            double Volts(int i, (int Loads, bool Full, bool Bad) at) => (at.Full ? high : low) - (at.Bad ? ohmHigh : ohmLow) * Enumerable.Range(0, parts.Count).Sum(j => Takes(j, at.Loads)) - (at.Bad ? Lost(i, at.Loads) : 0);
            for (var i = 0; i < parts.Count; i++)
            {
                var volts = corners.Select(at => Volts(i, at)).ToList();
                var line = Assert.Single(report.Lines, line => line.Kind == "voltage" && line.Subject == ids[i]);
                var passes = volts.Min() >= parts[i].Needs && volts.Max() <= parts[i].Permits;
                Assert.True(passes == (line.Verdict == "good"), $"{turn}, {i}: {line.Verdict}, {volts.Min()} for {parts[i].Needs}, {volts.Max()} for {parts[i].Permits}");
                // A refusal has a proof: this load fails with everything on at the worst corner, and the shown voltage is the one of a corner.
                if (line.Verdict == "refused")
                    Assert.True(volts.Min() < parts[i].Needs || high > parts[i].Permits);
                if (volts.Max() <= parts[i].Permits)
                    Assert.Equal(volts.Min(), line.Value!.Value, 6);
                foreach (var current in report.Lines.Where(line => line.Kind == "current" && line.SubjectKind == "connection").Where(_ => i == 0))
                {
                    var wire = (await project.Nets()).Connections.Single(one => one.Id == current.Subject);
                    var end = ids.IndexOf(wire.ComponentB);
                    var most = Enumerable.Range(0, 1 << parts.Count).Max(loads => Through(end, loads));
                    Assert.Equal(most <= parts[end].Carries, current.Verdict == "good");
                }
            }
        }

        // The projects reach each word, so a check that always says one word fails here.
        Assert.True(words.Count == 4, string.Join(", ", words));
    }
}
