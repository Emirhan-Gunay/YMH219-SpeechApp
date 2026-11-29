using System.Speech.Recognition;
using SesAsistani.Motorlar;

namespace SesAsistani;

/// <summary>
/// İki sekmeli ana pencere: "Metni Oku" (TTS) ve "Konuşmayı Yaz" (STT).
/// Üstteki renkli şerit o an hangi işlemin aktif olduğunu gösterir.
/// </summary>
public class AnaForm : Form
{
    private readonly Okuyucu _okuyucu = new();
    private readonly Dinleyici _dinleyici = new();

    private readonly Label _aktifIslem = new()
    {
        Dock = DockStyle.Top, Height = 40, TextAlign = ContentAlignment.MiddleCenter,
        Font = new Font("Segoe UI", 13, FontStyle.Bold), ForeColor = Color.White
    };
    private readonly TabControl _sekmeler = new() { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10) };

    // TTS
    private readonly TextBox _txtOkunacak = new() { Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 11) };
    private readonly ComboBox _cmbSes = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
    private readonly NumericUpDown _numHiz = new() { Minimum = -10, Maximum = 10, Value = 0, Width = 55 };
    private readonly NumericUpDown _numDuzey = new() { Minimum = 0, Maximum = 100, Value = 90, Width = 60 };
    private readonly Button _btnOku = new() { Text = "Başlat", Width = 90 };
    private readonly Button _btnDuraklat = new() { Text = "Duraklat", Width = 90 };
    private readonly Button _btnDurdur = new() { Text = "Durdur", Width = 90 };
    private readonly Button _btnTemizleTts = new() { Text = "Temizle", Width = 90 };
    private readonly Button _btnWav = new() { Text = "WAV Kaydet", Width = 100 };
    private readonly ProgressBar _prgOkuma = new() { Dock = DockStyle.Bottom, Height = 14 };

    // STT
    private readonly ComboBox _cmbTaniyici = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 230 };
    private readonly RadioButton _rdDikte = new() { Text = "Dikte", Checked = true, AutoSize = true };
    private readonly RadioButton _rdKomut = new() { Text = "Komut modu", AutoSize = true };
    private readonly Button _btnDinle = new() { Text = "Mikrofonu Aç", Width = 120 };
    private readonly Button _btnSustur = new() { Text = "Mikrofonu Kapat", Width = 120 };
    private readonly Button _btnTemizleStt = new() { Text = "Temizle", Width = 80 };
    private readonly Button _btnTxt = new() { Text = ".txt Kaydet", Width = 90 };
    private readonly ProgressBar _prgMikrofon = new() { Width = 120, Height = 16, Margin = new Padding(8, 8, 0, 0) };
    private readonly TextBox _txtYazilan = new() { Multiline = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 11) };
    private readonly ListBox _lstGecmis = new() { Dock = DockStyle.Right, Width = 330, IntegralHeight = false, Font = new Font("Consolas", 9) };

    public AnaForm()
    {
        Text = "YMH219 - Ses Asistanı (TTS / STT) | Emirhan Günay";
        Size = new Size(960, 580);
        MinimumSize = new Size(820, 480);
        StartPosition = FormStartPosition.CenterScreen;

        _sekmeler.TabPages.Add(TtsSekmesi());
        _sekmeler.TabPages.Add(SttSekmesi());
        Controls.Add(_sekmeler);
        Controls.Add(_aktifIslem);

        SesleriYukle();
        TaniyicilariYukle();
        OlaylariBagla();
        ArayuzuGuncelle();
    }

    private TabPage TtsSekmesi()
    {
        var sayfa = new TabPage("🔊 Metni Oku (Text-to-Speech)") { Padding = new Padding(8) };
        var ayarlar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 38 };
        ayarlar.Controls.AddRange(new Control[] { Etiket("Ses:"), _cmbSes, Etiket("Hız:"), _numHiz, Etiket("Ses düzeyi:"), _numDuzey });
        var butonlar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 40 };
        butonlar.Controls.AddRange(new Control[] { _btnOku, _btnDuraklat, _btnDurdur, _btnTemizleTts, _btnWav });

        sayfa.Controls.Add(_txtOkunacak);
        sayfa.Controls.Add(ayarlar);
        sayfa.Controls.Add(_prgOkuma);
        sayfa.Controls.Add(butonlar);
        _txtOkunacak.Text = "Nesne tabanlı programlama dersi için hazırlanan ses asistanına hoş geldiniz.";
        return sayfa;
    }

    private TabPage SttSekmesi()
    {
        var sayfa = new TabPage("🎤 Konuşmayı Yaz (Speech-to-Text)") { Padding = new Padding(8) };
        var ust = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 38 };
        ust.Controls.AddRange(new Control[] { Etiket("Tanıyıcı:"), _cmbTaniyici, _rdDikte, _rdKomut, Etiket("Mikrofon:"), _prgMikrofon });
        _rdDikte.Margin = _rdKomut.Margin = new Padding(8, 6, 0, 0);
        var butonlar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 40 };
        butonlar.Controls.AddRange(new Control[] { _btnDinle, _btnSustur, _btnTemizleStt, _btnTxt });
        var komutBilgi = new Label
        {
            Dock = DockStyle.Bottom, Height = 22, ForeColor = Color.DimGray,
            Text = "Komut modu: " + string.Join(", ", Dinleyici.Komutlar.Select(k => $"\"{k}\""))
        };

        sayfa.Controls.Add(_txtYazilan);
        sayfa.Controls.Add(_lstGecmis);
        sayfa.Controls.Add(ust);
        sayfa.Controls.Add(komutBilgi);
        sayfa.Controls.Add(butonlar);
        return sayfa;
    }

    private static Label Etiket(string metin) => new() { Text = metin, AutoSize = true, Margin = new Padding(6, 8, 0, 0) };

    private void SesleriYukle()
    {
        foreach (var ses in _okuyucu.Sesler())
        {
            _cmbSes.Items.Add(new SesOgesi(ses.Name, $"{ses.Name} ({ses.Culture.Name}, {ses.Gender})"));
        }
        if (_cmbSes.Items.Count == 0) return;

        // Türkçe ses (örn. Microsoft Tolga) varsa varsayılan olarak onu seç
        var turkce = _okuyucu.Sesler().Select((s, i) => (s, i)).FirstOrDefault(x => x.s.Culture.Name == "tr-TR");
        _cmbSes.SelectedIndex = turkce.s != null ? turkce.i : 0;
    }

    private void TaniyicilariYukle()
    {
        foreach (RecognizerInfo r in Dinleyici.YukluTaniyicilar()) _cmbTaniyici.Items.Add(new TaniyiciOgesi(r));
        if (_cmbTaniyici.Items.Count > 0) _cmbTaniyici.SelectedIndex = 0;
        else { _cmbTaniyici.Items.Add("(yüklü tanıyıcı yok)"); _cmbTaniyici.SelectedIndex = 0; }
    }

    private void OlaylariBagla()
    {
        _btnOku.Click += (_, _) => Oku();
        _btnDuraklat.Click += (_, _) => _okuyucu.DuraklatDevam();
        _btnDurdur.Click += (_, _) => _okuyucu.Durdur();
        _btnTemizleTts.Click += (_, _) => { _okuyucu.Durdur(); _txtOkunacak.Clear(); _prgOkuma.Value = 0; };
        _btnWav.Click += (_, _) => WavKaydet();
        _cmbSes.SelectedIndexChanged += (_, _) => { if (_cmbSes.SelectedItem is SesOgesi s) _okuyucu.SesSec(s.Ad); };
        _numHiz.ValueChanged += (_, _) => AyarlariUygula();
        _numDuzey.ValueChanged += (_, _) => AyarlariUygula();
        _okuyucu.DurumDegisti += (_, _) => UI(ArayuzuGuncelle);
        _okuyucu.IlerlemeDegisti += (_, yuzde) => UI(() => _prgOkuma.Value = yuzde);

        _btnDinle.Click += (_, _) => DinlemeyiBaslat();
        _btnSustur.Click += (_, _) => { _dinleyici.Durdur(); ArayuzuGuncelle(); };
        _btnTemizleStt.Click += (_, _) => { _txtYazilan.Clear(); _lstGecmis.Items.Clear(); };
        _btnTxt.Click += (_, _) => MetniKaydet();
        _dinleyici.Tanindi += (_, s) => UI(() => SonucIsle(s));
        _dinleyici.SesSeviyesi += (_, seviye) => UI(() => _prgMikrofon.Value = Math.Clamp(seviye, 0, 100));
        _dinleyici.Reddedildi += (_, mesaj) => UI(() => _lstGecmis.Items.Add($"{DateTime.Now:HH:mm:ss}  ?? {mesaj}"));
        AyarlariUygula();
    }

    private void AyarlariUygula() => _okuyucu.Ayarla((int)_numHiz.Value, (int)_numDuzey.Value);

    private void Oku()
    {
        try
        {
            _okuyucu.Oku(_txtOkunacak.Text);
        }
        catch (ArgumentException ex)
        {
            MessageBox.Show(ex.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show("Ses çıkış aygıtı kullanılamıyor.\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void WavKaydet()
    {
        if (string.IsNullOrWhiteSpace(_txtOkunacak.Text)) return;
        using var dlg = new SaveFileDialog { Filter = "WAV ses dosyası|*.wav", FileName = "okuma.wav" };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            Cursor = Cursors.WaitCursor;
            _okuyucu.WavOlarakKaydet(_txtOkunacak.Text, dlg.FileName);
            MessageBox.Show("Ses dosyası oluşturuldu.", "Tamam");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            MessageBox.Show("WAV kaydedilemedi: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void DinlemeyiBaslat()
    {
        if (_cmbTaniyici.SelectedItem is not TaniyiciOgesi oge)
        {
            MessageBox.Show(
                "Bu bilgisayarda konuşma tanıma motoru bulunamadı.\n" +
                "Ayarlar > Zaman ve dil > Konuşma bölümünden bir konuşma paketi yükleyin.",
                "Konuşma Servisi Yok", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        try
        {
            _dinleyici.Baslat(oge.Bilgi, _rdKomut.Checked ? DinlemeModu.Komut : DinlemeModu.Dikte);
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show(
                "Mikrofona erişilemedi.\nMikrofonun bağlı olduğunu ve Windows gizlilik ayarlarında " +
                "masaüstü uygulamalarının mikrofona erişimine izin verildiğini kontrol edin.\n\nAyrıntı: " + ex.Message,
                "Mikrofon Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        catch (Exception ex) when (ex is ArgumentException or PlatformNotSupportedException)
        {
            MessageBox.Show("Konuşma tanıma başlatılamadı: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        ArayuzuGuncelle();
    }

    private void SonucIsle(TanimaSonucu s)
    {
        _lstGecmis.Items.Add($"{s.Zaman:HH:mm:ss}  %{s.Guven * 100,3:0}  {s.Metin}");
        _lstGecmis.TopIndex = _lstGecmis.Items.Count - 1;

        if (s.Mod == DinlemeModu.Dikte)
        {
            _txtYazilan.AppendText(s.Metin + " ");
            return;
        }

        // Komut modu
        switch (s.Metin)
        {
            case "read text": _txtOkunacak.Text = _txtYazilan.Text; Oku(); break;
            case "stop reading": _okuyucu.Durdur(); break;
            case "clear text": _txtYazilan.Clear(); break;
            case "new line": _txtYazilan.AppendText(Environment.NewLine); break;
            case "save file": MetniKaydet(); break;
        }
    }

    private void MetniKaydet()
    {
        if (_txtYazilan.TextLength == 0)
        {
            MessageBox.Show("Kaydedilecek metin yok.", "Bilgi");
            return;
        }
        using var dlg = new SaveFileDialog { Filter = "Metin|*.txt", FileName = $"yazilan_{DateTime.Now:yyyyMMdd_HHmm}.txt" };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            File.WriteAllText(dlg.FileName, _txtYazilan.Text);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show("Kaydedilemedi: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>Aktif işlem şeridini ve buton durumlarını günceller.</summary>
    private void ArayuzuGuncelle()
    {
        bool okuyor = _okuyucu.Okuyor, duraklatildi = _okuyucu.Duraklatildi, dinliyor = _dinleyici.Dinliyor;

        (_aktifIslem.Text, _aktifIslem.BackColor) = (okuyor || duraklatildi, dinliyor) switch
        {
            (true, true) => (duraklatildi ? "AKTİF: Okuma duraklatıldı + Mikrofon dinleniyor" : "AKTİF: Metin okunuyor + Mikrofon dinleniyor", Color.Purple),
            (true, false) => (duraklatildi ? "AKTİF: Okuma duraklatıldı" : "AKTİF: Metin sesli okunuyor", duraklatildi ? Color.DarkOrange : Color.RoyalBlue),
            (false, true) => ($"AKTİF: Mikrofon dinleniyor ({_dinleyici.Mod})", Color.Crimson),
            _ => ("Hazır – aktif işlem yok", Color.SlateGray)
        };

        _btnDuraklat.Text = duraklatildi ? "Devam Et" : "Duraklat";
        _btnDuraklat.Enabled = okuyor || duraklatildi;
        _btnDurdur.Enabled = okuyor || duraklatildi;
        _btnOku.Enabled = _cmbSes.Items.Count > 0;

        _btnDinle.Enabled = !dinliyor;
        _btnSustur.Enabled = dinliyor;
        _cmbTaniyici.Enabled = _rdDikte.Enabled = _rdKomut.Enabled = !dinliyor;
    }

    private void UI(Action islem)
    {
        if (IsDisposed || !IsHandleCreated) return;
        if (InvokeRequired) BeginInvoke(islem);
        else islem();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _dinleyici.Dispose();
        _okuyucu.Dispose();
        base.OnFormClosing(e);
    }

    private sealed record SesOgesi(string Ad, string Gosterim)
    {
        public override string ToString() => Gosterim;
    }

    private sealed record TaniyiciOgesi(RecognizerInfo Bilgi)
    {
        public override string ToString() => $"{Bilgi.Culture.DisplayName}";
    }
}
