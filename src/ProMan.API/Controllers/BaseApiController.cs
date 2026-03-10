using MediatR;
using Microsoft.AspNetCore.Mvc;
using ProMan.Application.Common.Models;

namespace ProMan.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public abstract class BaseApiController : ControllerBase
{
    private ISender? _mediator;

    protected ISender Mediator => _mediator ??= HttpContext.RequestServices.GetRequiredService<ISender>();

    protected ActionResult<ApiResponse<T>> OkResponse<T>(T data, Dictionary<string, object>? meta = null)
    {
        return Ok(ApiResponse<T>.Success(data, meta));
    }

    protected ActionResult<ApiResponse<T>> CreatedResponse<T>(T data, Dictionary<string, object>? meta = null)
    {
        return StatusCode(StatusCodes.Status201Created, ApiResponse<T>.Success(data, meta));
    }

    protected ActionResult<ApiResponse<IReadOnlyList<T>>> OkPagedResponse<T>(
        IReadOnlyList<T> data,
        int totalCount,
        int page,
        int pageSize)
    {
        return OkResponse<IReadOnlyList<T>>(data, new Dictionary<string, object>
        {
            ["totalCount"] = totalCount,
            ["page"] = page,
            ["pageSize"] = pageSize,
            ["totalPages"] = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize)
        });
    }
}
// Base controller configuration
