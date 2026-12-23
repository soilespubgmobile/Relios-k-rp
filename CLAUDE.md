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
- 16 Aralık 15:13: "şuana kadar ne yaptıysan GitHub'a yükle, yaptığın her şeyi detaylıca yaz, başka Claude'a geçeceğim". Bu notun
  ve aşağıdaki değişikliklerin yüklenmesi bu istekle yapıldı. Yayın ya da main onayı verilmedi.
- 16 Aralık 18:26: "hata var mı kapsamlı incele". 21:00: "devam". 21:11: "yeni Claude'a geçeceğiz, GitHub bağlı olacak, en son kaldığımız
  yerden devam edelim, her şeyi bilsin": aşağıdaki DEVİR (21:20) bu istekle yazıldı ve yüklendi.

## DEVİR (23 Aralık 2026, 02:15): Kırp 1.0.3, dal `surum-1.0.3`; önce bunu, sonra aşağıdaki 1.0.2'yi oku
23 Aralık 01:16 kullanıcı: "Tekrardan bak gözünden kaçan mantıksız düzeltilmesi gereken bişey varmı". Davranış incelemesi (kod okuyarak)
on madde verdi (kullanıcının gördüğü ortak listede 1, 2, 3, 5-11; 4 ve 12-19 Relios Ara'nın). 01:33: **"14 hariç hepsini düzelt"**
(14 Ara'nın). Düzeltmeler 1.0.3 (1.0.2'nin exe'si kullanıcıya verilmişti); dal `surum-1.0.3` (surum-1.0.2'den). **main'e ve yayına
dokunulmadı; kullanıcı onaylamadan dokunma.** "Zevk meselesi" listesi (Kutu'da Enter, boş liste yazısı, çizelgeye tıklayınca oynatma
durması, Delete tuşu, çakışan parçalar, pencere boyutu) onaya dahil değil: dokunulmadı.
- Kurallar pencereden ayrı: `Cekirdek/KayitKurali.cs` (`Numaralar`, `Kaydedilecekler`, `DugmeYazisi`, `Ozet`); birimde `KayitKurallari`.
- **1 ve 5 (numara, dosya adı):** listede ve zaman çizelgesinde görünen numara dosya adındaki numaradır. Kaydedilmeye başlanan parçanın
  numarası donar (`_parcaNo`); öbürleri verilmiş en büyük numaradan (`_enBuyukNo`, kaldırılan parçanınki de sayılır) sonra zaman
  sırasıyla. Hiç kayıt yokken numara = sıra. Tek parça da numaralı: `ad_kırp1` (`Cikti.Ad(v, klasör, no)`; eskiden `ad_kırp`, sonra
  eklenen `ad_kırp2` olunca 1 eksik kalıyordu). Yeniden kayıtta numara aynı, ad `_kırp1_2` (üzerine yazılmaz).
- **2:** kaydedilmiş parça (`Kaydedildi` = doğrulandı) dosyası taşınsa da yeniden kaydedilmez (eski `KayitYerinde` `File.Exists`
  istiyordu).
- **3:** kaydedilmemiş parça varken işaretli seçim de kaydedilir (parça olarak eklenir; düğme "2 parçayı kaydet"). Kapatırken ve yeni
  video açarken eklenmemiş seçim için de sorulur (`KaybolacakIs`).
- **6:** hepsi kaydedilmişken Ctrl + S kaydetmez, durum satırında söyler (`KaydetAsync(klavyeden: true)`); "yeniden kaydet" düğmesi
  önce sorar ("Parçalar zaten kaydedildi").
- **7:** özet doğrulanamayanı ayrı yazar ("doğrulanamadı (dosyası silinmedi…)"); doğrulanırken hata da "doğrulanamadı" sayılır.
- **8:** kayıt klasörü yoksa "Kayıt klasörü bulunamadı" (izin yoksa eskisi gibi); o an seçilen klasör yalnızca o kayıtta kullanılır
  (eskiden kalıcı oluyordu). "Videonun yanına kaydet" düğmesi (seçili klasör varken görünür). "Değiştir" ile videonun klasörü seçilince
  o klasör saklanır (eskiden gizlice "videonun yanına"ya dönülüyordu).
- **9:** birden çok dosya bırakılınca ilki açılır, durum satırında söylenir (`DosyalariBirakAsync`).
- **10:** kayıt sürerken "Video aç" kapalı, ipucu nedenini söyler.
- **11:** parçanın dosyadaki aralığı işaretlenenden farklıysa (önceki anahtar kare, sonda fazla kare, içi yenilenen video) listede
  ikinci satırın altında "Dosyada: … → …" (`Kesim.DosyadakiAralik`, `AralikFarkli`, `ParcaKaydi.Dosyada`).
- **Denetimler:** birim 151 (Linux), kesim 556 (49 video; Linux), tip denetimi. Pencerede 5c-5g (numaralar 4,1,2,3 ve 4,1,2,5,3,6; Ctrl + S;
  "yeniden kaydet" sorusu; olmayan klasör; videonun yanına; eklenmemiş seçimde soru; taşınan dosya; seçim parçayla), 6 (iki dosya
  bırakma, MKV `_kırp1`, "Dosyada"), 9 ("Video aç" kayıt sürerken kapalı). **Pencere denetimleri yalnızca tip denetiminden geçti; GitHub
  sonucu GÖRÜLMEDİ.** Kullanıcının sözü: "Githuba gönderince sonuçlara 24 saat sonra bakarsın": gönderince koşuyu bekleme, yoklama.
- **Sonuç (23 Aralık 04:36): 42b2d94, CI 51190093366 iki Windows'ta yeşil** (koşu ~2 saat GitHub sırasında bekledi): birim 177 + 177, motor
  50, kesim 556, pencere 107 (5c-5g, 6, 9'un hepsi), açılış tamam. Ekran `05b-yeniden` (numaralar 4,1,2,5,3,6, "Dosyada" satırları,
  "Videonun yanına kaydet") ve `06-mkv` ("Dosyada: 0:02.000 → 0:06.033") düzgün. Exe 31.430.656 bayt, SHA-256
  `1822de62ae99b07d203c75b663352fda956ca389846c569f8ea65a72dfb690fa`: kullanıcıya verildi. **main + yayın sorulmadı; onaysız yapma.**

## DEVİR (22 Aralık 2026, 01:45): Kırp 1.0.2, dal `surum-1.0.2`; önce bunu, sonra aşağıdaki 18 Aralık'ı oku
21 Aralık 00:48 kullanıcı: "kırpa da titizlikle incele kapsamlı bak". surum-1.0.1 (e6fced5) baştan sona okundu ve denendi: bozuk parça
ya da veri kaybı yok; 11 kusur bulundu (8'i deneyle, 3'ü okuyarak), numaralı rapor verildi. 22 Aralık 00:56: **"Hepsini düzelt"**.
Düzeltmeler 1.0.2 (sürüm kuralı); yeni dal `surum-1.0.2` (surum-1.0.1'den). **main'e ve yayına dokunulmadı; kullanıcı onaylamadan dokunma**
(1.0.1'in main + yayın sorusu da hâlâ yanıtsız).

**Bu commit: tip denetimi, Linux'ta birim 132 / 132 ve 49 deneme videosunda kesim 556 / 556 (`yerel/dene.sh`). Yeni denetimler eski kodda
(e6fced5) düşüyor. GitHub sonucu GÖRÜLMEDİ; pencere denetimleri (5b, 7d, 7e) yalnızca tip denetiminden geçti.**
1. **Sessiz ses izi (yanlış "Doğrulanamadı"):** sessiz izin paketleri birbirinin aynısıdır; doğrulama parçanın ilk paketini aslında
   bulduğu İLK benzer yere hizalıyor, sonra "başında eksik / sonuna kadar gitmiyor" diyordu (OBS'de susturulmuş mikrofon izi). Şimdi
   bütün benzeyen yerler toplanır, önce beklenen yerdeki (zamanı tutan) denenir (`Dogrulama.Karsilastir` + `yakinlik`, `Yakin`, `SesTol`);
   duran görüntüde de aynısı. Bozuk parça yine yakalanır (denendi: bayt bozma, geç başlayan, erken biten, 10 ms kaymış ses).
2. **Motorun çözemediği kodek (yanlış "Doğrulanamadı"):** CineForm, PNG, ADPCM, TTA gibi izler çözülemediği için "çözülürken hata" deniyordu.
   `Motor.CozebilirAsync` (motorun `-codecs` listesi, bir kez okunur); çözülemeyen iz yalnızca paket paket karşılaştırılır, özet bunu söyler
   ("Bu programın çözemediği iz çözülerek denetlenmedi (paketleri aslıyla aynı): …"; `DogrulamaSonucu.Cozulemeyen`, `GoruntuCozuldu`).
   Çözülebilen izlerin çözme denetimi sürer. Bozuk ve yarım saniye kısa parça yakalanıyor.
3. **Yeniden Kaydet eski parçaları ikinci kez kaydediyordu.** Seçim (kullanıcıya rapor edildi): kayıttan sonra liste durur; Kaydet yalnızca
   kaydedilmemiş (ya da kaydedilememiş) parçaları kaydeder; hepsi kaydedilmişse ve yeni seçim varsa yalnızca seçimi ("Seçimi kaydet");
   hepsi kaydedilmiş ve seçim yoksa düğme "N parçayı yeniden kaydet" olur (yeni dosyalar; üzerine yazılmaz). Dosyası silinmiş parça
   kaydedilmemiş sayılır. Dosya adındaki numara sabit: sonradan eklenen sıradaki numarayı alır (`_parcaNo`, `Kaydedilecekler`,
   `KayitYerinde`, `HepsiKaydedildi`; `_kaydedildi` kalktı).
4. **Ses son kareden yarım ile 2,5 kare önce bitiyordu** (`-t` çözme sırasındaki yerde kesiyordu). Şimdi görüntü paketleri kendi yerinde
   süzgeçle kesilir (`Sonlu`), ses ve altyazı parçada görünen son karenin bitişine kadar alınır (`KesimPlani.BitisUs`); ses en çok bir
   paket (AAC'de ~21 ms) uzun olabilir, kısa olamaz. Doğrulama sesin parçanın sonundan sonra sürmediğini de denetler.
5. **Kareler arasında 20 sn'den uzun boşluk** (değişken kare hızı): ileri kare tuşu boşluğun başında ilerlemiyor, O bitişi videonun sonuna
   koyuyordu. `KareDizini.SonrakiAsync` / `OncekiAsync` / `KareAsync` aranan yöne doğru okuyarak bulur.
6. **Anahtar kare çizgileri:** 200 sn'den uzun videoda yakınlaştırınca çizgiler yalnızca imlecin gezdiği yerde çıkıyordu. Görünen aralık
   değişince o aralık okunur (`ZamanCizelgesi.GorunumDegisti`, `AnahtarlariOkuAsync(gecikmeli)`, 200 ms bekleyerek).
7. **MOV / MP4'te iz adları** (OBS'nin "Masaüstü", "Mikrofon" adları) parçada kayboluyordu: motor adı `name` diye okur, `title` diye yazar.
   Adlar başlık olarak verilir (`TasinacakAd`, `Kesim.EtiketDegeri`).
8. **Zaman kodu** her parçada videonun başındakiyle başlıyordu. Parçanın ilk karesinin zaman kodu yazılır
   (`ZamanKoduHesabi.Ilerlet`; kare atlamalı 29,97 / 59,94 dahil; çözülemeyen zaman koduna dokunulmaz).
9. **IDR'siz (içi yenilenen) H.264 / HEVC, MOV / MP4:** "anahtar" görünen kare kurtarma noktasıdır; işaretlenen kare ondan sonraki
   yenilenme aralığındaysa parça "Başlangıç işareti işaretlenen kareyi göstermiyor" diye doğrulanamıyordu. Tam o kareden başlatmak
   yeniden kodlamadan olmaz (dosyada gidilebilen kare o noktadır; oynatıcı hep oradan çözer). Yapılan: anahtar kareden çözmeye başlanıp
   gösterilen ilk kareye bakılır (`Inceleme.IlkGosterilenAsync`); işaretlenenden sonraysa parça o anahtar kareden hemen önceki kareden
   başlatılır, bir önceki anahtar kareden çözülerek (`Kesim.GosterilenBaslangicAsync`, `KesimPlani.IstenenBas`): işaretlenenden biraz
   önce ama doğru görüntüyle, doğrulanarak. Sonuçta "Başlangıç: işaretlenenden biraz önce (…)" yazar. Olağan videoda hiçbir şey değişmez
   (plan başına bir kısa ölçüm eklenir).
10. **PCM sesli DVD (VOB) hiç kesilemiyordu** (MKV `pcm_dvd`yi saklayamaz). Ses çözülüp aynı örneklerle yazılır: 16 bit `pcm_s16le`,
    20 / 24 bit `pcm_f32le` (`Kesim.PcmKodlayicisi`; doğrulama örnekleri birebir karşılaştırır). **Bu sırada bulunan ayrı hata:** AVI +
    sıkıştırılmamış seste başlangıç anahtar kare değilse motor, yeniden yazılan sesin 0'dan önceki kısmını atıyor, ses işaretlenen kareden
    başlıyordu (parça doğrulanamazdı). Ses yeniden yazılırken bütün zamanlar anahtar kare 0 olacak kadar kaydırılır (`kay`).
11. **README:** hangi kabın olduğu gibi kaldığı, hangisinin MKV'ye yazıldığı cümlesi koda uyduruldu; yeni davranışlar eklendi.
- **Denetimler:** `deneme/uret.sh` 16 yeni video (49): `za`-`zj`, `q6`, `ek_` (çözülemeyen kodekler; genel döngüye girmez).
  `KesimDenetimleri.EkDurumlarAsync`; her kesimde bağımsız ses denetimi artık son karenin bitişine göre (kısa: hz/200, sona kadar
  parçada hz/20). Birimde `AyniPaketler`, `KodekListesi`, `ZamanKodlari`, `KesimArgumanlari`. Pencerede 5b (yeniden kaydet), 7d (kare
  boşluğu), 7e (uzun videoda çizgiler); ekran görüntüleri `05b-yeniden`, `08-uzun-yakin`.
- **Sınanamayan:** pencere değişiklikleri yerelde çalıştırılamaz (yalnızca GitHub'da). Gerçek OBS / iPhone / kamera kayıtları ve
  kullanıcının bilgisayarı denenmedi (deneme videoları üretilmiş). CapCut'ın parçaları nasıl açtığı denenmedi.
- **Sonuç (23 Aralık 01:10): 1af1fd5, CI 50917394182 iki Windows'ta yeşil:** birim 158 + 158, motor 50, kesim 556, pencere 91 (5b: yalnızca
  yeni parça ve yalnızca seçim kaydedildi, sıradaki numarayla; 7d: kare boşluğunun hepsi; 7e: 200-240 sn'de 9 çizgi), açılış tamam (boşta
  işlemci 0). Ekran görüntüleri `05b-yeniden` ("4 parçayı yeniden kaydet") ve `08-uzun-yakin` düzgün. Exe 31.414.272 bayt, SHA-256
  `09d5c580b1e7922ec18b957632d41739543dc7514edab40a807c9d0cb620e299`: kullanıcıya verildi. **main + 1.0.2 yayını sorulmadı; onaysız yapma.**
  (22 Aralık kullanıcı: "Githuba gönderince sonuçlara 24 saat sonra bakarsın": gönderince koşuyu bekleme ya da yoklama.)
- Bilinen, değişmedi: AC-3 gibi kodeklerde sesi dosyanın sonuna varan parçada bağımsız ölçüm son örnekte ~0,009 fark gösterir (ölçümün
  kendisinden; paketler bayt bayt aynı; deneme videolarında yok).

## DEVİR (18 Aralık 2026, 02:40): Kırp 1.0.1, dal `surum-1.0.1`; önce bunu, sonra aşağıdaki 21:20'yi oku
01:32 kullanıcı: "titizlikle incele hata var mı"; hangisi diye sorulunca "İkisi de" (önce Kırp, sonra Ara). Kırp'ın bütün kodu satır
satır okundu. Düzeltmeler 1.0.1 (sürüm kuralı); yeni dal `surum-1.0.1` (surum-1.0.0'dan; main, bda3c1f, onun atası, fark yalnızca not).
İş akışı artık `surum-*` dallarında da çalışır. **main'e ve yayına kullanıcı onaylamadan dokunma.**
1. **Önizleme oynatması (gerçek hata):** ses görüntüden önce bitince (geç başlayan ya da erken biten ses, kısa ses izi) saat duvar
   saatine geçerken başlangıç yeri (`_bas`) çalınan süre kadar ileri alınıyordu; sonraki karelerin zamanı da o kadar kayıyordu:
   görüntü ses süresi kadar donuyor, oynatma o kadar geç bitiyordu (u_gec_ses.mp4'te 9 sn'den: 1,5 sn donma, son kare 13,47 sn > 12).
   Şimdi `_bas` oynarken değişmez, sesin çalındığı süre ayrı (`_sesSuresi`). Denetim `KesimDenetimleri.OynatmaSaatiAsync` (kesim
   denetiminin sonunda): ses aygıtı yerine saati duvar saati olan `SahteSes` (`Oynatici.SesAcici`, `ISesCikisi`; GitHub makinelerinde
   ses aygıtı yok, denetimlerde ses hiç çalınmıyordu); eski kodla düştüğü görüldü. Yerelde `bash yerel/dene.sh oynatma <klasör>`
   (motor derlenmediyse harness'a sistemin ffmpeg'i verilebilir: `harness.dll oynatma /usr/bin/ffmpeg /usr/bin/ffprobe <rapor> <klasör>`).
2. **Küçük resimler:** yüklenirken kaydırılınca, yakınlaştırılınca ya da ses izi değişince yarıda bırakılan resim (motor durdurulunca
   boş döner) "çözülemeyen" sayılıyor, şeritte o yer bir daha hiç yüklenmiyordu. Şimdi bırakılan yükleme işaretlenmez. Pencere
   denetimi 1b (yavaş sahte yükleyiciyle iki kez yakınlaştırıp geri; `ZamanCizelgesi.ResimlerTamam`, `OlmayanResimSayisi`).
3. **Ses dalgasının kendi iptali** (`_dalgaIptal`, `YeniDalga`): ses izi değişince önceki izin okuması arkada sürüyordu; açılamayan bir
   dosyayı açmayı denemek açık videonun dalgasını yarıda bırakıyordu (açmayla aynı iptal). Pencere denetimi 7c (f_cok_ses.mov,
   `SesIziSecDene`).
4. **Ayar dosyası:** kayıt yerinde geçersiz karakter varsa (bozulmuş ya da elle değiştirilmiş dosya) program hiç açılmıyordu
   (.NET Framework'te `Path.IsPathRooted` hata verir; "beklenmedik hata"). Şimdi önce karakterler denetlenir, okuma hatasında fabrika
   ayarı; yerine konamayan geçici ayar dosyası silinir. Birim denetimi.
- İncelenip sorun bulunmayanlar: kesim planı ve argümanlar, doğrulama (`OrnekKarsilastirici` dahil), süreç yönetimi ve iptal, motorun
  açılması, ses çıkışı (WAVEHDR / MMTIME düzeni x64), kare dizini, JSON, klavye sırası, kayıt akışı, klasör seçici, pencere kapanışı.
- Bilinen, tasarım: görüntüsü sesinden kısa videoda oynatma ses bitene kadar sürer (imleç sonda bekler).
- Yerelde: tip denetimi geçti; birim 95 / 95 (Linux); oynatma denetimi geçti.
- **053917c'nin CI'ı (50184280457): iki Windows'ta yeşil:** birim 121, motor 50, kesim 373 (oynatma: 90 kare, son kare 11,967 sn,
  en büyük atlama 0,033 sn, 2,98-2,99 sn), pencere 70 (1b: yarıda kalan 2 resim geri dönünce yüklendi, boş yer 0; 7c: 2. iz 0 / 2000
  kova, açılamayan dosyadan sonra 2000 / 2000), açılış tamam. Exe 31.354.880 bayt, SHA-256
  `bab156da6cb735b900a32948f758073f763625ed3609e8838b6ca47c39195f54`: kullanıcıya verildi (18 Aralık 03:12) sürüm notuyla;
  **main + 1.0.1 yayını onayı soruldu, yanıt bekleniyor (onaysız yapma).** Onay gelirse main'i surum-1.0.1'e ileri sar
  (`git push origin surum-1.0.1:main`; main onun atası); yayını kullanıcı açar: etiket `v1.0.1`, hedef `main`, başlık "Relios Kırp 1.0.1".

## DEVİR (16 Aralık 2026, 21:20): yeni oturum önce bunu, sonra Relios-Ara'nın CLAUDE.md'sini oku
**Yayın / main onayı hâlâ yok** (16:55'te soruldu, yanıt gelmedi; onaysız yapma). Kullanıcıya verilen son exe'ler: Kırp 45b7efc
(`b8974e5a…`), Ara 92d32eb (`53956b76…`). Sonrakilerin exe'si verilmedi.

**Sonraki oturum (21:20-): feff06c GitHub'da yeşil** (CI 49869655864, iki Windows: birim 116, motor 50, kesim 372, pencere 63; açılış
denetimi tamam: pencere 1143 ms, bellek 59 MB, boşta işlemci 0, kapanış 29 ms). **Exe kullanıcıya verildi** (21:50): `Relios Kırp.exe`,
31.344.128 bayt, SHA-256 `8fba95b61e42271dfa224aa0cc68fbe46c65622e2719aca01b9035635cde460b`. **main + 1.0.0 onayı yeniden soruldu, yanıt
bekleniyor (onaysız yapma).** Aşağıdaki "Yapılacaklar" 1-2 yapıldı. Aynı oturumda Ara'ya kullanıcının seçtiği a + b ve 4 hata düzeltmesi
(Ara notu).

**Yayın (17 Aralık 04:42): kullanıcı onay verdi** ("onay veriyorum başla": Kırp ve Ara için main + 1.0.0). main, surum-1.0.0'ın
bda3c1f'inden açıldı (önceden main yoktu; depoların varsayılan dalı hâlâ surum-1.0.0, değiştirilmedi). **GitHub yayınını (release) bu
oturum türü açamıyor** (REST 403: "Creating, editing, or deleting releases is not permitted for this session type"; GraphQL de kapalı).
Atlatılmadı (iş akışına yayın adımı eklenmedi). Kullanıcıya `Relios-Kirp-1.0.0.exe` (SHA-256 `8fba95b6…cde460b`, feff06c'nin CI'ı) ve
sürüm notu verildi; yayını kendisi açacak: etiket `v1.0.0`, hedef `main`, başlık "Relios Kırp 1.0.0". Ara aynı yoldan (Ara notu): 08:55'te
Ara'nın main'i açıldı (27fa4bb; kod 3be2711, CI 49975687608 iki Windows'ta yeşil), `Relios-Ara-1.0.0.exe` (SHA-256 `47ceaaf7…64b52e`) ve
sürüm notu verildi. **İki programda da bekleyen iş yok;** yayınları kullanıcı açacak.
**Ara 1.0.1 (18 Aralık 01:00):** kullanıcının "kapsamlı incele" isteğiyle Ara'da 8 düzeltme; Ara 1.0.0 hiç yayımlanmadı, Ara'nın main'i
1.0.1'e (2d027bb) taşındı, `Relios-Ara-1.0.1.exe` verildi (ayrıntı Ara notunda). Kırp'ta değişiklik yok.

**GitHub'da görülenler:**
- Kırp fb2d1a6 (açık GOP, iki kopya, `.part`; aşağıdaki "Kapsamlı inceleme"): CI 49836135396 iki Windows'ta yalnızca kesim denetiminde düştü
  (birim, motor, pencere, açılış geçti): `q2_avi_bkare.avi kare 180-238 | bağımsız: çıktının kareleri aslında ardışık bulunamadı`. Eski ve
  gerçek bir hata; yeni deneme videoları rastgele aralıkları kaydırınca ortaya çıktı. Bu commit'te düzeltildi (1. madde).
- Ara 21824fa (kapsamlı inceleme düzeltmeleri): CI 49836142158 iki Windows'ta yeşil: birim 150 + 150, dizin 44, pencere 47; kapatıp hemen
  yeniden açınca pencere 209-216 ms. Ara'da sonrasında değişiklik yok.

**Bu commit (yalnızca Kırp). Yerelde: tip denetimi, birim 90 / 90, CI seti 372 / 372 (33 video, yeni önizleme denetimi dahil), zor set
222 / 225 (bilinen 3: n1 AC-3 sonu iki kez, a_h264_bf3.mov o klasörde yok; 19 videonun önizlemesi doğru), açık GOP seti tamam. GitHub sonucu GÖRÜLMEDİ.**
1. **B-kareli AVI'nin sonu (CI'ın bulduğu):** AVI'de paketlerde gösterim zamanı yok, çözülerek bulunur (`GosterimZamanlariAsync`). Çözücü
   dosyanın sonunda son kareleri zamansız (N/A) veriyordu; o paketler çözme damgasıyla kalınca temiz bitiş son kareyi dışarıda bırakıyordu
   (sondan bir önceki kareye kadar kesince bir kare eksik; programın doğrulaması çözme sırasıyla baktığı için görmüyordu). Şimdi
   `Inceleme.GosterimZamanlari` (motorsuz, birim denetimli) zamansız karelere gösterim sırasıyla boşta kalan en küçük damgayı verir.
2. **B-kareli AVI genel (inceleme bulgusu; eski XviD / DivX AVI'lerin çoğu böyle):**
   - Önizleme işaretlenen kareden 1-2 kare öncesini gösteriyordu: çözücünün damgası = gösterim sırası + `has_b_frames`. Program kareleri
     gösterim sırasıyla numaralar (AVI'de damga = çözme sırası, sabit kare hızında aynı küme); motora damga + gecikme verilir
     (`Video.Gecikme`, `Video.GosterimKaymasi`, `BKareli` artık ondan).
   - Açık GOP'ta (XviD'in varsayılanı: anahtar kareden sonra gelen B-kareler ondan önce gösterilir) parçanın başında 1-3 kare eksik
     kalabiliyor, parçalar "Doğrulanamadı" çıkıyordu. Gösterim zamanı artık ilk anahtar kareye değil gecikmeye göre hizalanır; aralığın
     başında karesi çıkmayan öncü paketlere anahtar karenin öncesi verilir. Başlangıç anahtar karesi gösterim zamanına göre seçilir
     (`Kesim.PlanlaAsync` 1. adım pencereyi çözer); kopyalama ve ses yine paketin damgasından (AVI'de zaman paket sırasıdır). Öncü B-kareler
     parçada kalır: çözücüler atlar; çıkarılsa ses ile görüntü kayardı.
   - **Paketlenmiş B-kareli XviD / DivX** (bir pakette iki kare ve ardından boş bir yer tutucu; VOL başlığında "DivX…b…p" kullanıcı verisi)
     paket paket doğru kesilemiyor (parçalar çözülemiyordu): artık açılmıyor, ileti "Bu video eski bir XviD / DivX biçiminde (B-kareler
     paketlenmiş). Relios Kırp bu biçimi kayıpsız kesemiyor." (`PaketliBKareAsync`, `PaketliIsareti`, `VeriSatiri`). Desteklenmek istenirse:
     motorda `mpeg4_unpack_bframes` var, ama paket okuma (ffprobe süzgeç uygulayamaz), MD5 doğrulaması ve anahtar kare işaretleri (yer
     tutucuda da K bayrağı görüldü) ona göre değişmeli. Kullanıcıya sorulmadı; ister mi diye sorulabilir (özellik: 1.1.0).
3. **Önizleme her kapta tam kare (inceleme bulgusu; yeni önizleme denetimi buldu):** eskiden motora saniye verilip konum aranıyordu.
   TS / MPEG-PS'de motor saniyeyi ilk kareden sayıyor (önizleme bir sonraki kareyi gösteriyordu); açık GOP'ta (HEVC, H.264, MPEG-2)
   anahtar kareden hemen önceki kareler yerine anahtar kare; dosyanın başında B-kareli AVI ve FLV'de bambaşka bir kare; TS'nin sonunda
   bozuk kare. Şimdi (`Kareler.KonumArgumanlari`, `AlAsync`): `-copyts`, kare süzgeçte damgasıyla seçilir (`trim=start_pts=`), 0,5 sn
   geriden okunur (başa 0,5 sn'den yakınsa baştan: motor B-karelide konumu 0,13 sn geri alır, AVI / FLV'de başa yakın konum yanlış yere
   gidiyordu). Dizinsiz kapta (TS, MPEG-PS, FLV) motor gidilen yerden SONRAKİ ilk anahtar kareden başlıyor: önceki anahtar karenin 1 sn
   öncesine gidilir (pencere kare dizininden verir: `KareDizini.OncekiAnahtar(d + 1)`; bilinmiyorsa 10 sn geri). Oynatma da aynı yoldan
   (`Oynatici.Baslat(..., anahtar)`; görüntü `trim,setpts=PTS-(h)`, ses `atrim=start=,asetpts=PTS-(s)/TB`; geç başlayan ses yine
   sessizlikle dolar). Küçük resimler eskisi gibi (anahtar kare), yalnızca başa yakınsa `-ss` yok. Oynatma ve pencere Windows'ta, ilk kez
   GitHub'da çalışacak (oynatma komutları Linux motoruyla elle denendi: görüntü, ses ve geç ses dolgusu doğru). Kesimde de konum 0,5 sn'den
   küçükse `-ss` verilmez (aynı motor sorunu).
4. **Denetimler:** kesim denetiminde her videoya önizleme denetimi (baş, ilk üç anahtar karenin çevresi, orta, son; programın gösterdiği
   kare aslının çözülmüş karesiyle MD5), "sondan bir önceki kareye kadar" parçası; B-kareli AVI'de beklenen başlangıç çözülmüş anahtar
   karelerden (`AnahtarKareYerleriAsync`). Deneme setine `q4_avi_xvid_acikgop.avi`, `q5_avi_h264_acikgop.avi`, `p_xvid_paketli.avi`
   (açılmamalı; `OzelDurumlarAsync` iletiyi denetler). Birim denetimine gösterim zamanları (sonda zamansız kareler, açık GOP) ve paketlenmiş
   işareti. Rastgele aralıklar dosya listesine bağlı: video eklemek sonrakilerin aralıklarını değiştirir (q2 hatası böyle çıktı).

**Yapılacaklar:**
1. Bu commit'in CI koşusuna bak (`gh run list -R soilespubgmobile/Relios-k-rp`, iş başına ~25 dk; canlı izleme). Düşen varsa günlükte
   `HATA |` ara (`gh run view <id> -R soilespubgmobile/Relios-k-rp --log-failed`). En çok pencere ve açılış denetimine dikkat: önizleme ve
   oynatma komutları değişti.
2. Yeşilse: exe'yi `yerel/ci_al.py` ile win10 işinin günlüğünden çıkar (SHA denetle), kullanıcıya ver, bulguları kısaca anlat (açık GOP,
   iki kopya, B-kareli AVI, önizleme, paketlenmiş XviD), main + 1.0.0 onayını yeniden sor (son paragrafta, tek başına).
3. Bilinen, açık: AC-3 sonundaki 32 örnek (1.0.1 önerisi; aşağıda). Açık GOP'lu B-kareli AVI'de anahtar kare işaretleri çözme sırasından
   (`KareDizini`): Shift + → anahtar karenin 1-3 kare öncesine iner; oradan kesilirse parça bir önceki anahtar kareden başlar (fazla kare,
   eksik değil). 0,5 sn geriden okumanın kare adımı hızına etkisi ölçülmedi (anahtar kareden sonraki ilk ~0,6 sn'deki karelerde bir GOP
   fazla çözülür).
4. Ara: Ara'nın notu (bekleyen iş yok; kullanıcı isterse yarım tarama kaydı).

**Yerel çalışma (bu oturumda kullanılanlar):** `bash yerel/tip-denetimi.sh app/ReliosKirp ReliosKirp`, `bash yerel/dene.sh birim`,
`bash deneme/uret.sh /home/claude/calisma/v3 && bash yerel/dene.sh kesim /home/claude/calisma/v3` (~3 dk), zor set ve açık GOP seti
(`/home/claude/calisma/og`: `og1_mpeg2.ts`, `og2_h264.ts`, `og3_h264.mkv`, `og4_h264.mp4`; `yerel/`de üreticisi yok, c2 / c3 benzeri).
Rapor: `/home/claude/calisma/rapor.txt` (her satır OK / HATA). Çalışma ortamı oturumla silinebilir; kurulum aşağıda.

## Kapsamlı inceleme (16 Aralık 2026, 18:30-): kullanıcı "hata var mı kapsamlı incele" dedi
Yayın onayı gelmedi (sorulmuştu); onun yerine bu istek geldi. Kırp ve Ara baştan incelendi, yerelde denendi. **fb2d1a6'da (yerel: tip
denetimi, birim 83 / 83, kesim CI seti 270 / 270, zor set 187 / 190 (bilinen 3), açık GOP seti tamam; GitHub: CI 49836135396 yalnızca
q2_avi_bkare'de düştü, yukarıdaki DEVİR'de düzeltildi):**
- **Açık GOP'lu H.264 (gerçek hata, CI'da yoktu):** anahtar karesi önceki GOP'a başvuran videolarda (bazı kodlayıcılar, TV kayıtları)
  neredeyse her parça "Doğrulanamadı" çıkıyordu (yerelde 42 kesimden 26'sı): çözücü anahtar kareden başlayınca zararsız "mmco: unref
  short failure" yazıyor, çözme denetimi bunu hata sayıyordu. Ayrıca TS / MKV'de anahtar kareden sonra gelip ondan önce gösterilen kareler
  (önceki GOP'a başvurur, çözülemez) parçanın başında kalıyordu; bir kesimde de bu yüzden "ses başında eksik" çıkıyordu.
  Şimdi: kesim bu kareleri bırakır (`Kesim.Argumanlar`: anahtar olmayan ve zamanı başlangıç anahtar karesinden önce olan paketler,
  `noise=drop=(1-key)*lt(zaman, anahtar-1ms)`; MOV / MP4'te de, öbür kaplarda başlangıç süzgecinin içinde). Kapalı GOP'ta böyle kare yok,
  hiçbir şey değişmez (CI seti 270 / 270 aynı). Doğrulama bırakılanları bilir (`Dogrulama.Karsilastir(..., oncesiBirakilan)` her paketin
  aslındaki yerini döndürür; `ZamanlariKarsilastir` / `IstenenlerVarMi` bu yerlerle) ve yalnızca o uyarıyı göz ardı eder (`ZararsizUyari`).
  HEVC'nin açık GOP'u (CRA / RASL) ve MPEG-2 zaten sorunsuzdu. CI deneme setine `c2_h264_acikgop.ts`, `c3_h264_acikgop.mp4` eklendi.
- **Aynı anda açılan iki kopya (gerçek hata):** Gezgin'de iki video seçip "Birlikte aç" denince (ilk açılışta ya da yeni sürümde) iki kopya
  motoru aynı yere birlikte açmaya çalışıyor, birinin `File.Move`'u düşüp "Relios Kırp açılamadı" çıkıyordu. Şimdi motor
  `Local\ReliosKirp.Motor` kilidiyle sırayla açılır; dosya o an tutuluyorsa 4 kez denenir; lisans metinleri yazılamazsa geçilir.
  İş akışının açılış denetimine "aynı anda iki kopya (ilk açılış)" eklendi.
- Yarım dosya artıkları: kesilen dosya yerine konamazsa (ör. çok uzun yol) `.part` dosyası artık silinir; aynı süreç numarasını almış eski
  bir kopyadan kalan `.part` dosyası motor başlamadan silinir (motor `-n` ile üzerine yazmadığı için kesim düşerdi).
- İncelenip sorun bulunmayanlar: kesim planı, temiz bitiş, süreç yönetimi (iş nesnesi, iptal), kayıt akışı (durdurma, kapatma, disk yeri),
  açma akışı, parça listesi, ayarlar, günlük (1 MB'da döner).
- Bilinen, düzeltilmeyen: AC-3'ün sonundaki 32 örnek (aşağıda; kullanıcıya 1.0.1 için önerildi).

## Önceki devir (16 Aralık 2026, 16:40)
Bu oturum (16 Aralık 16:09'dan) önceki devir notunun 1-4. maddelerini yaptı. Kullanıcıya verilen son söz: Kırp kayıpsız ve hızlı kesiyor
(MOV/MP4 tam kareden, öbür kaplar önceki anahtar kareden başlar; sonda 0-3 fazla kare olabilir, eksik kare olmaz).

**Bitenler (GitHub'da kanıtlı):**
- c08e77f (kare adımları tek sıradan): CI 49804020822 iki Windows'ta yeşil: birim 102, motor 50, kesim 270, pencere 43.
- 8f61a13 (AVI düzeltmeleri, "Göster" düğmesi, iki AVI denemesi): CI 49801894989 yeşil; kesim 270 / 270.
- 4f43413 (MPEG-PS'de damgasız kare, `-fflags +genpts`, AVI'de değil): CI 49799358882 yeşil.
- Relios Ara 3b9a33f (kapatıp hemen yeniden açınca pencere geliyor): CI 49802069871 iki Windows'ta yeşil (pencere ~0,3 sn'de); exe
  kullanıcıya verildi (16:30, SHA-256 `85bd044f39f47345716f488dc955ad370e22c821047319127b67aed649bb3ecc`).

**Bu commit'te (yerel tip denetiminden geçti; GitHub sonucu GÖRÜLMEDİ):**
- **Klavye sırası tamam** (`Arayuz/AnaPencere.Video.cs`, "Klavye sırası" bölümü). ← / →, Shift + ← / →, I, O, Enter, Esc, Home / End, Boşluk
  ve aynı işi gören düğmeler (Başlangıç, Bitiş, Parça ekle, seçim kutusundaki ×, ok düğmeleri) tek sıraya giriyor:
  `SirayaKoy(Func<CancellationToken, Task>)` → `Task<bool>` (uygulandıysa true, bırakıldıysa false; işin hatası yalnızca isteyene gider,
  o zaman bekleyenler bırakılır). `_adimKusak` yerine her kuşağın `CancellationTokenSource`'u (`_adimIptal`): fareyle başka yere gidince,
  yeni video açılınca ya da pencere kapanınca (`AdimlariBirak`) bekleyenler bırakılıyor ve süren okuma (ffprobe) hemen durduruluyor
  (eskiden 600 sn'ye kadar süren anahtar kare araması bitene kadar sonraki tuşlar bekliyordu). Oynat düğmesi sırayı bırakıp hemen
  oynatır / duraklatır (`OynatDugmesi`); Boşluk sıradan çalışır (`OynatDurdurAsync`); `Oynat` artık sırayı silmez. `KaydetAsync` önce
  sıraya bir işaret koyup bekler (Ctrl + S'den önce basılan I / O / Enter uygulansın); işaret bırakıldıysa (fareyle başka yere gidildi,
  yeni video, pencere kapandı ya da önceki tuş okunamadı) kayıt başlamaz, günlüğe "Kayıt başlamadı" yazılır.
- **Aynı türden üç yarış kapandı:** pencere boyu değişince ekrandaki kare yerinde yeniden çözülüyor (imleci oynatmıyor, süren adımı iptal
  etmiyor; `AnaPencere.cs` `_boyutZamanlayici`); "oynatma bitti" haberi geç gelirse yeni başlayan oynatmaya dokunulmuyor ve sırada iş varken
  imleç ikinci kez istenmiyor (`OynatmaBitti`); motor hatası yalnızca kendi oynatmasını durduruyor (`Oynatici.Durdur(konum, kusak)`; eskiden
  o arada başlatılan yeni oynatmayı durdurabilirdi).
- Kapanınca anahtar kare okuması ve küçük resim yüklemeleri de durur (`ZamanCizelgesi.ResimleriBirak`).
- **Pencere denetimine eklenenler:** 2b (beklemeden 10 kez →; 10 kez ← + hemen I), 7b (`l_uzun_gop.mp4`, okuma penceresinin sınırı:
  `DiziniBosalt` ile 10 sn'den sonrası okunmamışken beklemeden 10 kez →, I, Shift + →, 2 kez →), 10 (kayıt sürerken kapatma: "Devam et";
  sonra doğrulanırken "Durdur ve kapat": `KaydetAsync` false, pencere 10 sn'de kapanır, yeni dosya / `*.part*` / motor süreci kalmaz).
  Denetimler artık `ParcaEkleAsync`, `SecimiKaldirAsync` kullanıyor (`ParcaEkle()` özel oldu, `SecimiKaldirDene()` kalktı).
- **İş akışına açılış denetimi** (`relios-kirp.yml`, pencere denetiminden sonra): gerçek exe `o_1080p60.mov` ile açılır (ilk açılış, motor
  yerine konur), pencere ve günlükte "Video açıldı" beklenir, bellek ve boşta işlemci (10 sn, sınır 8 sn) yazılır, `CloseMainWindow` →
  10 sn içinde kod 0; motor süreci ve "Relios Kirp" kalmaz; günlükte "açıldı" var, " HATA " yok.

**Sonuçlar (16:50):**
- 45b7efc: CI 49808103043 iki Windows'ta yeşil: birim 102, motor 50, kesim 270, **pencere 63** (yeni 20 denetimin hepsi: 2b, 7b
  "sınırda: ilk adım dosyanın okunmamış kısmını bekliyor", 10 "parça doğrulanırken kapatıldı (kapatıldığı an: Doğrulanıyor)", "kapanınca
  motor süreci kalmadı"). Açılış denetimi: pencere 481-715 ms (motor yerine konarak), video 714-1151 ms, bellek 60 MB, boşta 10 sn'de
  işlemci 0 sn, kapanış 35-39 ms (kod 0), motor süreci yok, günlük temiz. Ekran görüntüleri (01-07) incelendi: düzgün.
- **Exe kullanıcıya verildi** (16:55): `Relios Kırp.exe`, 31.324.160 bayt, SHA-256 `b8974e5a4605c052c118f24518b32a65a137d4a2d5f1ac91e9b7990ac3c7f713`.
  **main + 1.0.0 yayını için onayı soruldu; yanıt bekleniyor (onaysız yapma).**
- `yerel/ci_al.py` hatası düzeltildi (iki depoda): GitHub günlüğünün bazı satırlarında zaman damgasından önce BOM (U+FEFF) var; araç o
  satırları atlıyordu (bu koşunun exe'sinde 20 satır = 60.000 karakter eksikti, SHA denetimi yakaladı). Önceki Ara exe'si yeniden çıkarılıp
  denetlendi: aynı (85bd044f…).
- **Ses ölçümü (eski 2. madde) yapıldı:** `yerel/zor-videolar.sh`'de gürültülü AAC'ler `-aac_pns 0` ile (g1, g2, h1, i1, j1, o1, t1), AC-3
  (n1) tonlu sesle üretiliyor. Yerelde zor set: **61 hatadan 3'e** (187 / 190). Kalanlar: `a_h264_bf3.mov yok` (dosya o klasörde değil) ve
  n1'in sona kadar kesilen iki parçası: **gerçek ama çok küçük bir kusur, açıklandı:** asıl dosyada AC-3 sesin sonundaki 32 örneklik
  (0,67 ms) kodlayıcı dolgusu düzenleme listesiyle (süre 383.712, son paket 383.744'te biter) kırpılmış; sona kadar kesince program son paketi
  olduğu gibi kopyalıyor ama bu kırpma taşınmıyor: parçanın sesi aslından 32 örnek uzun (çözülmüş dolgu; duyulmaz; paketler aslıyla aynı,
  programın doğrulaması geçiyor). AAC'de (FFmpeg) kırpma son paketin süresinde tutulduğu için sorun yok (CI'daki kesimler bunu doğruluyor).
  Önceki notta "sona yakın örneklerdeki 0,13'lük fark ayrıca açıklanmadı" denen buydu (gürültülü seste dolgu daha büyük çıkıyordu).
  **Olası düzeltme (yapılmadı):** sona kadar kesimde, aslının ses izi düzenleme listesiyle bitiyorsa (izin sunum sonu < son paketin sonu)
  son ses paketinin süresi motorun `setts` süzgeciyle kısaltılır (`-bsf:a:i setts=duration=...`; motorda var). Önce Linux motoruyla
  denenmeli (`yerel/dene.sh kesim /home/claude/calisma/zor`: n1 geçmeli), CI'daki 270 kesim de geçmeli. Kullanıcıya önerildi (1.0.1).

**Yapılacaklar:**
1. Kullanıcının yayın onayı: onay gelirse `surum-1.0.0` → `main` ve 1.0.0 sürümü (exe ekli). Gelmezse bekle.
2. Kullanıcı isterse AC-3 sonundaki 32 örnek (yukarıda).
3. Relios Ara: Ara'nın notu (bu oturumda 92d32eb yüklendi: durum yazısı ve seçim düzeltmesi).

**Kullanıcının bu oturumdaki mesajları:** 16:10 "Relios Ara'yı masaüstü sağ tık menüsüne ekleyebilir miyiz" → yapılabileceği, ama Windows 11'de
"Daha fazla seçenek göster"in altında kalacağı söylendi → 16:12 "boşver", "iptal": **ekleme.** 16:25 "Relios Ara'yı ne zaman açsam daha önce
aranmış dosyalar sıfırdan aranıyor; bir yere kaydetse mi, mantıklı önerin var mı" → öneri verildi (Ara notu), hangi yazıyı gördüğü soruldu.

**Çalışma notları:** her C# değişikliğinden önce `bash yerel/tip-denetimi.sh app/ReliosKirp ReliosKirp` (önce `apt-get update` ve
`apt-get install -y dotnet-sdk-10.0`); çekirdek değişince `bash yerel/motor.sh` + `bash deneme/uret.sh /home/claude/calisma/v` +
`bash yerel/dene.sh kesim /home/claude/calisma/v`. Uzak adres küçük harfe dönebiliyor; gönderim yine çalışır:
`git -c push.negotiate=true push -q origin surum-1.0.0`. Getirirken: `git fetch -q origin "+refs/heads/surum-1.0.0:refs/remotes/origin/surum-1.0.0"`.
Kullanıcı Türkçe, kısa ve doğrudan yanıt ister; GitHub koşusunu canlı izleme, ~30 dk sonra bak; programa "mantıklı" bir şey eklemeden önce sor.

## Önceki devir (16 Aralık 2026, 16:15; özet)
Kare adımları tek sıradan (c08e77f) yüklendi; yapılacaklar 1-4 bu oturumda yapıldı (yukarıda), 5-7 yukarıdaki 2-4.

## Durum (16 Aralık 2026, 16:30) — önce bunu oku
- CI 49799358882 (4f43413): iki Windows'ta **hepsi geçti** (birim 102, motor 50, kesim 250 (y_mpeg2 300 / 300), pencere 43).
- `yerel/zor-videolar.sh` incelendi (bu commit):
  - **AVI'de ses görüntüden erken başlıyordu (gerçek hata):** AVI sesin görüntüden ne kadar sonra başladığını saklayamaz; parça ses
    paketinin başından başladığı için ses 8-24 ms erken çalıyordu. Şimdi AVI'de sıkıştırılmamış ses (pcm_s16le / pcm_f32le) çözülüp
    aynı biçimde yeniden yazılarak tam anahtar kareden başlıyor (kayıpsız; `-c:a:i <aynı> -filter:a:i atrim=start=…`); sıkıştırılmış ses
    anahtar kareye en yakın paketten (en çok yarım paket kayma). `Kesim.AviPcmKodlayicisi`.
  - **B-kareli AVI'de parçanın son 1-2 karesi eksik çıkıyordu (gerçek hata):** AVI'de gösterim damgası yok; temiz bitiş çözme sırasıyla
    hesaplanıyordu. Şimdi bitiş penceresi çözülüp her paketin gösterim zamanı bulunuyor (`Inceleme.GosterimZamanlariAsync`,
    `Video.BKareli`, `Video.GosterimSirasiCozulerek`; kare → paket eşlemesi dosyadaki yerle).
  - **ALAC (l1) programın değil ölçümün hatasıydı:** motor kareleri paralel çözen ses çözücülerinde başlangıç işaretinin atlattığı örnekleri
    atlamıyor (`-threads 1` ile doğru). Bağımsız ses denetimi artık tek iş parçacığıyla çözüyor.
  - Gürültülü AAC (PNS) ve AC-3 farkları ölçümün (çözücünün rastgele gürültüsü), programın değil; açık.
- CI deneme setine iki AVI eklendi: `q2_avi_bkare.avi` (B-kareli H.264 + MP3), `q3_avi_pcm.avi` (MJPEG + PCM). Yerelde AVI'lerin hepsi
  (s1, q1, q, q2, q3) program ve bağımsız denetimden geçiyor.
- Parça satırında "Göster" düğmesi kırpılıyordu ("Göst"): düğme sağa sabitlendi, uzun yazı "…" ile kısalır (tamamı ipucunda).
- Kullanıcıya bu oturumda Relios Ara'nın exe'si verildi (CI 49794963304'ün derlemesi, SHA-256 75bf41b1…).

## Durum (16 Aralık 2026, 15:45)
- 15:20 kullanıcı: "başka Claude ile bir şeyler yaptım; işine yarayanı al, önce incele". Öbür oturumun b293c3c ve 9ec000a'sı incelendi
  (kesim, doğrulama, süreç, ses çıkışı, pencere, motor, denetimler, `yerel/` araçları): yanlış bulunmadı, hepsi kaldı. Yerel araçlar kuruldu
  ve kullanıldı (tip denetimi, motorun Linux eşi, kesim denemesi).
- **CI 49794957692 (9ec000a), iki Windows'ta:** birim 102 / 102, motor 50 / 50, pencere 43 / 43; kesim 245 / 250. Düşen 5'in hepsi
  `y_mpeg2.mpg`: **gerçek hata.** MPEG-PS'de bazı karelerin başlığında gösterim damgası yok (bu dosyada 300 paketin 2'si). Program onları
  çözme damgasıyla dolduruyordu: iki kare aynı damgayı alıyordu (kare dizini 298, çözülen 300) ve o kareleri içeren parça MKV'ye
  yazılamıyordu ("Timestamps are unset in a packet", kod -22). Yerelde 250 / 250 çıkmasının nedeni: deneme dosyası makineden makineye
  farklı (mpeg2video iş parçacığı sayısına göre; GitHub'ın 4 çekirdeği 5 iş parçacığı demek, damgasız kare yalnızca onda çıkıyor).
- **Düzeltme (bu commit):** paketler okunurken ve kesilirken motor eksik damgayı çevresinden doldurur (`-fflags +genpts`;
  `Video.EksikDamgaDoldur`, `Video.GirdiAyari`). Doldurulan damgalar çözücünün kare zamanlarıyla birebir aynı (300 / 300, denendi).
  **AVI'de yapılmaz:** orada hiçbir pakette gösterim damgası yok, doldurma her kareyi bir kare kaydırıyor. Deneme dosyası artık
  `-threads 5` ile üretiliyor (her makinede GitHub'dakiyle bayt bayt aynı). Yerelde: o dosya tamam, 26 videonun 250 denemesi tamam.

## Durum (16 Aralık 2026, 15:19)
Program yazılmış durumda; yayımlanmadı. Öğleden sonraki değişiklikler `surum-1.0.0`'a yüklendi, **GitHub'daki sonucu daha görülmedi**.

| Ne | Nerede sınandı | Sonuç |
|---|---|---|
| Birim denetimleri (motorsuz) | yerel Linux | 76 / 76 |
| Kesim + doğrulama, 26 video | yerel Linux, aynı motor (9.0.3) | 250 / 250 |
| Pencere dahil bütün C# kodu | yerel tip denetimi (net48 + WPF tanımları) | derleniyor |
| Pencere, oynatıcı ve ses değişiklikleri | **çalıştırılmadı** (Windows gerekir) | ilk kez GitHub'da çalışacak |
| Yeni motor (noise süzgeci + eski kodekler) Windows derlemesi | **yapılmadı** | ilk kez GitHub'da derlenecek (~6,5 dk) |

Önceki koşular (hepsi eski kod): `49743952868` motor derlenemedi; `49749549064` motor ve pencere denetimi düştü (ham PCM yazıcısı eksikti, bu
yüzden kesimdeki ses denetimi sessizce atlanıyordu); `49755073994` (f54eda4) yalnızca kesimde 3 hata, birim 83 / motor 50 / pencere 43 tamam.
Bu koşunun `relios-kirp-exe` dosyası aşağıdaki ses, FLV ve MKV hatalarını taşır. Bu oturumda kullanıcıya exe verilmedi.

### Sıradaki işler
1. `gh run list -R soilespubgmobile/Relios-k-rp` ile son koşuya bak; düşen varsa günlükte `HATA |` satırlarını ara.
2. `Kontrol/PencereDenetimi.cs`'ye bugünkü pencere değişikliklerinin denetimini ekle (yazılmadı): art arda 10 kare adımı beklemeden istenince
   tam 10 kare ilerlemeli; kayıt sürerken `Close()` → "Kayıt sürüyor" sorusu, kayıt durur, yarım ya da doğrulanmamış dosya kalmaz, pencere
   sonra kapanır; "Devam et" denince kayıt biter.
3. Aşağıdaki açık sorunlar.
4. Ekran görüntülerine (günlükte `RESIM-BASLA` / `R|`) bu oturumda bakılmadı; görünümü gözden geçir.
5. Hepsi temizse kullanıcıya exe'yi ver ve yayın için onayını sor. Sonra Relios Ara.

### Açık sorunlar (`yerel/zor-videolar.sh`'nin 19 videosu; CI'da yok)
190 denetimin 61'i hata verdi. 10 video tam geçti: WMV, OGV, MXF, altyazılı MKV ve MP4, kapak resimli MP4, geç başlayan görüntü (MKV),
5 karelik video, FLAC'lı MKV, AVCHD. Kalanlar:
- **`s1_h264.avi` (AVI içinde B-kareli H.264), 5 hata. Önce buna bak:** program "doğrulandı" diyor, ama çıktının çözülen kareleri aslında
  ardışık bulunamıyor. Gerçek hata olabilir ve programın kendi doğrulaması görmüyor. Nedeni araştırılmadı.
- **`q1_mjpeg.avi` (AVI içinde PCM), 5 hata:** kareler doğru, programın doğrulaması "ses aslıyla örnek örnek aynı değil" diyor. Kullanıcı bunu
  "Doğrulanamadı" olarak görür. Ses gerçekten mi kayık, yoksa AVI'nin ses paketi boyu 3 ms'lik payı mı aşıyor, bilinmiyor.
- **`l1_karisik_ses.mov` 3. iz (ALAC, 44,1 kHz), 8 hata:** bağımsız ölçümde ses kayık ya da kısa; aynı dosyadaki AAC ve PCM izleri aynı.
  Nedeni bilinmiyor.
- `g1`, `h1`, `i1`, `j1`, `t1` (gürültülü AAC), 35 hata: programın değil ölçümün kusuru. AAC'nin gürültü ikamesi (PNS) her çözmede farklı
  gürültü üretir: aynı dosyanın aynı yeri, kesim olmadan, iki farklı yerden okununca fark 0,15; `-aac_pns 0` ile kodlanınca 0. (Ölçüm `t1`'in
  eşi bir dosyada yapıldı; öbür dördü aynı tür ses olduğu için aynı nedene bağlandı.)
- `n1_ac3.mp4`, 7 hata: AC-3 çözücüsü de kesim olmadan 0,012 fark veriyor. Sona yakın örneklerdeki 0,13'lük fark ayrıca açıklanmadı.
- `a_h264_bf3.mov yok`, 1 hata: yalnızca o dosya bu klasörde olmadığı için.
- Altyazıların içeriğini ne program ne denetimler doğruluyor. Yalnızca görüntü ve ses doğrulanıyor.

## 16 Aralık öğleden sonra yapılanlar
**1. Kesim: sesin ilk 21 ms'si (gerçek hata).** Başlangıç tam anahtar kareye oturunca ve videoda B-kare yoksa (AV1, B-karesiz H.264; baştan
ya da Shift + → ile kesmek) motor sesi tam o paketten kopyalıyordu. AAC bir önceki paket olmadan ilk paketi doğru çözemez: parçanın başında
kısa bozulma. CI'daki 3 hatanın kaynağı. Şimdi MOV / MP4'te ses aynı dosyadan ikinci girdi olarak, anahtar kareden birkaç paket önce okunur
(`KesimPlani.SesSeekUs / SesOffsetUs / SesEsikUs`, `Kesim.SesPayiUs`); fazlası `noise=drop=…` ile elenir, kalanı başlangıç işareti gizler.

**2. Doğrulama: sahte alarm.** Eski denetim ilk izin ilk 2 saniyesini çözüp bit bit karşılaştırıyordu. Asıl dosya `-ss` ile okununca motor
ilk ses çerçevesini atladığı için sağlam dosya "Ses aslıyla aynı hizada değil" diye reddediliyordu. PNS yüzünden bu yöntem zaten güvenilmezdi.
Yerine (`Dogrulama.cs`): **her** ses izinde paketlerin MD5'i, **her** paketin zamanı, başı ve sonu (`SesiDenetle`); PCM'de bütün örnekler
(`OrnekKarsilastirici`, akarak, az bellekle).

**3. Doğrulama: eksik parçaya "tamam" demesi (en ciddi bulgu).** FLV'de 117 kare istenip 58 kare kaydedilmişti ve doğrulama geçmişti; çünkü
çıktı kullanıcının işaretiyle değil planla kıyaslanıyordu. `IstenenlerVarMi` artık işaretlenen aralıktaki her karenin parçada olduğunu
plandan bağımsız denetler.

**4. Kesim: FLV.** Dizinsiz kapta `-ss 0` başa dönemeyip baştaki saniyeleri atlıyor. Konum 0 ise `-ss` verilmiyor; motor "could not seek" derse
dosya baştan okunarak yeniden kesiliyor.

**5. Kesim: MKV / TS / WebM.** Motor B-kareli MKV'de bir önceki anahtar kareye iniyordu (2 sn fazla), TS'de ses görüntüden 1 sn kadar önce
başlıyordu. Süzgeçle parça tam işaretlenenin önceki anahtar karesinden başlıyor, ses de o andan.

**6. Sesi olmayan aralık.** Ses izi o aralıkta boşsa (geç başlayan ses) kap izi yazmıyor; eskiden "ses izi sayısı farklı" diye reddediliyordu.
`SesleriEslestirAsync` izleri eşleştiriyor.

**7. Sağlamlık.** Boş çıktıda doğrulama çöküyordu. `Surec` okuyan taraf hata verirse motoru kapatıyor, hata çıktısının ilk 20 satırını da
saklıyor. Doğrulamadaki her okuma hatası "doğrulanamadı" sayılıyor (dosya `ad.dogrulanamadi.uz`).

**8. Önizleme (çalıştırılmadı).** `SesCikisi`: duraklatınca bellek bırakılırken arka plan oraya yazabiliyordu (çökme riski), bütün erişim
kilitli. Geç başlayan ses sessizlikle doluyor (yerelde süresi ölçüldü, doğru). Kare belleği yeniden kullanılıyor. `fps` süzgecine `start_time=0`.

**9. Pencere (çalıştırılmadı).** → basılı tutulunca her kare öncekini iptal ediyordu, ekran donuk kalıyordu (`KareleriGosterAsync`). Kayıt
sürerken kapatınca yarım dosyanın silinmesi bekleniyor. Durdurma doğrulama sırasında gelirse doğrulanmamış dosya siliniyor. Beklenmedik
hatada parça "Doğrulanıyor"da takılı kalmıyor. Yeni video açılamazsa eskisinin arka işleri sürüyor. Küçük resimler her çizimde baştan
yüklenmiyor. Çözücüsü olmayan videoda "önizlenemiyor" yazıyor. Uzak anahtar kare araması 600 sn'ye kadar çalışıyor.

**10. Motor.** `noise` süzgeci (yalnızca `drop` kipi; veriye dokunmaz) ve eski çözücüler: theora, wmv1/2, msmpeg4v1-3, flv, vp6, vp6a, vp6f,
wmav1, wmapro, adpcm_ms, adpcm_ima_wav (dosya penceresi WMV / OGV / FLV öneriyordu, önizlemeleri boş kalırdı).

**11. Denetimler.** Deneme videosu 17 → 26 (AVI, parçalı MP4, gürültülü MOV, geç ses, MP4 içinde Opus ve MP3, FLV, MPEG-2, PCM'li MKV). Her
videoda tam anahtar karede başlayan 2 parça daha. MOV / MP4'te bütün ses izlerinin her örneği bağımsız karşılaştırılıyor. Başlangıç işareti
olmayan kapta parçanın tam önceki anahtar karede başladığı denetleniyor. CI artık `deneme/v` klasörünün tamamını yüklüyor.

## Program
- C# WPF, .NET Framework 4.8, tek exe (derleme adı ASCII `Relios Kirp`; kullanıcıya verilen dosya `Relios Kırp.exe`).
  Kurulum yok, yönetici izni yok; yalnızca `%LOCALAPPDATA%\Relios Kırp`a yazar (motor, ayarlar.txt, gunluk.txt).
- Motor: `motor/derle.sh` (FFmpeg n9.0.3 76c070aa…, dav1d 1.5.5 6c7bee68…; LGPL, `--disable-network`, yalnızca file / pipe).
  CI'da derlenir, önbellekte durur (anahtar: derle.sh + SURUMLER); exe'ye gömülür (`motor/ffmpeg.exe`, `motor/ffprobe.exe`, `lisans/*`).
- Kesim (`Cekirdek/Kesim.cs`): başlangıçtan önceki anahtar kare, işaretlenen kare `-itsoffset` ile 0 (tam sayı µs), temiz bitiş (çözme
  sırasında, içeride kalanların hepsi dışarıdakilerden önce gösteriliyor; sonda 0-3 fazla kare olabilir, boşluk asla), `-c copy`, bütün ses /
  altyazı / bölümler. Komut satırı `Kesim.Argumanlar`. MOV / MP4'te düzenleme listesiyle tam başlangıç; öbür kaplarda anahtar kareden.
  Yarım dosya `ad.<pid>.part.uz`, bitince var olanın üzerine yazmadan yerleşir.
- Doğrulama (`Cekirdek/Dogrulama.cs`): görüntü ve ses paketlerinin MD5'i (PCM'de örnekler); her paketin zamanı; istenen her kare parçada;
  ilk karenin zamanı 0 (MOV); son kare; sesin başı ve sonu; baş ve sonun hatasız çözülmesi (dizinsiz kaplarda ya da ≤30 sn'de tamamı).
- Pencere (`Arayuz/`): önizleme (motor BGRA kare verir; oynatırken ses waveOut ile, saat sestir), kare kare (KareDizini), zaman çizelgesi
  (küçük resimler, ses dalgası, anahtar kareler, parçalar, seçim; Ctrl + tekerlek yakınlaştırır), parçalar, kayıt yeri, Kaydet.
- Kısayollar: Boşluk oynat / duraklat, ← → kare, Shift + ← → anahtar kare, Home / End, I / O, Enter parça ekle, Esc seçimi kaldır,
  Ctrl + O, Ctrl + S, + / − yakınlaştır.

## Denetimler ve yerel araçlar
- CI: `--birim-kontrol <rapor>`, `--motor-kontrol <rapor>`, `--kesim-kontrol <rapor> --videolar <klasör>`,
  `--pencere-kontrol <rapor> --ekran <klasör> --videolar <klasör>`. Geçici klasörde çalışır, kullanıcının klasörüne dokunmaz.
- Exe ve ekran görüntüleri günlüğe base64 yazılır (`EXE-BASLA` / `E|`, `RESIM-BASLA` / `R|`).
- **Yerelde (Linux) GitHub'ı beklemeden:** çalışma ortamı oturumla birlikte silinir, yeniden kurmak ~5 dk sürer.
  ```
  apt-get install -y dotnet-sdk-10.0 meson ninja-build nasm pkg-config     # ffmpeg 6.1 de gerekir (deneme videoları için)
  bash yerel/tip-denetimi.sh app/ReliosKirp ReliosKirp                     # pencere dahil bütün kod derleniyor mu
  bash yerel/motor.sh                                                      # motorun aynısı, Linux'ta
  bash deneme/uret.sh /home/claude/calisma/v && bash yerel/dene.sh birim && bash yerel/dene.sh kesim /home/claude/calisma/v
  bash yerel/zor-videolar.sh /home/claude/calisma/zor && bash yerel/dene.sh kesim /home/claude/calisma/zor
  ```
  Tip denetimi GitHub'ın bulduğu derleme hatasının aynısını bulduğu görülerek sınandı; XAML'i denetlemez, programı çalıştırmaz.
- Bu ortamda NuGet kapalı: gerçek exe yalnızca GitHub'da derlenir.

## Öğrenilenler
- Motor (ffmpeg) B-kareli videoda girdideki `-ss`'i 0,13 sn geri alır; başa bu kadar yakın bir konum AVI ve FLV'de yanlış yere gider
  (sonraki anahtar kare ya da anahtar olmayan kare). Çıktıdaki `-ss` saniyeyi kaba göre farklı yerden sayar (TS / MPEG-PS'de ilk kareden):
  kare seçmek için `-copyts` + `trim=start_pts=<damga>`.
- TS / MPEG-PS / FLV'de motor gidilen yerden sonraki ilk anahtar kareden başlar (önceki değil): önceki anahtar karenin 1 sn öncesine gidilir.
- Açık GOP'ta motor anahtar kareye gidince ondan önce gösterilen kareler çözülemez (atlanır): önizleme biraz geriden okunmalı.
- B-kareli AVI: çözücünün damgası (best effort) = gösterim sırası + `has_b_frames`; dosyanın sonundaki son karelerin damgası yok (N/A).
  MPEG-4 (XviD) AVI'de ayrıştırıcı yalnızca B-karelere damga verir; `+genpts` paketlenmemiş MPEG-4'te doğru, H.264 AVI'de ve paketlenmişte
  yanlış (kullanılmıyor).
- MPEG-PS'de damgasız kare olabilir: `-fflags +genpts` doğru doldurur. AVI'de (damga hiç yok) yanlış doldurur: orada kullanılmaz.
- Deneme videoları üretildikleri makineye göre değişir (kodlayıcıların iş parçacığı sayısı): yerelde geçen, GitHub'da düşebilir.
- MOV'da `-ss` görüntünün anahtar karesine gider, ses o karenin **dts**'ine göre konumlanır: B-kare varsa önünde kendiliğinden pay kalır, yoksa
  kalmaz. MKV'de motor B-kareli videoda 130 ms geriye nişan alır, bu yüzden bir önceki anahtar kareye iner.
- Sıkıştırılmış sesin çözülmüş örnekleri bit bit karşılaştırılmaz (PNS, AC-3, Opus); paketler ve zamanları karşılaştırılır.
- 16 bite çevirince yuvarlama farkı çıkar; bağımsız ses denetimi bu yüzden kayan noktalı örnekle, -74 dB sınırıyla çalışır (PCM'de 0).
- `-f null` ile çözme denetiminde `-enc_time_base demux` gerekir, yoksa yuvarlanan damgalar hata gibi görünür.
- Parçalı MP4 denemesi `delay_moov` ile üretilmeli; onsuz ses dolgusu işaretlenmez ve ölçüm kayar.
