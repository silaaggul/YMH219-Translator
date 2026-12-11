namespace YMH219Translator.Models;

/// <summary>Çeviri için seçilebilen bir dil.</summary>
/// <param name="Kod">MyMemory API'sinin beklediği dil kodu (ör. "tr", "en", "zh-CN").</param>
/// <param name="Ad">Arayüzde gösterilen Türkçe ad.</param>
/// <param name="LcidHex">Sesli okuma için Windows dil kimliği (hex, ör. "41F").</param>
public sealed record Dil(string Kod, string Ad, string LcidHex)
{
    public override string ToString() => $"{Ad} ({Kod})";
}

/// <summary>Hazır dil listesi (açılır menüler bu listeden beslenir).</summary>
public static class DilListesi
{
    public static IReadOnlyList<Dil> Tumu { get; } = new List<Dil>
    {
        new("tr", "Türkçe", "41F"),
        new("en", "İngilizce", "409"),
        new("de", "Almanca", "407"),
        new("fr", "Fransızca", "40C"),
        new("es", "İspanyolca", "40A"),
        new("it", "İtalyanca", "410"),
        new("pt", "Portekizce", "416"),
        new("nl", "Felemenkçe", "413"),
        new("ru", "Rusça", "419"),
        new("ar", "Arapça", "401"),
        new("ja", "Japonca", "411"),
        new("zh-CN", "Çince (Basitleştirilmiş)", "804"),
    };

    public static Dil? Bul(string kod) =>
        Tumu.FirstOrDefault(d => string.Equals(d.Kod, kod, StringComparison.OrdinalIgnoreCase));
}
