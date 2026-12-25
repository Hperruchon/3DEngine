using System.Text.Json;
using System.Text.Json.Serialization;
using Design.Api.Http.Errors;
using Design.Api.Http.Json;
using Design.Contracts;
using Design.Contracts.Handlers;
using Design.Core;
using Design.Core.Hosting;
using Design.Core.Proposing;
using Microsoft.AspNetCore.Http;

namespace Design.Api.Http.Endpoints;

// ADR-0092 item 2 (TASK-0326): the routes of the proposals of an agent.
//
//   POST   /proposals       { "summary": string, "commands": [envelope, ...], "targets": [path, ...] }  201 with the proposal
//   GET    /proposals       the open proposals, the oldest first
//   GET    /proposals/{id}  one open or kept proposal
//   DELETE /proposals/{id}  withdraws an open proposal
//   GET    /proposals/{id}/preview  the preview of the proposal on a fork of the Document (ADR-0185, TASK-0456)
//
// An envelope is the body of POST /commands. The post checks each envelope as POST /commands does: a known name and version,
// and parameters that bind. Nothing enters the log at the post. No route accepts or rejects: only the person in the window
// does, so an agent cannot accept its own proposal.
internal static class ProposalsEndpoint
{
    public static async Task<IResult> Post(HttpContext context, DesignHost host, DocumentFolder folder)
    {
        // ADR-0030 item 4: after an accepted open, the old document takes no proposal, as it takes no command.
        if (folder.OpenAccepted)
            return DocumentEndpoint.OpenPending();

        // Finding E17 of the codebase review of 2026-09-30, part 3 (R-0028, TASK-0481): an unknown charset gets HTTP 415.
        if (JsonRequest.Refusal(context.Request) is { } refused)
            return refused;

        ProposalRequest? body;
        try
        {
            body = await context.Request
                .ReadFromJsonAsync<ProposalRequest>(ApiJson.Options, context.RequestAborted)
                .ConfigureAwait(false);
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

        // Item 2: the summary is required and has at most 120 characters. The window shows it on one line, so it has no
        // control character.
        if (string.IsNullOrEmpty(body.Summary))
            return ApiErrorEnvelope.BadRequest("Required field missing: summary, a JSON string of 1 to 120 characters.");
        if (body.Summary.Length > Proposals.MostSummary)
            return ApiErrorEnvelope.BadRequest($"The summary has {body.Summary.Length} characters; the limit is {Proposals.MostSummary}.");
        if (body.Summary.Any(char.IsControl))
            return ApiErrorEnvelope.BadRequest("The summary holds a control character; the window shows it on one line.");

        // ADR-0242 item 3 (phase P23, TASK-0555): the targets, each with the form of the path of a selection. A proposal with
        // targets can have no command: it is a question.
        var targets = new List<SelectionPath>();
        if (body.Targets is { } paths)
        {
            if (paths.Count is 0 or > Proposals.MostTargets)
                return ApiErrorEnvelope.BadRequest($"The proposal has {paths.Count} targets; a proposal with targets has from 1 to {Proposals.MostTargets}.");
            for (var i = 0; i < paths.Count; i++)
            {
                var (path, refusal) = Target(paths[i]);
                if (refusal is not null)
                    return Refused("targets", i, refusal);
                targets.Add(path!);
            }
        }

        if (body.Commands is not { } envelopes)
            return ApiErrorEnvelope.BadRequest("Required field missing: commands, a JSON array of 1 to 16 envelopes, or of 0 to 16 with targets.");
        var least = targets.Count > 0 ? 0 : 1;
        if (envelopes.Count < least || envelopes.Count > Proposals.MostCommands)
            return ApiErrorEnvelope.BadRequest($"The proposal has {envelopes.Count} envelopes; a proposal has from {least} to {Proposals.MostCommands}{(least == 1 ? ", or from 0 with targets" : "")}.");

        // Finding E198 of the codebase review of 2026-11-09 (b) (TASK-0331): a command identifier that an earlier envelope of
        // the proposal holds is refused. Until TASK-0331 the bus gave the cached result of the first one for the second one,
        // and the proposal counted two applied commands for one step of undo.
        var commands = new List<(ProposedCommand, Command)>(envelopes.Count);
        var first = new Dictionary<Guid, int>();
        for (var i = 0; i < envelopes.Count; i++)
        {
            var (built, refusal) = Build(host, envelopes[i]);
            if (refusal is not null)
                return Refused("commands", i, refusal);
            var commandId = built!.Value.Item1.CommandId;
            if (!first.TryAdd(commandId, i))
                return Refused("commands", i, $"The commandId {commandId} is the commandId of commands[{first[commandId]}]; each command of a proposal has its own identifier.");
            commands.Add(built.Value);
        }

        // ADR-0242 item 3: each target names a live body, and a face and an edge that GetFaces of the body gives now.
        for (var i = 0; i < targets.Count; i++)
        {
            if (await Missing(host, targets[i], context.RequestAborted).ConfigureAwait(false) is { } missing)
                return Refused("targets", i, missing);
        }

        // Item 4: the proposal keeps the version of the Document at the post. It enters the queue inside the read, so each
        // later commit marks it (Proposals.OnEvent). The function of the read takes only the lock of the queue. ADR-0185
        // item 3: the queue copies the log there for the first preview.
        var summary = body.Summary;
        var added = await host.Session
            .Read((document, _) => host.Proposals.Add(summary, commands, document, targets), context.RequestAborted)
            .ConfigureAwait(false);
        if (added is null)
            return Failure(
                DiagnosticCodes.ApiProposalQueueFull,
                $"The queue holds {Proposals.MostOpen} open proposals. Wait for the person, or withdraw a proposal.",
                StatusCodes.Status409Conflict);

        context.Response.Headers.Location = $"/proposals/{added.Id}";
        return Results.Json(added, ApiJson.Options, statusCode: StatusCodes.Status201Created);
    }

    public static IResult List(DesignHost host) => Results.Json(host.Proposals.Waiting(), ApiJson.Options);

    public static IResult Get(string id, DesignHost host)
        => Guid.TryParse(id, out var key) && host.Proposals.Find(key) is { } proposal
            ? Results.Json(proposal, ApiJson.Options)
            : NotFound(id);

    // ADR-0185 item 3 (TASK-0456): the preview of an open or kept proposal. The route waits for a preview of the version of the
    // Document at the request, or for the last preview of a closed proposal. A host with no backend for a fork gives HTTP 501.
    // TASK-0461 (finding E240 of the codebase review of 2026-11-23): a proposal that leaves the queue while the request waits
    // gives HTTP 404, and a stop of the host gives HTTP 503 with E-API-HOST-STOPPED. Until TASK-0461 both escaped the route
    // as an exception with no error envelope.
    public static async Task<IResult> Preview(string id, DesignHost host, HttpContext context)
    {
        if (!host.Proposals.MakesPreviews)
            return Failure(
                DiagnosticCodes.ApiNotSupported,
                "This host makes no fork of the Document, so it gives no preview of a proposal (ADR-0185 item 3).",
                StatusCodes.Status501NotImplemented);
        if (!Guid.TryParse(id, out var key))
            return NotFound(id);
        ProposalPreview? preview;
        try
        {
            preview = await host.Proposals.Preview(key, context.RequestAborted).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!context.RequestAborted.IsCancellationRequested)
        {
            return Failure(
                DiagnosticCodes.ApiHostStopped,
                $"The host stopped while the request waited for the preview of the proposal {key}.",
                StatusCodes.Status503ServiceUnavailable);
        }

        return preview is null ? NotFound(id) : Results.Json(preview, ApiJson.Options);
    }

    public static IResult Withdraw(string id, DesignHost host)
    {
        if (!Guid.TryParse(id, out var key))
            return NotFound(id);
        var (withdrawn, state) = host.Proposals.Withdraw(key);
        if (state is null)
            return NotFound(id);
        // Finding E199 of the codebase review of 2026-11-09 (b) (TASK-0331): the refusal names the state of the proposal. Until
        // TASK-0331 the text of a proposal that applies said that it was closed.
        return withdrawn is null
            ? Failure(
                DiagnosticCodes.ApiProposalClosed,
                state == ProposalStates.Applying
                    ? $"The proposal {key} is not open: its state is applying, because the person accepted it and its commands apply now. Read it with GET /proposals/{key}."
                    : $"The proposal {key} is not open: its state is {state}. Read it with GET /proposals/{key}.",
                StatusCodes.Status409Conflict)
            : Results.Json(withdrawn, ApiJson.Options);
    }

    // One envelope as POST /commands checks it: the envelope, its handler, and the bind of its parameters (ADR-0016). The
    // handler builds the command at the post, so an accept applies the command that the post checked.
    internal static ((ProposedCommand, Command)? Built, string? Refusal) Build(DesignHost host, JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object)
            return (null, "The envelope is not a JSON object.");

        CommandsEndpoint.CommandRequest? envelope;
        try
        {
            envelope = element.Deserialize<CommandsEndpoint.CommandRequest>(ApiJson.Options);
        }
        catch (JsonException ex)
        {
            return (null, JsonRequest.Malformed("Malformed envelope", ex));
        }
        catch (InvalidOperationException)
        {
            return (null, "The envelope holds text that is not well-formed UTF-16.");
        }

        if (envelope is null)
            return (null, "The envelope is null.");
        if (string.IsNullOrEmpty(envelope.Name))
            return (null, "Required field missing: name.");
        if (envelope.SchemaVersion is not { } version)
            return (null, "Required field missing: schemaVersion.");
        if (!host.CommandRegistry.TryFind(envelope.Name, version, out var handler))
            return (null, $"No handler registered for command '{envelope.Name}'@{version}.");

        var bound = ParameterBinder.Bind(handler.Parameters, JsonParameters.AsRaw(envelope.Parameters));
        if (!bound.IsSuccess)
            return (null, bound.FirstMessage);

        var commandId = envelope.CommandId ?? Guid.NewGuid();
        var command = handler.Create(new CommandInput(bound.Values!, commandId, envelope.ExpectedDocumentVersion));
        var parameters = envelope.Parameters ?? new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        return ((new ProposedCommand(handler.CommandName, handler.SchemaVersion, parameters, commandId, envelope.ExpectedDocumentVersion), command), null);
    }

