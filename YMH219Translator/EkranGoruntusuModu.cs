using System.Drawing.Imaging;
using System.Net;
using System.Runtime.ExceptionServices;
using System.Text;
using System.Text.Json;
using System.Web;
using System.Windows.Forms;
using YMH219Translator.Services;

namespace YMH219Translator;

/// <summary>
/// "--screenshots [klasör] [--live]" modu: uygulamayı otomatik sürüp README için
/// iki ekran görüntüsü üretir (GitHub Actions / terminalden kullanım için).
///   01-basarili-ceviri.png  → başarılı çeviri (+ dolu geçmiş listesi)
///   02-cevrimdisi-hata.png  → ağ yokken kullanıcıya gösterilen hata mesajı
/// Varsayılan olarak servis cevapları simüle edilir (CI'da sonuç her zaman aynı olsun diye);
/// "--live" ile başarılı çeviri gerçek MyMemory servisinden alınır.
/// Simülasyon HttpClient + JSON çözümleme yolunu atlamaz: yalnızca ağ katmanı (HttpMessageHandler) sahtedir.
/// </summary>
internal static class EkranGoruntusuModu
{
    public const string BasariDosyasi = "01-basarili-ceviri.png";
    public const string HataDosyasi = "02-cevrimdisi-hata.png";

    public static int Calistir(string klasor, bool canli)
    {
        try
        {
            Directory.CreateDirectory(klasor);
            var gecici = Path.Combine(Path.GetTempPath(), "ymh219-ekran-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(gecici);

            // 1) Başarılı çeviri: iki çeviri yapılır, böylece geçmiş listesi de dolu görünür.
            using (var http = canli
                ? new HttpClient { Timeout = TimeSpan.FromSeconds(15) }
                : new HttpClient(new SahteIslemci(SahteBasariliCevap)))
            using (var servis = new CeviriServisi(http))
            {
                var gecmis = new GecmisServisi(Path.Combine(gecici, "gecmis-1.json"));
                Senaryo(servis, gecmis, Path.Combine(klasor, BasariDosyasi), async form =>
                {
                    form.DilleriAyarla("en", "tr");
                    form.KaynakMetniAyarla("Good morning");
                    await form.CeviriYapAsync();
                    form.KaynakMetniAyarla("Hello, how are you today?");
                    await form.CeviriYapAsync();
                });
            }

            // 2) Çevrim dışı: ağ katmanı HttpRequestException fırlatır (gerçek bir bağlantı kopmasıyla aynı yol).
            using (var http = new HttpClient(new SahteIslemci(_ => throw new HttpRequestException("Ağ bağlantısı yok (simüle)"))))
            using (var servis = new CeviriServisi(http))
            {
                var gecmis = new GecmisServisi(Path.Combine(gecici, "gecmis-2.json"));
                Senaryo(servis, gecmis, Path.Combine(klasor, HataDosyasi), async form =>
                {
                    form.DilleriAyarla("en", "tr");
                    form.KaynakMetniAyarla("Hello, how are you today?");
                    await form.CeviriYapAsync();
                });
            }

            foreach (var dosya in new[] { BasariDosyasi, HataDosyasi })
            {
                if (!File.Exists(Path.Combine(klasor, dosya)))
                    throw new FileNotFoundException("Ekran görüntüsü oluşmadı.", dosya);
            }

            Console.WriteLine("Ekran görüntüleri kaydedildi: " + Path.GetFullPath(klasor));
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("Ekran görüntüsü modu başarısız: " + ex);
            try
            {
                // WinExe uygulamalarında konsol çıktısı görünmeyebilir; hatayı dosyaya da yaz.
                File.WriteAllText(Path.Combine(klasor, "hata.txt"), ex.ToString());
            }
            catch (Exception)
            {
                // Hata dosyası yazılamıyorsa yapacak bir şey yok.
            }

            return 1;
        }
    }

    private static void Senaryo(CeviriServisi servis, GecmisServisi gecmis, string dosyaYolu, Func<AnaForm, Task> adimlar)
    {
        using var form = new AnaForm(servis, gecmis);
        Exception? hata = null;

        form.Shown += async (_, _) =>
        {
            try
            {
                await adimlar(form);
                await Task.Delay(500); // Son çizimin tamamlanması için kısa bekleme.
                using var resim = form.EkranGoruntusuAl();
                resim.Save(dosyaYolu, ImageFormat.Png);
            }
            catch (Exception ex)
            {
                hata = ex;
            }
            finally
            {
                form.Close();
            }
        };

        Application.Run(form);

        if (hata is not null)
            ExceptionDispatchInfo.Capture(hata).Throw();
    }

    // ---- Simüle edilen servis cevabı (MyMemory biçiminde) ----

    private static HttpResponseMessage SahteBasariliCevap(HttpRequestMessage istek)
    {
        var sorgu = HttpUtility.ParseQueryString(istek.RequestUri?.Query ?? string.Empty);
        var kaynak = sorgu["q"] ?? string.Empty;

        var cevrilen = kaynak switch
        {
            "Good morning" => "Günaydın",
            "Hello, how are you today?" => "Merhaba, bugün nasılsın?",
            _ => "[demo] " + kaynak,
        };

        var json = JsonSerializer.Serialize(new
        {
            responseData = new { translatedText = cevrilen, match = 1 },
            quotaFinished = false,
            responseDetails = "",
            responseStatus = 200,
        });

        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };
    }

    private sealed class SahteIslemci : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _cevap;

        public SahteIslemci(Func<HttpRequestMessage, HttpResponseMessage> cevap) => _cevap = cevap;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage istek, CancellationToken iptal)
        {
            try
            {
                return Task.FromResult(_cevap(istek));
            }
            catch (Exception ex)
            {
                return Task.FromException<HttpResponseMessage>(ex);
            }
        }
    }
}
