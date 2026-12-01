// 📄 BAKİYE UÇ NOKTASI — POST /api/settlement → bakiyeler ve önerilen ödemeler
using Microsoft.AspNetCore.Mvc;
using OrtakKasa.Api.Models;
using OrtakKasa.Api.Services;

namespace OrtakKasa.Api.Controllers;

/// <summary>
/// POST /api/settlement → grubun harcama ve ödemelerinden bakiyeleri ve önerilen ödemeleri hesaplar.
/// </summary>
[ApiController]
[Route("api/settlement")]
public class SettlementController : ControllerBase
{
    private readonly SettlementCalculator _calculator;
    private readonly ILogger<SettlementController> _logger;

    public SettlementController(SettlementCalculator calculator, ILogger<SettlementController> logger)
    {
        _calculator = calculator;
        _logger = logger;
    }

    [HttpPost]
    public IActionResult Calculate([FromBody] SettlementRequest request)
    {
        if (request.MemberIds.Count == 0)
            return BadRequest(new { error = "Grupta en az bir üye olmalı." });

        var balances = _calculator.ComputeBalances(request.MemberIds, request.Expenses, request.Settlements);
        var transfers = _calculator.SimplifyDebts(balances);

        _logger.LogInformation(
            "{Members} üye, {Expenses} harcama, {Settlements} ödeme → {Transfers} önerilen ödeme",
            request.MemberIds.Count, request.Expenses.Count, request.Settlements.Count, transfers.Count);

        return Ok(new SettlementResponse { Balances = balances, Transfers = transfers });
    }
}
