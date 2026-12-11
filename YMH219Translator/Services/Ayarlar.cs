using System.Text.Json;

namespace YMH219Translator.Services;

/// <summary>
/// İsteğe bağlı yerel ayarlar. Dosya: ayarlar.local.json (exe ile aynı klasör).
/// Bu dosya .gitignore ile repo dışında tutulur; gizli bilgi kaynak koda GÖMÜLMEZ.
/// Örnek içerik için ayarlar.ornek.json dosyasına bakın.
/// </summary>
public sealed class Ayarlar
{
    public string? MyMemoryEposta { get; set; }

    public static Ayarlar Yukle()
    {
        try
        {
            var yol = Path.Combine(AppContext.BaseDirectory, "ayarlar.local.json");
            if (File.Exists(yol))
                return JsonSerializer.Deserialize<Ayarlar>(File.ReadAllText(yol)) ?? new Ayarlar();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            // Bozuk ayar dosyası uygulamayı durdurmaz; varsayılan ayarlarla devam edilir.
        }

        return new Ayarlar();
    }
}
