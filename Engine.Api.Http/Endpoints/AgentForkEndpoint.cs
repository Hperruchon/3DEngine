using System.Text.Json;
using System.Text.Json.Serialization;
using Engine.Api.Http.Errors;
using Engine.Api.Http.Json;
using Engine.Contracts;
using Engine.Contracts.Handlers;
using Engine.Core;
using Engine.Core.Hosting;
using Engine.Core.Proposing;
using Microsoft.AspNetCore.Http;

namespace Engine.Api.Http.Endpoints;

// ADR-0220 item 1 (phase P27, TASK-0529): the routes of the fork of an agent. POST /fork opens the fork, GET /fork gives its state,
// DELETE /fork closes it. POST /fork/commands and POST /fork/queries take the bodies of POST /commands and POST /queries, and
// apply them to the fork, never to the Document of the person. POST /fork/review adds the commands of the fork to the queue as
// one proposal. No route accepts: only the person in the window does. A host with no factory of backends has
// no fork, and each route gives HTTP 501 with E-API-NOT-SUPPORTED.
internal static class AgentForkEndpoint
{
    public static async Task<IResult> Open(HttpContext context, EngineHost host, DocumentFolder folder)
    {
        if (host.Fork is not { } fork)
            return NotSupported();
        if (folder.OpenAccepted)
            return DocumentEndpoint.OpenPending();

        var (state, created) = await fork.Open(context.RequestAborted).ConfigureAwait(false);
        if (state.Error is { } error)
            return Failure(error.Code, error.Message, StatusCodes.Status500InternalServerError);
        if (created)
            context.Response.Headers.Location = "/fork";
        return Results.Json(state, ApiJson.Options, statusCode: created ? StatusCodes.Status201Created : StatusCodes.Status200OK);
    }

    public static async Task<IResult> Get(HttpContext context, EngineHost host)
    {
        if (host.Fork is not { } fork)
            return NotSupported();
        var state = await fork.State(context.RequestAborted).ConfigureAwait(false);
        return state is null ? NotFound() : Results.Json(state, ApiJson.Options);
    }

    public static async Task<IResult> Close(HttpContext context, EngineHost host)
    {
        if (host.Fork is not { } fork)
            return NotSupported();
        return await fork.Close(context.RequestAborted).ConfigureAwait(false) ? Results.NoContent() : NotFound();
    }

    // Item 4: the body of POST /commands. The surface checks it as a proposal checks each envelope (ProposalsEndpoint.Build), so
    // the review gives the commands that the fork applied. The bus refuses an Undo and a Redo on the fork (AgentFork.Apply).
    public static async Task<IResult> Command(HttpContext context, EngineHost host)
    {
        if (host.Fork is not { } fork)
            return NotSupported();
        if (JsonRequest.Refusal(context.Request) is { } refused)
            return refused;

        JsonElement body;
        try
        {
            body = await context.Request.ReadFromJsonAsync<JsonElement>(ApiJson.Options, context.RequestAborted).ConfigureAwait(false);
        }
        catch (JsonException ex)
        {
            return ApiErrorEnvelope.BadRequest(JsonRequest.Malformed("Malformed JSON", ex));
        }
        catch (InvalidOperationException)
        {
            return ApiErrorEnvelope.BadRequest("The body holds text that is not well-formed UTF-16.");
        }

        var (built, refusal) = ProposalsEndpoint.Build(host, body);
        if (refusal is not null)
            return ApiErrorEnvelope.BadRequest(refusal);
        var (text, command) = built!.Value;

        var (result, code) = await fork.Apply(text, command, context.RequestAborted).ConfigureAwait(false);
        return code is null ? Results.Json(result, ApiJson.Options) : Refused(code);
    }

    // Item 4: the body of POST /queries, on the fork.
    public static async Task<IResult> Query(HttpContext context, EngineHost host)
    {
        if (host.Fork is not { } fork)
            return NotSupported();
        if (JsonRequest.Refusal(context.Request) is { } refused)
            return refused;

        QueriesEndpoint.QueryRequest? body;
        try
        {
            body = await context.Request
                .ReadFromJsonAsync<QueriesEndpoint.QueryRequest>(ApiJson.Options, context.RequestAborted)
                .ConfigureAwait(false);
        }
        catch (JsonException ex)
        {
            return ApiErrorEnvelope.BadRequest(JsonRequest.Malformed("Malformed JSON", ex));
        }

        if (body is null)
            return ApiErrorEnvelope.BadRequest("Request body is required.");
        if (string.IsNullOrEmpty(body.Name))
            return ApiErrorEnvelope.BadRequest("Required field missing: name.");
        if (body.SchemaVersion is not { } version)
            return ApiErrorEnvelope.BadRequest("Required field missing: schemaVersion.");
        if (!host.QueryRegistry.TryFind(body.Name, version, out var handler))
            return Failure(DiagnosticCodes.QueryUnknown, $"No handler registered for query '{body.Name}'@{version}.", StatusCodes.Status400BadRequest);

        var bound = ParameterBinder.Bind(handler.Parameters, JsonParameters.AsRaw(body.Parameters));
        if (!bound.IsSuccess)
            return ApiErrorEnvelope.BadRequest(bound.FirstMessage);

        var (result, code) = await fork.Query(handler.Create(new QueryInput(bound.Values!, Guid.NewGuid())), context.RequestAborted).ConfigureAwait(false);
        return code is null ? Results.Json(result, ApiJson.Options) : Refused(code);
    }

