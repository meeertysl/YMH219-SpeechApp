using System.Speech.Synthesis;

namespace SpeechApp.Services;

/// <summary>
/// Windows'un yerleşik ses motoru (System.Speech.Synthesis) ile metni sesli okur.
/// Olaylar arka plan iş parçacıklarında tetiklenebilir; arayüz kendisi UI iş parçacığına geçmelidir.
/// </summary>
public class TextToSpeechService : IDisposable
{
    private readonly SpeechSynthesizer _synthesizer = new();

    /// <summary>Okuma bitti (sonuna gelindi veya durduruldu).</summary>
    public event Action? Completed;

    /// <summary>Okuma sırasında hata oluştu.</summary>
    public event Action<string>? Failed;

    public TextToSpeechService()
    {
        _synthesizer.SetOutputToDefaultAudioDevice();
        _synthesizer.SpeakCompleted += (_, e) =>
        {
            if (e.Error != null)
            {
                Failed?.Invoke($"Metin okunurken hata oluştu: {e.Error.Message}");
            }

            Completed?.Invoke();
        };
    }

    public bool IsPaused => _synthesizer.State == SynthesizerState.Paused;

    /// <summary>Şu anda konuşuyor veya duraklatılmış durumda mı?</summary>
    public bool IsBusy => _synthesizer.State != SynthesizerState.Ready;

    /// <summary>Bilgisayarda yüklü ve etkin seslerin listesi.</summary>
    public IReadOnlyList<VoiceInfo> GetVoices() =>
        _synthesizer.GetInstalledVoices().Where(v => v.Enabled).Select(v => v.VoiceInfo).ToList();

    /// <summary>
    /// Metni okumaya başlar.
    /// </summary>
    /// <param name="rate">Hız: -10 (yavaş) ile 10 (hızlı) arası.</param>
    /// <param name="volume">Ses düzeyi: 0 ile 100 arası.</param>
    public void Speak(string text, string? voiceName, int rate, int volume)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new SpeechException("Okutulacak bir metin yazın.");
        }

        if (GetVoices().Count == 0)
        {
            throw new SpeechException(
                "Bilgisayarda yüklü bir ses (TTS) bulunamadı. Windows Ayarları → Zaman ve dil → Konuşma bölümünden ses ekleyin.");
        }

        try
        {
            if (!string.IsNullOrEmpty(voiceName))
            {
                _synthesizer.SelectVoice(voiceName);
            }

            _synthesizer.Rate = Math.Clamp(rate, -10, 10);
            _synthesizer.Volume = Math.Clamp(volume, 0, 100);
            _synthesizer.SpeakAsync(text);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            throw new SpeechException($"Metin okunamadı: {ex.Message}", ex);
        }
    }

    public void Pause()
    {
        if (_synthesizer.State == SynthesizerState.Speaking)
        {
            _synthesizer.Pause();
        }
    }

    public void Resume()
    {
        if (_synthesizer.State == SynthesizerState.Paused)
        {
            _synthesizer.Resume();
        }
    }

    /// <summary>Okumayı tamamen durdurur.</summary>
    public void Stop()
    {
        bool wasPaused = IsPaused;
        _synthesizer.SpeakAsyncCancelAll();
        if (wasPaused)
        {
            _synthesizer.Resume(); // İptalin işlenmesi için duraklatma kaldırılır
        }
    }

    public void Dispose()
    {
        _synthesizer.Dispose();
    }
}
