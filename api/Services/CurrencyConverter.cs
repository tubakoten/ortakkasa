// 📄 DÖVİZ ÇEVİRİCİ (C#) — kur çekme, gram altın hesabı, 1 saatlik önbellek
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using OrtakKasa.Api.Exceptions;
using OrtakKasa.Api.Logging;
using OrtakKasa.Api.Models;

namespace OrtakKasa.Api.Services;

/// <summary>
/// Döviz ve altın kurunu TL'ye çevirir. (Derste gördüğümüz Currency Converter örneğinin,
/// sabit kurlar yerine gerçek ve güncel kurlarla çalışan hali.)
/// Kurlar Frankfurter API'sinden alınır ve 1 saat önbellekte (cache) tutulur.
/// </summary>
public class CurrencyConverter
{
    public static readonly string[] SupportedCodes = { "TRY", "EUR", "USD", "GBP", "GAU" };

    // Altın fiyatı ons (troy ounce) başına gelir; 1 ons = 31,1034768 gram
    private const decimal TroyOunceGrams = 31.1034768m;
    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(1);

    private readonly HttpClient _http;
    private readonly IMemoryCache _cache;
    private readonly ILogger<CurrencyConverter> _logger;
    private readonly ErrorLog _errorLog;

    public CurrencyConverter(HttpClient http, IMemoryCache cache, ILogger<CurrencyConverter> logger, ErrorLog errorLog)
    {
        _http = http;
        _cache = cache;
        _logger = logger;
        _errorLog = errorLog;
    }

    /// <summary>1 birim = kaç TL? (GAU = gram altın)</summary>
    public async Task<RateResult> GetRateToTryAsync(string code)
    {
        code = code.Trim().ToUpperInvariant();
        if (!SupportedCodes.Contains(code))
            throw new UnsupportedCurrencyException(code);

        if (code == "TRY")
            return new RateResult { Code = "TRY", Rate = 1m, Source = "Sabit" };

        // Önbellekte varsa internete gitmeden döndür
        if (_cache.TryGetValue(code, out RateResult? cached) && cached != null)
        {
            _logger.LogInformation("{Code} kuru önbellekten okundu: {Rate}", code, cached.Rate);
            return new RateResult { Code = cached.Code, Rate = cached.Rate, Date = cached.Date, FromCache = true, Source = cached.Source };
        }

        string baseCode = code == "GAU" ? "XAU" : code;
        try
        {
            using HttpResponseMessage response = await _http.GetAsync($"v2/rate/{baseCode}/TRY");
            response.EnsureSuccessStatusCode();

            FrankfurterRate? data = await response.Content.ReadFromJsonAsync<FrankfurterRate>();
            if (data == null || data.Rate <= 0)
                throw new RateServiceException("Kur servisi geçersiz bir cevap döndürdü.");

            decimal rate = code == "GAU" ? data.Rate / TroyOunceGrams : data.Rate;
            var result = new RateResult
            {
                Code = code,
                Rate = Math.Round(rate, 4),
                Date = data.Date,
                FromCache = false,
                Source = "Frankfurter",
            };

            _cache.Set(code, result, CacheDuration);
            _logger.LogInformation("{Code} kuru alındı: 1 {Code} = {Rate} TL ({Date})", code, code, result.Rate, result.Date);
            return result;
        }
        catch (HttpRequestException ex)
        {
            _errorLog.Write(nameof(CurrencyConverter), ex);
            throw new RateServiceException("Kur servisine ulaşılamadı.", ex);
        }
        catch (TaskCanceledException ex)
        {
            _errorLog.Write(nameof(CurrencyConverter), ex);
            throw new RateServiceException("Kur servisi zamanında cevap vermedi.", ex);
        }
        catch (JsonException ex)
        {
            _errorLog.Write(nameof(CurrencyConverter), ex);
            throw new RateServiceException("Kur servisinin cevabı okunamadı.", ex);
        }
    }

    /// <summary>Orijinal para birimindeki tutarı (×100) TL kuruşa çevirir.</summary>
    public long ToKurus(long minorAmount, decimal rate)
    {
        return (long)Math.Round(minorAmount * rate, MidpointRounding.AwayFromZero);
    }

    /// <summary>Frankfurter'ın cevabı: { "date": "...", "base": "EUR", "quote": "TRY", "rate": 36.80 }</summary>
    private class FrankfurterRate
    {
        public string? Date { get; set; }
        public string? Base { get; set; }
        public string? Quote { get; set; }
        public decimal Rate { get; set; }
    }
}
