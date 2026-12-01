// 📄 VERİ SINIFLARI — Expense, Settlement, Transfer ve istek/cevap sınıfları
namespace OrtakKasa.Api.Models;

// Tüm tutarlar kuruş cinsinden tam sayı (long): 125,50 TL = 12550.
// Böylece 0.1 + 0.2 gibi kayan nokta (floating point) hataları oluşmaz.

/// <summary>Bakiye hesabı için bir harcama: kim ödedi, ne kadar, kimin payı ne.</summary>
public class Expense
{
    public string PaidBy { get; set; } = "";
    public long Amount { get; set; }
    public Dictionary<string, long> Shares { get; set; } = new();
}

/// <summary>Bir üyenin diğerine yaptığı borç ödemesi.</summary>
public class Settlement
{
    public string From { get; set; } = "";
    public string To { get; set; } = "";
    public long Amount { get; set; }
}

/// <summary>Önerilen ödeme: From kişisi To kişisine Amount kadar öder.</summary>
public class Transfer
{
    public Transfer(string from, string to, long amount)
    {
        From = from;
        To = to;
        Amount = amount;
    }

    public string From { get; }
    public string To { get; }
    public long Amount { get; }
}

/// <summary>POST /api/settlement isteğinin gövdesi.</summary>
public class SettlementRequest
{
    public List<string> MemberIds { get; set; } = new();
    public List<Expense> Expenses { get; set; } = new();
    public List<Settlement> Settlements { get; set; } = new();
}

/// <summary>POST /api/settlement cevabı.</summary>
public class SettlementResponse
{
    public Dictionary<string, long> Balances { get; set; } = new();
    public List<Transfer> Transfers { get; set; } = new();
    public string CalculatedBy { get; set; } = "OrtakKasa API (C#)";
}

/// <summary>POST /api/expenses/validate isteğinin gövdesi: kaydedilmeden önce kontrol edilecek harcama.</summary>
public class ExpenseValidationRequest
{
    public string Description { get; set; } = "";
    public long Amount { get; set; }
    public string PaidBy { get; set; } = "";
    public List<string> MemberIds { get; set; } = new();
    public Dictionary<string, long> Shares { get; set; } = new();
}

/// <summary>Bir para biriminin TL karşılığı.</summary>
public class RateResult
{
    public string Code { get; set; } = "";
    public decimal Rate { get; set; }
    public string? Date { get; set; }
    public bool FromCache { get; set; }
    public string Source { get; set; } = "Frankfurter";
}