    // Item 5: the agent asks the person for a review, with a summary as for a proposal. ADR-0248 item 1 (TASK-0562): and with
    // the targets of a proposal, with the same checks against the Document of the person.
    public static async Task<IResult> Review(HttpContext context, EngineHost host, DocumentFolder folder)
    {
        if (host.Fork is not { } fork)
            return NotSupported();
        if (folder.OpenAccepted)
            return DocumentEndpoint.OpenPending();
        if (JsonRequest.Refusal(context.Request) is { } refused)
            return refused;

        ReviewRequest? body;
        try
        {
            body = await context.Request.ReadFromJsonAsync<ReviewRequest>(ApiJson.Options, context.RequestAborted).ConfigureAwait(false);
        }
        catch (JsonException ex)
        {
            return ApiErrorEnvelope.BadRequest(JsonRequest.Malformed("Malformed JSON", ex));
        }
        catch (InvalidOperationException)
        {
            return ApiErrorEnvelope.BadRequest("The body holds text that is not well-formed UTF-16.");
        }

        if (body is null || string.IsNullOrEmpty(body.Summary))
            return ApiErrorEnvelope.BadRequest("Required field missing: summary, a JSON string of 1 to 120 characters.");
        if (body.Summary.Length > Proposals.MostSummary)
            return ApiErrorEnvelope.BadRequest($"The summary has {body.Summary.Length} characters; the limit is {Proposals.MostSummary}.");
        if (body.Summary.Any(char.IsControl))
            return ApiErrorEnvelope.BadRequest("The summary holds a control character; the window shows it on one line.");

        var targets = new List<SelectionPath>();
        if (body.Targets is { } paths)
        {
            if (paths.Count is 0 or > Proposals.MostTargets)
                return ApiErrorEnvelope.BadRequest($"The review has {paths.Count} targets; a review with targets has from 1 to {Proposals.MostTargets}.");
            for (var i = 0; i < paths.Count; i++)
            {
                var (path, refusal) = ProposalsEndpoint.Target(paths[i]);
                if (refusal is not null)
                    return ProposalsEndpoint.Refused("targets", i, refusal);
                targets.Add(path!);
            }

            for (var i = 0; i < targets.Count; i++)
            {
                if (await ProposalsEndpoint.Missing(host, targets[i], context.RequestAborted).ConfigureAwait(false) is { } missing)
                    return ProposalsEndpoint.Refused("targets", i, missing);
            }
        }

        var (proposal, code) = await fork.AskReview(body.Summary, targets, context.RequestAborted).ConfigureAwait(false);
        if (code == DiagnosticCodes.ApiBadRequest)
            return ApiErrorEnvelope.BadRequest("The fork holds no command, so it has nothing to review.");
        if (code is not null)
            return Refused(code);
        if (proposal is null)
            return Failure(
                DiagnosticCodes.ApiProposalQueueFull,
                $"The queue holds {Proposals.MostOpen} open proposals. Wait for the person, or withdraw a proposal.",
                StatusCodes.Status409Conflict);

        context.Response.Headers.Location = $"/proposals/{proposal.Id}";
        return Results.Json(proposal, ApiJson.Options, statusCode: StatusCodes.Status201Created);
    }

    // ADR-0223 item 1: also for POST /commands and POST /queries on the desktop.
    internal static IResult Refused(string code) => code switch
    {
        DiagnosticCodes.ApiForkNotFound => NotFound(),
        DiagnosticCodes.ApiForkInReview => Failure(code, "The fork is in review: the person decides its proposal now, so the fork takes no command. Read the proposal, or withdraw it.", StatusCodes.Status409Conflict),
        DiagnosticCodes.ApiForkFull => Failure(code, $"The fork holds {AgentFork.MostCommands} commands, the limit. Ask for a review, or close the fork.", StatusCodes.Status409Conflict),
        _ => Failure(code, "The fork could not replay the log of the Document. Read GET /fork for the cause, then close the fork and open a new one.", StatusCodes.Status500InternalServerError),
    };

    private static IResult NotFound()
        => Failure(DiagnosticCodes.ApiForkNotFound, "No fork is open. Open one with POST /fork.", StatusCodes.Status404NotFound);

    private static IResult NotSupported()
        => Failure(
            DiagnosticCodes.ApiNotSupported,
            "This host makes no fork of the Document, so it gives an agent no fork (ADR-0220 item 1).",
            StatusCodes.Status501NotImplemented);

    private static IResult Failure(string code, string message, int status)
        => Results.Json(new ApiErrorEnvelope(new ApiErrorBody(code, message)), ApiJson.Options, statusCode: status);

    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    internal sealed record ReviewRequest(string? Summary, List<JsonElement>? Targets = null);
}
