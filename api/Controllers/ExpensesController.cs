// 📄 DOĞRULAMA UÇ NOKTASI — POST /api/expenses/validate → harcama kurallara uyuyor mu (try/catch)
using Microsoft.AspNetCore.Mvc;
using OrtakKasa.Api.Exceptions;
using OrtakKasa.Api.Logging;
using OrtakKasa.Api.Models;
using OrtakKasa.Api.Services;

namespace OrtakKasa.Api.Controllers;

/// <summary>
/// POST /api/expenses/validate → harcama kaydedilmeden önce sunucu tarafında kurallara uyuyor mu kontrol eder.
/// </summary>
[ApiController]
[Route("api/expenses")]
public class ExpensesController : ControllerBase
{
    private readonly SettlementCalculator _calculator;
    private readonly ILogger<ExpensesController> _logger;
    private readonly ErrorLog _errorLog;

    public ExpensesController(SettlementCalculator calculator, ILogger<ExpensesController> logger, ErrorLog errorLog)
    {
        _calculator = calculator;
        _logger = logger;
        _errorLog = errorLog;
    }

    [HttpPost("validate")]
    public IActionResult Validate([FromBody] ExpenseValidationRequest request)
    {
        try
        {
            _calculator.ValidateExpense(request);
            _logger.LogInformation("Harcama geçerli: {Description}, {Amount} kuruş", request.Description, request.Amount);
            return Ok(new { valid = true });
        }
        catch (InvalidExpenseException ex)
        {
            _logger.LogWarning("Geçersiz harcama reddedildi: {Message}", ex.Message);
            _errorLog.Write(nameof(ExpensesController), ex);
            return BadRequest(new { valid = false, error = ex.Message });
        }
    }
}
