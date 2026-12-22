# Relios Kırp

Videodan istediğin parçaları **kayıpsız** kesip ayrı dosyalar olarak kaydeden, tamamen çevrimdışı Windows programı.

- Görüntü ve ses **yeniden kodlanmaz**: kaydedilen parçalar aslıyla bayt bayt aynıdır, kalite kaybı olmaz, saniyeler sürer.
- Her parça kaydedildikten sonra **doğrulanır**: görüntü ve ses paketleri aslıyla karşılaştırılır, ilk ve son kare denetlenir.
  Programın çözemediği bir kodekte (ör. CineForm) parça yine kesilir ve paketleri doğrulanır; yalnızca önizleme ve çözerek
  yapılan denetim olmaz (sonuçta yazılır).
- MOV / MP4'te parça tam işaretlenen karede başlar. MKV, WebM, TS ve AVI'de, işaretlenenin hemen önceki anahtar karesinden başlar
  (bu biçimlerde kayıpsız kesimin gereği). Ses, parçada görünen son karenin bitişine kadar sürer.
- Bütün ses izleri (adlarıyla), altyazılar ve bölüm işaretleri olduğu gibi kalır.
- Çıktı kaynakla aynı biçimdedir: MOV, MP4, MKV, WebM, TS ve AVI kendi biçiminde kalır. Başka biçimler (FLV, WMV, MPG / VOB, MXF,
  OGV…) kayıpsız yazılabilen MKV'ye kaydedilir. AVI'de ve DVD'de (VOB) sıkıştırılmamış ses aynı örneklerle yeniden yazılır.
- Önizleme sesli oynatılır; kare kare ilerlenir (← →), anahtar kareler arasında gezilir (Shift + ← →).

## Kullanım

1. Videoyu pencereye sürükle (ya da "Video aç", Ctrl + O).
2. Başlangıç karesine git, **Başlangıç** (I); bitiş karesine git, **Bitiş** (O). Bitiş karesi parçaya dahildir.
3. **Parça ekle** (Enter). İstediğin kadar parça ekleyebilirsin; her biri ayrı dosya olur.
4. **Kaydet** (Ctrl + S). Parçalar varsayılan olarak videonun yanına `ad_kırp1.mov`, `ad_kırp2.mov` … adıyla kaydedilir (tek parça
   da `ad_kırp1`); dosya adındaki numara listede görünen numaradır. Var olan dosyanın üzerine yazılmaz. Kaydettikten sonra yeni parça
   eklersen Kaydet yalnızca yenisini kaydeder; işaretlediğin ama eklemediğin seçim de onunla kaydedilir. Hepsi kaydedilmişse
   Ctrl + S bir şey kaydetmez; "yeniden kaydet" düğmesi önce sorar. Parça dosyada işaretlediğinden farklı bir yerden başlıyorsa
   (önceki anahtar kare) listede yazar. Kayıt yeri "Değiştir" ile seçilir, "Videonun yanına kaydet" ile geri alınır.

## Teknik

- C# WPF, .NET Framework 4.8 (Windows 10 ve 11'in kendi parçası), tek exe, kurulum gerektirmez, yönetici izni istemez.
- Motor: FFmpeg 9.0.3 + dav1d 1.5.5, resmî kaynaktan, commit'i denetlenerek, **ağ desteği olmadan** (yalnızca dosya ve boru
  protokolü) derlenir ve exe'nin içinde gömülüdür. İlk açılışta kullanıcının klasörüne (`%LOCALAPPDATA%\Relios Kırp`) açılır,
  her açılışta SHA-256 ile doğrulanır; program açıkken kilitlidir.
- Programın internete bağlanan hiçbir kodu yoktur (GitHub denetimleri kaynağı ve derlenmiş exe'yi tarar).
- Lisanslar: FFmpeg LGPL 2.1+, dav1d BSD 2-Clause (motorun yanındaki `lisanslar` klasöründe).

## Denetimler (GitHub Actions)

`relios-kirp.yml`: hızlı derleme + birim; motorun derlenmesi (önbellekli); Windows 11 ve Windows 10 benzeri makinelerde birim,
motor, kesim (49 deneme videosu: H.264 B-kareli, HEVC açık GOP, AV1, VP9, ProRes, MPEG-TS, MKV + Opus, değişken kare hızı,
çok ses izi, döndürülmüş video, AVI, FLV, MPEG-2, parçalı MP4, geç başlayan ses, sessiz ses izi, kareler arasında uzun boşluk,
zaman kodu, içi yenilenen H.264, DVD sesi, programın çözemediği kodekler … her birinde baştan, ortadan, sondan, tam anahtar
kareden ve rastgele parçalar; programın kendi doğrulaması, ayrıca çözülen karelerin ve MOV / MP4'te bütün ses izlerinin her
örneğinin bağımsız karşılaştırması) ve gerçek pencereyle uçtan uca denetim (ekran görüntüleriyle).

Geliştirirken yerelde (Linux) denemek için: `yerel/` (motorun aynısı, kesim denetimleri, pencere kodu dahil tip denetimi).
