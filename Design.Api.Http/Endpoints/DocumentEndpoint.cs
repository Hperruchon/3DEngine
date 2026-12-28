using System.Text.Json;
using Design.Api.Http.Errors;
using Design.Api.Http.Json;
using Design.Core;
using Microsoft.AspNetCore.Http;

namespace Design.Api.Http.Endpoints;

// ADR-0030 item 4: the document file of the session, for an agent (ADR-0002).
//
//   GET  /document                     { name, lengthUnit, version }
//   POST /document/save { "name": n }  saves the file as n.3de in the document folder; the answer lists its warnings
//   POST /document/open { "name": n }  only on a host that opens a file (the desktop)
//
// ADR-0223 item 3 (phase P17b, TASK-0533): a host that sends the commands of an agent to its fork (the desktop) refuses the save
// and the open with E-API-PERSON-ONLY: the person opens and saves the Document in the window.
internal static class DocumentEndpoint
{
    public static async Task<IResult> Get(DesignHost host, CancellationToken ct)
    {
        var (version, unit, kind) = await host.Session.Read((document, _) => (document.Version, document.LengthUnit, document.Kind), ct);
        return Results.Json(new DocumentState(host.FileName, unit, version, kind), ApiJson.Options);
    }

    public static async Task<IResult> Save(HttpRequest request, DesignHost host, DocumentFolder folder, CancellationToken ct)
    {
        // Before each other answer: a web page can send text/plain with no question of the browser (TASK-1759).
        if (JsonRequest.Refusal(request) is { } notJson)
            return notJson;
        if (host.CommandsToFork)
            return PersonOnly("saves");
        // ADR-0030 item 4: a host with no document file refuses a save, as it refuses an open.
        // Until TASK-0099 it gave HTTP 409 with E-IO-SAVE-FAILED (finding E85 of the second
        // codebase review of 2026-10-28).
        if (host.Session.FilePath is null)
            return Failure(
                DiagnosticCodes.ApiNotSupported,
                "This host has no document file, so it does not save; start it with --file (ADR-0030 item 4).",
                StatusCodes.Status501NotImplemented);
        if (folder.OpenAccepted)
            return OpenPending();

        var (path, refused) = await Target(request, folder, ct);
        if (refused is not null)
            return refused;

        // ADR-0090 (finding E164, the owner, 2026-11-08, TASK-0291): the answer of a save lists its warnings, as
        // W-IO-OLD-FILE-KEPT; until TASK-0291 only the desktop showed that warning, and an agent did not see it.
        var warnings = new List<Design.Contracts.Diagnostic>();
        var error = await host.Session.SaveAs(path!, warnings, ct);
        return error is null
            ? Results.Json(
                new SavedState(
                    Path.GetFileName(path!), host.Session.LengthUnit, null, host.Session.Kind,
                    [.. warnings.Select(warning => new SaveWarning(warning.Code, warning.Message, warning.Path))]),
                ApiJson.Options)
            : Failure(error.Code, error.Message, StatusCodes.Status409Conflict);
    }

    public static async Task<IResult> Open(HttpRequest request, DesignHost host, DocumentFolder folder, CancellationToken ct)
    {
        if (JsonRequest.Refusal(request) is { } notJson)
            return notJson;
        if (host.CommandsToFork)
            return PersonOnly("opens");
        if (folder.Reopen is null)
            return Failure(
                DiagnosticCodes.ApiNotSupported,
                "This host does not open a file over HTTP; start it with --file (ADR-0030 item 4).",
                StatusCodes.Status501NotImplemented);
        if (folder.OpenAccepted)
            return OpenPending();

        var (path, refused) = await Target(request, folder, ct);
        if (refused is not null)
            return refused;

        var error = await folder.Open(path!, ct);
        return error is null
            ? Results.Json(new DocumentState(Path.GetFileName(path!), null, null, null), ApiJson.Options, statusCode: StatusCodes.Status202Accepted)
            : Failure(error.Code, error.Message, StatusCodes.Status409Conflict);
    }

    // ADR-0030 item 4: the reply to a command, a save or an open after an accepted open (V37).
    private static IResult PersonOnly(string verb)
        => Failure(
            DiagnosticCodes.ApiPersonOnly,
            $"On the desktop only the person {verb} the Document. Your commands go to your fork; ask the person for a review with POST /fork/review (ADR-0223 item 3).",
            StatusCodes.Status409Conflict);

    internal static IResult OpenPending()
        => Failure(
            DiagnosticCodes.ApiOpenPending,
            "This host accepted an open and opens the new file in a next session, so it refuses each command, save and open. Connect again after the start.",
            StatusCodes.Status503ServiceUnavailable);

    // The path in the document folder of the name in the body, or the reply of a refusal.
    private static async Task<(string? Path, IResult? Refused)> Target(HttpRequest request, DocumentFolder folder, CancellationToken ct)
    {
        string? name;
        try
        {
            // Finding E105 of the codebase review of 2026-10-31 (TASK-0132): a repeated member took its
            // last value, as E101 found for the envelopes.
            using var body = await JsonDocument.ParseAsync(request.Body, new JsonDocumentOptions { AllowDuplicateProperties = false }, ct);
            name = body.RootElement.ValueKind == JsonValueKind.Object
                && body.RootElement.TryGetProperty("name", out var field)
                && field.ValueKind == JsonValueKind.String
                    ? field.GetString()
                    : null;
        }
        catch (JsonException ex)
        {
            return (null, ApiErrorEnvelope.BadRequest($"Malformed JSON: {ex.Message}"));
        }
        // A name that is not well-formed UTF-16 gave HTTP 500 until TASK-0099; this is the
        // form of E73 in these routes (finding E80 of the second codebase review of 2026-10-28).
        catch (InvalidOperationException)
        {
            return (null, ApiErrorEnvelope.BadRequest("The field name is not well-formed UTF-16 text."));
        }

        if (name is null)
            return (null, ApiErrorEnvelope.BadRequest("Required field missing: name, a JSON string."));

        var path = folder.Resolve(name, out var refusal);
        return path is null ? (null, ApiErrorEnvelope.BadRequest(refusal!)) : (path, null);
    }

    private static IResult Failure(string code, string message, int status)
        => Results.Json(new ApiErrorEnvelope(new ApiErrorBody(code, message)), ApiJson.Options, statusCode: status);

    // ADR-0071 item 6: the kind of the Document, part or assembly.
    internal sealed record DocumentState(string? Name, string? LengthUnit, long? Version, string? Kind);

    // ADR-0090: the answer of a save, with the list of its warnings, empty when the save gives none.
    internal sealed record SavedState(string? Name, string? LengthUnit, long? Version, string? Kind, IReadOnlyList<SaveWarning> Warnings);

    // ADR-0090: one warning of a save: its code, its message, and the file that it names, or null.
    internal sealed record SaveWarning(string Code, string Message, string? Path);
}
