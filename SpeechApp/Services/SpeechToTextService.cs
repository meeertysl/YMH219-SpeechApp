using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Speech.Recognition;
using SpeechApp.Models;

namespace SpeechApp.Services;

/// <summary>
/// Windows'un yerleşik konuşma tanıma motoru (System.Speech.Recognition) ile
/// mikrofondan alınan konuşmayı metne çevirir.
/// Olaylar arka plan iş parçacıklarında tetiklenir; arayüz kendisi UI iş parçacığına geçmelidir.
/// </summary>
public class SpeechToTextService : IDisposable
{
    private SpeechRecognitionEngine? _engine;

    /// <summary>Bir ifade tanındı.</summary>
    public event Action<RecognitionEntry>? Recognized;

    /// <summary>Mikrofon ses düzeyi (0-100); mikrofonun çalıştığını göstermek için.</summary>
    public event Action<int>? AudioLevelChanged;

    /// <summary>Dinleme beklenmedik şekilde durdu (ör. mikrofon çıkarıldı).</summary>
    public event Action<string>? Failed;

    public bool IsListening => _engine != null;

    /// <summary>Yüklü konuşma tanıma motorları (her biri bir dil).</summary>
    public static IReadOnlyList<RecognizerInfo> GetRecognizers() =>
        SpeechRecognitionEngine.InstalledRecognizers().ToList();

    /// <summary>
    /// Dinlemeye başlar. Motor veya mikrofon yoksa <see cref="SpeechException"/> fırlatır.
    /// </summary>
    public void Start(RecognizerInfo? recognizer)
    {
        if (IsListening)
        {
            return;
        }

        IReadOnlyList<RecognizerInfo> installed = GetRecognizers();
        if (installed.Count == 0)
        {
            throw new SpeechException(
                "Bilgisayarda yüklü bir konuşma tanıma motoru bulunamadı. " +
                "Windows Ayarları → Zaman ve dil → Konuşma bölümünden bir konuşma tanıma dili ekleyin.");
        }

        RecognizerInfo info = recognizer ?? PickDefault(installed);
        SpeechRecognitionEngine? engine = null;
        try
        {
            engine = new SpeechRecognitionEngine(info);
            engine.SetInputToDefaultAudioDevice(); // Mikrofon yoksa InvalidOperationException
            engine.LoadGrammar(new DictationGrammar());
            engine.SpeechRecognized += OnSpeechRecognized;
            engine.AudioLevelUpdated += (_, e) => AudioLevelChanged?.Invoke(e.AudioLevel);
            engine.RecognizeCompleted += OnRecognizeCompleted;
            engine.RecognizeAsync(RecognizeMode.Multiple);
            _engine = engine;
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or COMException
                                       or UnauthorizedAccessException or IOException)
        {
            engine?.Dispose();
            throw new SpeechException(
                "Mikrofon bulunamadı veya kullanılamıyor. Bir mikrofon bağlı olduğundan ve Windows Ayarları → " +
                $"Gizlilik → Mikrofon bölümünde erişime izin verildiğinden emin olun. ({ex.Message})", ex);
        }
    }

    /// <summary>Dinlemeyi durdurur.</summary>
    public void Stop()
    {
        SpeechRecognitionEngine? engine = _engine;
        _engine = null;
        if (engine == null)
        {
            return;
        }

        engine.SpeechRecognized -= OnSpeechRecognized;
        engine.RecognizeCompleted -= OnRecognizeCompleted;
        try
        {
            engine.RecognizeAsyncCancel();
            engine.Dispose();
        }
        catch (Exception ex) when (ex is InvalidOperationException or ObjectDisposedException)
        {
            // Zaten kapanmış
        }

        AudioLevelChanged?.Invoke(0);
    }

    private void OnSpeechRecognized(object? sender, SpeechRecognizedEventArgs e)
    {
        string text = e.Result.Text?.Trim() ?? string.Empty;
        if (text.Length > 0)
        {
            Recognized?.Invoke(new RecognitionEntry(DateTime.Now, text, e.Result.Confidence));
        }
    }

    private void OnRecognizeCompleted(object? sender, RecognizeCompletedEventArgs e)
    {
        if (e.Error != null && _engine != null)
        {
            Stop();
            Failed?.Invoke($"Dinleme durdu: {e.Error.Message}");
        }
    }

    /// <summary>Türkçe motor varsa onu, yoksa arayüz diline uyan motoru, o da yoksa ilkini seçer.</summary>
    private static RecognizerInfo PickDefault(IReadOnlyList<RecognizerInfo> installed)
    {
        string uiLanguage = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        return installed.FirstOrDefault(r => r.Culture.TwoLetterISOLanguageName == "tr")
               ?? installed.FirstOrDefault(r => r.Culture.TwoLetterISOLanguageName == uiLanguage)
               ?? installed[0];
    }

    public void Dispose()
    {
        Stop();
    }
}
