// 📄 ÖZEL HATA SINIFLARI — InvalidExpenseException, UnsupportedCurrencyException, RateServiceException
namespace OrtakKasa.Api.Exceptions;

// Uygulamaya özel hata (exception) sınıfları.
// Hepsi Exception sınıfından kalıtım (inheritance) alır; controller'lar bunları
// türüne göre ayrı ayrı yakalayıp kullanıcıya anlaşılır bir mesaj döndürür.

/// <summary>Harcama kurallara uymuyor (tutar negatif, paylar toplamı tutmuyor vb.).</summary>
public class InvalidExpenseException : Exception
{
    public InvalidExpenseException(string message) : base(message) { }
}

/// <summary>Desteklenmeyen bir para birimi istendi.</summary>
public class UnsupportedCurrencyException : Exception
{
    public UnsupportedCurrencyException(string code)
        : base($"'{code}' para birimi desteklenmiyor. Desteklenenler: TRY, EUR, USD, GBP, GAU.")
    {
        Code = code;
    }

    public string Code { get; }
}

/// <summary>Kur servisine ulaşılamadı ya da geçersiz cevap döndü.</summary>
public class RateServiceException : Exception
{
    public RateServiceException(string message, Exception? inner = null) : base(message, inner) { }
}
