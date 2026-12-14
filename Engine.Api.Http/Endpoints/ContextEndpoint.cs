using System.Text.Json;
using Engine.Api.Http.Errors;
using Engine.Api.Http.Json;
using Microsoft.AspNetCore.Http;

namespace Engine.Api.Http.Endpoints;

// ADR-0242 items 1 and 2 (phase P23, TASK-0555): the context of the person.
//
//   GET /context   { "context": message or null }, the last message
//   PUT /context   a message; 200 with { "context": message }
//
// The host keeps the last message only, and no history. A PUT replaces it and sends it on the event stream, as the window of the
// host does in its process. The surface has no identity of a client, so an agent can also send a message; the owner took this on
// 2026-12-14 ("Also PUT /context").
internal static class ContextEndpoint
{
    public static IResult Get(EngineHost host) => Results.Json(new ContextAnswer(host.Context), ApiJson.Options);

    public static async Task<IResult> Put(HttpContext context, EngineHost host)
    {
        if (JsonRequest.Refusal(context.Request) is { } refused)
            return refused;

        ContextMessage? message;
        try
        {
            message = await context.Request
                .ReadFromJsonAsync<ContextMessage>(ApiJson.Strict, context.RequestAborted)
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

        if (message is null)
            return ApiErrorEnvelope.BadRequest("Request body is required: a context message.");
        if (host.SetContext(message) is { } refusal)
            return ApiErrorEnvelope.BadRequest(refusal);
        return Results.Json(new ContextAnswer(message), ApiJson.Options);
    }

    // The answer of both routes.
    internal sealed record ContextAnswer(ContextMessage? Context);
}
