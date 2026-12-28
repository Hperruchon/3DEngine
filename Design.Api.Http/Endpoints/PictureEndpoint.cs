using System.Globalization;
using Design.Api.Http.Errors;
using Design.Api.Http.Json;
using Design.Core;
using Microsoft.AspNetCore.Http;

namespace Design.Api.Http.Endpoints;

// Row B16.12 (TASK-1763): GET /picture?view=current|front|top|right|iso&width=800&height=600&proposal=<id>, each one optional. The answer is a PNG file
// of the 3D view only, with the bodies of the proposal in amber. A picture with less than the request is a refusal, never a picture.
internal static class PictureEndpoint
{
    public const int LeastWidth = 256, MostWidth = 1600, LeastHeight = 192, MostHeight = 1200;

    private static readonly string[] Names = ["view", "width", "height", "proposal"];

    public static async Task<IResult> Get(HttpContext context, DesignHost host)
    {
        var query = context.Request.Query;
        if (query.Keys.FirstOrDefault(key => !Names.Contains(key, StringComparer.OrdinalIgnoreCase)) is { } unknown)
            return Bad($"'{unknown}' is not a parameter of a picture. The parameters are {string.Join(", ", Names)}.");
        if (query.FirstOrDefault(pair => pair.Value.Count > 1).Key is { } twice)
            return Bad($"The parameter '{twice}' stands more than one time.");
        var view = PictureView.Current;
        // The parser alone also takes a number and a list of names.
        if (query["view"] is [{ } name] && (!Enum.GetNames<PictureView>().Contains(name, StringComparer.OrdinalIgnoreCase) || !Enum.TryParse(name, ignoreCase: true, out view)))
            return Bad($"'{name}' is not a view. The views are current, front, top, right and iso.");
        if (Size(query["width"], 800, LeastWidth, MostWidth) is not { } width)
            return Bad($"The width is a whole number from {LeastWidth} to {MostWidth} pixels.");
        if (Size(query["height"], 600, LeastHeight, MostHeight) is not { } height)
            return Bad($"The height is a whole number from {LeastHeight} to {MostHeight} pixels.");

        if (!host.Pictures.Draws)
            return Failure(DiagnosticCodes.ApiNotSupported, "This host has no window, so it draws no picture.", StatusCodes.Status501NotImplemented);

        Guid? proposal = null;
        try
        {
            if (query["proposal"] is [{ } id])
            {
                if (!host.Proposals.MakesPreviews)
                    return Failure(DiagnosticCodes.ApiNotSupported, "This host makes no preview of a proposal.", StatusCodes.Status501NotImplemented);
                if (!Guid.TryParse(id, out var key))
                    return NotFound(id);
                // The shapes of the proposal exist only after its preview.
                if (await host.Proposals.Preview(key, context.RequestAborted).ConfigureAwait(false) is not { } preview || host.Proposals.Kept(key) is not { } kept)
                    return NotFound(id);
                if (preview.Error is { } error)
                    return Failure(error.Code, $"The preview of the proposal failed, so no picture shows it: {error.Message}", StatusCodes.Status409Conflict);
                if (preview.FailedIndex is { } index)
                    return Failure(preview.FailedCode ?? DiagnosticCodes.ApiPreviewFailed, $"Command {index} of the proposal fails, so no picture shows its result.", StatusCodes.Status409Conflict);
                if (kept.ShapesLeftOut > 0)
                    return Failure(DiagnosticCodes.ApiNotSupported, $"{kept.ShapesLeftOut} bodies of the proposal are too large for a preview, so no picture shows all of it.", StatusCodes.Status501NotImplemented);
                proposal = key;
            }

            var png = await host.Pictures.Ask(new PictureRequest(view, width, height, proposal), context.RequestAborted).ConfigureAwait(false);
            if (png is null)
                return Failure(DiagnosticCodes.ApiProposalClosed, "The proposal is not open, so its shapes are gone.", StatusCodes.Status409Conflict);
            context.Response.Headers.CacheControl = "no-store";
            return Results.Bytes(png, "image/png");
        }
        catch (TimeoutException)
        {
            return Failure(DiagnosticCodes.ApiPictureLate, "The window drew no frame in the time limit, so there is no picture. Nothing changed: ask again later.", StatusCodes.Status503ServiceUnavailable);
        }
        catch (OperationCanceledException) when (!context.RequestAborted.IsCancellationRequested)
        {
            return Failure(DiagnosticCodes.ApiHostStopped, "The window closed while the request waited, so there is no picture.", StatusCodes.Status503ServiceUnavailable);
        }
    }

    // The number of the text, the usual number with no text, or null when it is not a whole number between the two limits.
    private static int? Size(Microsoft.Extensions.Primitives.StringValues text, int usual, int least, int most)
        => text is not [{ } given] ? usual
            : int.TryParse(given, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number >= least && number <= most ? number : null;

    private static IResult Bad(string message) => Failure(DiagnosticCodes.ApiBadRequest, message, StatusCodes.Status400BadRequest);

    private static IResult NotFound(string id)
        => Failure(DiagnosticCodes.ApiProposalNotFound, $"No open or kept proposal has the identifier '{id}'.", StatusCodes.Status404NotFound);

    private static IResult Failure(string code, string message, int status)
        => Results.Json(new ApiErrorEnvelope(new ApiErrorBody(code, message)), ApiJson.Options, statusCode: status);
}
