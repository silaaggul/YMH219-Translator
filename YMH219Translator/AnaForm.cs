using System.Drawing;
using System.Windows.Forms;
using YMH219Translator.Models;
using YMH219Translator.Services;

namespace YMH219Translator;

/// <summary>Ana pencere: dil seçimi, metin girişi, çeviri sonucu, geçmiş ve sesli okuma.</summary>
public sealed class AnaForm : Form
{
    private enum DurumTuru { Bilgi, Basari, Hata }

    private readonly CeviriServisi _servis;
    private readonly GecmisServisi _gecmis;
    private readonly SesliOkuyucu _okuyucu = new();

    private readonly ComboBox _cmbKaynak = new();
    private readonly ComboBox _cmbHedef = new();
    private readonly Button _btnDegistir = new();
    private readonly Label _lblSayac = new();
    private readonly TextBox _txtKaynak = new();
    private readonly TextBox _txtSonuc = new();
    private readonly Button _btnCevir = new();
    private readonly Button _btnIptal = new();
    private readonly Button _btnOku = new();
    private readonly Button _btnTemizle = new();
    private readonly Label _lblDurum = new();
    private readonly ProgressBar _prg = new();
    private readonly ListBox _lstGecmis = new();
    private readonly Button _btnDisaAktar = new();
    private readonly Button _btnGecmisSil = new();

    private CancellationTokenSource? _iptal;

    public AnaForm(CeviriServisi servis, GecmisServisi gecmis)
    {
        _servis = servis;
        _gecmis = gecmis;

        Text = "Çok Dilli Sözlük ve Çeviri — YMH219";
        Font = new Font("Segoe UI", 10F);
        ClientSize = new Size(960, 600);
        MinimumSize = new Size(840, 540);
        StartPosition = FormStartPosition.CenterScreen;

        ArayuzuKur();
        OlaylariBagla();
        SayaciGuncelle();
        GecmisiYenile();
        DurumYaz("Hazır. Bir metin girip “Çevir”e basın (Ctrl+Enter).", DurumTuru.Bilgi);
    }

    // ------------------------------------------------------------------
    //  Dışarıya (ekran görüntüsü modu) açılan küçük yardımcılar
    // ------------------------------------------------------------------

    public void DilleriAyarla(string kaynakKod, string hedefKod)
    {
        var kaynak = DilListesi.Bul(kaynakKod);
        var hedef = DilListesi.Bul(hedefKod);
        if (kaynak is not null) _cmbKaynak.SelectedItem = kaynak;
        if (hedef is not null) _cmbHedef.SelectedItem = hedef;
    }

    public void KaynakMetniAyarla(string metin) => _txtKaynak.Text = metin;

    public Bitmap EkranGoruntusuAl()
    {
        Refresh();
        var bmp = new Bitmap(Width, Height);
        DrawToBitmap(bmp, new Rectangle(0, 0, Width, Height));
        return bmp;
    }

    // ------------------------------------------------------------------
    //  Çeviri akışı (async/await: istek sürerken arayüz donmaz)
    // ------------------------------------------------------------------

    public async Task CeviriYapAsync()
    {
        if (_iptal is not null)
            return; // Zaten bir istek sürüyor.

        if (_cmbKaynak.SelectedItem is not Dil kaynak || _cmbHedef.SelectedItem is not Dil hedef)
        {
            DurumYaz("Lütfen kaynak ve hedef dili seçin.", DurumTuru.Hata);
            return;
        }

        var metin = _txtKaynak.Text;
        var iptal = new CancellationTokenSource();
        _iptal = iptal;
        MesguliAyarla(true);
        DurumYaz("Çevriliyor…", DurumTuru.Bilgi);

        try
        {
            var sonuc = await _servis.CevirAsync(metin, kaynak.Kod, hedef.Kod, iptal.Token);

            _txtSonuc.Text = sonuc;
            _gecmis.Ekle(new CeviriKaydi(DateTime.Now, kaynak.Kod, hedef.Kod, metin.Trim(), sonuc));
            GecmisiYenile();
            DurumYaz("Çeviri tamamlandı.", DurumTuru.Basari);
        }
        catch (CeviriHatasi ex)
        {
            _txtSonuc.Clear();
            DurumYaz(ex.Message, DurumTuru.Hata);
        }
        catch (OperationCanceledException)
        {
            DurumYaz("İstek iptal edildi.", DurumTuru.Bilgi);
        }
        catch (Exception ex)
        {
            _txtSonuc.Clear();
            DurumYaz("Beklenmeyen bir hata oluştu: " + ex.Message, DurumTuru.Hata);
        }
        finally
        {
            iptal.Dispose();
            _iptal = null;
            MesguliAyarla(false);
        }
    }

