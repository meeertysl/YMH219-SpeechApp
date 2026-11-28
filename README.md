# YMH219-SpeechApp — Speech-to-Text / Text-to-Speech Uygulaması

[![Build](https://github.com/meeertysl/YMH219-SpeechApp/actions/workflows/build.yml/badge.svg)](https://github.com/meeertysl/YMH219-SpeechApp/actions/workflows/build.yml)

Ses ile metin arasında çift yönlü dönüşüm yapan Windows Forms uygulaması:
yazılan metni sesli okur (**Text-to-Speech**), mikrofondan alınan konuşmayı metne çevirir (**Speech-to-Text**).
Nesne Tabanlı Programlama (YMH 219) dersi ek uygulama ödevidir.

**Öğrenci:** İsmet Mert Uysal — **No:** 250542017

## Kullanılan Teknolojiler
- C# / .NET 8 (Windows Forms)
- NuGet: [`System.Speech`](https://www.nuget.org/packages/System.Speech) 8.0.0 — Windows'un yerleşik konuşma altyapısı
  (`SpeechSynthesizer`, `SpeechRecognitionEngine`, `DictationGrammar`)

## Kurulum ve Çalıştırma
Gereksinimler: Windows 10/11, Visual Studio 2022 (".NET masaüstü geliştirme" iş yükü) veya .NET 8 SDK, **mikrofon** (Speech-to-Text için).

```bash
git clone https://github.com/meeertysl/YMH219-SpeechApp.git
cd YMH219-SpeechApp
dotnet run --project SpeechApp
```

Visual Studio ile: `SpeechApp.sln` dosyasını açın ve **F5** ile çalıştırın (NuGet paketi otomatik yüklenir).

### Ortam notları
- **Text-to-Speech** için Windows'ta en az bir ses yüklü olmalıdır (Ayarlar → Zaman ve dil → Konuşma). Türkçe ses varsa varsayılan olarak seçilir.
- **Speech-to-Text** için Windows'ta bir konuşma tanıma dili yüklü olmalıdır. Hangi dillerin kullanılabildiği "Tanıma dili" listesinde görünür.
  Türkçe tanıma motoru yüklü değilse başka bir motor (ör. İngilizce) seçilir ve o dilde konuşmanız gerekir.
- Mikrofon için Windows Ayarları → Gizlilik → Mikrofon bölümünde masaüstü uygulamalarına erişim izni verilmelidir.

## Özellikler
**Metinden Konuşmaya**
- Metin kutusundaki metni sesli okuma; **Oku (Başlat)**, **Duraklat / Devam Et**, **Durdur** ve **Temizle**
- Yüklü seslerden seçim ve okuma hızı ayarı

**Konuşmadan Metne**
- Mikrofondan alınan konuşmayı metin alanına aktarma; **Dinlemeyi Başlat**, **Durdur**, **Temizle**
- Yüklü tanıma dillerinden seçim ve canlı mikrofon düzeyi göstergesi
- Tanınan her ifadenin zaman damgası ve güven skoruyla listelenmesi
- Dönüştürülen metni `.txt` dosyasına kaydetme

**Genel**
- Üstteki renkli durum çubuğunda aktif işlem açıkça gösterilir: HAZIR / METİN OKUNUYOR / OKUMA DURAKLATILDI / DİNLENİYOR
- Aynı anda tek işlem yapılır (okuma sırasında dinleme kapalıdır; hoparlör sesinin mikrofona karışması önlenir)
- Ses motoru, mikrofon veya konuşma tanıma motoru yoksa anlaşılır bir hata mesajı gösterilir; uygulama kapanmaz

## Proje Yapısı
```
SpeechApp/
├── Models/AppState.cs                 # Uygulama durumu ve durum metinleri
├── Models/RecognitionEntry.cs         # Zaman damgalı tanıma sonucu
├── Services/TextToSpeechService.cs    # SpeechSynthesizer sarmalayıcısı
├── Services/SpeechToTextService.cs    # SpeechRecognitionEngine sarmalayıcısı
├── Services/TextFileSaver.cs          # .txt kaydetme
├── Services/SpeechException.cs        # Ortama bağlı hatalar
├── MainForm.cs                        # Arayüz
└── Program.cs
```

## Ekran Görüntüleri
![Metin okutma](SpeechApp/ekran1.png)
![Konuşma tanıma](SpeechApp/ekran2.png)

## Bilinen Sınırlamalar / Geliştirme Notları
- `System.Speech` yalnızca Windows'ta çalışır.
- Tanıma doğruluğu Windows'taki konuşma tanıma motoruna, dile ve mikrofon kalitesine bağlıdır; Türkçe motor her bilgisayarda yüklü değildir.
- Dinleme sürekli moddadır; ifadeler Windows motoru bir cümleyi bitirdiğine karar verince listelenir.
