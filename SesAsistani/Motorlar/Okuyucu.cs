using System.Speech.Synthesis;

namespace SesAsistani.Motorlar;

/// <summary>
/// Metni sesli okuyan sınıf (Text-to-Speech). SpeechSynthesizer'ı sarar.
/// </summary>
public sealed class Okuyucu : IDisposable
{
    private readonly SpeechSynthesizer _sentezleyici = new();
    private Prompt? _aktifOkuma;

    public bool Okuyor => _sentezleyici.State == SynthesizerState.Speaking;
    public bool Duraklatildi => _sentezleyici.State == SynthesizerState.Paused;

    /// <summary>Durum her değiştiğinde (okuyor/duraklatıldı/hazır) tetiklenir.</summary>
    public event EventHandler? DurumDegisti;
    /// <summary>Okuma ilerledikçe 0-100 arası yüzde bildirir.</summary>
    public event EventHandler<int>? IlerlemeDegisti;

    private int _metinUzunlugu = 1;

    public Okuyucu()
    {
        _sentezleyici.SetOutputToDefaultAudioDevice();
        _sentezleyici.StateChanged += (_, _) => DurumDegisti?.Invoke(this, EventArgs.Empty);
        _sentezleyici.SpeakProgress += (_, e) =>
            IlerlemeDegisti?.Invoke(this, Math.Min(100, (e.CharacterPosition + e.CharacterCount) * 100 / _metinUzunlugu));
        _sentezleyici.SpeakCompleted += (_, e) =>
        {
            if (e.Prompt == _aktifOkuma) IlerlemeDegisti?.Invoke(this, e.Cancelled ? 0 : 100);
        };
    }

    /// <summary>Yüklü sesler (ad, cinsiyet, dil).</summary>
    public IEnumerable<VoiceInfo> Sesler() =>
        _sentezleyici.GetInstalledVoices().Where(v => v.Enabled).Select(v => v.VoiceInfo);

    public void SesSec(string ad) => _sentezleyici.SelectVoice(ad);

    public void Ayarla(int hiz, int sesDuzeyi)
    {
        _sentezleyici.Rate = Math.Clamp(hiz, -10, 10);
        _sentezleyici.Volume = Math.Clamp(sesDuzeyi, 0, 100);
    }

    public void Oku(string metin)
    {
        if (string.IsNullOrWhiteSpace(metin))
            throw new ArgumentException("Okunacak metin girilmedi.");
        Durdur();
        _metinUzunlugu = Math.Max(1, metin.Length);
        _aktifOkuma = _sentezleyici.SpeakAsync(metin);
    }

    /// <summary>Okuyorsa duraklatır, duraklatılmışsa devam ettirir.</summary>
    public void DuraklatDevam()
    {
        if (Okuyor) _sentezleyici.Pause();
        else if (Duraklatildi) _sentezleyici.Resume();
    }

    public void Durdur()
    {
        if (Duraklatildi) _sentezleyici.Resume();
        _sentezleyici.SpeakAsyncCancelAll();
    }

    /// <summary>Metni hoparlör yerine WAV dosyasına kaydeder (senkron).</summary>
    public void WavOlarakKaydet(string metin, string dosyaYolu)
    {
        Durdur();
        try
        {
            _sentezleyici.SetOutputToWaveFile(dosyaYolu);
            _sentezleyici.Speak(metin);
        }
        finally
        {
            _sentezleyici.SetOutputToDefaultAudioDevice();
        }
    }

    public void Dispose()
    {
        _sentezleyici.SpeakAsyncCancelAll();
        _sentezleyici.Dispose();
    }
}
