using System.Windows.Forms;
using YMH219Translator.Services;

namespace YMH219Translator;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.SystemAware);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        // Otomatik ekran görüntüsü modu:  YMH219Translator.exe --screenshots [klasör] [--live]
        var ekranIndeksi = Array.IndexOf(args, "--screenshots");
        if (ekranIndeksi >= 0)
        {
            var klasor = ekranIndeksi + 1 < args.Length && !args[ekranIndeksi + 1].StartsWith("--", StringComparison.Ordinal)
                ? args[ekranIndeksi + 1]
                : "screenshots";
            var canli = Array.IndexOf(args, "--live") >= 0;
            return EkranGoruntusuModu.Calistir(klasor, canli);
        }

        // Normal çalışma
        var ayarlar = Ayarlar.Yukle();
        using var servis = new CeviriServisi(eposta: ayarlar.MyMemoryEposta);
        var gecmis = new GecmisServisi();
        gecmis.Yukle();

        Application.Run(new AnaForm(servis, gecmis));
        return 0;
    }
}
