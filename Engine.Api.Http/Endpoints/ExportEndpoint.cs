using Engine.Api.Http.Errors;
using Engine.Api.Http.Json;
using Engine.Core;
using Engine.Core.Export;
using Microsoft.AspNetCore.Http;

namespace Engine.Api.Http.Endpoints;

// ADR-0048 item 4 (phase P8g, TASK-0157): the live bodies of the document of the session as one binary STL
// file, for an agent (ADR-0002). The route reads the session and changes nothing, and the log does not
// change. It is outside the triad of ADR-0008: the bytes of a file are not the result of a query.
//
//   GET /export/stl   the bytes of the file, model/stl
internal static class ExportEndpoint
{
    //   GET /export/stl?bodyId=<id>   ADR-0197 item 3 (phase P14, TASK-0494, the answer Q3 A): the print export of one body with
    //                                 the role print, after the check of its mesh
    public static async Task<IResult> Stl(HttpRequest request, EngineHost host, CancellationToken ct)
    {
        byte[]? content;
        Engine.Contracts.ErrorDetail? error;
        var part = request.Query["bodyId"].ToString();
        if (part.Length > 0)
        {
            if (!Guid.TryParse(part, out var bodyId))
                return ApiErrorEnvelope.BadRequest("The query parameter bodyId of /export/stl is the id of a body.");
            (content, _, error) = await host.Session.ReadGeometry((document, backend) => StlExport.Part(document, backend, bodyId), ct);
            if (error is null)
                return Results.File(content!, "model/stl", $"{bodyId:D}.stl");
        }
        else
        {
            (content, error) = await host.Session.ReadGeometry(StlExport.Write, ct);
            if (error is null)
                return Results.File(content!, "model/stl", "document.stl");
        }

        return Results.Json(new ApiErrorEnvelope(new ApiErrorBody(error!.Code, error.Message)), ApiJson.Options, statusCode: error.Code switch
        {
            DiagnosticCodes.GeomCapMissing => StatusCodes.Status501NotImplemented,
            // Finding E121 (TASK-0160): the bodies of the document do not fit the form of an STL file.
            DiagnosticCodes.ExportRange or DiagnosticCodes.ExportTooLarge => StatusCodes.Status422UnprocessableEntity,
            // ADR-0197 items 3 and 4: a body that is not to print, and a mesh that fails the check.
            DiagnosticCodes.ExportNotPrint or DiagnosticCodes.ExportMeshOpen or DiagnosticCodes.ExportMeshDegenerate => StatusCodes.Status422UnprocessableEntity,
            DiagnosticCodes.GeomBodyNotFound => StatusCodes.Status404NotFound,
            _ => StatusCodes.Status500InternalServerError,
        });
    }

    // ADR-0211 item 6 (phase P22a, TASK-0518, the answer 1 of the owner): the joints of the part as one URDF file. A client takes
    // the mesh of each link from GET /export/stl?bodyId=<id> and puts it in the folder meshes next to the file.
    //
    //   GET /export/urdf   the bytes of the file, application/xml
    public static async Task<IResult> Urdf(EngineHost host, CancellationToken ct)
    {
        var (file, error) = await host.Session.Read((document, _) => UrdfExport.Write(document), ct);
        if (error is null)
            return Results.File(file!.Content, "application/xml", UrdfExport.FileName);

        return Results.Json(new ApiErrorEnvelope(new ApiErrorBody(error.Code, error.Message)), ApiJson.Options, statusCode: error.Code switch
        {
            DiagnosticCodes.ExportUrdfInvalid => StatusCodes.Status422UnprocessableEntity,
            _ => StatusCodes.Status500InternalServerError,
        });
    }

