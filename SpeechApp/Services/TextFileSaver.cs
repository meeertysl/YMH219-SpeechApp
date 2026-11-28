using System.Text;

namespace SpeechApp.Services;

/// <summary>Dönüştürülen metni yerel bir .txt dosyasına kaydeder.</summary>
public static class TextFileSaver
{
    public static void Save(string path, string text)
    {
        try
        {
            File.WriteAllText(path, text, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new SpeechException($"Dosya kaydedilemedi: {ex.Message}", ex);
        }
    }
}
