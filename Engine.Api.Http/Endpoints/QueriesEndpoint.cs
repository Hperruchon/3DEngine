using System.Text.Json;
using System.Text.Json.Serialization;
using Engine.Api.Http.Errors;
using Engine.Api.Http.Json;
using Engine.Contracts;
using Engine.Contracts.Handlers;
using Engine.Core;
using Engine.Core.Hosting;
using Engine.Core.Queries;
using Microsoft.AspNetCore.Http;

namespace Engine.Api.Http.Endpoints;

// POST /queries handler.
//
// Body shape:
//   {
//     "name": string,           // required
//     "schemaVersion": integer, // required
//     "parameters": object      // required, may be {}
//   }
//
// Response: HTTP 200 with QueryResult JSON when the engine answers.
// HTTP 4xx only for transport-level problems.
//
// ADR-0223 item 2 (phase P17b, TASK-0533): on a host that sends the commands of an agent to its fork (the desktop), a query reads
// the fork while one is open, so the agent reads the result of its own commands. With no fork it reads the Document of the person.
internal static class QueriesEndpoint
{
    public static async Task<IResult> Handle(HttpContext context, EngineHost host)
    {
        // Finding E17 of the codebase review of 2026-09-30 (R-0028, TASK-0321): HTTP 415 has the envelope. Part 3 (TASK-0481):
        // an unknown charset too.
        if (JsonRequest.Refusal(context.Request) is { } refused)
            return refused;

        QueryRequest? body;
        try
        {
            body = await context.Request
                .ReadFromJsonAsync<QueryRequest>(ApiJson.Options, context.RequestAborted)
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

        // Per ADR-0016: same three steps as CommandsEndpoint.
        if (!host.QueryRegistry.TryFind(body.Name, body.SchemaVersion.Value, out var handler))
        {
            // Unknown query — surface the existing E-QRY-UNKNOWN diagnostic.
            var version = await host.Session
                .Read((document, _) => document.Version, context.RequestAborted)
                .ConfigureAwait(false);
            var unknown = new QueryResult<object>(
                QueryName: body.Name,
                AsOfDocumentVersion: version,
                Result: null,
                Diagnostics: Array.Empty<Diagnostic>(),
                Error: new ErrorDetail(
                    DiagnosticCodes.QueryUnknown,
                    $"No handler registered for query '{body.Name}'@{body.SchemaVersion}."),
                DurationMs: 0);
            return Results.Json(unknown, ApiJson.Options);
        }

        var bound = ParameterBinder.Bind(
            handler.Parameters,
            JsonParameters.AsRaw(body.Parameters));

        if (!bound.IsSuccess)
            return ApiErrorEnvelope.BadRequest(bound.FirstMessage);

        var query = handler.Create(new QueryInput(bound.Values!, Guid.NewGuid()));

        // Each result is held as an object and written with its fields, so a new
        // query needs no change here (ADR-0018 item 7, TASK-0028). Until TASK-0028
        // the surface read each result as an Aabb.
        if (host.CommandsToFork)
        {
            var (forked, code) = await host.Fork!.Query(query, context.RequestAborted).ConfigureAwait(false);
            if (code != DiagnosticCodes.ApiForkNotFound)
                return code is null ? Results.Json(forked, ApiJson.Options) : AgentForkEndpoint.Refused(code);
        }

        var result = await host.Session
            .Query<object>(query, context.RequestAborted)
            .ConfigureAwait(false);

        return Results.Json(result, ApiJson.Options);
    }

    // Finding E16 of the codebase review of 2026-09-30 (TASK-0115): a member that the envelope
    // does not name, for example a typing error in expectedDocumentVersion, is refused with
    // HTTP 400, as the binder refuses an unknown parameter.
    [JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
    internal sealed record QueryRequest(
        string? Name,
        int? SchemaVersion,
        Dictionary<string, JsonElement>? Parameters);
}
