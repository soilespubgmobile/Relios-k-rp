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
        AyniPaketler(r);
        KodekListesi(r);
        ZamanKodlari(r);
        KesimArgumanlari(r);
        KayitKurallari(r);
    }

    /// <summary>
    /// Birbirinin aynısı paketler (sessiz ses, hiç değişmeyen görüntü): dizi aslında birden çok yerde bulunur; beklenen yerdeki seçilir.
    /// Eskiden ilk bulunan yer alınıyor, doğru parça "zamanları uyuşmuyor" diye doğrulanamıyordu. Baytı ya da sırası farklı parça yine yakalanır.
    /// </summary>
    /// <summary>
    /// Kaydet'in kuralları (pencereden ayrı): parça numarası dosya adındakiyle aynı; kaydedilmiş parça (dosyası taşınsa da) yeniden
    /// kaydedilmez; işaretlenmiş seçim kaydedilmemiş parçalarla birlikte kaydedilir; kaydedilecek bir şey yoksa "yeniden kaydet".
    /// </summary>
    private static void KayitKurallari(Rapor r)
    {
        string N(int[] a) => string.Join(",", a.Select(x => x.ToString(CultureInfo.InvariantCulture)));
        var a = "a";
        var b = "b";
        var c = "c";
        var d = "d";
        var verilen = new Dictionary<string, int>();
        r.Esit(N(KayitKurali.Numaralar(new[] { a, b, c }, verilen, 0)), "1,2,3", "hiç kayıt yokken numara = sıra");

        // a, b kaydedildi (1, 2). Sonra en başa c eklendi: c 3 olur, a ve b numarasını korur (dosya adlarıyla aynı).
        verilen[a] = 1;
        verilen[b] = 2;
        r.Esit(N(KayitKurali.Numaralar(new[] { c, a, b }, verilen, 2)), "3,1,2", "kayıttan sonra öne eklenen parça sıradaki numarayı alır, öncekiler değişmez");
        r.Esit(N(KayitKurali.Numaralar(new[] { c, a, d, b }, verilen, 2)), "3,1,4,2", "kaydedilmemiş iki parça kendi aralarında sırayla");

        // b kaldırıldı: numarası (2) yeniden verilmez (o adda dosya var).
        verilen.Remove(b);
        r.Esit(N(KayitKurali.Numaralar(new[] { a, d }, verilen, 2)), "1,3", "kaldırılan kaydedilmiş parçanın numarası yeniden verilmez");

        // Kaydedilecekler.
        var kayitli = new HashSet<string> { a, b };
        var s1 = KayitKurali.Kaydedilecekler(new[] { a, b, c }, x => kayitli.Contains(x), null);
        r.Dogru(s1.Liste.SequenceEqual(new[] { c }) && !s1.Yeniden && !s1.SecimDahil, "yalnızca kaydedilmemiş parça kaydedilir (dosyası taşınmış olsa da kaydedilmiş parça yeniden kaydedilmez)");
        r.Esit(KayitKurali.DugmeYazisi(s1), "Parçayı kaydet", "düğme: tek kaydedilmemiş parça");
        var s2 = KayitKurali.Kaydedilecekler(new[] { a, b, c }, x => kayitli.Contains(x), d);
        r.Dogru(s2.Liste.SequenceEqual(new[] { c, d }) && s2.SecimDahil && !s2.Yeniden, "kaydedilmemiş parça varken işaretli seçim de kaydedilir");
        r.Esit(KayitKurali.DugmeYazisi(s2), "2 parçayı kaydet", "düğme: parça ve seçim");
        var s3 = KayitKurali.Kaydedilecekler(new[] { a, b }, x => kayitli.Contains(x), d);
        r.Dogru(s3.Liste.SequenceEqual(new[] { d }) && s3.SecimDahil, "parçaların hepsi kaydedilmişken yalnızca seçim");
        r.Esit(KayitKurali.DugmeYazisi(s3), "Seçimi kaydet", "düğme: yalnızca seçim");
        var s4 = KayitKurali.Kaydedilecekler(new[] { a, b }, x => kayitli.Contains(x), null);
        r.Dogru(s4.Liste.SequenceEqual(new[] { a, b }) && s4.Yeniden, "kaydedilecek bir şey yoksa hepsi yeniden (önce sorulur)");
        r.Esit(KayitKurali.DugmeYazisi(s4), "2 parçayı yeniden kaydet", "düğme: yeniden kaydet");
        var s5 = KayitKurali.Kaydedilecekler(Array.Empty<string>(), _ => false, null);
        r.Dogru(s5.Liste.Count == 0 && !s5.Yeniden, "parça ve seçim yoksa kaydedilecek bir şey yok");
        r.Esit(KayitKurali.DugmeYazisi(s5), "Kaydet", "düğme: boş");
        var dolu = Enumerable.Range(0, KayitKurali.EnCokParca).Select(i => "p" + i.ToString(CultureInfo.InvariantCulture)).ToList();
        var s6 = KayitKurali.Kaydedilecekler(dolu, _ => false, d);
        r.Dogru(!s6.SecimDahil && s6.Liste.Count == KayitKurali.EnCokParca, "99 parçada seçim eklenmez");

        // Özet: doğrulanamayan parçanın dosyası durur, "kaydedilemedi" denmez.
        var o1 = KayitKurali.Ozet(2, 1, 0);
        r.Dogru(o1.Contains("1 parça doğrulanamadı") && o1.Contains("silinmedi") && !o1.Contains("kaydedilemedi"), "özet: doğrulanamayan \"kaydedilemedi\" sayılmıyor: " + o1);
        var o2 = KayitKurali.Ozet(0, 0, 2);
        r.Dogru(o2.StartsWith("2 parça kaydedilemedi", StringComparison.Ordinal), "özet: kaydedilemeyen: " + o2);

        // Dosyadaki aralık: MKV'de önceki anahtar kareden başlar, sonda fazla kare.
        var v = new Video { KapAdi = "matroska,webm", Tb = new ZamanTabani(1, 1000), IlkDamga = 0, SonDamga = 10000 };
        var pl = new KesimPlani { BasDamga = 3300, BitDamga = 6000, GercekBas = 3000, SondaFazla = 2, BitisUs = 2_766_000 };
        var (db, ds) = Kesim.DosyadakiAralik(v, pl);
        r.Dogru(Math.Abs(db - 3.0) < 1e-9 && Math.Abs(ds - 6.066) < 1e-9 && Kesim.AralikFarkli(pl, 3300), "dosyadaki aralık: 3,000 → 6,066 (işaretlenen 3,300 → 6,000)");
        var ayni = new KesimPlani { BasDamga = 3300, BitDamga = 6000, GercekBas = 3300, BitisUs = 2_700_000 };
        r.Dogru(!Kesim.AralikFarkli(ayni, 3300), "dosyadaki aralık işaretlenenle aynıysa gösterilmez");
    }

    private static void AyniPaketler(Rapor r)
    {
        Paket P(long pts, string o) => new(pts, pts, true, o.PadRight(32, '0'));
        var sessiz = Enumerable.Range(0, 12).Select(i => P(i * 1024L, "s")).ToList();
        List<Paket> Parca(int n, string son = "s") => Enumerable.Range(0, n).Select(i => P(i * 1024L, i == n - 1 ? son : "s")).ToList();
        Func<Paket, double?> Yer(long pts, long pay = 0) => x => Math.Abs(x.Pts - pts) <= pay ? Math.Abs(x.Pts - pts) : (double?)null;

        r.Esit(Dogrulama.Karsilastir(Parca(3), sessiz, "ses").Sira, 0, "aynı paketler: beklenen yer verilmezse ilk bulunan yer (eski davranış)");
        var (say, ilkPts, sira, yerler) = Dogrulama.Karsilastir(Parca(3), sessiz, "ses", yakinlik: Yer(5 * 1024));
        r.Dogru(say == 3 && ilkPts == 5 * 1024 && sira == 5 && yerler.SequenceEqual(new[] { 5, 6, 7 }), "aynı paketler: beklenen yerdeki dizi seçiliyor (sıra " + sira + ")");
        r.Esit(Dogrulama.Karsilastir(Parca(3), sessiz, "ses", yakinlik: Yer(5 * 1024 + 300, 1024)).Sira, 5, "aynı paketler: payın içindeki adaylardan en yakını seçiliyor");
        r.Esit(Dogrulama.Karsilastir(Parca(3), sessiz, "ses", yakinlik: Yer(999_999)).Sira, 0, "aynı paketler: beklenen yerde aday yoksa ilk bulunan yer (zamanı sonra denetlenir)");
        Hatali(r, () => Dogrulama.Karsilastir(Parca(3, "x"), sessiz, "ses", yakinlik: Yer(5 * 1024)), "aynı paketler: bir paketi değişmiş parça beklenen yer verilse de yakalanıyor");
        Hatali(r, () => Dogrulama.Karsilastir(Parca(13), sessiz, "ses", yakinlik: Yer(0)), "aynı paketler: aslından uzun parça yakalanıyor");
        // Sona kadar giden parça: aynı baytlar daha önce de var; sonda biten yer bulunmalı (eskiden ilk yere bakılıp "sona kadar gitmiyor" deniyordu).
        r.Esit(Dogrulama.Karsilastir(Parca(4), sessiz, "ses", sonaKadar: true).Sira, 8, "aynı paketler: sona kadar giden parçanın yeri sonda bulunuyor");
        var karisik = sessiz.Take(11).Concat(new[] { P(11 * 1024L, "z") }).ToList();
        Hatali(r, () => Dogrulama.Karsilastir(Parca(4), karisik, "ses", sonaKadar: true), "aynı paketler: sona kadar gitmeyen parça yine yakalanıyor");

        // Zaman denetimi, yer seçildikten sonra da her paketi denetler: yarım paket kaymış sessiz ses hiçbir yere oturmaz.
        Video V()
        {
            var v = new Video { KapAdi = "mov,mp4,m4a,3gp,3g2,mj2", Tb = new ZamanTabani(1, 15360), IlkDamga = 0, SonDamga = 15360 * 10 };
            v.Sesler.Add(new SesIzi { Kodek = "aac", Profil = "LC", Hz = 48000, Kanal = 2, Tb = new ZamanTabani(1, 48000) });
            return v;
        }

        var kaynak = Enumerable.Range(0, 200).Select(i => P(-1024 + i * 1024L, "s")).ToList();
        var plan = new KesimPlani { BasDamga = 30720, BitDamga = 46080, SureUs = 983_000, BitisUs = 1_000_000 };
        List<Paket> Cikti(int ilk, int son, long kay = 0) => kaynak.GetRange(ilk, son - ilk + 1).Select(x => P(x.Pts - 96000 + kay, "s")).ToList();
        void Dene(List<Paket> cs)
        {
            var tb = new ZamanTabani(1, 48000);
            var beklenen = tb.Saniye(cs[0].Pts) + 2.0;
            var (_, _, yer, _) = Dogrulama.Karsilastir(cs, kaynak, "ses (1. iz)", yakinlik: x => Math.Abs(tb.Saniye(x.Pts) - beklenen) <= 3e-5 ? Math.Abs(tb.Saniye(x.Pts) - beklenen) : (double?)null);
            Dogrulama.SesiDenetle(V(), plan, 0, tb, cs, kaynak, yer, 2.0, 0, "ses (1. iz)");
        }

        Dene(Cikti(93, 141));
        r.Dogru(true, "sessiz ses: doğru parça doğrulanıyor (paketleri birbirinin aynısı)");
        Hatali(r, () => Dene(Cikti(93, 141, 512)), "sessiz ses: yarım paket kaymış ses yakalanıyor");
        Hatali(r, () => Dene(Cikti(96, 141)), "sessiz ses: başı eksik ses yakalanıyor");
        Hatali(r, () => Dene(Cikti(93, 130)), "sessiz ses: sonu eksik ses yakalanıyor");
        Hatali(r, () => Dene(Cikti(93, 150)), "sessiz ses: parçanın sonundan sonra da süren ses yakalanıyor");
    }

    private static void KodekListesi(Rapor r)
    {
        const string Cikti = "Codecs:\n D..... = Decoding supported\n .E.... = Encoding supported\n -------\n ..V.L. cfhd                 GoPro CineForm HD\n" +
                             " D.V.LS h264                 H.264 / AVC\r\n DEA.L. aac                  AAC (Advanced Audio Coding)\n ..A.L. apple_apac           Apple Positional Audio Codec\n" +
                             " D.V.LS av1                  Alliance for Open Media AV1 (decoders: libdav1d)\n DEAI.S pcm_s16le            PCM signed 16-bit little-endian\n";
        var l = Motor.CozulenKodekler(Cikti);
        r.Dogru(l.SetEquals(new[] { "h264", "aac", "av1", "pcm_s16le" }), "motorun çözebildiği kodekler listeden okunuyor: " + string.Join(", ", l.OrderBy(x => x, StringComparer.Ordinal)));
        r.Dogru(Motor.CozulenKodekler("").Count == 0 && Motor.CozulenKodekler("anlamsız\n D.V... x\n").Count == 0, "kodek listesi okunamazsa boş (o zaman her kodek çözülür sayılır)");
        r.Dogru(Hatalar.Yazma("[out#0/matroska @ 0x55] Could not write header (incorrect codec parameters ?): Invalid argument") == "Bu videodaki bir iz bu dosya türüne kayıpsız yazılamıyor.",
            "kabın saklayamadığı kodek: motorun İngilizce satırı yerine Türkçe açıklama");
    }

    private static void ZamanKodlari(Rapor r)
    {
        r.Esit(ZamanKoduHesabi.Ilerlet("01:00:00:00", 60, 25), "01:00:02:10", "zaman kodu: 25 kare/sn'de 60 kare ileri");
        r.Esit(ZamanKoduHesabi.Ilerlet("23:59:59:24", 1, 25), "00:00:00:00", "zaman kodu: gün dönümü");
        r.Esit(ZamanKoduHesabi.Ilerlet("00:00:00:00", 24 * 60 * 60 + 5, 23.976), "01:00:00:05", "zaman kodu: 23,976 kare/sn 24'lük sayılır");
        r.Esit(ZamanKoduHesabi.Ilerlet("00:00:59;29", 1, 29.97), "00:01:00;02", "kare atlamalı zaman kodu: dakika başında 2 kare numarası atlanır");
        r.Esit(ZamanKoduHesabi.Ilerlet("00:09:59;29", 1, 29.97), "00:10:00;00", "kare atlamalı zaman kodu: 10. dakikada atlanmaz");
        r.Esit(ZamanKoduHesabi.Ilerlet("00:59:58;00", 90, 29.97), "01:00:01;00", "kare atlamalı zaman kodu: saat başı");
        r.Esit(ZamanKoduHesabi.Ilerlet("00:00:00;00", 17982, 29.97), "00:10:00;00", "kare atlamalı zaman kodu: 10 dakika = 17982 kare");
        r.Esit(ZamanKoduHesabi.Ilerlet("00:00:59;59", 1, 59.94), "00:01:00;04", "kare atlamalı zaman kodu: 59,94 kare/sn'de 4 kare numarası atlanır");
        r.Esit(ZamanKoduHesabi.Ilerlet("10:20:30:12", 0, 30), "10:20:30:12", "zaman kodu: 0 kare ileri aynı kalır");
        r.Dogru(ZamanKoduHesabi.Ilerlet("bozuk", 10, 25) is null && ZamanKoduHesabi.Ilerlet("01:00:00:30", 10, 25) is null && ZamanKoduHesabi.Ilerlet("01:00:00;00", 10, 25) is null &&
                ZamanKoduHesabi.Ilerlet("01:00:00:00", 10, 0) is null && ZamanKoduHesabi.Ilerlet("01:60:00:00", 10, 25) is null,
            "anlaşılamayan zaman kodu değiştirilmiyor");
    }

    /// <summary>Motorun komut satırı: parçanın bitişi, iz adları, zaman kodu, sıkıştırılmamış sesin yeniden yazılması.</summary>
    private static void KesimArgumanlari(Rapor r)
    {
        string Sonraki(List<string> a, string ad) => a.IndexOf(ad) is >= 0 and var i && i + 1 < a.Count ? a[i + 1] : "";
        var mov = new Video { Yol = "v.mov", KapAdi = "mov,mp4,m4a,3gp,3g2,mj2", Kodek = "h264", Tb = new ZamanTabani(1, 15360), IlkDamga = 0, SonDamga = 15360 * 20, KareHizi = 25, ZamanKodu = "01:00:00:00" };
        mov.Sesler.Add(new SesIzi { Kodek = "aac", Hz = 48000, Kanal = 2, Tb = new ZamanTabani(1, 48000), TasinacakAd = "Masaüstü \"oyun\"\nsesi" });
        mov.Sesler.Add(new SesIzi { Kodek = "aac", Hz = 48000, Kanal = 2, Tb = new ZamanTabani(1, 48000) });
        var p = new KesimPlani
        {
            BasDamga = 15360 * 4, BitDamga = 15360 * 6, AnahtarDamga = 15360 * 3, GercekBas = 15360 * 4, GercekSon = 15360 * 6 - 614,
            SeekUs = 3_000_000, OffsetUs = -1_000_000, SureUs = 1_980_000, BitisUs = 2_000_000, SesEsikUs = new long[] { -1_043_000, -1_043_000 }, SesSeekUs = 2_800_000, SesOffsetUs = -1_200_000,
        };
        var a = Kesim.Argumanlar(mov, p);
        r.Esit(Sonraki(a, "-t"), "2.000000", "parça görünen son karenin bitişinde biter (ses oraya kadar sürer)");
        r.Dogru(Sonraki(a, "-bsf:v").Contains("gte(dts*tb\\,1.980000)"), "görüntü kendi kesim yerinde bırakılır: " + Sonraki(a, "-bsf:v"));
        r.Esit(Sonraki(a, "-metadata:s:a:0"), "title=Masaüstü \"oyun\" sesi", "MOV / MP4: ses izinin adı parçaya taşınır (satır sonu boşluk olur)");
        r.Dogru(!a.Contains("-metadata:s:a:1"), "adı olmayan ize ad yazılmaz");
        r.Esit(Sonraki(a, "-metadata:s:v:0"), "timecode=01:00:04:00", "zaman kodu parçanın ilk karesine göre yazılır");
        p.SonaKadar = true;
        var sona = Kesim.Argumanlar(mov, p);
        r.Dogru(!sona.Contains("-t") && !Sonraki(sona, "-bsf:v").Contains("dts*tb"), "sona kadar giden parçada süre sınırı yok");

        var vob = new Video { Yol = "v.vob", KapAdi = "mpeg", Kodek = "mpeg2video", Tb = new ZamanTabani(1, 90000), IlkDamga = 0, SonDamga = 90000 * 20, KareHizi = 25 };
        vob.Sesler.Add(new SesIzi { Kodek = "pcm_dvd", OrnekBicimi = "s32", Hz = 48000, Kanal = 2, Tb = new ZamanTabani(1, 90000) });
        vob.Sesler.Add(new SesIzi { Kodek = "ac3", Hz = 48000, Kanal = 2, Tb = new ZamanTabani(1, 90000) });
        var pv = new KesimPlani { BasDamga = 90000 * 4, BitDamga = 90000 * 6, AnahtarDamga = 360000 - 28800, GercekBas = 360000 - 28800, SeekUs = 2_680_000, OffsetUs = -1_320_000, SureUs = 1_980_000, BitisUs = 2_000_000 };
        var av = Kesim.Argumanlar(vob, pv);
        r.Dogru(Sonraki(av, "-c:a:0") == "pcm_f32le" && Sonraki(av, "-filter:a:0") == "atrim=start=0.000000" && !av.Contains("-c:a:1"),
            "DVD'nin sıkıştırılmamış sesi aynı örneklerle yeniden yazılır, öbür iz kopyalanır: " + Sonraki(av, "-c:a:0") + " " + Sonraki(av, "-filter:a:0"));
        r.Dogru(Sonraki(av, "-t") == "2.320000" && Sonraki(av, "-itsoffset") == "-1.000000" && Sonraki(av, "-bsf:v").Contains("gte(dts*tb\\,2.300000)") && Sonraki(av, "-bsf:a:1").Contains("-0.001000"),
            "ses yeniden yazılırken bütün zamanlar anahtar kare 0 olacak kadar kayar: -t " + Sonraki(av, "-t") + ", -itsoffset " + Sonraki(av, "-itsoffset"));
        r.Esit(Kesim.PcmKodlayicisi("matroska", new SesIzi { Kodek = "pcm_dvd", OrnekBicimi = "s16" }), "pcm_s16le", "16 bit DVD sesi 16 bit yazılır");
        r.Dogru(Kesim.PcmKodlayicisi("matroska", new SesIzi { Kodek = "pcm_s16le" }) is null && Kesim.PcmKodlayicisi("mpegts", new SesIzi { Kodek = "pcm_dvd" }) is null &&
                Kesim.PcmKodlayicisi("avi", new SesIzi { Kodek = "pcm_s16le" }) == "pcm_s16le" && Kesim.PcmKodlayicisi("avi", new SesIzi { Kodek = "mp3" }) is null,
            "sıkıştırılmamış ses yalnızca gereken yerde yeniden yazılır");
        r.Dogru(Kesim.EtiketDegeri("  ") is null && Kesim.EtiketDegeri(null) is null && Kesim.EtiketDegeri(" Mikrofon\t") == "Mikrofon", "boş iz adı yazılmaz");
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

        // B-kareli AVI'nin sonu: paketlerde gösterim zamanı yok, çözücüden alınır. Çözme sırası I P B B P B B (gösterim 0 3 1 2 6 4 5);
        // çözücü kareleri 2 kare gecikmeyle verir, en son verdiği iki karenin (çözücü boşaltılırken) zamanı yazmaz.
        var yerdenDts = Enumerable.Range(0, 7).ToDictionary(i => 1000L + 100 * i, i => (long)i);
        var kareler = new List<(long Yer, long? Zaman, bool Anahtar)>
        {
            (1000, 2, true), (1200, 3, false), (1300, 4, false), (1100, 5, false), (1500, 6, false), (1600, null, false), (1400, null, false),
        };
        var g = Inceleme.GosterimZamanlari(yerdenDts, kareler, 2);
        var gosterim = new long[] { 0, 3, 1, 2, 6, 4, 5 };
        r.Dogru(g is not null && Enumerable.Range(0, 7).All(i => g[i] == gosterim[i]), "B-kareli AVI: zamanı yazmayan son karelerin gösterim zamanı bulunuyor");
        var son = Enumerable.Range(0, 7).Select(i => new Paket(g?[i] ?? i, i, i == 0)).ToList();
        r.Dogru(Kesim.TemizBitis(son, 6, sonaDek: true) is null, "B-kareli AVI: sondan bir önceki kareye kadar istenince parça sona kadar gidiyor (son kare dışarıda kalmıyor)");
        r.Dogru(Inceleme.GosterimZamanlari(yerdenDts, kareler.Select(k => (k.Yer, k.Zaman, false)).ToList(), 2) is null, "B-kareli AVI: anahtar kare yoksa zaman uydurulmuyor");

        // Açık GOP (XviD / DivX'in varsayılanı): anahtar kareden (10) sonra gelen iki kare (11, 12) ondan önce gösterilir ve aralığın
        // başında çözülemez (karesi çıkmaz). Anahtar kare kendi damgasında değil, onlardan sonra (12) gösterilir. Gecikme 1 kare.
        var acikYer = Enumerable.Range(10, 9).ToDictionary(i => 1000L + 100 * i, i => (long)i);
        var acikKareler = new List<(long Yer, long? Zaman, bool Anahtar)>
        {
            (2000, 13, true), (2400, 14, false), (2500, 15, false), (2300, 16, false), (2700, 17, false), (2800, 18, false), (2600, null, false),
        };
        var ag = Inceleme.GosterimZamanlari(acikYer, acikKareler, 1);
        var acikGosterim = new Dictionary<long, long> { [10] = 12, [11] = 10, [12] = 11, [13] = 15, [14] = 13, [15] = 14, [16] = 18, [17] = 16, [18] = 17 };
        r.Dogru(ag is not null && acikGosterim.All(x => ag.TryGetValue(x.Key, out var z) && z == x.Value),
            "B-kareli AVI, açık GOP: anahtar kare kendinden önce gösterilen karelerden sonra; bütün paketlerin gösterim zamanı doğru");

        // Paketlenmiş B-kareli XviD / DivX'in işareti (motorun döküm satırından okunur).
        var veri = new List<byte>();
        Inceleme.VeriSatiri("00000020: 0001 b244 6976 5835 3033 6231 3339 3370  ...DivX503b1393p", veri);
        Inceleme.VeriSatiri("00000030: 0000 01b2                                ....", veri);
        Inceleme.VeriSatiri("pos=1234", veri);
        r.Dogru(veri.Count == 20 && veri[3] == 0x44 && veri[15] == (byte)'p' && veri[19] == 0xb2, "döküm satırları okunuyor (yarım satır dahil)");
        byte[] B(string x) => x.Select(c => (byte)c).ToArray();
        r.Dogru(Inceleme.PaketliIsareti(veri) && Inceleme.PaketliIsareti(B("..DivX5Build1234p..")) && Inceleme.PaketliIsareti(B("DivX999b000p")),
            "paketlenmiş B-kare işareti tanınıyor (DivX…b…p, DivX…Build…p)");
        r.Dogru(!Inceleme.PaketliIsareti(B("DivX503b1393\0XviD0069")) && !Inceleme.PaketliIsareti(B("Lavc60.31.102")) && !Inceleme.PaketliIsareti(B("DivXb12p")) &&
                !Inceleme.PaketliIsareti(B("DivX")), "paketlenmemiş videoda işaret yok");
    }

    private static void Karsilastirmalar(Rapor r)
    {
        Paket P(long pts, string o) => new(pts, pts, false, o.PadRight(32, '0'));
        var kaynak = new List<Paket> { P(0, "a"), P(1, "b"), P(2, "c"), P(3, "d"), P(4, "e") };
        var (sayi, ilk, sira, _) = Dogrulama.Karsilastir(new List<Paket> { P(0, "b"), P(1, "c"), P(2, "d") }, kaynak, "görüntü");
        r.Dogru(sayi == 3 && ilk == 1 && sira == 1, "paketler aslındaki ardışık paketlerle eşleşiyor");
        Hatali(r, () => Dogrulama.Karsilastir(new List<Paket> { P(0, "b"), P(1, "d") }, kaynak, "görüntü"), "atlanan paket yakalanıyor");
        Hatali(r, () => Dogrulama.Karsilastir(new List<Paket> { P(0, "b"), P(1, "x") }, kaynak, "görüntü"), "değişmiş paket yakalanıyor");
        Hatali(r, () => Dogrulama.Karsilastir(new List<Paket> { P(0, "c"), P(1, "d") }, kaynak, "görüntü", sonaKadar: true), "sona kadar gitmeyen yakalanıyor");
        Hatali(r, () => Dogrulama.Karsilastir(new List<Paket>(), kaynak, "görüntü"), "boş çıktı yakalanıyor");

        // Açık GOP: anahtar kare (100) ile ondan önce gösterilen, ondan sonra gelen kareler (90, 95). Kesim onları bırakır; doğrulama
        // yalnızca onları atlar. Başka hiçbir eksik paket (anahtar kare, ondan sonra gösterilen kare) atlanmaz.
        Paket K(long pts, string o, bool anahtar = false) => new(pts, pts, anahtar, o.PadRight(32, '0'));
        var acik = new List<Paket> { K(60, "o"), K(100, "k", true), K(90, "b1"), K(95, "b2"), K(130, "p"), K(110, "x"), K(120, "y"), K(140, "z") };
        var (asay, ailk, asira, ayer) = Dogrulama.Karsilastir(new List<Paket> { K(0, "k", true), K(1, "p"), K(2, "x"), K(3, "y") }, acik, "görüntü", oncesiBirakilan: 100);
        r.Dogru(asay == 4 && ailk == 100 && asira == 1 && ayer.SequenceEqual(new[] { 1, 4, 5, 6 }), "açık GOP: başlangıçtan önce gösterilen kareler atlanarak eşleşiyor");
        Hatali(r, () => Dogrulama.Karsilastir(new List<Paket> { K(0, "k", true), K(1, "p") }, acik, "görüntü"), "açık GOP: atlama yalnızca istenince");
        Hatali(r, () => Dogrulama.Karsilastir(new List<Paket> { K(0, "k", true), K(1, "x") }, acik, "görüntü", oncesiBirakilan: 100), "açık GOP: sonra gösterilen eksik kare yakalanıyor");
        Hatali(r, () => Dogrulama.Karsilastir(new List<Paket> { K(0, "k", true), K(1, "b1"), K(2, "p") }, acik, "görüntü", oncesiBirakilan: 100), "açık GOP: bırakılması gereken kare kalmışsa yakalanıyor");
        Dogrulama.IstenenlerVarMi(acik, ayer, new KesimPlani { AnahtarDamga = 100, BasDamga = 100, BitDamga = 125 });
        r.Dogru(true, "açık GOP: atlanan kareler istenen aralıkta sayılmıyor");
        Hatali(r, () => Dogrulama.IstenenlerVarMi(acik, ayer, new KesimPlani { AnahtarDamga = 100, BasDamga = 100, BitDamga = 145 }), "açık GOP: istenip kaydedilmeyen kare yakalanıyor");
        r.Dogru(Dogrulama.ZararsizUyari("[h264 @ 0000020] mmco: unref short failure") && !Dogrulama.ZararsizUyari("[h264 @ 0000020] Missing reference picture"),
            "çözmede yalnızca açık GOP'un zararsız uyarısı göz ardı ediliyor");
        // İstenen karelerin hepsi parçada mı (B-kareli sıra: 0 30 10 20 | 60 40 50; istenen 30-59 arası).
        var sirali = new[] { 0L, 30, 10, 20, 60, 40, 50, 90, 70, 80 }.Select(x => new Paket(x, x, x == 0)).ToList();
        var istek = new KesimPlani { BasDamga = 30, BitDamga = 60 };
        Dogrulama.IstenenlerVarMi(sirali, 0, 7, istek);
        r.Dogru(true, "işaretlenen bütün kareler parçada");
        Hatali(r, () => Dogrulama.IstenenlerVarMi(sirali, 2, 5, istek), "başındaki kare eksik parça yakalanıyor");
        Hatali(r, () => Dogrulama.IstenenlerVarMi(sirali, 0, 6, istek), "sonundaki kare eksik parça yakalanıyor");
        Hamlar(r);
        SesHizasi(r);
    }

    private static (bool Ayni, long Kare, bool Surdu) Ornekler(byte[] a, byte[] b, int pay)
    {
        var k = new OrnekKarsilastirici(8, pay);
        k.CalistirAsync(new MemoryStream(a), new MemoryStream(b), CancellationToken.None).GetAwaiter().GetResult();
        return (k.Ayni, k.Kare, k.AsilSurdu);
    }

    /// <summary>Sıkıştırılmamış sesin karşılaştırılması (kare 8 bayt: 2 kanal, 32 bit).</summary>
    private static void Hamlar(Rapor r)
    {
        var rnd = new Random(5);
        byte[] Gurultu(int kare)
        {
            var t = new byte[kare * 8];
            rnd.NextBytes(t);
            return t;
        }

        byte[] Ekle(params byte[][] l) => l.SelectMany(x => x).ToArray();
        var ses = Gurultu(50000);
        r.Esit(Ornekler(ses, ses, 4), (true, 50000L, false), "ham ses aynı");
        r.Esit(Ornekler(ses, Ekle(Gurultu(3), ses), 4), (true, 50000L, false), "ham ses 3 örnek kayık bulunuyor");
        r.Dogru(!Ornekler(ses, Ekle(Gurultu(6), ses), 4).Ayni, "paydan fazla kayma yakalanıyor");
        var bozuk = (byte[])ses.Clone();
        bozuk[bozuk.Length - 1] ^= 0x55;
        r.Dogru(!Ornekler(ses, bozuk, 4).Ayni, "son örneği değişmiş ham ses yakalanıyor");
        r.Dogru(!Ornekler(Ekle(ses, Gurultu(1)), ses, 4).Ayni, "aslında olmayan örnek yakalanıyor");
        var sessiz = new byte[40000 * 8];
        r.Esit(Ornekler(Ekle(sessiz, ses), Ekle(new byte[3 * 8], sessiz, ses), 4), (true, 90000L, false), "sessizlikle başlayan ham sesin kayması sonradan bulunuyor");
        r.Dogru(!Ornekler(Ekle(sessiz, ses), Ekle(new byte[7 * 8], sessiz, ses), 4).Ayni, "sessizlikten sonra paydan fazla kayma yakalanıyor");
        r.Dogru(Ornekler(ses, Ekle(ses, Gurultu(24000)), 4) is { Ayni: true, Surdu: true }, "aslında sesin sürdüğü görülüyor");
        var tam = true;
        foreach (var n in new[] { 1, 7, 16383, 16384, 16385, 32768, 32769, 60001 })
        {
            var x = Gurultu(n);
            tam &= Ornekler(x, Ekle(Gurultu(2), x, Gurultu(9)), 4) == (true, (long)n, false) && Ornekler(x, Ekle(x, Gurultu(6000)), 4) == (true, (long)n, true);
        }

        r.Dogru(tam, "ham ses: blok sınırlarındaki boylar");
        r.Esit(Ornekler(new byte[0], ses, 4), (true, 0L, true), "boş çıktı: aslında ses sürüyor");
    }

    /// <summary>Ses paketlerinin zamanı, başı ve sonu (AAC, 48 kHz; parça 2. saniyeden 1 saniye).</summary>
    private static void SesHizasi(Rapor r)
    {
        Video V() 
        {
            var v = new Video { KapAdi = "mov,mp4,m4a,3gp,3g2,mj2", Tb = new ZamanTabani(1, 15360), IlkDamga = 0, SonDamga = 15360 * 10 };
            v.Sesler.Add(new SesIzi { Kodek = "aac", Profil = "LC", Hz = 48000, Kanal = 2, Tb = new ZamanTabani(1, 48000) });
            return v;
        }

        var p = new KesimPlani { BasDamga = 30720, BitDamga = 46080, SureUs = 1_000_000 };
        var kaynak = Enumerable.Range(0, 200).Select(i => new Paket(-1024 + i * 1024L, -1024 + i * 1024L, true)).ToList();
        // 2. saniye = örnek 96000; onu içeren paket 95232'de (sıra 94), bir öncekiyle birlikte sıra 93'ten başlanır; son paket 3. saniyeden önce.
        List<Paket> Cikti(int ilk, int son, long kay = 0) => kaynak.GetRange(ilk, son - ilk + 1).Select(x => new Paket(x.Pts - 96000 + kay, x.Dts - 96000 + kay, true)).ToList();
        void Dene(List<Paket> cs, int sira, KesimPlani plan) => Dogrulama.SesiDenetle(V(), plan, 0, new ZamanTabani(1, 48000), cs, kaynak, sira, 2.0, 0, "ses (1. iz)");
        Dene(Cikti(93, 141), 93, p);
        Dene(Cikti(94, 141, 1), 94, p);
        r.Dogru(true, "sesin zamanı, başı ve sonu doğru");
        Hatali(r, () => Dene(Cikti(93, 141, 5), 93, p), "görüntüye göre 5 örnek kaymış ses yakalanıyor");
        Hatali(r, () => Dene(Cikti(95, 141), 95, p), "başı eksik ses yakalanıyor");
        Hatali(r, () => Dene(Cikti(93, 120), 93, p), "sonu eksik ses yakalanıyor");
        Hatali(r, () => Dene(Cikti(93, 198), 93, new KesimPlani { BasDamga = 30720, SonaKadar = true }), "sona kadar gitmeyen ses yakalanıyor");
        Dene(Cikti(93, 199), 93, new KesimPlani { BasDamga = 30720, SonaKadar = true });
        r.Dogru(true, "sona kadar giden ses doğru");
        r.Dogru(Kesim.SesPayiUs(new SesIzi { Kodek = "aac", Profil = "LC", Hz = 48000 }) is > 42_000 and < 50_000, "AAC'de iki paket önceden başlanıyor");
        r.Dogru(Kesim.SesPayiUs(new SesIzi { Kodek = "opus", Hz = 48000 }) >= 120_000, "Opus'ta en az 80 ms + bir paket önceden başlanıyor");
        r.Dogru(Kesim.SesPayiUs(new SesIzi { Kodek = "pcm_s16le", Hz = 48000 }) is > 21_000 and < 30_000, "PCM'de bir paket önceden başlanıyor");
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
        var ad1 = Cikti.Ad(v, k, 1);
        r.Esit(Path.GetFileName(ad1), "Çekim 1_kırp1.mov", "tek parçanın adında da numara var (sonra eklenen 2 olunca 1 eksik kalmasın)");
        File.WriteAllText(ad1, "x");
        r.Esit(Path.GetFileName(Cikti.Ad(v, k, 1)), "Çekim 1_kırp1_2.mov", "var olanın üzerine yazılmıyor");
        r.Esit(Path.GetFileName(Cikti.Ad(v, k, 2)), "Çekim 1_kırp2.mov", "parça numarası adda");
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

        // Kayıt yerinde geçersiz karakter (bozulmuş ya da elle değiştirilmiş dosya): .NET Framework'te eskiden hata veriyor, program açılmıyordu.
        foreach (var bozuk in new[] { klasor + "\0x", klasor + "|x", klasor + "\u0001", klasor + "<x" })
        {
            File.WriteAllText(yol, "KayitYeri=" + bozuk + "\r\n", new UTF8Encoding(false));
            string? okunan;
            try
            {
                okunan = Ayarlar.Oku(yol).KayitYeri;
            }
            catch (Exception ex)
            {
                okunan = ex.GetType().Name + ": " + ex.Message;
            }

            var gecersiz = bozuk.IndexOfAny(Path.GetInvalidPathChars()) >= 0;
            r.Esit(okunan, gecersiz ? "" : bozuk, "geçersiz karakterli kayıt yeri hata vermeden yok sayılıyor (" + (int)bozuk.First(c => c < 32 || "|<".IndexOf(c) >= 0) + ")");
        }

        var artik = Directory.GetFiles(Path.GetDirectoryName(yol)!, Path.GetFileName(yol) + ".*.yeni");
        r.Dogru(artik.Length == 0, "ayar kaydından geçici dosya kalmadı (" + artik.Length.ToString(CultureInfo.InvariantCulture) + ")");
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
