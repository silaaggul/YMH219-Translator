using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using YMH219Translator.Models;

namespace YMH219Translator.Services;

/// <summary>
/// Çeviri geçmişini bellekte tutar, JSON dosyasına kaydeder/yükler ve dışa aktarır.
/// Varsayılan dosya: %AppData%\YMH219Translator\gecmis.json
/// </summary>
public sealed class GecmisServisi
{
    private const int AzamiKayit = 200;

    private static readonly JsonSerializerOptions Secenekler = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, // Türkçe karakterler okunaklı kalsın.
    };

    private readonly string _dosyaYolu;
    private readonly List<CeviriKaydi> _kayitlar = new();

    public GecmisServisi(string? dosyaYolu = null)
    {
        _dosyaYolu = dosyaYolu ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "YMH219Translator",
            "gecmis.json");
    }

    /// <summary>En yeni kayıt başta olacak şekilde geçmiş.</summary>
    public IReadOnlyList<CeviriKaydi> Kayitlar => _kayitlar;

    public void Yukle()
    {
        try
        {
            if (!File.Exists(_dosyaYolu))
                return;

            var liste = JsonSerializer.Deserialize<List<CeviriKaydi>>(File.ReadAllText(_dosyaYolu, Encoding.UTF8));
            _kayitlar.Clear();
            if (liste is not null)
                _kayitlar.AddRange(liste);
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            _kayitlar.Clear(); // Bozuk/okunamayan dosya: boş geçmişle devam et, uygulama kapanmasın.
        }
    }

    public void Ekle(CeviriKaydi kayit)
    {
        _kayitlar.Insert(0, kayit);
        if (_kayitlar.Count > AzamiKayit)
            _kayitlar.RemoveRange(AzamiKayit, _kayitlar.Count - AzamiKayit);
        Kaydet();
    }

    public void Temizle()
    {
        _kayitlar.Clear();
        Kaydet();
    }

    /// <summary>Geçmişi varsayılan dosyaya yazar. Başarısız olursa false döner (uygulama çalışmaya devam eder).</summary>
    public bool Kaydet()
    {
        try
        {
            var klasor = Path.GetDirectoryName(_dosyaYolu);
            if (!string.IsNullOrEmpty(klasor))
                Directory.CreateDirectory(klasor);

            File.WriteAllText(_dosyaYolu, JsonSerializer.Serialize(_kayitlar, Secenekler), Encoding.UTF8);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Geçmişi kullanıcının seçtiği dosyaya yazar: .txt uzantısı düz metin, diğerleri JSON.</summary>
    public void DisariAktar(string yol)
    {
        if (string.Equals(Path.GetExtension(yol), ".txt", StringComparison.OrdinalIgnoreCase))
        {
            var sb = new StringBuilder();
            foreach (var k in _kayitlar)
            {
                sb.AppendLine($"[{k.Zaman:yyyy-MM-dd HH:mm:ss}] {k.KaynakDil} -> {k.HedefDil}");
                sb.AppendLine($"  {k.Kaynak}");
                sb.AppendLine($"  {k.Sonuc}");
                sb.AppendLine();
            }

            File.WriteAllText(yol, sb.ToString(), Encoding.UTF8);
        }
        else
        {
            File.WriteAllText(yol, JsonSerializer.Serialize(_kayitlar, Secenekler), Encoding.UTF8);
        }
    }
}
