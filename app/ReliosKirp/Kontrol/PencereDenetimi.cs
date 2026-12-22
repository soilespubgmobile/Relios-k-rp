using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using ReliosKirp.Arayuz;
using ReliosKirp.Cekirdek;

namespace ReliosKirp.Kontrol;

/// <summary>Gerçek pencereyle uçtan uca denetim: video açma, kare kare gezme, işaretleme, oynatma, kaydetme; ekran görüntüleri.</summary>
internal static partial class Denetimler
{
    private static void PencereDenetimi(Rapor r, string ekran, string videolar)
    {
        Directory.CreateDirectory(ekran);
        Motor.Hazirla();
        var app = Program.Uygulama();
        app.Startup += async (_, _) =>
        {
            try
            {
                await PencereAsync(r, ekran, videolar);
            }
            catch (Exception ex)
            {
                r.Hata("Pencere denetimi: " + ex);
            }
            finally
            {
                foreach (Window w in app.Windows)
                {
                    w.Close();
                }

                app.Shutdown();
            }
        };
        app.Run();
    }

    private static async Task<bool> Bekle(Func<bool> kosul, int ms)
    {
        var saat = System.Diagnostics.Stopwatch.StartNew();
        while (!kosul())
        {
            if (saat.ElapsedMilliseconds > ms)
            {
                return false;
            }

            await Task.Delay(40);
        }

        return true;
    }

    private static void Resim(Rapor r, Window w, string klasor, string ad)
    {
        try
        {
            w.UpdateLayout();
            Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(() => { }));
            var kok = (FrameworkElement)w.Content;
            var en = kok.ActualWidth;
            var boy = kok.ActualHeight;
            var rtb = new RenderTargetBitmap((int)Math.Ceiling(en), (int)Math.Ceiling(boy), 96, 96, PixelFormats.Pbgra32);
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                dc.DrawRectangle(new VisualBrush(kok), null, new Rect(0, 0, en, boy));
            }

