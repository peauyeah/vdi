using Microsoft.AspNetCore.Mvc;
using StringAnagramDiscount.Api.Data;

namespace StringAnagramDiscount.Api.Controllers;

/// GET /api/health
[ApiController]
[Route("api/health")]
public sealed class HealthController : ControllerBase
{
    private readonly IDiscountRepository _repository;

    public HealthController(IDiscountRepository repository) => _repository = repository;

    [HttpGet]
    public IActionResult Get() => Ok(new
    {
        status = "ok",
        database = _repository.ProviderName, // "SqlServer" | "InMemory" (mode demo)
        time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
    });
}
