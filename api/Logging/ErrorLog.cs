// 📄 HATA LOGU — hataları logs/errors.log dosyasına yazan sınıf
namespace OrtakKasa.Api.Logging;

/// <summary>
/// Basit özel loglama sınıfı: hataları tarih ve saatleriyle logs/errors.log dosyasına yazar.
/// (Derste Windows Event Log ile gördüğümüz "custom log" fikrinin dosya tabanlı karşılığı.)
/// </summary>
public class ErrorLog
{
    private readonly string _path;
    private static readonly object FileLock = new();

    public ErrorLog(IWebHostEnvironment env)
    {
        string folder = Path.Combine(env.ContentRootPath, "logs");
        try
        {
            Directory.CreateDirectory(folder);
        }
        catch (Exception)
        {
            // Sunucuda uygulama klasörüne yazılamıyorsa geçici klasörü kullan
            folder = Path.Combine(Path.GetTempPath(), "ortakkasa-logs");
            Directory.CreateDirectory(folder);
        }
        _path = Path.Combine(folder, "errors.log");
    }

    public void Write(string source, Exception ex)
    {
        string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | {source} | {ex.GetType().Name} | {ex.Message}";
        if (ex.InnerException != null)
        {
            line += $" | Inner: {ex.InnerException.Message}";
        }

        // Aynı anda iki istek hata yazarsa satırlar karışmasın diye kilit kullanıyoruz
        lock (FileLock)
        {
            File.AppendAllText(_path, line + Environment.NewLine);
        }
    }

    /// <summary>Son n hata kaydını döndürür (en yenisi en üstte).</summary>
    public List<string> ReadLast(int count)
    {
        lock (FileLock)
        {
            if (!File.Exists(_path)) return new List<string>();
            return File.ReadAllLines(_path).Reverse().Take(count).ToList();
        }
    }
}
