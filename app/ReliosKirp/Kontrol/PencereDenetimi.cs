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

        // 3) İşaretleme ve parçalar.
        await w.GitAsync(2.0);
        await w.GirisIsaretleAsync();
        await w.GitAsync(4.0);
        await w.CikisIsaretleAsync();
        r.Esit(w.Giris, (long?)KareAt(2.0), "başlangıç imlecin karesi");
        r.Esit(w.Cikis, (long?)Sonraki(KareAt(4.0)), "bitiş imlecin karesini içeriyor (sonraki karenin başı)");
        Resim(r, w, ekran, "03-secim");
        w.ParcaEkle();
        r.Dogru(w.Parcalar.Count == 1 && w.Giris is null && w.Cikis is null, "parça eklendi, seçim temizlendi");
        await w.GitAsync(5.5);
        await w.GirisIsaretleAsync();
        await w.GitAsync(7.25);
        await w.CikisIsaretleAsync();
        w.ParcaEkle();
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
        w.SecimiKaldirDene();
        var kaydet = await w.KaydetAsync();
        r.Dogru(kaydet, "kaydedildi: " + w.DurumMetni);
        foreach (var p in w.Parcalar)
        {
            var k = w.Kayitlar.TryGetValue(p, out var x) ? x : null;
            r.Dogru(k is { Tamam: true } && File.Exists(k.Yol), "parça kaydedildi ve doğrulandı: " + (k?.Yol is null ? "-" : Path.GetFileName(k.Yol)) + " · " + (k?.Ayrinti ?? k?.Metin));
        }

        var dosyalar = Directory.GetFiles(cikis).Select(Path.GetFileName).OrderBy(x => x, StringComparer.Ordinal).ToList();
        r.Dogru(dosyalar.SequenceEqual(new[] { "o_1080p60_kırp1.mov", "o_1080p60_kırp2.mov" }), "dosya adları: " + string.Join(", ", dosyalar));
        Resim(r, w, ekran, "05-kaydedildi");

        // 6) MKV: yalnızca seçim kaydediliyor (anahtar kareden başlar notu).
        var mkv = Path.Combine(videolar, "d_h264_opus.mkv");
        r.Dogru(await w.VideoAcAsync(mkv), "MKV açıldı");
        await w.GitAsync(3.3);
        await w.GirisIsaretleAsync();
        await w.GitAsync(6.0);
        await w.CikisIsaretleAsync();
        r.Dogru(await w.KaydetAsync(), "MKV seçimi kaydedildi: " + w.DurumMetni);
        r.Dogru(File.Exists(Path.Combine(cikis, "d_h264_opus_kırp.mkv")), "MKV çıktısı MKV olarak kaldı");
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
        w.ParcaEkle();
        var kayit = w.KaydetAsync();
        await Task.Delay(30);
        w.KaydiDurdur();
        await kayit;
        await Task.Delay(300);
        r.Dogru(Directory.GetFiles(cikis, "*.part*").Length == 0, "durdurunca yarım dosya kalmadı (" + w.DurumMetni + ")");

        // 10) Kapatma: kaydedilmemiş parça varsa sorulur (denetimde "evet").
        Kutu.DenetimYaniti = true;
        w.Close();
        r.Dogru(!w.IsVisible, "pencere kapandı");
        r.Dogru(Directory.GetFiles(cikis, "*.part*").Length == 0, "kapanınca yarım dosya yok");
    }
}
