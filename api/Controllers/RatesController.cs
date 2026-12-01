// 📄 KUR UÇ NOKTASI — GET /api/rates/EUR → 1 Euro kaç TL
using Microsoft.AspNetCore.Mvc;
using OrtakKasa.Api.Exceptions;
using OrtakKasa.Api.Services;

namespace OrtakKasa.Api.Controllers;

/// <summary>GET /api/rates/EUR → 1 Euro kaç TL?</summary>
[ApiController]
[Route("api/rates")]
public class RatesController : ControllerBase
{
    private readonly CurrencyConverter _converter;
    private readonly ILogger<RatesController> _logger;

    public RatesController(CurrencyConverter converter, ILogger<RatesController> logger)
    {
        _converter = converter;
        _logger = logger;
    }

    [HttpGet("{code}")]
    public async Task<IActionResult> GetRate(string code)
    {
        try
        {
            var result = await _converter.GetRateToTryAsync(code);
            return Ok(result);
        }
        catch (UnsupportedCurrencyException ex)
        {
            _logger.LogWarning("Desteklenmeyen para birimi istendi: {Code}", ex.Code);
            return BadRequest(new { error = ex.Message });
        }
        catch (RateServiceException ex)
        {
            _logger.LogError("Kur alınamadı: {Message}", ex.Message);
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = ex.Message });
        }
    }
}