    // ADR-0242 item 3: one target, with the checks of its form; a member that the path does not name is refused.
    internal static (SelectionPath? Path, string? Refusal) Target(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object)
            return (null, "The target is not a JSON object.");
        SelectionPath? path;
        try
        {
            path = element.Deserialize<SelectionPath>(ApiJson.Strict);
        }
        catch (JsonException ex)
        {
            return (null, JsonRequest.Malformed("Malformed target", ex));
        }
        catch (InvalidOperationException)
        {
            return (null, "The target holds text that is not well-formed UTF-16.");
        }

        return path is null ? (null, "The target is null.") : PersonContext.PathRefusal(path) is { } refusal ? (null, refusal) : (path, null);
    }

    // ADR-0242 item 3: the refusal of a target whose body is not live, or whose face or edge GetFaces of the body does not give
    // now, or null. A target with no face and no edge needs only a live body, so a mesh body can be a target.
    // ADR-0248 item 1 (TASK-0562): the review of a fork checks its targets with the same rule.
    internal static async Task<string?> Missing(DesignHost host, SelectionPath target, CancellationToken ct)
    {
        if (target.Face is null && target.Edge is null)
        {
            var live = await host.Session.Read((document, _) => document.Bodies.Any(body => body.Handle.Id == target.BodyId), ct).ConfigureAwait(false);
            return live ? null : $"No live body with id '{target.BodyId}' exists in the Document.";
        }

        var result = await host.Session.Query<Design.Core.Queries.FacesInfo>(new Design.Core.Queries.GetFacesQuery { QueryId = Guid.NewGuid(), BodyId = target.BodyId }, ct).ConfigureAwait(false);
        if (result.Error is { } error)
            return $"{error.Code}: {error.Message}";
        var faces = result.Result!;
        if (target.Face is { } face && !faces.Faces.Any(entry => entry.Reference == face))
            return $"The body '{target.BodyId}' has no face ({face.FeatureId}, {face.Element}{(face.ItemId is { } item ? $", {item}" : "")}) now.";
        if (target.Edge is { } edge && !faces.Edges.Any(entry => (entry.First == edge.First && entry.Second == edge.Second) || (entry.First == edge.Second && entry.Second == edge.First)))
            return $"The body '{target.BodyId}' has no edge between the two faces now.";
        return null;
    }

    // Item 2: a refused envelope gives HTTP 400 with E-API-BAD-REQUEST and the index of the envelope. ADR-0242 item 3: a refused
    // target too, with the index of the target.
    internal static IResult Refused(string list, int index, string message)
        => Results.Json(
            new ProposalErrorEnvelope(new ProposalErrorBody(DiagnosticCodes.ApiBadRequest, $"{list}[{index}]: {message}", index)),
            ApiJson.Options,
            statusCode: StatusCodes.Status400BadRequest);

    private static IResult NotFound(string id)
        => Failure(DiagnosticCodes.ApiProposalNotFound, $"No open or kept proposal has the identifier '{id}'.", StatusCodes.Status404NotFound);

    private static IResult Failure(string code, string message, int status)
        => Results.Json(new ApiErrorEnvelope(new ApiErrorBody(code, message)), ApiJson.Options, statusCode: status);

    // A member that the body does not name is refused, as CommandRequest refuses one (finding E16).
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    internal sealed record ProposalRequest(string? Summary, List<JsonElement>? Commands, List<JsonElement>? Targets = null);

    // The error of a refused envelope: the envelope of ApiErrorEnvelope with the index of the envelope.
    internal sealed record ProposalErrorEnvelope(ProposalErrorBody Error);

    internal sealed record ProposalErrorBody(string Code, string Message, int Index);
}
