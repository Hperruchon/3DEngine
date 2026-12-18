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

// POST /commands handler.
//
// Body shape:
//   {
//     "name": string,                    // required
//     "schemaVersion": integer,          // required
//     "parameters": object,              // required, may be {}
//     "commandId": string?,              // optional UUID; generated if omitted
//     "expectedDocumentVersion": long?   // optional
//   }
//
// Response: HTTP 200 with CommandResult JSON when the engine answers.
// HTTP 4xx only for transport-level problems. See TASK-0007 §3 + §5.
//
// ADR-0223 item 1 (phase P17b, TASK-0533): on a host that sends the commands of an agent to its fork (EngineHost.CommandsToFork,
// the desktop), the command goes to the fork and never to the Document of the person, and the answer is the result of the fork,
// as POST /fork/commands gives it. The fork opens at the first command. Only the accept of the person changes the Document.
internal static class CommandsEndpoint
{
    public static async Task<IResult> Handle(HttpContext context, EngineHost host, DocumentFolder folder)
    {
        // ADR-0030 item 4: after an accepted open, no command changes the old document (V37).
        if (folder.OpenAccepted)
            return DocumentEndpoint.OpenPending();

        // Finding E17 of the codebase review of 2026-09-30 (R-0028, TASK-0321): HTTP 415 has the envelope. Part 3 (TASK-0481):
        // an unknown charset too.
        if (JsonRequest.Refusal(context.Request) is { } refused)
            return refused;

        CommandRequest? body;
        try
        {
            body = await context.Request
                .ReadFromJsonAsync<CommandRequest>(ApiJson.Options, context.RequestAborted)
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

        if (body.SchemaVersion is null)
            return ApiErrorEnvelope.BadRequest("Required field missing: schemaVersion.");

        var commandId = body.CommandId ?? Guid.NewGuid();

        // Per ADR-0016: find the handler, bind, then let the handler build its
        // command. No command name appears in this file.
        if (!host.CommandRegistry.TryFind(body.Name, body.SchemaVersion.Value, out var handler))
        {
            // ADR-0204 item 5 (TASK-0507, finding E6 (c)): the name goes through the bus, so the refusal takes a Seq and each
            // subscriber gets the event command.rejected. Until TASK-0507 this file made the refusal with no event, because
            // Command is abstract and TASK-0007 refused a sentinel type of Command.
            if (host.CommandsToFork)
            {
                var (refusedOnFork, code) = await host.Fork!
                    .RefuseUnknown(body.Name, body.SchemaVersion.Value, commandId, context.RequestAborted)
                    .ConfigureAwait(false);
                return code is null ? Results.Json(refusedOnFork, ApiJson.Options) : AgentForkEndpoint.Refused(code);
            }

            var unknown = await host.Session
                .RefuseUnknown(body.Name, body.SchemaVersion.Value, commandId, context.RequestAborted)
                .ConfigureAwait(false);
            return Results.Json(unknown, ApiJson.Options);
        }

        var bound = ParameterBinder.Bind(
            handler.Parameters,
            JsonParameters.AsRaw(body.Parameters));

        if (!bound.IsSuccess)
            return ApiErrorEnvelope.BadRequest(bound.FirstMessage);

        var command = handler.Create(
            new CommandInput(bound.Values!, commandId, body.ExpectedDocumentVersion));

        if (host.CommandsToFork)
        {
            var text = new ProposedCommand(
                handler.CommandName,
                handler.SchemaVersion,
                body.Parameters ?? new Dictionary<string, JsonElement>(StringComparer.Ordinal),
                commandId,
                body.ExpectedDocumentVersion);
            var (forked, code) = await host.Fork!.Apply(text, command, context.RequestAborted, open: true).ConfigureAwait(false);
            return code is null ? Results.Json(forked, ApiJson.Options) : AgentForkEndpoint.Refused(code);
        }

        var result = await host.Session
            .Apply(command, context.RequestAborted)
            .ConfigureAwait(false);

        return Results.Json(result, ApiJson.Options);
    }

    // Finding E16 of the codebase review of 2026-09-30 (TASK-0115): a member that the envelope
    // does not name, for example a typing error in expectedDocumentVersion, is refused with
    // HTTP 400, as the binder refuses an unknown parameter.
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    internal sealed record CommandRequest(
        string? Name,
        int? SchemaVersion,
        Dictionary<string, JsonElement>? Parameters,
        Guid? CommandId,
        long? ExpectedDocumentVersion);
}
