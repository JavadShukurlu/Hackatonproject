using Microsoft.AspNetCore.Mvc;
using BackHackaton.Application.Common.Models;

namespace BackHackaton.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public abstract class BaseController : ControllerBase
{
    protected IActionResult HandleResult<T>(Result<T> result)
    {
        if (result.IsSuccess)
            return StatusCode(result.StatusCode, ApiResponse<T>.Ok(result.Data!));

        return result.StatusCode switch
        {
            401 => Unauthorized(ApiResponse<T>.Fail(result.Error ?? "Unauthorized")),
            403 => StatusCode(403, ApiResponse<T>.Fail(result.Error ?? "Forbidden")),
            404 => NotFound(ApiResponse<T>.Fail(result.Error ?? "Not found")),
            _ => BadRequest(ApiResponse<T>.Fail(result.Error ?? "Bad request", result.Errors))
        };
    }

    protected IActionResult HandleResult(Result result)
    {
        if (result.IsSuccess) return Ok(ApiResponse.Ok());
        return result.StatusCode switch
        {
            401 => Unauthorized(ApiResponse.Fail(result.Error ?? "Unauthorized")),
            404 => NotFound(ApiResponse.Fail(result.Error ?? "Not found")),
            _ => BadRequest(ApiResponse.Fail(result.Error ?? "Bad request"))
        };
    }
}
