namespace YMH219Translator.Services;

/// <summary>
/// Çevrilen metni Windows'un yerleşik SAPI konuşma bileşeniyle seslendirir.
/// NuGet paketi gerektirmez (late-binding COM). Yalnızca Windows'ta çalışır.
/// </summary>
public sealed class SesliOkuyucu
{
    private const int SvsAsync = 1;          // SVSFlagsAsync: arayüzü bloklama
    private const int SvsPurgeBefore = 2;    // SVSFPurgeBeforeSpeak: önceki okumayı kes

    private object? _ses;

    public void Oku(string metin, string? lcidHex = null)
    {
        try
        {
            if (_ses is null)
            {
                var tur = Type.GetTypeFromProgID("SAPI.SpVoice")
                    ?? throw new CeviriHatasi("Bu bilgisayarda sesli okuma bileşeni (SAPI) bulunamadı.");
                _ses = Activator.CreateInstance(tur)
                    ?? throw new CeviriHatasi("Sesli okuma bileşeni başlatılamadı.");
            }

            dynamic ses = _ses;

            if (!string.IsNullOrEmpty(lcidHex))
            {
                try
                {
                    // Hedef dile uygun bir ses yüklüyse onu seç; yoksa varsayılan sesle oku.
                    var sesler = ses.GetVoices("Language=" + lcidHex);
                    if (sesler.Count > 0)
                        ses.Voice = sesler.Item(0);
                }
                catch (Exception)
                {
                    // Ses seçimi isteğe bağlıdır; hata verirse varsayılan sesle devam edilir.
                }
            }

            ses.Speak(metin, SvsAsync | SvsPurgeBefore);
        }
        catch (CeviriHatasi)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new CeviriHatasi("Sesli okuma başlatılamadı: " + ex.Message, ex);
        }
    }
}
