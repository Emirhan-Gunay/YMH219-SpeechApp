using System.Globalization;
using System.Speech.Recognition;

namespace SesAsistani.Motorlar;

/// <summary>Dinleme modu.</summary>
public enum DinlemeModu
{
    Dikte,  // Serbest konuşma -> metin
    Komut   // Yalnızca tanımlı komutlar
}

/// <summary>Tanıma sonucu.</summary>
public record TanimaSonucu(DateTime Zaman, string Metin, double Guven, DinlemeModu Mod);

/// <summary>
/// Mikrofondan konuşmayı metne çeviren sınıf (Speech-to-Text).
/// </summary>
public sealed class Dinleyici : IDisposable
{
    /// <summary>Komut modunda tanınan sözcükler (tanıyıcı dili İngilizce olduğundan İngilizce).</summary>
    public static readonly string[] Komutlar = { "read text", "stop reading", "clear text", "new line", "save file" };

    private SpeechRecognitionEngine? _motor;

    public bool Dinliyor => _motor != null;
    public DinlemeModu Mod { get; private set; }

    public event EventHandler<TanimaSonucu>? Tanindi;
    public event EventHandler<int>? SesSeviyesi;      // 0-100 mikrofon seviyesi
    public event EventHandler<string>? Reddedildi;    // Anlaşılamayan konuşma

    public static IReadOnlyList<RecognizerInfo> YukluTaniyicilar() =>
        SpeechRecognitionEngine.InstalledRecognizers();

    public void Baslat(RecognizerInfo taniyici, DinlemeModu mod)
    {
        if (Dinliyor) return;

        var motor = new SpeechRecognitionEngine(taniyici);
        try
        {
            motor.LoadGrammar(mod == DinlemeModu.Dikte ? new DictationGrammar() : KomutGramer(taniyici.Culture));
            motor.SetInputToDefaultAudioDevice(); // Mikrofon yoksa InvalidOperationException
        }
        catch
        {
            motor.Dispose();
            throw;
        }

        motor.SpeechRecognized += (_, e) =>
            Tanindi?.Invoke(this, new TanimaSonucu(DateTime.Now, e.Result.Text, e.Result.Confidence, Mod));
        motor.SpeechRecognitionRejected += (_, _) => Reddedildi?.Invoke(this, "Konuşma anlaşılamadı.");
        motor.AudioLevelUpdated += (_, e) => SesSeviyesi?.Invoke(this, e.AudioLevel);

        motor.RecognizeAsync(RecognizeMode.Multiple);
        _motor = motor;
        Mod = mod;
    }

    public void Durdur()
    {
        if (_motor == null) return;
        _motor.RecognizeAsyncCancel();
        _motor.Dispose();
        _motor = null;
        SesSeviyesi?.Invoke(this, 0);
    }

    private static Grammar KomutGramer(CultureInfo kultur)
    {
        var secenekler = new Choices(Komutlar);
        var builder = new GrammarBuilder(secenekler) { Culture = kultur };
        return new Grammar(builder) { Name = "Komutlar" };
    }

    public void Dispose() => Durdur();
}
