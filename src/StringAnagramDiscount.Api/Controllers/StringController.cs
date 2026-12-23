using Microsoft.AspNetCore.Mvc;
using StringAnagramDiscount.Api.Models;
using StringAnagramDiscount.Api.Services;

namespace StringAnagramDiscount.Api.Controllers;

[ApiController]
[Route("api/string")]
public sealed class StringController : ControllerBase
{
    private readonly ISplitStringService _service;

    public StringController(ISplitStringService service) => _service = service;

    /// POST /api/string/transform
    [HttpPost("transform")]
    [ProducesResponseType(typeof(StringTransformResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public ActionResult<StringTransformResponse> Transform(StringTransformRequest? request)
    {
        if (request?.Input is null)
        {
            return BadRequest(new ErrorResponse(
                "VALIDATION_ERROR",
                "String input wajib diisi.",
                new Dictionary<string, string> { ["input"] = "Field input tidak boleh null." }));
        }

        return Ok(new StringTransformResponse(request.Input, _service.Transform(request.Input)));
    }
}
