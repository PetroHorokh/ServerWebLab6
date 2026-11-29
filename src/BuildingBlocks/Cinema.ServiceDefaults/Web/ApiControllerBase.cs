using System.Net.Mime;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Cinema.ServiceDefaults;

[ApiController]
[Produces(MediaTypeNames.Application.Json)]
public abstract class ApiControllerBase : ControllerBase
{
    protected ActionResult NoContentOrError(ServiceResult result) =>
        result.Succeeded ? NoContent() : ServiceError(result.Status, result.Error);

    protected ActionResult ServiceError(ServiceResultStatus status, string? error) => status switch
    {
        ServiceResultStatus.NotFound => NotFound(),
        ServiceResultStatus.Forbidden => Problem(detail: error, statusCode: StatusCodes.Status403Forbidden),
        _ => Problem(detail: error, statusCode: StatusCodes.Status400BadRequest),
    };
}
