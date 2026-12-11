# YMH219-Translator — Çok Dilli Sözlük ve Çeviri Uygulaması

| | |
|---|---|
| **Ad-Soyad** | Sıla Ağgül |
| **Öğrenci No** | 250541020 |
| **Ders** | Nesne Tabanlı Programlama (YMH 219) |
| **Ödev** | Çok Dilli Sözlük & Çeviri (API) |

## Proje amacı

Kullanıcının girdiği metni bir **çeviri web servisine (API)** gönderip başka bir dile çeviren bir Windows Forms
uygulamasıdır. Odak noktaları: `HttpClient` ile dış servise istek atmak, **async/await** ile arayüzü
bloklamadan çalışmak ve servisten dönen **JSON** cevabını `System.Text.Json` ile çözümlemek.

**API tercihi:** [MyMemory Translation API](https://mymemory.translated.net/doc/spec.php) — **ücretsiz ve anahtarsızdır**
(`https://api.mymemory.translated.net/get?q=...&langpair=en|tr`). Bu nedenle kaynak kodda veya repoda hiçbir API anahtarı yoktur.

## Kullanılan teknolojiler

- C# / **.NET 10** (`net10.0-windows`), **Windows Forms**
- `System.Net.Http.HttpClient` (asenkron istek), `System.Text.Json` (JSON çözümleme / geçmiş dosyası)
- Windows SAPI (`SAPI.SpVoice`) — sesli okuma
- GitHub Actions (`windows-latest`) — otomatik derleme ve ekran görüntüsü üretimi
- **NuGet paketi kullanılmaz** (hepsi .NET'in kendi kütüphaneleri); bu yüzden restore sırasında paket uyarısı/hatası oluşmaz.

## Kurulum ve çalıştırma adımları

**Gereksinimler:** Windows 10/11, [.NET 10 SDK](https://dotnet.microsoft.com/download) (Visual Studio ile çalışmak için Visual Studio 2026 veya .NET 10 destekli sürüm), internet bağlantısı.

### Visual Studio ile
1. Repoyu klonlayın: `git clone https://github.com/<kullanıcı-adınız>/YMH219-Translator.git`
2. `YMH219-Translator.sln` dosyasını açın.
3. `F5` ile çalıştırın.

### Komut satırı ile
```powershell
dotnet restore YMH219Translator/YMH219Translator.csproj
dotnet build   YMH219Translator/YMH219Translator.csproj -c Release
dotnet run --project YMH219Translator/YMH219Translator.csproj -c Release
```

### (İsteğe bağlı) Yerel ayar
MyMemory günlük kotayı artırmak için isteğe bağlı bir e-posta adresi kabul eder (API anahtarı değildir).
`YMH219Translator/ayarlar.ornek.json` dosyasını `ayarlar.local.json` olarak kopyalayıp doldurabilirsiniz.
Bu dosya `.gitignore` ile repo dışında tutulur.

## Uygulamanın temel özellikleri

**Zorunlu gereksinimler**
- Kaynak ve hedef dil seçimi (hazır dil listesi) + metin girişi
- **Asenkron** API isteği (`async/await`); istek sürerken arayüz donmaz, ilerleme çubuğu görünür, **İptal** düğmesi çalışır
- Çeviriyi arayüzde gösterme
- Ağ / servis / girdi hatalarında **anlaşılır mesaj**; uygulama kapanmaz (çevrim dışı durum dahil)
- Çeviri işi ayrı bir servis sınıfında kapsüllenmiştir: `CeviriServisi`

**İsteğe bağlı geliştirmeler (hepsi yapıldı)**
- Çeviri **geçmişi** listesi (çift tıklayınca tekrar yüklenir)
- Geçmişi **dosyaya kaydetme**: otomatik `%AppData%\YMH219Translator\gecmis.json` + "Dışa aktar…" ile `.json` / `.txt`
- Hazır **dil listesi** (12 dil) ve dilleri tek tuşla değiştirme (↔)
- Çevrilen metni **sesli okutma** (Windows SAPI; hedef dile uygun ses yüklüyse otomatik seçilir)

Ek olarak: `Ctrl+Enter` kısayolu, 500 karakter sınırı için canlı sayaç, giriş doğrulama.

### Kod yapısı (nesne tabanlı tasarım)

| Dosya | Sorumluluk |
|---|---|
| `Services/CeviriServisi.cs` | API çağrısı (HttpClient), JSON çözümleme, hata çevirisi |
| `Services/CeviriHatasi.cs` | Kullanıcıya gösterilebilir mesaj taşıyan özel istisna |
| `Services/GecmisServisi.cs` | Geçmişi tutma, JSON'a kaydetme/yükleme, dışa aktarma |
| `Services/SesliOkuyucu.cs` | Sesli okuma (SAPI, late-binding COM) |
| `Services/Ayarlar.cs` | İsteğe bağlı yerel ayar dosyası |
| `Models/Dil.cs`, `Models/CeviriKaydi.cs` | Dil listesi ve geçmiş kaydı (record türleri) |
| `AnaForm.cs` | Arayüz (kodla kurulur) ve olay yönetimi |
| `EkranGoruntusuModu.cs` | `--screenshots` otomasyon modu (CI için) |
| `Program.cs` | Giriş noktası |

## Ekran görüntüleri

**1) Başarılı çeviri** (geçmiş listesi dolu)

![Başarılı çeviri](screenshots/01-basarili-ceviri.png)

**2) Çevrim dışı / ağ hatası** (kullanıcıya anlaşılır mesaj, uygulama açık kalır)

![Çevrim dışı hata durumu](screenshots/02-cevrimdisi-hata.png)

> Bu görüntüler GitHub Actions (`windows-latest`) üzerinde `--screenshots` modu ile **otomatik** üretilir.
> Varsayılan modda servis cevabı, ağ katmanı (`HttpMessageHandler`) sahtelenerek simüle edilir; böylece
> `HttpClient` → JSON çözümleme → arayüz akışının tamamı çalışır ve görüntüler her çalıştırmada aynı çıkar.
> Çevrim dışı görüntüsü de gerçek bir bağlantı kopmasıyla aynı kod yolunu (`HttpRequestException`) kullanır.
> Başarılı çeviri görüntüsünü gerçek MyMemory servisinden almak için workflow'u `live=true` ile çalıştırın (aşağıya bakın).

### Ekran görüntülerini yeniden üretme (macOS / Linux terminali)

```bash
# Tek komut: tetikle → bekle → indir (./screenshots klasörüne)
./scripts/ekran-goruntusu-indir.sh          # simüle edilmiş cevaplar
./scripts/ekran-goruntusu-indir.sh --live   # gerçek API ile başarılı çeviri
```

Aynı işi elle yapmak için:

```bash
gh workflow run build-and-screenshots.yml --ref main
RUN_ID=$(gh run list --workflow build-and-screenshots.yml --limit 1 --json databaseId --jq '.[0].databaseId')
gh run watch "$RUN_ID" --exit-status
gh run download "$RUN_ID" --name screenshots --dir screenshots
```

Uygulamayı Windows'ta doğrudan da çalıştırabilirsiniz:
`YMH219Translator.exe --screenshots screenshots` (veya gerçek API için `--screenshots screenshots --live`).

## Bilinen sınırlamalar / geliştirme notları

- MyMemory ücretsiz sürümde tek istekte **en fazla 500 karakter** ve günlük bir **kota** vardır; aşıldığında uygulama anlaşılır bir mesaj gösterir.
- Çeviri kalitesi servis tarafından belirlenir; çok kısa / belirsiz metinlerde sonuç beklenenden farklı olabilir.
- Sesli okuma yalnızca Windows'ta çalışır; hedef dile ait bir Windows ses paketi yüklü değilse varsayılan ses kullanılır.
- Uygulama internet bağlantısı gerektirir; çevrim dışıyken yalnızca geçmiş görüntülenebilir.
- Geliştirme fikirleri: otomatik dil algılama, çeviri önbelleği, birim testleri (ör. `CeviriServisi.Coz` için), koyu tema.

## Teslim kontrol listesi

- [ ] GitHub profil bağlantımı Classroom'a ekledim.
- [ ] Bu proje için repository'm profilimde görünür durumda.
- [ ] Repository derlenebilir kaynak kod içeriyor.
- [ ] `.gitignore` dosyam var; `bin/obj/.vs` gibi gereksiz klasörleri yüklemedim.
- [ ] `README.md` ve en az iki ekran görüntüsü var.
- [ ] Commit geçmişim geliştirme sürecini gösteriyor.
- [ ] Projeyi farklı bir bilgisayarda açıp çalıştırmayı denedim.
- [ ] Teslim işlemini son teslim tarihinden önce tamamladım.
