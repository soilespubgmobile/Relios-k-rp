using System.Runtime.InteropServices;
using ReliosKirp.Cekirdek;

namespace ReliosKirp.Kontrol;

/// <summary>Motor ve pencere gerektirmeyen birim denetimleri (Linux'ta da derlenip çalıştırılabilir).</summary>
internal static class BirimDenetimleri
{
    public static void Calistir(Rapor r)
    {
        if (Environment.OSVersion.Platform == PlatformID.Win32NT)
        {
            Tirnaklama(r);
        }

        Sureler(r);
        ZamanTabanlari(r);
        PaketSatirlari(r);
        TemizBitisler(r);
        Karsilastirmalar(r);
        Ciktilar(r);
        AyarDosyasi(r);
        JsonOkuma(r);
    }


    [DllImport("shell32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr CommandLineToArgvW(string lpCmdLine, out int pNumArgs);

    [DllImport("kernel32.dll")]
    private static extern IntPtr LocalFree(IntPtr hMem);

    private static string[] Ayristir(string satir)
    {
        // CommandLineToArgvW ilk öğeyi program adı sayar; önüne bir ad eklenir.
        var p = CommandLineToArgvW("x " + satir, out var n);
        try
        {
            var l = new string[Math.Max(0, n - 1)];
            for (var i = 1; i < n; i++)
            {
                l[i - 1] = Marshal.PtrToStringUni(Marshal.ReadIntPtr(p, i * IntPtr.Size))!;
            }

            return l;
        }
        finally
        {
            LocalFree(p);
        }
    }

    private static void Tirnaklama(Rapor r)
    {
        var ornekler = new[]
        {
            "basit", "boşluklu ad", "C:\\Kullanıcılar\\Çağrı Öz\\Videolar\\İş ş.mov", "", "a\"b", "son\\", "iki\\\\", "\\\"", "C:\\a b\\", "tab\tli",
            "-ss", "12.345678", "ğüşıöç ĞÜŞİÖÇ", "a\\\\\"b", "\"tırnakla başlar", "sonu tırnak\"",
        };
        var satir = Arguman.Birlestir(ornekler);
        var geri = Ayristir(satir);
        r.Dogru(geri.Length == ornekler.Length && geri.Zip(ornekler, (a, b) => a == b).All(x => x),
            "komut satırı tırnaklaması Windows'un ayrıştırmasıyla birebir (" + ornekler.Length.ToString(CultureInfo.InvariantCulture) + " örnek)");
        r.Esit(Arguman.Mikro(12_345_678), "12.345678", "mikrosaniye yazımı");
        r.Esit(Arguman.Mikro(-5), "-0.000005", "eksi mikrosaniye yazımı");
        r.Esit(Arguman.Mikro(0), "0.000000", "sıfır mikrosaniye");
    }

    private static void Sureler(Rapor r)
    {
        r.Esit(Sure.Yaz(3723.25), "1:02:03.250", "süre yazımı (saatli)");
        r.Esit(Sure.Yaz(83.5), "1:23.500", "süre yazımı");
        r.Esit(Sure.Yaz(0.0004), "0:00.000", "süre yazımı (sıfıra yakın)");
        r.Esit(Sure.Yaz(59.9996), "1:00.000", "süre yazımı (yuvarlama)");
        r.Esit(Sure.Kisa(145), "2 dk 25 sn", "kısa süre");
        r.Esit(Sure.Kisa(0.8), "0,8 sn", "kısa süre (ondalık virgül)");
        r.Esit(Sure.Kisa(3840), "1 sa 4 dk", "kısa süre (saat)");
        r.Esit(Sure.Boyut(4_509_715_660L), "4,2 GB", "boyut GB");
        r.Esit(Sure.Boyut(220_200_960L), "210 MB", "boyut MB");
        r.Esit(Sure.Boyut(1000), "1 KB", "boyut KB");
    }

    private static void ZamanTabanlari(Rapor r)
    {
        var tb = new ZamanTabani(1, 90000);
        r.Esit(tb.MikroAsagi(90000), 1_000_000L, "1/90000: 1 sn");
        r.Esit(tb.MikroAsagi(1), 11L, "1/90000: aşağı yuvarlama (11,1 µs → 11)");
        r.Esit(tb.MikroAsagi(-1), -12L, "1/90000: eksi aşağı yuvarlama");
        var ntsc = new ZamanTabani(1001, 30000);
        r.Esit(ntsc.MikroAsagi(30000), 1_001_000_000L, "1001/30000 tam");
        r.Esit(ntsc.DamgaYakin(1.001), 30L, "1001/30000: saniyeden damga");
        var mkv = new ZamanTabani(1, 1000);
        r.Esit(mkv.MikroAsagi(9_000_000_000L), 9_000_000_000_000L, "uzun video (1/1000, 104 gün) taşmıyor");
        var buyuk = new ZamanTabani(1, 2_147_483_647);
        r.Dogru(buyuk.MikroAsagi(long.MaxValue / 4) > 0, "çok büyük payda taşmıyor");
    }

    private static void PaketSatirlari(Rapor r)
    {
        var p = Inceleme.Satir("1001,0,K__,MD5:0123456789abcdef0123456789abcdef", true);
        r.Dogru(p is { Pts: 1001, Dts: 0, Anahtar: true, Ozet: "0123456789abcdef0123456789abcdef" }, "paket satırı (MD5 önekli)");
        var q = Inceleme.Satir("N/A,2002,__,0123456789abcdef0123456789abcdef", true);
        r.Dogru(q is { Dts: 2002, Anahtar: false } && q.Value.Pts == long.MinValue, "paket satırı (pts yok)");
        r.Dogru(Inceleme.Satir("N/A,N/A,K_", false) is null, "damgasız paket atlanır");
        r.Dogru(Inceleme.Satir("bozuk", false) is null, "bozuk satır atlanır");
        var l = Inceleme.Doldur(new List<Paket>
        {
            new(0, long.MinValue, true), new(long.MinValue, long.MinValue, false), new(2, 1, false), new(long.MinValue, 3, false),
        });
        r.Dogru(l.Count == 4 && l[0].Dts < l[1].Dts && l[1].Dts < l[2].Dts && l[3].Pts == 3, "eksik damgalar sırayla dolduruluyor");
    }

    private static List<Paket> Akis(params (long Pts, long Dts, bool K)[] p) => p.Select(x => new Paket(x.Pts, x.Dts, x.K)).ToList();

    private static void TemizBitisler(Rapor r)
    {
        // B-karesiz: her kare kendi sırasında.
        var duz = Enumerable.Range(0, 20).Select(i => new Paket(i * 10, i * 10, i % 10 == 0)).ToList();
        var a = Kesim.TemizBitis(duz, 55);
        r.Dogru(a is { Sira: 6, SonPts: 50 }, "B-karesiz: bitiş tam kareden sonra");
        // B-kareli (I P B B): gösterim sırası 0 30 10 20 | 60 40 50 ...
        var b = Akis((0, -20, true), (30, -10, false), (10, 0, false), (20, 10, false), (60, 20, false), (40, 30, false), (50, 40, false),
            (90, 50, false), (70, 60, false), (80, 70, false), (120, 80, false), (100, 90, false), (110, 100, false), (150, 110, false),
            (130, 120, false), (140, 130, false));
        var t = Kesim.TemizBitis(b, 40);
        r.Dogru(t is { Sira: 4, SonPts: 30 }, "B-kareli: 40'tan önceki bütün kareler (0 10 20 30), sonrakilerin hiçbiri (sıra 4)");
        var u = Kesim.TemizBitis(b, 50);
        r.Dogru(u is not null && u.Value.SonPts >= 40 && b.Take(u.Value.Sira).All(x => x.Pts < 50 || x.Pts <= u.Value.SonPts) &&
                b.Skip(u.Value.Sira).All(x => x.Pts > u.Value.SonPts), "B-kareli: içeride kalanlar sonrakilerden önce gösteriliyor");
        r.Dogru(Kesim.TemizBitis(b.Take(5).ToList(), 70) is null, "pencerenin sonunda güvenilmez nokta kullanılmıyor");
        r.Dogru(Kesim.TemizBitis(new List<Paket>(), 10) is null, "boş pencere");
    }

    private static void Karsilastirmalar(Rapor r)
    {
        Paket P(long pts, string o) => new(pts, pts, false, o.PadRight(32, '0'));
        var kaynak = new List<Paket> { P(0, "a"), P(1, "b"), P(2, "c"), P(3, "d"), P(4, "e") };
        var (sayi, ilk, sira) = Dogrulama.Karsilastir(new List<Paket> { P(0, "b"), P(1, "c"), P(2, "d") }, kaynak, "görüntü");
        r.Dogru(sayi == 3 && ilk == 1 && sira == 1, "paketler aslındaki ardışık paketlerle eşleşiyor");
        Hatali(r, () => Dogrulama.Karsilastir(new List<Paket> { P(0, "b"), P(1, "d") }, kaynak, "görüntü"), "atlanan paket yakalanıyor");
        Hatali(r, () => Dogrulama.Karsilastir(new List<Paket> { P(0, "b"), P(1, "x") }, kaynak, "görüntü"), "değişmiş paket yakalanıyor");
        Hatali(r, () => Dogrulama.Karsilastir(new List<Paket> { P(0, "c"), P(1, "d") }, kaynak, "görüntü", sonaKadar: true), "sona kadar gitmeyen yakalanıyor");
        Hatali(r, () => Dogrulama.Karsilastir(new List<Paket>(), kaynak, "görüntü"), "boş çıktı yakalanıyor");
        var ses = new byte[48000 * 4];
        new Random(5).NextBytes(ses);
        var kayik = new byte[ses.Length];
        Array.Copy(ses, 0, kayik, 8, ses.Length - 8);
        r.Esit(Dogrulama.Hizala(ses, (byte[])ses.Clone()), 0, "ses aynı (kayma 0)");
        r.Esit(Dogrulama.Hizala(ses, kayik), 2, "ses 2 örnek kayık bulunuyor");
        var farkli = (byte[])ses.Clone();
        farkli[20000] ^= 0x55;
        r.Dogru(Dogrulama.Hizala(ses, farkli) is null, "değişmiş ses yakalanıyor");
    }

    private static void Hatali(Rapor r, Action a, string ad)
    {
        try
        {
            a();
            r.Hata(ad + " (hata beklenirdi)");
        }
        catch (DogrulamaHatasi)
        {
            r.Dogru(true, ad);
        }
    }

    private static void Ciktilar(Rapor r)
    {
        Video V(string yol, string kap) => new() { Yol = yol, KapAdi = kap };
        r.Esit(Cikti.Bicim(V(@"C:\v\a.MOV", "mov,mp4,m4a,3gp,3g2,mj2")), ("mov", ".mov"), "MOV kalır");
        r.Esit(Cikti.Bicim(V(@"C:\v\a.mp4", "mov,mp4,m4a,3gp,3g2,mj2")), ("mp4", ".mp4"), "MP4 kalır");
        r.Esit(Cikti.Bicim(V(@"C:\v\a.m4a", "mov,mp4,m4a,3gp,3g2,mj2")), ("mp4", ".mp4"), "m4a → mp4");
        r.Esit(Cikti.Bicim(V(@"C:\v\a.mkv", "matroska,webm")), ("matroska", ".mkv"), "MKV kalır");
        r.Esit(Cikti.Bicim(V(@"C:\v\a.webm", "matroska,webm")), ("webm", ".webm"), "WebM kalır");
        r.Esit(Cikti.Bicim(V(@"C:\v\a.m2ts", "mpegts")), ("mpegts", ".m2ts"), "M2TS kalır");
        r.Esit(Cikti.Bicim(V(@"C:\v\a.avi", "avi")), ("avi", ".avi"), "AVI kalır");
        r.Esit(Cikti.Bicim(V(@"C:\v\a.flv", "flv")), ("matroska", ".mkv"), "başka biçimler MKV'ye (kayıpsız)");
        var k = Path.Combine(Klasorler.Kok, "adlar-" + Guid.NewGuid().ToString("N").Substring(0, 8));
        Directory.CreateDirectory(k);
        var v = V(Path.Combine(k, "Çekim 1.mov"), "mov,mp4");
        var ad1 = Cikti.Ad(v, k, 1, 1);
        r.Esit(Path.GetFileName(ad1), "Çekim 1_kırp.mov", "tek parça adı");
        File.WriteAllText(ad1, "x");
        r.Esit(Path.GetFileName(Cikti.Ad(v, k, 1, 1)), "Çekim 1_kırp_2.mov", "var olanın üzerine yazılmıyor");
        r.Esit(Path.GetFileName(Cikti.Ad(v, k, 2, 3)), "Çekim 1_kırp2.mov", "çok parça adı");
        var gecici = Cikti.GeciciAd(Path.Combine(k, "b.mov"));
        r.Dogru(Path.GetFileName(gecici).StartsWith("b.", StringComparison.Ordinal) && gecici.EndsWith(".part.mov", StringComparison.Ordinal), "yarım dosya adı");
        File.WriteAllText(gecici, "yarım");
        var hedef = Path.Combine(k, "b.mov");
        File.WriteAllText(hedef, "başkası");
        var son = Cikti.Yerlestir(gecici, hedef);
        r.Dogru(son != hedef && File.ReadAllText(hedef) == "başkası" && File.ReadAllText(son) == "yarım" && !File.Exists(gecici),
            "yerleştirme, araya giren dosyanın üzerine yazmıyor");
        var sakla = Cikti.DogrulanamayaniSakla(son);
        r.Dogru(sakla.Contains(".dogrulanamadi") && File.Exists(sakla) && !File.Exists(son), "doğrulanamayan dosya silinmeden saklanıyor");
        r.Dogru(Cikti.Yazilabilir(k) && !Cikti.Yazilabilir(Path.Combine(k, "yok")), "yazılabilir klasör denetimi");
        r.Dogru(!Directory.GetFiles(k, ".relios-kirp-*").Any(), "yazma denemesi iz bırakmıyor");
    }

    private static void AyarDosyasi(Rapor r)
    {
        var yol = Path.Combine(Klasorler.Kok, "ayar-deneme.txt");
        var klasor = Path.Combine(Path.GetTempPath(), "Kullanıcılar Çağrı", "Videolar ğüşıöç");
        var a = new Ayarlar { KayitYeri = klasor };
        a.Kaydet(yol);
        r.Esit(Ayarlar.Oku(yol).KayitYeri, klasor, "ayar kaydedilip okunuyor (Türkçe karakter)");
        File.WriteAllText(yol, "KayitYeri=goreli\\yol\r\nbozuk satır\r\n=\r\n");
        r.Esit(Ayarlar.Oku(yol).KayitYeri, "", "göreli / bozuk kayıt yeri yok sayılıyor");
        File.WriteAllBytes(yol, new byte[] { 0xFF, 0xFE, 0x00, 0x01, 0x02 });
        r.Esit(Ayarlar.Oku(yol).KayitYeri, "", "bozuk dosya fabrika ayarıyla açılıyor");
        r.Esit(Ayarlar.Oku(Path.Combine(Klasorler.Kok, "yok.txt")).KayitYeri, "", "dosya yoksa fabrika ayarı");
    }

    private static void JsonOkuma(Rapor r)
    {
        var j = Json.Oku("{\"a\":1.5,\"b\":\"ş\\u011f\\\"x\",\"c\":[{\"d\":-2}],\"e\":null,\"f\":true}") as Dictionary<string, object?>;
        r.Dogru(j is not null && Json.Sayi(j, "a") == 1.5 && Json.Yazi(j, "b") == "şğ\"x" && Json.Liste(j, "c").Count == 1 &&
                Json.Tam(Json.Liste(j, "c")[0], "d") == -2 && Json.Yazi(j, "e") is null, "JSON okuma");
        try
        {
            Json.Oku("{\"a\":");
            r.Hata("bozuk JSON hata vermeli");
        }
        catch (FormatException)
        {
            r.Dogru(true, "bozuk JSON yakalanıyor");
        }
    }
}
