namespace YMH219Translator.Services;

/// <summary>
/// Kullanıcıya olduğu gibi gösterilebilecek, anlaşılır mesaj taşıyan çeviri hatası
/// (girdi, ağ, servis veya cevap çözümleme hataları bu türe çevrilir).
/// </summary>
public sealed class CeviriHatasi : Exception
{
    public CeviriHatasi(string mesaj) : base(mesaj)
    {
    }

    public CeviriHatasi(string mesaj, Exception icHata) : base(mesaj, icHata)
    {
    }
}