    private void MesguliAyarla(bool mesgul)
    {
        _prg.Visible = mesgul;
        _btnCevir.Enabled = !mesgul;
        _btnIptal.Enabled = mesgul;
        _cmbKaynak.Enabled = !mesgul;
        _cmbHedef.Enabled = !mesgul;
        _btnDegistir.Enabled = !mesgul;
    }

    // ------------------------------------------------------------------
    //  Olaylar
    // ------------------------------------------------------------------

    private void OlaylariBagla()
    {
        _btnCevir.Click += async (_, _) => await CeviriYapAsync();
        _btnIptal.Click += (_, _) => _iptal?.Cancel();
        _btnTemizle.Click += (_, _) => Temizle();
        _btnOku.Click += (_, _) => SesliOku();
        _btnDegistir.Click += (_, _) => DilleriDegistir();
        _txtKaynak.TextChanged += (_, _) => SayaciGuncelle();
        _txtKaynak.KeyDown += async (_, e) =>
        {
            if (e.Control && e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await CeviriYapAsync();
            }
        };
        _lstGecmis.DoubleClick += (_, _) => GecmistenYukle();
        _btnDisaAktar.Click += (_, _) => GecmisiDisaAktar();
        _btnGecmisSil.Click += (_, _) => GecmisiSil();
    }

    private void Temizle()
    {
        _txtKaynak.Clear();
        _txtSonuc.Clear();
        DurumYaz("Temizlendi.", DurumTuru.Bilgi);
        _txtKaynak.Focus();
    }

    private void DilleriDegistir()
    {
        var kaynak = _cmbKaynak.SelectedItem;
        _cmbKaynak.SelectedItem = _cmbHedef.SelectedItem;
        _cmbHedef.SelectedItem = kaynak;

        if (!string.IsNullOrWhiteSpace(_txtSonuc.Text))
        {
            _txtKaynak.Text = _txtSonuc.Text;
            _txtSonuc.Clear();
        }
    }

    private void SesliOku()
    {
        if (string.IsNullOrWhiteSpace(_txtSonuc.Text))
        {
            DurumYaz("Önce bir çeviri yapın; sonra sesli okutabilirsiniz.", DurumTuru.Hata);
            return;
        }

        try
        {
            _okuyucu.Oku(_txtSonuc.Text, (_cmbHedef.SelectedItem as Dil)?.LcidHex);
            DurumYaz("Çeviri sesli okunuyor…", DurumTuru.Bilgi);
        }
        catch (CeviriHatasi ex)
        {
            DurumYaz(ex.Message, DurumTuru.Hata);
        }
    }

    private void GecmistenYukle()
    {
        if (_lstGecmis.SelectedItem is not CeviriKaydi kayit)
            return;

        DilleriAyarla(kayit.KaynakDil, kayit.HedefDil);
        _txtKaynak.Text = kayit.Kaynak;
        _txtSonuc.Text = kayit.Sonuc;
        DurumYaz("Geçmiş kaydı yüklendi.", DurumTuru.Bilgi);
    }

    private void GecmisiDisaAktar()
    {
        if (_gecmis.Kayitlar.Count == 0)
        {
            DurumYaz("Dışa aktarılacak geçmiş kaydı yok.", DurumTuru.Hata);
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Title = "Çeviri geçmişini kaydet",
            Filter = "JSON dosyası (*.json)|*.json|Metin dosyası (*.txt)|*.txt",
            FileName = "ceviri-gecmisi.json",
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            _gecmis.DisariAktar(dialog.FileName);
            DurumYaz("Geçmiş dosyaya kaydedildi: " + dialog.FileName, DurumTuru.Basari);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            DurumYaz("Dosya kaydedilemedi: " + ex.Message, DurumTuru.Hata);
        }
    }

