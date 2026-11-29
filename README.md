# YMH219 – Ses Asistanı (Text-to-Speech / Speech-to-Text)

İki sekmeli bir Windows Forms uygulamasıdır:
- **Metni Oku (TTS):** Yazılan metni seçilen sesle okur, ilerlemeyi çubukta gösterir, istenirse WAV dosyasına kaydeder.
- **Konuşmayı Yaz (STT):** Mikrofondan alınan konuşmayı metne çevirir. **Dikte** ve **Komut** olmak üzere iki modu vardır.

Pencerenin üstündeki renkli şerit o an **hangi işlemin aktif olduğunu** gösterir.

## Kullanılan Teknolojiler
- C# / .NET 8, Windows Forms
- NuGet: **System.Speech 8.0.0**
  - `SpeechSynthesizer` (okuma, WAV çıktısı)
  - `SpeechRecognitionEngine`, `DictationGrammar`, `Choices` / `GrammarBuilder` (komut grameri)

## Kurulum ve Çalıştırma
1. `git clone https://github.com/<kullanici-adi>/YMH219-SpeechApp.git`
2. `YMH219-SpeechApp.sln` dosyasını Visual Studio ile açın ve **F5** ile çalıştırın.  
   Komut satırından: `dotnet run --project SesAsistani`

### Konuşma tanıma gereksinimi
`System.Speech`, Windows'ta yüklü **masaüstü konuşma tanıyıcılarını** kullanır (Türkçe masaüstü tanıyıcısı yoktur, genellikle İngilizce kullanılır):
1. **Ayarlar > Zaman ve dil > Dil ve bölge** → **English (United States)** ekleyin ve **Konuşma tanıma** paketini indirin.
2. **Ayarlar > Gizlilik ve güvenlik > Mikrofon** → masaüstü uygulamalarına izin verin.

Tanıyıcı veya mikrofon yoksa uygulama kapanmaz, ne yapılacağını anlatan bir hata mesajı gösterir.

## Temel Özellikler
**Metni Oku**
- **Başlat**, **Duraklat / Devam Et**, **Durdur**, **Temizle**
- **Ses seçimi** (ad, dil, cinsiyet bilgisiyle; Türkçe ses varsa otomatik seçilir), **hız** (-10…10) ve **ses düzeyi** (0…100)
- Okuma **ilerleme çubuğu**
- Metni **WAV ses dosyası** olarak kaydetme

**Konuşmayı Yaz**
- **Mikrofonu Aç / Kapat**, **Temizle**, **.txt Kaydet**
- Canlı **mikrofon ses seviyesi göstergesi**
- Tanınan sonuçlar **zaman damgası ve güven yüzdesi** ile listelenir
- **Komut modu:** `read text`, `stop reading`, `clear text`, `new line`, `save file` komutlarıyla uygulamayı sesle kontrol etme

## Sınıf Yapısı
| Sınıf | Görevi |
|---|---|
| `Motorlar/Okuyucu` | `SpeechSynthesizer` sarmalayıcısı: oku, duraklat/devam, durdur, WAV kaydet; `DurumDegisti` ve `IlerlemeDegisti` olayları |
| `Motorlar/Dinleyici` | `SpeechRecognitionEngine` sarmalayıcısı: dikte/komut modları; `Tanindi`, `SesSeviyesi`, `Reddedildi` olayları |
| `Motorlar/TanimaSonucu` | Tanıma sonucu (`record`) |
| `AnaForm` | Sekmeli arayüz, aktif işlem şeridi, hata mesajları |

## Ekran Görüntüleri
| Metni Oku | Okuma sırasında | Konuşmayı Yaz |
|---|---|---|
| ![Metni Oku](docs/screenshots/01-metni-oku.png) | ![Okunuyor](docs/screenshots/02-okunuyor.png) | ![STT](docs/screenshots/03-konusmayi-yaz.png) |

## Bilinen Sınırlamalar / Geliştirme Notları
- `System.Speech` yalnızca Windows'ta çalışır; Türkçe dikte desteği yoktur.
- Komut modu sözcükleri, yüklü tanıyıcı İngilizce olduğu için İngilizcedir.

## Öğrenci Bilgileri
- **Ad Soyad:** Emirhan Günay
- **Öğrenci No:** 250541013
- **Ders:** YMH219 – Nesne Tabanlı Programlama
