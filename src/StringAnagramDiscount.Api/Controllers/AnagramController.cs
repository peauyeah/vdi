using Microsoft.AspNetCore.Mvc;
using StringAnagramDiscount.Api.Models;
using StringAnagramDiscount.Api.Services;

namespace StringAnagramDiscount.Api.Controllers;

[ApiController]
[Route("api/anagram")]
public sealed class AnagramController : ControllerBase
{
    private readonly IAnagramService _service;

    public AnagramController(IAnagramService service) => _service = service;

    /// POST /api/anagram/check
    [HttpPost("check")]
    [ProducesResponseType(typeof(AnagramCheckResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public ActionResult<AnagramCheckResponse> Check(AnagramCheckRequest? request)
    {
        var fields = new Dictionary<string, string>();

        if (request?.FirstWords is null) fields["firstWords"] = "firstWords wajib diisi (boleh berupa daftar kosong).";
        if (request?.SecondWords is null) fields["secondWords"] = "secondWords wajib diisi (boleh berupa daftar kosong).";
        if (fields.Count > 0)
            return BadRequest(new ErrorResponse("VALIDATION_ERROR", "Data anagram tidak lengkap.", fields));

        if (request!.FirstWords!.Count != request.SecondWords!.Count)
        {
            return BadRequest(new ErrorResponse(
                "VALIDATION_ERROR",
                $"Jumlah firstWords ({request.FirstWords.Count}) harus sama dengan secondWords ({request.SecondWords.Count}).",
                new Dictionary<string, string> { ["secondWords"] = "Jumlah elemen kedua daftar harus sama." }));
        }

        try
        {
            var results = _service.CheckPairs(request.FirstWords!, request.SecondWords!);
            return Ok(new AnagramCheckResponse(results, string.Join("", results)));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ErrorResponse("VALIDATION_ERROR", ex.Message));
        }
    }
}
