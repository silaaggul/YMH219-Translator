namespace YMH219Translator.Models;

/// <summary>Geçmişte tutulan tek bir çeviri kaydı.</summary>
public sealed record CeviriKaydi(DateTime Zaman, string KaynakDil, string HedefDil, string Kaynak, string Sonuc)
{
    // Geçmiş listesinde (ListBox) görünen metin.
    public override string ToString() =>
        $"{Zaman:dd.MM HH:mm}  [{KaynakDil}→{HedefDil}]  {Kisalt(Kaynak)} → {Kisalt(Sonuc)}";

    private static string Kisalt(string metin, int uzunluk = 24)
    {
        var tek = metin.ReplaceLineEndings(" ");
        return tek.Length <= uzunluk ? tek : tek[..uzunluk] + "…";
    }
}
