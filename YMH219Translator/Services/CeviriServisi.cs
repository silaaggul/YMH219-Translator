using System.Net;
using System.Text.Json;

namespace YMH219Translator.Services;

/// <summary>
/// MyMemory çeviri web servisine (anahtarsız, ücretsiz) bağlanan servis sınıfı.
/// HttpClient ile asenkron istek atar, JSON cevabını System.Text.Json ile çözer.
/// Tüm hatalar <see cref="CeviriHatasi"/> olarak, kullanıcıya gösterilebilir mesajla fırlatılır.
/// </summary>
public sealed class CeviriServisi : IDisposable
{
    public const int AzamiKarakter = 500; // MyMemory tek istekte en fazla 500 karaktere izin verir.

    private const string TemelAdres = "https://api.mymemory.translated.net/get";

    private readonly HttpClient _http;
    private readonly bool _httpSahibiBiziz;
    private readonly string? _eposta;

    /// <param name="http">Test / ekran görüntüsü için dışarıdan verilebilir; verilmezse kendi HttpClient'ı oluşturulur.</param>
    /// <param name="eposta">İsteğe bağlı: MyMemory günlük kotasını artırmak için e-posta (API anahtarı değildir).</param>
    public CeviriServisi(HttpClient? http = null, string? eposta = null)
    {
        if (http is null)
        {
            _http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
            _httpSahibiBiziz = true;
        }
        else
        {
            _http = http;
        }

        _eposta = eposta;
    }

    public async Task<string> CevirAsync(string metin, string kaynakDil, string hedefDil, CancellationToken iptal = default)
    {
        if (string.IsNullOrWhiteSpace(metin))
            throw new CeviriHatasi("Lütfen çevrilecek bir metin girin.");

        metin = metin.Trim();

        if (metin.Length > AzamiKarakter)
            throw new CeviriHatasi($"Metin en fazla {AzamiKarakter} karakter olabilir (şu an {metin.Length}).");

        if (string.Equals(kaynakDil, hedefDil, StringComparison.OrdinalIgnoreCase))
            throw new CeviriHatasi("Kaynak ve hedef dil aynı olamaz.");

        var adres = $"{TemelAdres}?q={Uri.EscapeDataString(metin)}&langpair={Uri.EscapeDataString(kaynakDil + "|" + hedefDil)}";
        if (!string.IsNullOrWhiteSpace(_eposta))
            adres += "&de=" + Uri.EscapeDataString(_eposta);

        try
        {
            using var yanit = await _http.GetAsync(adres, iptal);

            if (!yanit.IsSuccessStatusCode)
                throw new CeviriHatasi($"Servis hata döndürdü (HTTP {(int)yanit.StatusCode}). Biraz sonra tekrar deneyin.");

            var json = await yanit.Content.ReadAsStringAsync(iptal);
            return Coz(json);
        }
        catch (CeviriHatasi)
        {
            throw;
        }
        catch (OperationCanceledException) when (iptal.IsCancellationRequested)
        {
            throw; // Kullanıcı iptal etti; çağıran taraf ayrıca ele alır.
        }
        catch (OperationCanceledException)
        {
            throw new CeviriHatasi("İstek zaman aşımına uğradı. Bağlantınızı kontrol edip tekrar deneyin.");
        }
        catch (HttpRequestException ex)
        {
            throw new CeviriHatasi("Servise ulaşılamadı. İnternet bağlantınızı kontrol edin.", ex);
        }
        catch (JsonException ex)
        {
            throw new CeviriHatasi("Servisten gelen cevap okunamadı.", ex);
        }
    }

    /// <summary>MyMemory JSON cevabını çözümler ve çevrilmiş metni döndürür.</summary>
    internal static string Coz(string json)
    {
        using var belge = JsonDocument.Parse(json);
        var kok = belge.RootElement;

        if (kok.ValueKind != JsonValueKind.Object)
            throw new CeviriHatasi("Servisten beklenmeyen bir cevap geldi.");

        // responseStatus bazen sayı (200), bazen metin ("403") olarak gelir.
        var durum = 200;
        if (kok.TryGetProperty("responseStatus", out var durumAlani))
        {
            if (durumAlani.ValueKind == JsonValueKind.Number)
                durum = durumAlani.GetInt32();
            else if (durumAlani.ValueKind == JsonValueKind.String && int.TryParse(durumAlani.GetString(), out var sayi))
                durum = sayi;
        }

        if (kok.TryGetProperty("quotaFinished", out var kota) && kota.ValueKind == JsonValueKind.True)
            throw new CeviriHatasi("Günlük ücretsiz çeviri kotası doldu. Daha sonra tekrar deneyin.");

        if (durum != 200)
        {
            var detay = kok.TryGetProperty("responseDetails", out var d) && d.ValueKind == JsonValueKind.String
                ? d.GetString() ?? string.Empty
                : string.Empty;
            throw new CeviriHatasi($"Servis çeviriyi reddetti (kod {durum}). {detay}".Trim());
        }

        string? cevrilen = null;
        if (kok.TryGetProperty("responseData", out var veri)
            && veri.ValueKind == JsonValueKind.Object
            && veri.TryGetProperty("translatedText", out var metin)
            && metin.ValueKind == JsonValueKind.String)
        {
            cevrilen = metin.GetString();
        }

        if (string.IsNullOrWhiteSpace(cevrilen))
            throw new CeviriHatasi("Servis boş bir çeviri döndürdü.");

        return WebUtility.HtmlDecode(cevrilen);
    }

    public void Dispose()
    {
        if (_httpSahibiBiziz)
            _http.Dispose();
    }
}
