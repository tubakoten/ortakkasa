// 📄 HESAPLAMA (C#) — bakiye, borç sadeleştirme algoritması, sunucu tarafı doğrulama, "10 milyon TL" sınırı
using OrtakKasa.Api.Exceptions;
using OrtakKasa.Api.Models;

namespace OrtakKasa.Api.Services;

/// <summary>
/// Bakiye hesabı, borç sadeleştirme ve harcama doğrulaması.
/// Tüm tutarlar kuruş cinsinden tam sayıdır.
/// </summary>
public class SettlementCalculator
{
    /// <summary>Tek bir harcamanın üst sınırı: 10 milyon TL.</summary>
    public const long MaxAmountKurus = 1_000_000_000;

    /// <summary>
    /// Her üyenin net bakiyesi.
    ///   pozitif  → gruptan alacaklı
    ///   negatif  → gruba borçlu
    /// Harcama: ödeyen +tutar, payı olan herkes −payı.
    /// Ödeme: borcunu ödeyen (From) +, parayı alan (To) −.
    /// </summary>
    public Dictionary<string, long> ComputeBalances(
        IEnumerable<string> memberIds,
        IEnumerable<Expense> expenses,
        IEnumerable<Settlement> settlements)
    {
        var balances = new Dictionary<string, long>();
        foreach (string id in memberIds)
        {
            balances[id] = 0;
        }

        foreach (Expense e in expenses)
        {
            Add(balances, e.PaidBy, e.Amount);
            foreach (var share in e.Shares)
            {
                Add(balances, share.Key, -share.Value);
            }
        }

        foreach (Settlement s in settlements)
        {
            Add(balances, s.From, s.Amount);
            Add(balances, s.To, -s.Amount);
        }

        return balances;
    }

    /// <summary>
    /// Borç sadeleştirme (greedy / açgözlü yaklaşım):
    /// en çok borçlu olan, en çok alacaklı olana min(borç, alacak) kadar öder; biri sıfırlanır; tekrar edilir.
    /// Her adımda en az bir kişi kapandığı için n kişilik grupta en fazla n − 1 ödeme çıkar.
    /// Not: Mutlak en az ödeme sayısını bulmak NP-hard bir problemdir; bu yöntem her zaman onu bulmaz.
    /// </summary>
    public List<Transfer> SimplifyDebts(Dictionary<string, long> balances)
    {
        // Alacak/borç miktarını değiştireceğimiz için dizilerde tutuyoruz
        var debtors = balances.Where(b => b.Value < 0)
            .Select(b => new Party(b.Key, -b.Value))
            .OrderByDescending(p => p.Amount)
            .ToList();
        var creditors = balances.Where(b => b.Value > 0)
            .Select(b => new Party(b.Key, b.Value))
            .OrderByDescending(p => p.Amount)
            .ToList();

        var transfers = new List<Transfer>();
        int i = 0, j = 0;
        while (i < debtors.Count && j < creditors.Count)
        {
            long pay = Math.Min(debtors[i].Amount, creditors[j].Amount);
            transfers.Add(new Transfer(debtors[i].Id, creditors[j].Id, pay));

            debtors[i].Amount -= pay;
            creditors[j].Amount -= pay;
            if (debtors[i].Amount == 0) i++;
            if (creditors[j].Amount == 0) j++;
        }

        return transfers;
    }

    /// <summary>
    /// Tutarı kişiler arasında eşit böler; bölünemeyen kuruşlar ilk kişilere birer birer dağıtılır.
    /// Örnek: 100 kuruş / 3 kişi → 34, 33, 33 (toplam yine 100).
    /// </summary>
    public Dictionary<string, long> SplitEqually(long amount, IList<string> memberIds)
    {
        var shares = new Dictionary<string, long>();
        if (memberIds.Count == 0) return shares;

        long baseShare = amount / memberIds.Count;
        long remainder = amount - baseShare * memberIds.Count;
        foreach (string id in memberIds)
        {
            shares[id] = baseShare + (remainder > 0 ? 1 : 0);
            if (remainder > 0) remainder--;
        }

        return shares;
    }

    /// <summary>
    /// Sunucu tarafı (server-side) doğrulama: harcama kurallara uymuyorsa InvalidExpenseException fırlatır.
    /// Arayüzdeki kontroller atlatılsa bile bu kurallar sunucuda tekrar kontrol edilir.
    /// </summary>
    public void ValidateExpense(ExpenseValidationRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Description))
            throw new InvalidExpenseException("Açıklama boş olamaz.");

        if (request.Description.Length > 100)
            throw new InvalidExpenseException("Açıklama en fazla 100 karakter olabilir.");

        if (request.Amount <= 0)
            throw new InvalidExpenseException("Tutar sıfırdan büyük olmalı.");

        if (request.Amount > MaxAmountKurus)
            throw new InvalidExpenseException("Tek bir harcama 10 milyon TL'yi geçemez.");

        if (!request.MemberIds.Contains(request.PaidBy))
            throw new InvalidExpenseException("Ödeyen kişi grubun üyesi değil.");

        if (request.Shares.Count == 0)
            throw new InvalidExpenseException("Harcama en az bir kişiye bölünmeli.");

        foreach (var share in request.Shares)
        {
            if (!request.MemberIds.Contains(share.Key))
                throw new InvalidExpenseException("Paylardan biri grubun üyesi olmayan birine ait.");
            if (share.Value < 0)
                throw new InvalidExpenseException("Paylar negatif olamaz.");
        }

        long total = request.Shares.Values.Sum();
        if (total != request.Amount)
            throw new InvalidExpenseException(
                $"Payların toplamı ({total} kuruş) tutara ({request.Amount} kuruş) eşit değil.");
    }

    private static void Add(Dictionary<string, long> balances, string id, long value)
    {
        balances.TryGetValue(id, out long current);
        balances[id] = current + value;
    }

    /// <summary>Borçlu ya da alacaklı bir kişi (yalnızca hesaplama sırasında kullanılır).</summary>
    private class Party
    {
        public Party(string id, long amount)
        {
            Id = id;
            Amount = amount;
        }

        public string Id { get; }
        public long Amount { get; set; }
    }
}
