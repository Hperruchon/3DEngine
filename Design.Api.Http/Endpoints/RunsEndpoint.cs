using System.Text.Json;
using System.Text.Json.Serialization;
using Design.Api.Http.Errors;
using Design.Api.Http.Json;
using Design.Contracts;
using Design.Contracts.Handlers;
using Design.Core;
using Design.Core.Analysis;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Microsoft.AspNetCore.Http;

namespace Design.Api.Http.Endpoints;

// ADR-0605 item 8 (row B2.2, TASK-1206): the routes of a long calculation.
//
//   POST   /runs       { "query": string, "schemaVersion": integer, "parameters": object }  201 with the run
//   GET    /runs/{id}  the state, the percent, the partial answer and the result
//   DELETE /runs/{id}  stops the run, and gives its state
//
// A query is outside the log, and so is a run: nothing here changes the Document. On a host that sends the commands of an agent to its
// fork (the desktop), a run reads the fork while one is open, as POST /queries does, and no file keeps the result of a fork.
internal static class RunsEndpoint
{
    public static async Task<IResult> Start(HttpContext context, DesignHost host, DocumentFolder folder)
    {
        // ADR-0030 item 4: after an accepted open, the session of the old document ends.
        if (folder.OpenAccepted)
            return DocumentEndpoint.OpenPending();
        if (JsonRequest.Refusal(context.Request) is { } refused)
            return refused;

        RunRequest? body;
        try
        {
            body = await context.Request.ReadFromJsonAsync<RunRequest>(ApiJson.Options, context.RequestAborted).ConfigureAwait(false);
        }
        catch (JsonException ex)
        {
            return ApiErrorEnvelope.BadRequest(JsonRequest.Malformed("Malformed JSON", ex));
        }
        catch (InvalidOperationException)
        {
            return ApiErrorEnvelope.BadRequest("The body holds text that is not well-formed UTF-16.");
        }

        if (body is null)
            return ApiErrorEnvelope.BadRequest("Request body is required.");
        if (string.IsNullOrEmpty(body.Query))
            return ApiErrorEnvelope.BadRequest("Required field missing: query.");
        if (body.SchemaVersion is not { } version)
            return ApiErrorEnvelope.BadRequest("Required field missing: schemaVersion.");
        if (!host.QueryRegistry.TryFind(body.Query, version, out var handler))
            return Failure(new ErrorDetail(DiagnosticCodes.QueryUnknown, $"No handler registered for query '{body.Query}'@{version}."), StatusCodes.Status400BadRequest);

        var bound = ParameterBinder.Bind(handler.Parameters, JsonParameters.AsRaw(body.Parameters));
        if (!bound.IsSuccess)
            return ApiErrorEnvelope.BadRequest(bound.FirstMessage);
        var query = handler.Create(new QueryInput(bound.Values!, Guid.NewGuid()));

        var runs = host.Session.Runs;
        CalculationRun? run = null;
        ErrorDetail? refusal = null;
        if (host.CommandsToFork)
            (run, refusal) = await runs.Start(host.Fork!.StartOf, store: null, query, context.RequestAborted).ConfigureAwait(false);
        if (!host.CommandsToFork || refusal?.Code == DiagnosticCodes.ApiForkNotFound)
            (run, refusal) = await runs.Start(host.Session, query, context.RequestAborted).ConfigureAwait(false);

        if (run is null)
        {
            return refusal!.Code switch
            {
                DiagnosticCodes.ApiForkFailed => AgentForkEndpoint.Refused(refusal.Code),
                DiagnosticCodes.RunQuery => Failure(refusal, StatusCodes.Status400BadRequest),
                DiagnosticCodes.RunFailed => Failure(refusal, StatusCodes.Status500InternalServerError),
                _ => Failure(refusal, StatusCodes.Status409Conflict),
            };
        }

        context.Response.Headers.Location = $"/runs/{run.Id}";
        return Results.Json(View(run), ApiJson.Options, statusCode: StatusCodes.Status201Created);
    }

    public static async Task<IResult> Get(string id, HttpContext context, DesignHost host)
        => Guid.TryParse(id, out var known) && await host.Session.Runs.Get(known, context.RequestAborted).ConfigureAwait(false) is { } run
            ? Results.Json(View(run), ApiJson.Options)
            : NotFound(id);

    public static IResult Stop(string id, DesignHost host)
        => Guid.TryParse(id, out var known) && host.Session.Runs.Stop(known) is { } run ? Results.Json(View(run), ApiJson.Options) : NotFound(id);

    private static IResult NotFound(string id)
        => Failure(
            new ErrorDetail(DiagnosticCodes.RunNotFound, $"No run has the identifier '{id}'. The host keeps the last {CalculationRunner.MostEnded} runs that ended."),
            StatusCodes.Status404NotFound);

    private static IResult Failure(ErrorDetail error, int status)
        => Results.Json(new ApiErrorEnvelope(new ApiErrorBody(error.Code, error.Message)), ApiJson.Options, statusCode: status);

    // The partial answer and the result have the members of the file of the store, so a hand and an agent read one form.
    private static RunView View(CalculationRun run)
        => new(
            run.Id,
            run.Query,
            run.State.ToString().ToLowerInvariant(),
            run.Percent,
            run.Version,
            run.Stale,
            run.Word,
            run.Saved,
            run.NotSaved,
            run.Partial is { } partial ? JsonElement.Parse(ResultText.OfPartial(partial)) : null,
            run.Result is { } result ? JsonElement.Parse(ResultText.Of(result)) : null,
            run.Error);

    private sealed record RunView(
        Guid Id,
        string Query,
        string State,
        double Percent,
        long AsOfDocumentVersion,
        bool? Stale,
        string? Verdict,
        bool? Saved,
        string? NotSaved,
        JsonElement? Partial,
        JsonElement? Result,
        ErrorDetail? Error);

    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    internal sealed record RunRequest(string? Query, int? SchemaVersion, Dictionary<string, JsonElement>? Parameters);
}
