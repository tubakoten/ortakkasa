// 📄 API BAŞLANGICI — servislerin kaydı, CORS izni, hata yakalayıcı, uç noktalar
using OrtakKasa.Api.Logging;
using OrtakKasa.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Controller'lar (RatesController, SettlementController, ExpensesController)
builder.Services.AddControllers();

// Kurları 1 saat hafızada tutmak için önbellek (cache)
builder.Services.AddMemoryCache();

// Hataları logs/errors.log dosyasına yazan özel log sınıfı
builder.Services.AddSingleton<ErrorLog>();

// Kur servisine (Frankfurter) istek atan HttpClient, CurrencyConverter'a verilir
// Kur servisinin adresi appsettings.json dosyasındaki "Frankfurter:BaseUrl" ayarından okunur
string rateServiceUrl = builder.Configuration["Frankfurter:BaseUrl"] ?? "https://api.frankfurter.dev/";
builder.Services.AddHttpClient<CurrencyConverter>(client =>
{
    client.BaseAddress = new Uri(rateServiceUrl);
    client.Timeout = TimeSpan.FromSeconds(8);
});

builder.Services.AddSingleton<SettlementCalculator>();

// React uygulamasının (localhost:5173 ve Netlify) bu API'ye istek atabilmesi için CORS izni
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy => policy
        .WithOrigins("http://localhost:5173", "https://ortakkasa.netlify.app")
        .AllowAnyHeader()
        .AllowAnyMethod());
});

var app = builder.Build();

// Yakalanmamış bir hata olursa: dosyaya logla, kullanıcıya sade bir mesaj dön (iç ayrıntıyı gösterme)
app.UseExceptionHandler(errorApp => errorApp.Run(async context =>
{
    var feature = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>();
    if (feature?.Error != null)
    {
        context.RequestServices.GetRequiredService<ErrorLog>().Write("Unhandled", feature.Error);
    }
    context.Response.StatusCode = StatusCodes.Status500InternalServerError;
    await context.Response.WriteAsJsonAsync(new { error = "Sunucuda beklenmeyen bir hata oluştu." });
}));

app.UseCors("Frontend");
app.MapControllers();

// Sağlık kontrolü: tarayıcıda http://localhost:5080 açınca API'nin çalıştığı görülür
app.MapGet("/", () => Results.Ok(new { name = "OrtakKasa API", status = "running" }));

// Son 20 hata kaydı (sunumda loglamayı göstermek için)
app.MapGet("/api/logs", (ErrorLog log) => Results.Ok(log.ReadLast(20)));

app.Run();
