using MediatR;
using Microsoft.AspNetCore.Mvc;
using TixHub.Domain.Common.Errors;

namespace TixHub.API.Common;

[ApiController]
public abstract class ApiController(ISender sender) : ControllerBase
{
    protected readonly ISender Sender = sender;

    protected IActionResult Problem(Error error)
    {
        var statusCode = error.Code switch
        {
            var c when c.EndsWith(".NotFound") => StatusCodes.Status404NotFound,
            var c when c.EndsWith(".Conflict") => StatusCodes.Status409Conflict,
            var c when c.StartsWith("Auth.") => StatusCodes.Status401Unauthorized,
            var c when c.StartsWith("Validation.") => StatusCodes.Status400BadRequest,
            _ => StatusCodes.Status422UnprocessableEntity
        };

        return Problem(title: error.Code, detail: error.Description, statusCode: statusCode);
    }
}