    private void GecmisiSil()
    {
        if (_gecmis.Kayitlar.Count == 0)
            return;

        var cevap = MessageBox.Show(this, "Tüm çeviri geçmişi silinsin mi?", "Onay",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (cevap != DialogResult.Yes)
            return;

        _gecmis.Temizle();
        GecmisiYenile();
        DurumYaz("Geçmiş temizlendi.", DurumTuru.Bilgi);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _iptal?.Cancel();
        base.OnFormClosed(e);
    }

    // ------------------------------------------------------------------
    //  Görünüm güncelleme
    // ------------------------------------------------------------------

    private void SayaciGuncelle()
    {
        var uzunluk = _txtKaynak.Text.Trim().Length;
        _lblSayac.Text = $"Çevrilecek metin ({uzunluk}/{CeviriServisi.AzamiKarakter})";
        _lblSayac.ForeColor = uzunluk > CeviriServisi.AzamiKarakter ? Color.Firebrick : SystemColors.ControlText;
    }

    private void GecmisiYenile()
    {
        _lstGecmis.BeginUpdate();
        _lstGecmis.Items.Clear();
        foreach (var kayit in _gecmis.Kayitlar)
            _lstGecmis.Items.Add(kayit);
        _lstGecmis.EndUpdate();
    }

    private void DurumYaz(string mesaj, DurumTuru tur)
    {
        _lblDurum.Text = mesaj;
        _lblDurum.ForeColor = tur switch
        {
            DurumTuru.Basari => Color.FromArgb(22, 128, 61),
            DurumTuru.Hata => Color.Firebrick,
            _ => SystemColors.GrayText,
        };
    }

    // ------------------------------------------------------------------
    //  Arayüz kurulumu (kodla; Designer dosyası gerekmez)
    // ------------------------------------------------------------------

    private void ArayuzuKur()
    {
        var kok = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(12),
        };
        kok.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68F));
        kok.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32F));
        kok.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        kok.Controls.Add(SolPaneliOlustur(), 0, 0);
        kok.Controls.Add(GecmisPaneliOlustur(), 1, 0);
        Controls.Add(kok);
    }

    private Control SolPaneliOlustur()
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(0, 0, 8, 0),
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        panel.Controls.Add(DilSatiriOlustur(), 0, 0);
        panel.Controls.Add(MetinSatiriOlustur(), 0, 1);
        panel.Controls.Add(ButonSatiriOlustur(), 0, 2);
        panel.Controls.Add(DurumSatiriOlustur(), 0, 3);
        return panel;
    }

    private Control DilSatiriOlustur()
    {
        var satir = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = false,
            Margin = new Padding(0, 0, 0, 8),
        };

        foreach (var cmb in new[] { _cmbKaynak, _cmbHedef })
        {
            cmb.DropDownStyle = ComboBoxStyle.DropDownList;
            cmb.Width = 190;
            cmb.Items.AddRange(DilListesi.Tumu.Cast<object>().ToArray());
        }

        _cmbKaynak.SelectedItem = DilListesi.Bul("tr");
        _cmbHedef.SelectedItem = DilListesi.Bul("en");

        _btnDegistir.Text = "↔";
        _btnDegistir.Width = 44;
        _btnDegistir.Height = 30;
        _btnDegistir.Margin = new Padding(8, 0, 8, 0);
        _btnDegistir.AccessibleName = "Dilleri değiştir";

        satir.Controls.Add(new Label { Text = "Kaynak dil:", AutoSize = true, Margin = new Padding(0, 6, 6, 0) });
        satir.Controls.Add(_cmbKaynak);
        satir.Controls.Add(_btnDegistir);
        satir.Controls.Add(new Label { Text = "Hedef dil:", AutoSize = true, Margin = new Padding(0, 6, 6, 0) });
        satir.Controls.Add(_cmbHedef);
        return satir;
    }

    private Control MetinSatiriOlustur()
    {
        var satir = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
        };
        satir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        satir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        satir.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        satir.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        _lblSayac.AutoSize = true;
        _lblSayac.Margin = new Padding(0, 0, 0, 4);
        var lblSonuc = new Label { Text = "Çeviri", AutoSize = true, Margin = new Padding(8, 0, 0, 4) };

        MetinKutusuAyarla(_txtKaynak, salt: false);
        MetinKutusuAyarla(_txtSonuc, salt: true);
        _txtKaynak.Margin = new Padding(0, 0, 4, 0);
        _txtSonuc.Margin = new Padding(4, 0, 0, 0);

        satir.Controls.Add(_lblSayac, 0, 0);
        satir.Controls.Add(lblSonuc, 1, 0);
        satir.Controls.Add(_txtKaynak, 0, 1);
        satir.Controls.Add(_txtSonuc, 1, 1);
        return satir;
    }

    private static void MetinKutusuAyarla(TextBox kutu, bool salt)
    {
        kutu.Multiline = true;
        kutu.ScrollBars = ScrollBars.Vertical;
        kutu.Dock = DockStyle.Fill;
        kutu.Font = new Font("Segoe UI", 11F);
        kutu.ReadOnly = salt;
        kutu.AcceptsReturn = !salt;
        kutu.MaxLength = 2000;
        if (salt)
            kutu.BackColor = SystemColors.Window;
    }

    private Control ButonSatiriOlustur()
    {
        var satir = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = false,
            Margin = new Padding(0, 8, 0, 0),
        };

        ButonAyarla(_btnCevir, "Çevir (Ctrl+Enter)", 170);
        ButonAyarla(_btnIptal, "İptal", 80);
        ButonAyarla(_btnOku, "Sesli oku", 110);
        ButonAyarla(_btnTemizle, "Temizle", 90);
        _btnIptal.Enabled = false;

        satir.Controls.Add(_btnCevir);
        satir.Controls.Add(_btnIptal);
        satir.Controls.Add(_btnOku);
        satir.Controls.Add(_btnTemizle);
        return satir;
    }

    private static void ButonAyarla(Button dugme, string metin, int genislik)
    {
        dugme.Text = metin;
        dugme.Width = genislik;
        dugme.Height = 34;
        dugme.Margin = new Padding(0, 0, 8, 0);
    }

    private Control DurumSatiriOlustur()
    {
        var satir = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0, 6, 0, 0),
            AutoSize = true,
        };
        satir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        satir.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150F));
        satir.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _lblDurum.AutoSize = false;
        _lblDurum.Dock = DockStyle.Fill;
        _lblDurum.Height = 44;
        _lblDurum.TextAlign = ContentAlignment.MiddleLeft;

        _prg.Style = ProgressBarStyle.Marquee;
        _prg.MarqueeAnimationSpeed = 30;
        _prg.Visible = false;
        _prg.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        _prg.Margin = new Padding(8, 14, 0, 14);

        satir.Controls.Add(_lblDurum, 0, 0);
        satir.Controls.Add(_prg, 1, 0);
        return satir;
    }

    private Control GecmisPaneliOlustur()
    {
        var grup = new GroupBox
        {
            Text = "Çeviri geçmişi (çift tıkla: yükle)",
            Dock = DockStyle.Fill,
            Padding = new Padding(8),
        };

        var ic = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
        };
        ic.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        ic.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        ic.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _lstGecmis.Dock = DockStyle.Fill;
        _lstGecmis.IntegralHeight = false;
        _lstGecmis.HorizontalScrollbar = true;

        var butonlar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            WrapContents = true,
            Margin = new Padding(0, 8, 0, 0),
        };
        ButonAyarla(_btnDisaAktar, "Dışa aktar…", 120);
        ButonAyarla(_btnGecmisSil, "Geçmişi sil", 110);
        butonlar.Controls.Add(_btnDisaAktar);
        butonlar.Controls.Add(_btnGecmisSil);

        ic.Controls.Add(_lstGecmis, 0, 0);
        ic.Controls.Add(butonlar, 0, 1);
        grup.Controls.Add(ic);
        return grup;
    }
}
