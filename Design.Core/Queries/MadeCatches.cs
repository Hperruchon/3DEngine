using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Strength;
using Design.Core.Commands;
using Design.Core.Persistence;
using Design.Values;

namespace Design.Core.Queries;

// ADR-0816 item 6 (row B7.3, TASK-1644): the catches of the parts that CheckMaking looks at. The word is the one of CheckCatch, with the parts as they are made
// here. This class adds only what CheckCatch supposes and a made part must know: a process, a face on the plate and the thickness of the layers.
internal static class MadeCatches
{
    // Bodies is null for each body. The function that comes back does not read the Document.
    public static Func<CancellationToken, IReadOnlyList<MadeCatch>> Begin(
        Document document, IGeometryBackend backend, HashSet<Guid>? bodies, Dictionary<Guid, MadePart> parts, PlateFaces plates, CancellationToken ct)
    {
        var jobs = new List<(StrengthCheckRecord Check, MadePart? Lid, MadePart? Box, Func<CancellationToken, CatchCheckInfo>? Work, string? Error)>();
        foreach (var check in GetSheetsQueryHandler.InLogOrder(document, ((IDocumentView)document).Records<StrengthCheckRecord>().Where(check => check.Kind == StrengthCheckRecord.Catch).ToDictionary(check => check.Id)))
        {
            var (lid, box) = (PartOf(check.BodyId), check.OtherBodyId is { } other ? PartOf(other) : null);
            if (bodies is not null && !(lid is not null && bodies.Contains(lid.BodyId)) && !(box is not null && bodies.Contains(box.BodyId)))
                continue;
            var (_, work, error) = CheckCatchQueryHandler.Prepare(check.Id, document, backend, (parts, plates), ct);
            jobs.Add((check, lid, box, work, error is null ? null : error.Code == DiagnosticCodes.CheckWorkLimit ? MakingReason.SearchStopped : document.WhyNoSolid(check.BodyId, check.OtherBodyId ?? default)));
        }

        return token => [.. jobs.Select(job => job.Work is null || job.Lid is null || job.Box is null
            ? new MadeCatch(job.Check.Id, Verdicts.Token(Verdict.NotVerified), job.Error ?? MakingReason.Catch) : Line(job.Check.Id, job.Work(token), plates.On(job.Lid), job.Box))];

        MadePart? PartOf(Guid origin) => StrengthCheckResults.BodyOf(document, origin) is { } body ? parts[body.Handle.Id] : null;
    }

    private static MadeCatch Line(Guid check, CatchCheckInfo caught, MadePart lid, MadePart box)
    {
        var missing = new List<MissingValue>();
        if (caught.Unverified.Contains(CatchWords.Process))
            missing.AddRange(new[] { lid, box }.Where(part => part.ProcessId is null).Select(part => new MissingValue(part.BodyId, "process")));
        if (caught.Unverified.Contains(CatchWords.Layers))
            missing.Add(new MissingValue(lid.BodyId, "down"));
        var isHeightKnown = !caught.Unverified.Contains(CatchWords.LayerHeight);
        if (!isHeightKnown)
            lid.Layers(missing);

        // The things that lie on the lid are not a part of how it is made.
        var word = Verdicts.Worst([.. caught.Lines.Where(line => line.Name != CatchWords.Contents).Select(line => Verdicts.Of(line.Verdict))]);
        var (made, reason) = missing.Count > 0 ? (Verdict.NotVerified, MakingReason.ValueMissing)
            : !isHeightKnown ? (Verdict.NotVerified, lid.Plate is { Reason: { } fault } ? fault : MakingReason.NotConfirmed)
            : caught.Lines.Any(line => line.Reason == CatchWords.LayersAcross) ? (word, MakingReason.AcrossLayers)
            : (word, word == Verdict.Good ? null : MakingReason.Catch);
        return new MadeCatch(check, Verdicts.Token(made), reason)
        {
            Missing = missing,
            NotCounted = "things that lie on the lid",
            Supposes = [.. caught.Unverified.Where(name => name is not (CatchWords.Process or CatchWords.Layers or CatchWords.LayerHeight))],
        };
    }
}
