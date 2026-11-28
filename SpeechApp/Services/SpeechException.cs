namespace SpeechApp.Services;

/// <summary>
/// Ses/mikrofon/konuşma motoru gibi ortama bağlı hataları kullanıcıya anlaşılır
/// bir mesajla iletmek için kullanılır (uygulama çökmez, arayüz mesajı gösterir).
/// </summary>
public class SpeechException : Exception
{
    public SpeechException(string message) : base(message)
    {
    }

    public SpeechException(string message, Exception inner) : base(message, inner)
    {
    }
}
