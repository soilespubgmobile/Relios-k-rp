# Relios Kırp: devir notu

Kullanıcıyla her zaman Türkçe konuş. Kısa ve doğrudan ol. Depo herkese açık: kullanıcının bilgisayarının ayrıntıları
(yollar, ayarlar) buraya yazılmaz; parola ve e-posta asla yazılmaz.

## Kullanıcının kararları (16 Aralık 2026)
- İki yeni program: **Relios Kırp** (bu depo; GitHub'da adı `Relios-k-rp`, programın adı "Relios Kırp") ve **Relios Ara**
  (`soilespubgmobile/Relios-Ara`). Önce Kırp, sonra Ara.
- "2 programı da yap, GitHub'a bağla, testleri orada da yap", "sorunsuz kusursuz stabil olmalı", "çevrimdışı, ağ kodu olmasın",
  "mantıklı bulduğun bir şey varsa ekle; sade, anlaşılır, profesyonel".
- Çalışma dalı `surum-1.0.0`. **main'e ve sürüm yayınına yalnızca kullanıcı onaylayınca.**
- Sürüm kuralı: düzeltme 1.0.1, özellik 1.1.0; commit mesajı sürümle başlar.
- GitHub koşusunu canlı izleme; ~30 dk sonra bak.

## Program
- C# WPF, .NET Framework 4.8, tek exe (derleme adı ASCII `Relios Kirp`; kullanıcıya verilen dosya `Relios Kırp.exe`).
  Kurulum yok, yönetici izni yok; yalnızca `%LOCALAPPDATA%\Relios Kırp`a yazar (motor, ayarlar.txt, gunluk.txt).
- Motor: `motor/derle.sh` (FFmpeg n9.0.3 76c070aa…, dav1d 1.5.5 6c7bee68…; LGPL, `--disable-network`, yalnızca file / pipe).
  CI'da derlenir, önbellekte durur; exe'ye gömülür (`motor/ffmpeg.exe`, `motor/ffprobe.exe`, `lisans/*`).
- Kesim (`Cekirdek/Kesim.cs`): başlangıçtan önceki anahtar kareye `-ss`, işaretlenen kare `-itsoffset` ile 0 (tam sayı µs),
  temiz bitiş (çözme sırasında, içeride kalanların hepsi dışarıdakilerden önce gösteriliyor; sonda 0-3 fazla kare olabilir, boşluk
  asla), `-c copy`, bütün ses / altyazı / bölümler. MOV/MP4'te düzenleme listesiyle tam başlangıç; MKV / WebM / TS / AVI anahtar
  kareden. Yarım dosya `ad.<pid>.part.uz`, bitince var olanın üzerine yazmadan yerleşir.
- Doğrulama (`Cekirdek/Dogrulama.cs`): görüntü ve ses paketlerinin MD5'i aslıyla; damga eşlemesi; ilk karenin zamanı 0 (MOV);
  son kare; baş ve sonun hatasız çözülmesi (dizinsiz kaplarda ya da ≤30 sn'de tamamı); MOV'da ses örnekleri ±4 örnek.
  Doğrulanamayan çıktı silinmez: `ad.dogrulanamadi.uz`.
- Pencere (`Arayuz/`): önizleme (motor BGRA kare verir; oynatırken ses waveOut ile, saat sestir), kare kare (KareDizini),
  zaman çizelgesi (küçük resimler, ses dalgası, anahtar kareler, parçalar, seçim; Ctrl + tekerlek yakınlaştırır), parçalar,
  kayıt yeri (Windows'un klasör seçme penceresi), Kaydet (parça başına plan → kesim → doğrulama, ilerleme, durdurma).
- Kısayollar: Boşluk oynat / duraklat, ← → kare, Shift + ← → anahtar kare, Home / End, I / O, Enter parça ekle, Esc seçimi
  kaldır, Ctrl + O, Ctrl + S, + / − yakınlaştır.

## Denetimler
- `--birim-kontrol <rapor>` (motorsuz; `Kontrol/BirimDenetimleri.cs` Linux'ta da derlenir), `--motor-kontrol <rapor>`,
  `--kesim-kontrol <rapor> --videolar <klasör>`, `--pencere-kontrol <rapor> --ekran <klasör> --videolar <klasör>`.
  Denetimler geçici bir klasörde çalışır (kullanıcının klasörüne dokunmaz).
- Deneme videoları: `deneme/uret.sh <klasör>` (Ubuntu'nun FFmpeg'iyle, 17 dosya; r_bozuk ve p_yalniz_ses açılmamalı).
- Exe ve ekran görüntüleri günlüğe base64 yazılır (`EXE-BASLA` / `E|`, `RESIM-BASLA` / `R|`).
- Yerel (Linux) çekirdek denemesi: geçici net8.0 projesi Cekirdek + Kontrol/Rapor + BirimDenetimleri + KesimDenetimleri'ni derler,
  `Motor.DenemeYollari` ile sistem FFmpeg'i kullanılır (FFmpeg 6.1'de AV1 başlangıcı hatalı: yalnızca CI'daki 9.0.3 sonucu geçerli).

## Durum
- 16 Aralık: çekirdek yerelde 14 biçimde 125 / 131 (kalan 6'sı yalnızca yerel FFmpeg 6.1'in AV1 hatası). Pencere, denetimler ve
  CI yazıldı; ilk GitHub koşusu bekleniyor.
