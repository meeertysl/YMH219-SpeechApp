namespace SpeechApp.Models;

/// <summary>Uygulamanın o anda yaptığı işlem; arayüzde açıkça gösterilir.</summary>
public enum AppState
{
    Idle,
    Speaking,
    Paused,
    Listening
}

public static class AppStateExtensions
{
    /// <summary>Durum çubuğunda gösterilecek açıklama.</summary>
    public static string Describe(this AppState state) => state switch
    {
        AppState.Speaking => "● METİN OKUNUYOR (Text-to-Speech)",
        AppState.Paused => "❚❚ OKUMA DURAKLATILDI",
        AppState.Listening => "● DİNLENİYOR (Speech-to-Text, mikrofon açık)",
        _ => "■ HAZIR (işlem yok)"
    };
}