    // ADR-0070 item 4 (phase K6a, TASK-0200): the live bodies as one STEP file of AP214, from the owned kernel.
    //
    //   GET /export/step   the bytes of the file, model/step
    public static async Task<IResult> Step(EngineHost host, CancellationToken ct)
    {
        var (content, error) = await host.Session.ReadGeometry((document, _) => StepExport.Write(document), ct);
        if (error is null)
            return Results.File(content!, "model/step", "document.step");

        return Results.Json(new ApiErrorEnvelope(new ApiErrorBody(error.Code, error.Message)), ApiJson.Options, statusCode: error.Code switch
        {
            DiagnosticCodes.ExportBodyFailed => StatusCodes.Status422UnprocessableEntity,
            _ => StatusCodes.Status500InternalServerError,
        });
    }

    // ADR-0159 item 7 (phase P10a, TASK-0396): one live sheet as one SVG file. The query parameter sheetId names the sheet.
    //
    //   GET /export/svg?sheetId=<id>   the bytes of the file, image/svg+xml
    public static async Task<IResult> Svg(HttpRequest request, EngineHost host, CancellationToken ct)
    {
        if (!Guid.TryParse(request.Query["sheetId"], out var sheetId))
            return ApiErrorEnvelope.BadRequest("The route /export/svg needs the query parameter sheetId with the id of a sheet.");

        var (content, _, error) = await host.Session.Read((document, _) => SvgExport.Write(document, sheetId, ct), ct);
        if (error is null)
            return Results.File(content!, "image/svg+xml", "sheet.svg");

        return Results.Json(new ApiErrorEnvelope(new ApiErrorBody(error.Code, error.Message)), ApiJson.Options, statusCode: error.Code switch
        {
            DiagnosticCodes.SheetNotFound => StatusCodes.Status404NotFound,
            _ => StatusCodes.Status500InternalServerError,
        });
    }

    // ADR-0160 item 8 (phase P10b, TASK-0398): one live sheet as one DXF file of release 12, as for the SVG file.
    //
    //   GET /export/dxf?sheetId=<id>   the bytes of the file, image/vnd.dxf
    public static async Task<IResult> Dxf(HttpRequest request, EngineHost host, CancellationToken ct)
    {
        if (!Guid.TryParse(request.Query["sheetId"], out var sheetId))
            return ApiErrorEnvelope.BadRequest("The route /export/dxf needs the query parameter sheetId with the id of a sheet.");

        var (content, _, error) = await host.Session.Read((document, _) => DxfExport.Write(document, sheetId, ct), ct);
        if (error is null)
            return Results.File(content!, "image/vnd.dxf", "sheet.dxf");

        return Results.Json(new ApiErrorEnvelope(new ApiErrorBody(error.Code, error.Message)), ApiJson.Options, statusCode: error.Code switch
        {
            DiagnosticCodes.SheetNotFound => StatusCodes.Status404NotFound,
            _ => StatusCodes.Status500InternalServerError,
        });
    }

    // ADR-0161 item 8 (phase P10c, TASK-0401): one live sheet as one PDF file of version 1.4, as for the SVG and the DXF file.
    //
    //   GET /export/pdf?sheetId=<id>   the bytes of the file, application/pdf
    public static async Task<IResult> Pdf(HttpRequest request, EngineHost host, CancellationToken ct)
    {
        if (!Guid.TryParse(request.Query["sheetId"], out var sheetId))
            return ApiErrorEnvelope.BadRequest("The route /export/pdf needs the query parameter sheetId with the id of a sheet.");

        var (content, _, error) = await host.Session.Read((document, _) => PdfExport.Write(document, sheetId, ct), ct);
        if (error is null)
            return Results.File(content!, "application/pdf", "sheet.pdf");

        return Results.Json(new ApiErrorEnvelope(new ApiErrorBody(error.Code, error.Message)), ApiJson.Options, statusCode: error.Code switch
        {
            DiagnosticCodes.SheetNotFound => StatusCodes.Status404NotFound,
            _ => StatusCodes.Status500InternalServerError,
        });
    }
}
