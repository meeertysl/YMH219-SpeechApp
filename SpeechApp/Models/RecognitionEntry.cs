namespace SpeechApp.Models;

/// <summary>
/// Konuşma tanıma sonucunun tek bir kaydı: ne zaman, ne söylendi, tanıma güveni.
/// </summary>
public class RecognitionEntry
{
    public DateTime Time { get; }
    public string Text { get; }

    /// <summary>Tanıma motorunun güven skoru (0 ile 1 arası).</summary>
    public float Confidence { get; }

    public RecognitionEntry(DateTime time, string text, float confidence)
    {
        Time = time;
        Text = text;
        Confidence = Math.Clamp(confidence, 0f, 1f);
    }

    /// <summary>Zaman damgalı liste satırı.</summary>
    public override string ToString() => $"[{Time:HH:mm:ss}] {Text}  (güven: %{Confidence * 100:0})";
}