            rtb.Render(dv);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(rtb));
            using (var fs = File.Create(Path.Combine(klasor, ad + ".png")))
            {
                png.Save(fs);
            }

            r.Dogru(en > 900 && boy > 600, "ekran görüntüsü " + ad + " " + ((int)en).ToString(CultureInfo.InvariantCulture) + "×" + ((int)boy).ToString(CultureInfo.InvariantCulture));
        }
        catch (Exception ex)
        {
            r.Hata("ekran görüntüsü " + ad + ": " + ex.Message);
        }
    }

    private static async Task<List<Paket>> KarelerAsync(string yol)
    {
        var l = await Inceleme.PaketOkuAsync(yol, "V:0", null, false, CancellationToken.None);
        return l.GroupBy(p => p.Pts).Select(g => g.First()).OrderBy(p => p.Pts).ToList();
    }

    private static async Task PencereAsync(Rapor r, string ekran, string videolar)
    {
        var cikis = Path.Combine(Klasorler.Kok, "Kayıtlar ğüş");
        Directory.CreateDirectory(cikis);
        var ayar = new Ayarlar { KayitYeri = cikis };
        var w = new AnaPencere(ayar)
        {
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = 0,
            Top = 0,
            ShowActivated = false,
        };
        w.Show();
        await Task.Delay(300);
        Resim(r, w, ekran, "01-bos");

        // 1) MOV, 1080p60, sesli: aç, ilk kare, ses dalgası, küçük resimler.
        var mov = Path.Combine(videolar, "o_1080p60.mov");
        var acildi = await w.VideoAcAsync(mov);
        r.Dogru(acildi && w.Video is not null, "video açıldı: " + Path.GetFileName(mov));
        r.Dogru(await Bekle(() => w.KareVar, 15000), "ilk kare görünüyor");
        r.Dogru(await Bekle(() => w.Dalga is { Bitti: true }, 30000) && w.Dalga!.Dolu > 100, "ses dalgası okundu (" + (w.Dalga?.Dolu ?? 0).ToString(CultureInfo.InvariantCulture) + " kova)");
        await Task.Delay(2500); // küçük resimler
        Resim(r, w, ekran, "02-video");

        // 1b) Küçük resimler: yüklenirken başka yere bakılınca (burada daha da yakınlaştırılınca) yarıda bırakılan resim "çözülemeyen"
        // sayılmaz, o yere dönülünce yüklenir (eskiden şeritte orası hep boş kalıyordu). Yarıda bırakılan resim, motor durdurulunca
        // olduğu gibi boş döner.
        r.Dogru(await Bekle(() => w.Cizelge.ResimlerTamam, 20000), "küçük resimler yüklendi");
        var gercekYukle = w.Cizelge.ResimYukle!;
        var yarida = 0;
        w.Cizelge.ResimYukle = async (t, pw, ph, iptal) =>
        {
            try
            {
                await Task.Delay(4000, iptal);
            }
            catch (OperationCanceledException)
            {
                Interlocked.Increment(ref yarida);
                return null;
            }

            return await gercekYukle(t, pw, ph, iptal);
        };
        w.Cizelge.Yakinlastir(0.8);
        await Task.Delay(600);
        w.Cizelge.Yakinlastir(0.8);
        await Task.Delay(600);
        w.Cizelge.ResimYukle = gercekYukle;
        w.Cizelge.Yakinlastir(1.25);
        var resimler = await Bekle(() => w.Cizelge.ResimlerTamam, 20000);
        r.Dogru(yarida > 0 && resimler && w.Cizelge.OlmayanResimSayisi == 0,
            "küçük resimler: yüklenirken yakınlaştırınca yarıda kalan resim (" + yarida.ToString(CultureInfo.InvariantCulture) + ") geri dönünce yükleniyor, şeritte boş yer yok (" +
            w.Cizelge.OlmayanResimSayisi.ToString(CultureInfo.InvariantCulture) + ")");
        w.Cizelge.Tumu();

        var v = w.Video!;
        var kareler = await KarelerAsync(mov);
        long KareAt(double t) => kareler.Last(k => k.Pts <= v.Damga(t)).Pts;
        long Sonraki(long d) => kareler.First(k => k.Pts > d).Pts;

        // 2) Tam kareye gitme ve kare kare.
        await w.GitAsync(1.0);
        r.Esit(w.KonumDamga, (long?)KareAt(1.0), "1,0 sn'ye gidince imleç oradaki kareye oturuyor");
        var d0 = w.KonumDamga!.Value;
        await w.KareAdimAsync(1);
        r.Esit(w.KonumDamga, (long?)Sonraki(d0), "→ bir sonraki kare");
        await w.KareAdimAsync(1);
        await w.KareAdimAsync(-1);
        r.Esit(w.KonumDamga, (long?)Sonraki(d0), "→ → ← doğru kare");
        await w.KareAdimAsync(-1);
        r.Esit(w.KonumDamga, (long?)d0, "← geri geliyor");
        await w.AnahtarAdimAsync(1);
        var anahtar = kareler.FirstOrDefault(k => k.Anahtar && k.Pts > d0);
        r.Esit(w.KonumDamga, (long?)anahtar.Pts, "Shift + → sonraki anahtar kare");

        // 2b) Art arda basışlar, birini beklemeden ötekine geçilerek (ok tuşu basılı tutulunca da böyle gelir): hiçbiri kaybolmaz,
        // sırayla uygulanır; I, ondan önce basılan okların vardığı kareyi işaretler; ekran en son kareye yetişir.
        await w.GitAsync(1.0);
        var a0 = w.KonumDamga!.Value;
        var basislar = new List<Task>();
        for (var i = 0; i < 10; i++)
        {
            basislar.Add(w.KareAdimAsync(1));
        }

        await Task.WhenAll(basislar);
        var onuncu = kareler.SkipWhile(k => k.Pts <= a0).Skip(9).First().Pts;
        r.Esit(w.KonumDamga, (long?)onuncu, "beklemeden 10 kez →: imleç tam 10 kare ilerde");
        r.Esit(w.GosterilenDamga, (long?)onuncu, "beklemeden 10 kez →: ekranda o kare");
        basislar.Clear();
        for (var i = 0; i < 10; i++)
        {
            basislar.Add(w.KareAdimAsync(-1));
        }

        basislar.Add(w.GirisIsaretleAsync());
        await Task.WhenAll(basislar);
        r.Esit(w.KonumDamga, (long?)a0, "beklemeden 10 kez ← ve hemen I: imleç başladığı karede");
        r.Esit(w.Giris, (long?)a0, "beklemeden 10 kez ← ve hemen I: başlangıç, okların vardığı kare");
        r.Esit(w.GosterilenDamga, (long?)a0, "beklemeden 10 kez ← ve hemen I: ekranda o kare");
        await w.SecimiKaldirAsync();
        r.Dogru(w.Giris is null && w.Cikis is null && !w.SiraCalisiyor, "seçim kaldırıldı, klavye sırası boş");

        // 3) İşaretleme ve parçalar.
        await w.GitAsync(2.0);
        await w.GirisIsaretleAsync();
        await w.GitAsync(4.0);
        await w.CikisIsaretleAsync();
        r.Esit(w.Giris, (long?)KareAt(2.0), "başlangıç imlecin karesi");
        r.Esit(w.Cikis, (long?)Sonraki(KareAt(4.0)), "bitiş imlecin karesini içeriyor (sonraki karenin başı)");
        Resim(r, w, ekran, "03-secim");
        await w.ParcaEkleAsync();
        r.Dogru(w.Parcalar.Count == 1 && w.Giris is null && w.Cikis is null, "parça eklendi, seçim temizlendi");
        await w.GitAsync(5.5);
        await w.GirisIsaretleAsync();
        await w.GitAsync(7.25);
        await w.CikisIsaretleAsync();
        await w.ParcaEkleAsync();
        r.Dogru(w.Parcalar.Count == 2, "ikinci parça eklendi");
        // Bitiş başlangıçtan önce işaretlenirse başlangıç kalkar.
        await w.GitAsync(8.0);
        await w.GirisIsaretleAsync();
        await w.GitAsync(7.0);
        await w.CikisIsaretleAsync();
        r.Dogru(w.Giris is null && w.Cikis is not null, "bitiş başlangıçtan önceyse başlangıç kaldırılıyor (ters parça olmaz)");
        w.Cizelge.Yakinlastir(0.3, 5.0);
        await Task.Delay(1500);
        Resim(r, w, ekran, "04-parcalar-yakin");
        r.Dogru(w.Cizelge.Yakin && w.Cizelge.G1 - w.Cizelge.G0 < 4, "zaman çizelgesi yakınlaştı");
        w.Cizelge.Tumu();
        r.Dogru(!w.Cizelge.Yakin, "zaman çizelgesi tümünü gösteriyor");

        // 4) Oynatma.
        await w.GitAsync(0.5);
        w.OynatDurdurDene();
        r.Dogru(await Bekle(() => w.Oynuyor && w.KonumSaniye > 0.8, 8000), "oynatma başladı");
        var t1 = w.KonumSaniye;
        await Task.Delay(1000);
        var t2 = w.KonumSaniye;
        r.Dogru(t2 - t1 > 0.6 && t2 - t1 < 1.6, "oynarken zaman ilerliyor (1 sn'de " + (t2 - t1).ToString("0.00", CultureInfo.InvariantCulture) + " sn)");
        w.OynatDurdurDene();
        r.Dogru(await Bekle(() => !w.Oynuyor && w.KonumDamga is not null, 5000), "duraklatınca imleç bir kareye oturuyor");
        await w.GitAsync(v.Saniye(v.SonDamga) - 0.4);
        w.OynatDurdurDene();
        r.Dogru(await Bekle(() => !w.Oynuyor, 8000), "videonun sonunda oynatma kendiliğinden duruyor");

        // 5) Kaydet: iki parça, doğrulama.
        await w.SecimiKaldirAsync();
        var kaydet = await w.KaydetAsync();
        r.Dogru(kaydet, "kaydedildi: " + w.DurumMetni);
        foreach (var p in w.Parcalar)
        {
            var k = w.Kayitlar.TryGetValue(p, out var x) ? x : null;
            r.Dogru(k is { Tamam: true } && File.Exists(k.Yol), "parça kaydedildi ve doğrulandı: " + (k?.Yol is null ? "-" : Path.GetFileName(k.Yol)) + " · " + (k?.Ayrinti ?? k?.Metin));
        }

        var dosyalar = Directory.GetFiles(cikis).Select(Path.GetFileName).OrderBy(x => x, StringComparer.Ordinal).ToList();
        r.Dogru(dosyalar.SequenceEqual(new[] { "o_1080p60_kırp1.mov", "o_1080p60_kırp2.mov" }), "dosya adları: " + string.Join(", ", dosyalar));
        r.Esit(string.Join(",", w.ListeNumaralari), "1,2", "listedeki numaralar dosya adlarındakiyle aynı");
        Resim(r, w, ekran, "05-kaydedildi");

        // 5b) Kayıttan sonra yeni parça: yalnızca o kaydedilir. Eskiden Kaydet öncekileri de ikinci kez kaydediyordu ("_kırp1_2"…).
        // Parçaların hepsi kaydedilmişken düğme "yeniden kaydet" der; o sırada yapılan yeni seçim de tek başına kaydedilir.
        r.Esit(w.KaydetMetni, "2 parçayı yeniden kaydet", "kayıttan sonra Kaydet düğmesi");
        await w.GitAsync(8.0);
        await w.GirisIsaretleAsync();
        await w.GitAsync(9.0);
        await w.CikisIsaretleAsync();
        await w.ParcaEkleAsync();
        r.Dogru(w.Parcalar.Count == 3, "üçüncü parça eklendi");
        r.Esit(w.KaydetMetni, "Parçayı kaydet", "yeni parça eklenince Kaydet düğmesi (yalnızca kaydedilmemiş parça)");
        r.Dogru(await w.KaydetAsync(), "yeni parça kaydedildi: " + w.DurumMetni);
        dosyalar = Directory.GetFiles(cikis).Select(Path.GetFileName).OrderBy(x => x, StringComparer.Ordinal).ToList();
        r.Dogru(dosyalar.SequenceEqual(new[] { "o_1080p60_kırp1.mov", "o_1080p60_kırp2.mov", "o_1080p60_kırp3.mov" }),
            "yalnızca yeni parça kaydedildi, öncekiler ikinci kez kaydedilmedi: " + string.Join(", ", dosyalar));
        r.Dogru(w.Parcalar.All(p => w.Kayitlar.TryGetValue(p, out var k) && k.Tamam && File.Exists(k.Yol)), "üç parça da kaydedildi görünüyor");
        await w.GitAsync(0.5);
        await w.GirisIsaretleAsync();
        await w.GitAsync(1.0);
        await w.CikisIsaretleAsync();
        r.Esit(w.KaydetMetni, "Seçimi kaydet", "parçaların hepsi kaydedilmişken yeni seçim: Kaydet düğmesi");
        r.Dogru(await w.KaydetAsync(), "seçim kaydedildi: " + w.DurumMetni);
        dosyalar = Directory.GetFiles(cikis).Select(Path.GetFileName).OrderBy(x => x, StringComparer.Ordinal).ToList();
        r.Dogru(dosyalar.SequenceEqual(new[] { "o_1080p60_kırp1.mov", "o_1080p60_kırp2.mov", "o_1080p60_kırp3.mov", "o_1080p60_kırp4.mov" }) && w.Parcalar.Count == 4,
            "yalnızca seçim kaydedildi (sıradaki numarayla): " + string.Join(", ", dosyalar));
        r.Esit(w.KaydetMetni, "4 parçayı yeniden kaydet", "hepsi kaydedilince Kaydet düğmesi");

        // 5c) Numara = dosya adındaki numara: 0,5 sn'deki parça listenin başında ama dosyası _kırp4. Eskiden listede 1 yazıyordu.
        r.Esit(string.Join(",", w.ListeNumaralari), "4,1,2,3", "kayıttan sonra öne eklenen parçanın listedeki numarası dosyasındaki (4)");

        // 5d) Hepsi kaydedilmişken Ctrl + S hiçbir şey kaydetmiyor; düğme önce soruyor. Eskiden ikisi de sormadan kopyaları yazıyordu.
        var sayi = Directory.GetFiles(cikis).Length;
        r.Dogru(!await w.KaydetAsync(klavyeden: true) && Directory.GetFiles(cikis).Length == sayi && w.DurumMetni.Contains("hepsi kaydedildi"),
            "hepsi kaydedilmişken Ctrl + S kopya yazmıyor (" + w.DurumMetni + ")");
        Kutu.DenetimYaniti = false;
        r.Dogru(!await w.KaydetAsync() && Kutu.SonKutu == "Parçalar zaten kaydedildi" && Directory.GetFiles(cikis).Length == sayi,
            "\"yeniden kaydet\" önce soruyor; \"Vazgeç\" denince hiçbir şey yazılmıyor (" + (Kutu.SonKutu ?? "-") + ")");
        Kutu.DenetimYaniti = true;

        // 5e) Kayıt klasörü yoksa (çıkarılmış disk) bu söyleniyor; ayar değişmiyor. Videonun yanına dönüş düğmesi.
        await w.GitAsync(7.5);
        await w.GirisIsaretleAsync();
        await w.GitAsync(7.9);
        await w.CikisIsaretleAsync();
        var yokKlasor = Path.Combine(cikis, "çıkarılan disk");
        ayar.KayitYeri = yokKlasor;
        r.Dogru(!await w.KaydetAsync() && Kutu.SonKutu == "Kayıt klasörü bulunamadı" && ayar.KayitYeri == yokKlasor && w.Giris is not null,
            "kayıt klasörü yoksa \"bulunamadı\" deniyor, kayıt yeri ayarı değişmiyor (" + (Kutu.SonKutu ?? "-") + ")");
        w.KayitYeriniSifirla();
        r.Dogru(ayar.KayitYeri.Length == 0 && w.KayitYeriMetni == "Videonun yanına", "\"Videonun yanına kaydet\" düğmesi kayıt yerini sıfırlıyor (" + w.KayitYeriMetni + ")");
        ayar.KayitYeri = cikis;

        // 5f) Eklenmemiş seçim varken yeni video açılınca soruluyor (eskiden seçim sessizce kayboluyordu).
        Kutu.DenetimYaniti = false;
        r.Dogru(!await w.VideoAcAsync(Path.Combine(videolar, "d_h264_opus.mkv")) && Kutu.SonKutu == "Yeni video açılsın mı?" && w.Video is { } ac && ac.Yol == mov && w.Giris is not null,
            "eklenmemiş seçim varken yeni video açılırken soruldu; \"Vazgeç\": video ve seçim yerinde (" + (Kutu.SonKutu ?? "-") + ")");
        Kutu.DenetimYaniti = true;

        // 5g) Kaydedilmemiş parça varken işaretli seçim de kaydediliyor (eskiden atlanıyordu). Kaydedilen bir dosya taşınmışsa o parça
        // yeniden kaydedilmiyor (eskiden yeni parçayla birlikte bir kez daha kaydediliyordu).
        await w.ParcaEkleAsync();
        await w.GitAsync(9.2);
        await w.GirisIsaretleAsync();
        await w.GitAsync(9.6);
        await w.CikisIsaretleAsync();
        r.Esit(w.KaydetMetni, "2 parçayı kaydet", "kaydedilmemiş parça ve seçim varken Kaydet düğmesi");
        var tasinan = Path.Combine(cikis, "taşınan");
        Directory.CreateDirectory(tasinan);
        File.Move(Path.Combine(cikis, "o_1080p60_kırp1.mov"), Path.Combine(tasinan, "o_1080p60_kırp1.mov"));
        r.Dogru(await w.KaydetAsync(), "parça ve seçim kaydedildi: " + w.DurumMetni);
        dosyalar = Directory.GetFiles(cikis).Select(Path.GetFileName).OrderBy(x => x, StringComparer.Ordinal).ToList();
        r.Dogru(dosyalar.SequenceEqual(new[] { "o_1080p60_kırp2.mov", "o_1080p60_kırp3.mov", "o_1080p60_kırp4.mov", "o_1080p60_kırp5.mov", "o_1080p60_kırp6.mov" }),
            "parça ve seçim kaydedildi (5, 6); taşınan _kırp1 yeniden kaydedilmedi: " + string.Join(", ", dosyalar));
        r.Dogru(w.Parcalar.Count == 6 && w.Giris is null && w.Cikis is null, "seçim parça olarak eklendi, seçim temizlendi");
        r.Esit(string.Join(",", w.ListeNumaralari), "4,1,2,5,3,6", "listedeki numaralar dosya adlarındakiyle aynı (zaman sırasıyla)");
        r.Esit(w.KaydetMetni, "6 parçayı yeniden kaydet", "hepsi kaydedilince Kaydet düğmesi");
        Resim(r, w, ekran, "05b-yeniden");

        // 6) MKV: yalnızca seçim kaydediliyor (anahtar kareden başlar notu).
        var mkv = Path.Combine(videolar, "d_h264_opus.mkv");

        // Birden çok dosya bırakılınca ilki açılıyor ve bu söyleniyor (eskiden öbürleri sessizce bırakılıyordu).
        r.Dogru(await w.DosyalariBirakAsync(new[] { mkv, mov }) && w.Video is { } mv && mv.Yol == mkv && w.DurumMetni.Contains("yalnızca ilki açıldı"),
            "iki dosya bırakılınca ilki açıldı ve söylendi (" + w.DurumMetni + ")");
        await w.GitAsync(3.3);
        await w.GirisIsaretleAsync();
        await w.GitAsync(6.0);
        await w.CikisIsaretleAsync();
        r.Dogru(await w.KaydetAsync(), "MKV seçimi kaydedildi: " + w.DurumMetni);
        r.Dogru(File.Exists(Path.Combine(cikis, "d_h264_opus_kırp1.mkv")), "MKV çıktısı MKV olarak kaldı (tek parçanın adında da numara)");
        var mkvKayit = w.Parcalar.Count == 1 && w.Kayitlar.TryGetValue(w.Parcalar[0], out var mk) ? mk : null;
        r.Dogru(mkvKayit?.Dosyada is string dy && dy.StartsWith("Dosyada: ", StringComparison.Ordinal),
            "MKV'de parçanın dosyada başladığı yer (önceki anahtar kare) listede yazıyor: " + (mkvKayit?.Dosyada ?? "-"));
        Resim(r, w, ekran, "06-mkv");

        // 7) Döndürülmüş dikey video ve değişken kare hızlı video.
        r.Dogru(await w.VideoAcAsync(Path.Combine(videolar, "h_donuk.mp4")), "döndürülmüş video açıldı");
        r.Dogru(w.Video is { GorunenGenislik: < 1000 } dv && dv.GorunenYukseklik > dv.GorunenGenislik, "döndürülmüş video dik görünüyor");
        await Bekle(() => w.KareVar, 8000);
        await Task.Delay(2000);
        Resim(r, w, ekran, "07-dikey");
        var vfr = Path.Combine(videolar, "e_vfr.mp4");
        r.Dogru(await w.VideoAcAsync(vfr), "değişken kare hızlı video açıldı");
        var vk = await KarelerAsync(vfr);
        await w.GitAsync(3.0);
        var e0 = w.KonumDamga!.Value;
        for (var i = 0; i < 5; i++)
        {
            await w.KareAdimAsync(1);
        }

        var beklenenVfr = vk.SkipWhile(k => k.Pts <= e0).Skip(4).First().Pts;
        r.Esit(w.KonumDamga, (long?)beklenenVfr, "değişken kare hızında 5 kare ileri");

        // 7b) Okuma penceresinin sınırı (uzun GOP, 60 fps, anahtar kareler 0 / 10 / 20 sn): imleç 9,9 sn'de, 10 sn'den sonrası henüz
        // okunmamış. Beklemeden 10 kez →, I, Shift + →, 2 kez →: ilk adım dosyanın okunmasını beklerken gelenler de sırayla uygulanır.
        var uzun = Path.Combine(videolar, "l_uzun_gop.mp4");
        r.Dogru(await w.VideoAcAsync(uzun), "uzun GOP'lu video açıldı");
        var uk = await KarelerAsync(uzun);
        w.DiziniBosalt();
        await w.GitAsync(9.9);
        var b0 = w.KonumDamga!.Value;
        var islar = new List<Task>();
        for (var i = 0; i < 10; i++)
        {
            islar.Add(w.KareAdimAsync(1));
        }

        islar.Add(w.GirisIsaretleAsync());
        islar.Add(w.AnahtarAdimAsync(1));
        islar.Add(w.KareAdimAsync(1));
        islar.Add(w.KareAdimAsync(1));
        r.Dogru(w.SiraCalisiyor, "sınırda: ilk adım dosyanın okunmamış kısmını bekliyor, öbür basışlar sırada");
        await Task.WhenAll(islar);
        var uOnuncu = uk.SkipWhile(k => k.Pts <= b0).Skip(9).First().Pts;
        var u20 = uk.First(k => k.Anahtar && k.Pts > uOnuncu).Pts;
        var uSon = uk.SkipWhile(k => k.Pts <= u20).Skip(1).First().Pts;
        r.Esit(w.Giris, (long?)uOnuncu, "sınırda: I, 10 kez →'nin vardığı kareyi işaretledi");
        r.Esit(w.KonumDamga, (long?)uSon, "sınırda: Shift + → ve 2 kez → ile imleç 20 sn'deki anahtar kareden 2 kare sonra");
        r.Esit(w.GosterilenDamga, (long?)uSon, "sınırda: ekranda o kare");
        await w.SecimiKaldirAsync();

        // 7d) Kareler arasında 25 sn boşluk (değişken kare hızı). Boşluktan önceki son karede: bitiş (O) boşluktan sonraki ilk karenin
        // başına konur (eskiden videonun sonuna konuyordu), → o kareye gider (eskiden ilerlemiyordu), ← geri gelir; boşluğun içine
        // gidilince imleç boşluktan önceki karede durur.
        var bosluk = Path.Combine(videolar, "ze_kare_boslugu.mp4");
        r.Dogru(await w.VideoAcAsync(bosluk), "kare boşluklu video açıldı");
        var bv = w.Video!;
        var bk = await KarelerAsync(bosluk);
        var boslukOnce = bk.Last(k => bv.Saniye(k.Pts) < 10).Pts;
        var boslukSonra = bk.First(k => k.Pts > boslukOnce).Pts;
        await w.GitAsync(bv.Saniye(boslukOnce));
        r.Esit(w.KonumDamga, (long?)boslukOnce, "kare boşluğu: boşluktan önceki son kareye gidildi");
        await w.CikisIsaretleAsync();
        r.Esit(w.Cikis, (long?)boslukSonra, "kare boşluğu: bitiş, boşluktan sonraki ilk karenin başı (videonun sonu " + bv.SonDamga.ToString(CultureInfo.InvariantCulture) + " değil)");
        await w.KareAdimAsync(1);
        r.Esit(w.KonumDamga, (long?)boslukSonra, "kare boşluğu: → boşluğun ötesindeki kareye gidiyor");
        await w.KareAdimAsync(-1);
        r.Esit(w.KonumDamga, (long?)boslukOnce, "kare boşluğu: ← geri geliyor");
        await w.GitAsync(20.0);
        r.Esit(w.KonumDamga, (long?)boslukOnce, "kare boşluğu: boşluğun içine gidilince imleç boşluktan önceki karede");
        await w.SecimiKaldirAsync();

        // 7e) Uzun video (260 sn): zaman çizelgesi imlecin hiç gitmediği bir yere yakınlaştırılınca oranın anahtar kare çizgileri de
        // çıkar (eskiden anahtar kareler yalnızca video açılınca, o da 200 sn'den kısaysa okunuyordu).
        r.Dogru(await w.VideoAcAsync(Path.Combine(videolar, "zj_uzun.mp4")), "uzun video açıldı");
        r.Dogru(w.Cizelge.AnahtarCizgisi == 0, "uzun videonun tamamı görünürken anahtar kare çizgisi çizilmiyor");
        w.Cizelge.Goster(200, 240);
        var cizgiler = await Bekle(() => w.Cizelge.AnahtarCizgisi >= 8, 20000);
        r.Dogru(cizgiler, "uzun video: yakınlaştırılan yerde anahtar kare çizgileri var (" + w.Cizelge.AnahtarCizgisi.ToString(CultureInfo.InvariantCulture) + " çizgi, 200-240 sn)");
        await Task.Delay(300);
        Resim(r, w, ekran, "08-uzun-yakin");
        w.Cizelge.Tumu();

        // 7c) Ses dalgasının kendi iptali: ses izi hemen yeniden değişince önceki izin okuması arkada sürmez; açılamayan bir dosyayı açmayı
        // denemek açık videonun dalgasını yarıda bırakmaz (eskiden ikisi de açmayla aynı iptali kullanıyordu).
        r.Dogru(await w.VideoAcAsync(Path.Combine(videolar, "f_cok_ses.mov")), "çok sesli video açıldı");
        r.Dogru(await Bekle(() => w.Dalga is { Bitti: true }, 30000), "1. izin ses dalgası okundu");
        var tamDalga = w.Dalga!.Dolu;
        w.SesIziSecDene(1);
        var ikinciDalga = w.Dalga!;
        w.SesIziSecDene(2);
        r.Dogru(await Bekle(() => w.Dalga is { Bitti: true }, 30000) && w.Dalga!.Dolu >= tamDalga - 2, "3. izin ses dalgası okundu (" + w.Dalga!.Dolu.ToString(CultureInfo.InvariantCulture) + " kova)");
        await Task.Delay(1500);
        r.Dogru(!ReferenceEquals(ikinciDalga, w.Dalga) && ikinciDalga.Dolu < tamDalga / 2,
            "ses izi hemen yeniden değişince 2. izin dalga okuması bırakıldı (" + ikinciDalga.Dolu.ToString(CultureInfo.InvariantCulture) + " / " + tamDalga.ToString(CultureInfo.InvariantCulture) + " kova)");
        w.SesIziSecDene(0);
        var acilmadi = !await w.VideoAcAsync(Path.Combine(videolar, "r_bozuk.mp4"));
        r.Dogru(acilmadi && await Bekle(() => w.Dalga is { Bitti: true }, 30000) && w.Dalga!.Dolu >= tamDalga - 2,
            "açılamayan dosyadan sonra açık videonun ses dalgası tamamlandı (" + w.Dalga!.Dolu.ToString(CultureInfo.InvariantCulture) + " / " + tamDalga.ToString(CultureInfo.InvariantCulture) + " kova)");

        // 8) Hatalı dosyalar: anlaşılır ileti, pencere sağlam.
        Kutu.DenetimYaniti = true;
        var bozuk = await w.VideoAcAsync(Path.Combine(videolar, "r_bozuk.mp4"));
        r.Dogru(!bozuk && Kutu.SonKutu == "Video açılamadı" && w.Video is not null, "bozuk dosya: \"Video açılamadı\", açık video yerinde");
        var ses = await w.VideoAcAsync(Path.Combine(videolar, "p_yalniz_ses.m4a"));
        r.Dogru(!ses && Kutu.SonKutu == "Video açılamadı", "yalnızca ses: açılmadı");

        // 9) Kayıt sırasında durdurma: yarım dosya kalmaz.
        r.Dogru(await w.VideoAcAsync(Path.Combine(videolar, "k_prores.mov")), "ProRes açıldı");
        await w.GitAsync(0);
        await w.GirisIsaretleAsync();
        await w.GitAsync(v.Saniye(v.SonDamga));
        await w.ParcaEkleAsync();
        var kayit = w.KaydetAsync();
        r.Dogru(w.Kaydediliyor && !w.AcDugmesiAcik, "kayıt sürerken \"Video aç\" düğmesi kapalı (eskiden açık görünüp hiçbir şey yapmıyordu)");
        await Task.Delay(30);
        w.KaydiDurdur();
        await kayit;
        r.Dogru(w.AcDugmesiAcik, "kayıt bitince \"Video aç\" düğmesi açık");
        await Task.Delay(300);
        r.Dogru(Directory.GetFiles(cikis, "*.part*").Length == 0, "durdurunca yarım dosya kalmadı (" + w.DurumMetni + ")");

        // 10) Kayıt sürerken kapatma. Önce "Devam et": pencere açık kalır, kayıt biter ve doğrulanır. Sonra parça doğrulanırken
        // "Durdur ve kapat": kayıt durur, doğrulanmamış dosya silinir, pencere kapanır, motor süreci kalmaz.
        r.Dogru(await w.VideoAcAsync(mov), "kapatma denemesi: video yeniden açıldı");
        await w.GitAsync(0);
        await w.GirisIsaretleAsync();
        await w.ParcaEkleAsync();
        r.Dogru(w.Parcalar.Count == 1, "kapatma denemesi: bütün video tek parça");
        var once = new HashSet<string>(Directory.GetFiles(cikis), StringComparer.OrdinalIgnoreCase);
        Kutu.DenetimYaniti = false;
        var kayit1 = w.KaydetAsync();
        w.Close();
        r.Dogru(w.IsVisible && Kutu.SonKutu == "Kayıt sürüyor", "kayıt sürerken kapatınca soruldu, \"Devam et\": pencere açık (" + (Kutu.SonKutu ?? "-") + ")");
        r.Dogru(await kayit1, "\"Devam et\": kayıt bitti ve doğrulandı: " + w.DurumMetni);
        var yeni1 = Directory.GetFiles(cikis).Where(f => !once.Contains(f)).ToList();
        r.Dogru(yeni1.Count == 1 && w.IsVisible, "\"Devam et\": bir dosya kaydedildi, pencere açık (" + string.Join(", ", yeni1.Select(Path.GetFileName)) + ")");

        Kutu.DenetimYaniti = true;
        once = new HashSet<string>(Directory.GetFiles(cikis), StringComparer.OrdinalIgnoreCase);
        var parca = w.Parcalar[0];
        var kayit2 = w.KaydetAsync();
        var asama = "";
        var saat = System.Diagnostics.Stopwatch.StartNew();
        while (!kayit2.IsCompleted && saat.ElapsedMilliseconds < 60000)
        {
            asama = w.Kayitlar.TryGetValue(parca, out var pk) ? pk.Metin : "";
            if (asama == "Doğrulanıyor")
            {
                break;
            }

            await Task.Delay(5);
        }

        w.Close();
        r.Dogru(asama == "Doğrulanıyor", "parça doğrulanırken kapatıldı (kapatıldığı an: " + (kayit2.IsCompleted ? "kayıt bitmişti" : asama) + ")");
        r.Dogru(!await kayit2, "\"Durdur ve kapat\": kayıt durdu (" + w.DurumMetni + ")");
        r.Dogru(await Bekle(() => !w.IsVisible, 10000), "\"Durdur ve kapat\": pencere 10 sn içinde kapandı");
        var yeni2 = Directory.GetFiles(cikis).Where(f => !once.Contains(f)).ToList();
        r.Dogru(yeni2.Count == 0, "durdurulan kayıttan dosya kalmadı" + (yeni2.Count == 0 ? "" : ": " + string.Join(", ", yeni2.Select(Path.GetFileName))));
        r.Dogru(Directory.GetFiles(cikis, "*.part*").Length == 0, "kapanınca yarım dosya yok");
        var kalan = "";
        r.Dogru(await Bekle(() => (kalan = MotorSurecleri()).Length == 0, 10000), "kapanınca motor süreci kalmadı" + (kalan.Length == 0 ? "" : ": " + kalan));
    }

    /// <summary>Programın motor klasöründen çalışan ffmpeg / ffprobe süreçleri ("ad numara", virgülle; yoksa boş).</summary>
    private static string MotorSurecleri()
    {
        var klasor = Motor.Klasor;
        if (string.IsNullOrEmpty(klasor))
        {
            return "";
        }

        var bulunan = new List<string>();
        foreach (var ad in new[] { "ffmpeg", "ffprobe" })
        {
            foreach (var p in System.Diagnostics.Process.GetProcessesByName(ad))
            {
                try
                {
                    var yol = p.MainModule?.FileName;
                    if (yol is not null && yol.StartsWith(klasor!, StringComparison.OrdinalIgnoreCase))
                    {
                        bulunan.Add(ad + " " + p.Id.ToString(CultureInfo.InvariantCulture));
                    }
                }
                catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or NotSupportedException)
                {
                    // süreç bu arada kapandı ya da erişilemiyor: bizim değil sayılır
                }
                finally
                {
                    p.Dispose();
                }
            }
        }

        return string.Join(", ", bulunan);
    }
}
