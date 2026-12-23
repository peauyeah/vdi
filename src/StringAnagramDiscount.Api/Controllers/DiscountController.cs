using Microsoft.AspNetCore.Mvc;
using StringAnagramDiscount.Api.Data;
using StringAnagramDiscount.Api.Models;
using StringAnagramDiscount.Api.Services;

namespace StringAnagramDiscount.Api.Controllers;

[ApiController]
[Route("api/discount")]
public sealed class DiscountController : ControllerBase
{
    private readonly IDiscountService _service;
    private readonly IDiscountRepository _repository;

    public DiscountController(IDiscountService service, IDiscountRepository repository)
    {
        _service = service;
        _repository = repository;
    }

    /// POST /api/discount/calculate
    [HttpPost("calculate")]
    [ProducesResponseType(typeof(DiscountResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<DiscountResponse>> Calculate(
        DiscountCalculateRequest? request, CancellationToken cancellationToken)
    {
        if (request is null)
        {
            return BadRequest(new ErrorResponse("VALIDATION_ERROR", "Body request wajib diisi."));
        }

        try
        {
            TransaksiDiskon saved = await _service.CalculateAndSaveAsync(
                request.TipeCustomer, request.PointReward, request.TotalBelanja,
                request.DibuatOleh, cancellationToken);

            return CreatedAtAction(nameof(GetById),
                new { transaksiId = saved.TransaksiID },
                DiscountResponse.From(saved));
        }
        catch (ArgumentException ex)
        {
            string message = System.Text.RegularExpressions.Regex
                .Replace(ex.Message, @"\s*\(Parameter '[^']+'\)\s*$", "");
            string field = ex.ParamName?.ToLowerInvariant() switch
            {
                "tipecustomer" => "tipeCustomer",
                "pointreward" => "pointReward",
                "totalbelanja" => "totalBelanja",
                _ => "request",
            };
            return BadRequest(new ErrorResponse(
                "VALIDATION_ERROR", message,
                new Dictionary<string, string> { [field] = message }));
        }
    }

    /// GET /api/discount/{transaksiId}
    [HttpGet("{transaksiId}")]
    [ProducesResponseType(typeof(DiscountResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DiscountResponse>> GetById(string transaksiId, CancellationToken cancellationToken)
    {
        TransaksiDiskon? t = await _repository.GetByIdAsync(transaksiId, cancellationToken);
        if (t is null)
        {
            return NotFound(new ErrorResponse("NOT_FOUND", $"Transaksi '{transaksiId}' tidak ditemukan."));
        }
        return Ok(DiscountResponse.From(t));
    }

    /// GET /api/discount?tanggal=yyyy-MM-dd
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<DiscountResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<DiscountResponse>>> GetByDate(
        [FromQuery] string? tanggal, CancellationToken cancellationToken)
    {
        DateTime date;
        if (string.IsNullOrWhiteSpace(tanggal))
        {
            date = DateTime.Today;
        }
        else if (!DateTime.TryParseExact(tanggal.Trim(), "yyyy-MM-dd",
                     System.Globalization.CultureInfo.InvariantCulture,
                     System.Globalization.DateTimeStyles.None, out date))
        {
            return BadRequest(new ErrorResponse(
                "VALIDATION_ERROR",
                "Format tanggal harus yyyy-MM-dd, contoh: 2026-12-22.",
                new Dictionary<string, string> { ["tanggal"] = "Gunakan format yyyy-MM-dd." }));
        }

        var rows = await _repository.GetByDateAsync(date, cancellationToken);
        return Ok(rows.Select(DiscountResponse.From).ToList());
    }
}
