namespace ReliosKirp.Cekirdek;

/// <summary>Bir parçanın kayıpsız kesim planı. Damgalar videonun zaman tabanında.</summary>
internal sealed class KesimPlani
{
    /// <summary>İşaretlenen ilk kare (dahil).</summary>
    public long BasDamga { get; set; }

    /// <summary>İşaretlenen son karenin bitişi (hariç).</summary>
    public long BitDamga { get; set; }

    /// <summary>Kopyalamanın başladığı anahtar kare (başlangıçtan önce ya da aynı).</summary>
    public long AnahtarDamga { get; set; }

    public long SeekUs { get; set; }

    public long OffsetUs { get; set; }

    /// <summary>
    /// Başlangıç işaretli kapta ses aynı dosyadan ayrıca okunur ve görüntünün anahtar karesinden birkaç paket önce başlar: sesin
    /// çözücüsü ilk örneği doğru çıkarmak için önceki paketlere ihtiyaç duyar. Fazlalığı başlangıç işareti gizler.
    /// Okumaya başlanan yer (mikrosaniye); null ise dosyanın başı.
    /// </summary>
    public long? SesSeekUs { get; set; }

    public long SesOffsetUs { get; set; }

    /// <summary>Her ses izi için çıktının zamanıyla (işaretlenen kare 0) bundan önceki paketler alınmaz (mikrosaniye). Boşsa ses ayrıca okunmaz.</summary>
    public long[] SesEsikUs { get; set; } = Array.Empty<long>();

    /// <summary>Süre sınırı (mikrosaniye); null ise videonun sonuna kadar.</summary>
    public long? SureUs { get; set; }

    /// <summary>Çıktıda görünen ilk karenin damgası: başlangıç işareti olan kapta işaretlenen kare, öbürlerinde anahtar kare.</summary>
    public long GercekBas { get; set; }

    /// <summary>Çıktıda görünen son karenin damgası (dahil).</summary>
    public long GercekSon { get; set; }

    /// <summary>İşaretlenen sondan sonra gelen kare sayısı (kesim temiz bir noktaya oturur; çoğunlukla 0-3).</summary>
    public int SondaFazla { get; set; }

    public bool SonaKadar { get; set; }
}

internal sealed class KesimSonucu
{
    public string Yol { get; set; } = "";

    public long Boyut { get; set; }

    public TimeSpan Sure { get; set; }

    public KesimPlani Plan { get; set; } = new();
}

/// <summary>
/// Kayıpsız kesim: hiçbir kare yeniden kodlanmaz. Kopyalama başlangıçtan önceki anahtar kareden başlar; MOV/MP4'te dosyaya
/// başlangıç işareti (edit list) yazılır, oynatıcı tam işaretlenen kareden başlar. Öbür kaplarda parça tam o anahtar kareden başlar
/// (motor daha geriye gitse de öncesi alınmaz). Bitiş, B-kare düzenini bozmayan ilk temiz noktaya oturur (işaretlenen son kare her
/// zaman içindedir; sonda en çok birkaç kare fazla olabilir, boşluk olmaz).
/// </summary>
internal static class Kesim
{
    public static async Task<KesimPlani> PlanlaAsync(Video v, long bas, long bit, CancellationToken iptal)
    {
        if (bit <= bas)
        {
            throw new VideoHatasi("Parçanın bitişi başlangıcından sonra olmalı.");
        }

        var p = new KesimPlani { BasDamga = bas, BitDamga = bit };

        // 1) Başlangıçtan önceki (ya da aynı) anahtar kare. B-kareli AVI'de paketin damgası çözme sırasıdır: açık GOP'ta anahtar kare
        //    kendinden sonra gelen birkaç kareden sonra gösterilir. Başlangıçtaki kare ondan önce gösteriliyorsa parçada olmazdı (eskiden
        //    başta 1-3 kare eksik kalabiliyordu): gösterim zamanı çözülerek bulunur, kopyalama yine paketin damgasından yapılır.
        long? anahtar = null;
        foreach (var geri in new[] { 12.0, 65.0, double.PositiveInfinity })
        {
            var bs = v.Saniye(bas);
            var a = double.IsInfinity(geri) ? 0 : bs - geri;
            var l = await Inceleme.PaketlerAsync(v, a, bs + 0.5, iptal).ConfigureAwait(false);
            var gosterim = v.GosterimSirasiCozulerek ? await Inceleme.GosterimZamanlariAsync(v, l, Math.Max(0, a), bs + 2, iptal).ConfigureAwait(false) : l;
            for (var i = 0; i < l.Count; i++)
            {
                var pk = l[i];
                if (pk.Anahtar && gosterim[i].Pts <= bas && (anahtar is null || pk.Pts > anahtar))
                {
                    anahtar = pk.Pts;
                }
            }

            if (anahtar is not null || bs - geri <= 0)
            {
                break;
            }
        }

        p.AnahtarDamga = anahtar ?? v.IlkDamga;

        // 2) Temiz bitiş.
        if (bit >= v.SonDamga)
        {
            p.SonaKadar = true;
        }
        else
        {
            var bulundu = false;
            foreach (var (geri, ileri) in new[] { (3.0, 3.0), (15.0, 12.0), (65.0, 40.0), (double.PositiveInfinity, 40.0) })
            {
                var es = v.Saniye(bit);
                var l = await Inceleme.PaketlerAsync(v, double.IsInfinity(geri) ? 0 : Math.Max(0, es - geri), es + ileri, iptal).ConfigureAwait(false);
                // Pencere işaretlenen sondan önce başlamalı (uzun anahtar kare aralığında motor daha ileriden başlayabilir).
                if (l.Count == 0 || (l.Min(x => x.Pts) >= bit && !double.IsInfinity(geri)))
                {
                    continue;
                }

                var sonaDek = es + ileri >= v.Saniye(v.SonDamga);
                if (v.GosterimSirasiCozulerek)
                {
                    // B-kareli AVI: paketlerde gösterim zamanı yok; çözme sırasıyla kesilirse son kareler eksik kalır.
                    l = await Inceleme.GosterimZamanlariAsync(v, l, double.IsInfinity(geri) ? 0 : Math.Max(0, es - geri), es + ileri, iptal).ConfigureAwait(false);
                }

                var k = TemizBitis(l, bit, sonaDek);
                if (k is not null)
                {
                    var (sira, sonPts) = k.Value;
                    p.GercekSon = sonPts;
                    p.SondaFazla = l.Take(sira).Count(x => x.Pts >= bit);
                    var ortaUs = OrtaMikro(v.Tb, l[sira - 1].Dts, l[sira].Dts);
                    p.SureUs = ortaUs - v.Tb.MikroAsagi(bas);
                    bulundu = true;
                    break;
                }

                if (sonaDek)
                {
                    p.SonaKadar = true;
                    bulundu = true;
                    break;
                }
            }

            if (!bulundu)
            {
                throw new VideoHatasi("Parçanın sonu için uygun kesim noktası bulunamadı.");
            }
        }

        // 3) Motorun konum parametreleri (mikrosaniye, tam sayı): -ss anahtar kareye gider, -itsoffset işaretlenen kareyi 0 yapar.
        var sUs = v.Tb.MikroAsagi(bas);
        var kUs = v.Tb.MikroAsagi(p.AnahtarDamga);
        var marj = v.Dizinsiz ? 1_000_000L : 0L;
        p.SeekUs = Math.Max(0, kUs - marj - v.BaslangicUs);
        p.OffsetUs = p.SeekUs + v.BaslangicUs - sUs;
        p.GercekBas = v.TamBaslangic ? bas : p.AnahtarDamga;
        if (p.SonaKadar)
        {
            p.GercekSon = v.SonDamga - 1;
            p.SondaFazla = 0;
        }

        // 4) Başlangıç işaretli kapta ses. Motor görüntünün anahtar karesine gidince sesi de tam o ana götürür; bir önceki ses paketi
        // alınmazsa parçanın ilk 20-40 ms'sinde ses bozuk çözülür. Ses için birkaç paket daha geriden (ya da dosyanın başından) okunur.
        if (v.TamBaslangic && v.Sesler.Count > 0)
        {
            p.SesEsikUs = v.Sesler.Select(s => kUs - sUs - SesPayiUs(s)).ToArray();
            var enErken = kUs - v.Sesler.Max(SesPayiUs) - 100_000;
            p.SesSeekUs = enErken > v.Tb.MikroAsagi(v.IlkDamga) ? enErken - v.BaslangicUs : null;
            p.SesOffsetUs = (p.SesSeekUs ?? 0) + v.BaslangicUs - sUs;
        }

        return p;
    }

    /// <summary>
    /// Anahtar kareden önce alınacak ses (mikrosaniye): o anı içeren paket ve çözücünün ihtiyaç duyduğu öncekiler (AAC'de bir paket,
    /// MP3'te bit deposu, Opus'ta 80 ms). Bilinmeyen kodekte 200 ms.
    /// </summary>
    internal static long SesPayiUs(SesIzi s)
    {
        var hz = s.Hz > 0 ? s.Hz : 48000;
        var ornek = s.Kodek switch
        {
            "aac" => (s.Profil ?? "").IndexOf("HE", StringComparison.OrdinalIgnoreCase) >= 0 ? 3 * 2048 : 2 * 1024,
            "ac3" or "eac3" => 2 * 1536,
            "mp3" or "mp2" => 5 * 1152,
            _ when s.Pcm => 1024,
            _ => hz / 5,
        };
        return ornek * 1_000_000L / hz + 1000;
    }

    /// <summary>
    /// Çözme sırasındaki paketlerde, işaretlenen sonun (hariç) bütün karelerini içeren ve sonraki hiçbir karenin daha önce
    /// gösterilmediği ilk kesim noktası: (kesimden sonraki ilk paketin sırası, içerideki en büyük damga). Bulunamazsa null.
    /// </summary>
    internal static (int Sira, long SonPts)? TemizBitis(IReadOnlyList<Paket> l, long bit, bool sonaDek = false)
    {
        var n = l.Count;
        if (n == 0)
        {
            return null;
        }

        var sonrakiEnKucuk = new long[n + 1];
        sonrakiEnKucuk[n] = long.MaxValue;
        for (var i = n - 1; i >= 0; i--)
        {
            sonrakiEnKucuk[i] = Math.Min(l[i].Pts, sonrakiEnKucuk[i + 1]);
        }

        var enBuyuk = long.MinValue;
        for (var k = 1; k < n; k++)
        {
            enBuyuk = Math.Max(enBuyuk, l[k - 1].Pts);
            if (sonrakiEnKucuk[k] >= bit && enBuyuk < sonrakiEnKucuk[k])
            {
                // Pencerenin son birkaç paketinde temiz nokta güvenilmez (sonrası okunmadı).
                if (!sonaDek && n - k < 4)
                {
                    return null;
                }

                return (k, enBuyuk);
            }
        }

        return null;
    }

    private static long OrtaMikro(ZamanTabani tb, long a, long b) =>
        (long)decimal.Floor(((decimal)a + b) * tb.Pay * 1_000_000m / (2m * tb.Payda));

    /// <summary>Motorun komut satırı (hedef dosya hariç). <paramref name="bastan"/> ise konuma gidilmez, dosya baştan okunur.</summary>
    internal static List<string> Argumanlar(Video v, KesimPlani p, bool bastan = false)
    {
        var (bicim, _) = Cikti.Bicim(v);
        var arg = new List<string> { "-hide_banner", "-nostdin", "-loglevel", "warning", "-progress", "pipe:1", "-nostats" };
        // Konum 0 ise "-ss" verilmez: dizinsiz kaplarda motor başa dönemeyip baştaki saniyeleri atlayabiliyor. Başa çok yakınsa da
        // verilmez: motor B-kareli videoda konumu 0,13 sn geri alır ve AVI / FLV'de başa bu kadar yakın bir konum yanlış yere gidiyor.
        var konum = bastan || p.SeekUs < 500_000 ? 0 : p.SeekUs;
        // Damgası eksik paket (MPEG-PS) olduğu gibi kopyalanırsa kap yazamaz ("Timestamps are unset"): motor onu doldurur.
        arg.AddRange(v.GirdiAyari);
        if (konum > 0)
        {
            arg.AddRange(new[] { "-ss", Arguman.Mikro(konum) });
        }

        arg.AddRange(new[] { "-itsoffset", Arguman.Mikro(p.OffsetUs - p.SeekUs + konum), "-i", v.Yol });
        var sesAyri = p.SesEsikUs.Length > 0;
        if (sesAyri)
        {
            arg.AddRange(v.GirdiAyari);
            if (p.SesSeekUs is not null)
            {
                arg.AddRange(new[] { "-ss", Arguman.Mikro(p.SesSeekUs.Value) });
            }

            arg.AddRange(new[] { "-itsoffset", Arguman.Mikro(p.SesOffsetUs), "-i", v.Yol });
        }

        if (!p.SonaKadar && p.SureUs is not null)
        {
            arg.Add("-t");
            arg.Add(Arguman.Mikro(p.SureUs.Value));
        }

        arg.AddRange(new[] { "-map", "0:V:0", "-map", sesAyri ? "1:a" : "0:a?", "-map", "0:s?" });
        if (bicim == "matroska")
        {
            arg.AddRange(new[] { "-map", "0:t?" });
        }

        arg.AddRange(new[] { "-c", "copy", "-map_metadata", "0", "-map_chapters", "0", "-max_muxing_queue_size", "9999" });

        // Açık GOP: başlangıçtaki anahtar kareden sonra gelip ondan önce gösterilen kareler önceki kareleri gerektirir; onlar parçada
        // olmadığı için çözülemezler (başlangıç işareti olmayan kapta parçanın başında bozuk görünürler). Zaten başlangıçtan önce
        // gösterildikleri için bırakılırlar. Kapalı GOP'ta böyle kare yoktur (hiçbir şey bırakılmaz). Doğrulama bunu bilir.
        var anahtarUs = v.Tb.MikroAsagi(p.AnahtarDamga) - v.Tb.MikroAsagi(p.BasDamga);
        var oncekiler = "(1-key)*lt(" + Zaman + "\\," + Arguman.Mikro(anahtarUs - 1000) + ")";
        for (var i = 0; i < p.SesEsikUs.Length; i++)
        {
            // Yalnızca eşikten önceki paketleri eler; kalan paketlerin verisine dokunmaz (doğrulamada MD5 ile denetlenir).
            arg.Add("-bsf:a:" + i.ToString(CultureInfo.InvariantCulture));
            arg.Add("noise=drop=lt(" + Zaman + "\\," + Arguman.Mikro(p.SesEsikUs[i]) + ")");
        }

        if (v.TamBaslangic)
        {
            arg.AddRange(new[] { "-bsf:v", "noise=drop=" + oncekiler });
        }
        else
        {
            // Başlangıç işareti olmayan kap: motor konuma giderken daha önceki bir anahtar kareye inebilir. Görüntü tam planlanan
            // anahtar karede başlar (ondan sonra gelen paketler alınır; yukarıdaki açık GOP kareleri hariç), ses ve altyazı da o andan.
            var k = anahtarUs;
            arg.AddRange(new[] { "-bsf:v", "noise=drop=if(ld(0)\\," + oncekiler + "\\,if(key*gte(" + Zaman + "\\," + Arguman.Mikro(k - 2000) + ")\\,0*st(0\\,1)\\,1))" });
            for (var i = 0; i < v.Sesler.Count; i++)
            {
                var iz = i.ToString(CultureInfo.InvariantCulture);
                if (bicim != "avi")
                {
                    // Damgalar kapta saklanır: ses, görüntünün başladığı andan sonraki ilk paketten başlar.
                    arg.AddRange(new[] { "-bsf:a:" + iz, "noise=drop=lt(" + Zaman + "\\," + Arguman.Mikro(k - 1000) + ")" });
                }
                else if (AviPcmKodlayicisi(v.Sesler[i]) is string pcm)
                {
                    // AVI sesin görüntüden ne kadar sonra başladığını saklayamaz: sıkıştırılmamış ses tam anahtar kareden başlatılır
                    // (çözülüp aynı biçimde yeniden yazılır; bu kayıpsızdır, doğrulama örnekleri birebir karşılaştırır).
                    arg.AddRange(new[] { "-c:a:" + iz, pcm, "-filter:a:" + iz, "atrim=start=" + Arguman.Mikro(k) });
                }
                else
                {
                    // Sıkıştırılmış ses bölünemez: anahtar kareye en yakın paketten başlar (ses ile görüntü en çok yarım paket kayar).
                    arg.AddRange(new[] { "-bsf:a:" + iz, "noise=drop=lt(" + Zaman + "+d*tb/2\\," + Arguman.Mikro(k) + ")" });
                }
            }

            if (v.AltyaziSayisi > 0)
            {
                arg.AddRange(new[] { "-bsf:s", "noise=drop=lt(" + Zaman + "\\," + Arguman.Mikro(k - 1000) + ")" });
            }
        }

        if (bicim is "mov" or "mp4")
        {
            arg.AddRange(new[] { "-movflags", "+faststart" });
        }

        arg.AddRange(new[] { "-f", bicim });
        return arg;
    }

    /// <summary>AVI'de örneği örneğine başlatılabilen (motorun yazabildiği) sıkıştırılmamış ses biçimi; değilse null.</summary>
    internal static string? AviPcmKodlayicisi(SesIzi s) => s.Kodek is "pcm_s16le" or "pcm_f32le" ? s.Kodek : null;

    /// <summary>Süzgeçte paketin çıktıdaki zamanı (saniye); gösterim damgası olmayan kapta çözme damgası.</summary>
    private const string Zaman = "if(eq(pts\\,nopts)\\,dts\\,pts)*tb";

    public static async Task<KesimSonucu> KesAsync(Video v, KesimPlani p, string hedef, IProgress<double>? ilerleme, CancellationToken iptal)
    {
        var gecici = Cikti.GeciciAd(hedef);
        // Adında bu sürecin numarası var: varsa, aynı numarayı almış eski bir kopyanın yarıda kalmış dosyasıdır (motor üzerine yazmaz).
        Cikti.Sil(gecici);
        var toplamUs = p.SonaKadar ? (long)((v.Saniye(v.SonDamga) - v.Saniye(p.BasDamga)) * 1_000_000) : p.SureUs!.Value;
        var saat = System.Diagnostics.Stopwatch.StartNew();
        Gunluk.Yaz("Kesim: " + v.Yol + " -> " + hedef + " | konum " + Arguman.Mikro(p.SeekUs) + ", kaydırma " + Arguman.Mikro(p.OffsetUs) +
                   ", süre " + (p.SonaKadar || p.SureUs is null ? "sona kadar" : Arguman.Mikro(p.SureUs.Value)) +
                   (p.SesEsikUs.Length > 0 ? ", ses konumu " + (p.SesSeekUs is null ? "baş" : Arguman.Mikro(p.SesSeekUs.Value)) : ""));
        void Satir(string s)
        {
            if (s.StartsWith("out_time_us=", StringComparison.Ordinal) &&
                long.TryParse(s.Substring(12), NumberStyles.Integer, CultureInfo.InvariantCulture, out var us) && toplamUs > 0)
            {
                ilerleme?.Report(Math.Max(0, Math.Min(1, (double)us / toplamUs)));
            }
        }

        Task<SurecSonucu> Calistir(bool bastan) =>
            Surec.CalistirAsync(Motor.Ffmpeg, Argumanlar(v, p, bastan).Concat(new[] { "-n", gecici }).ToList(), iptal, Satir, ciktiTopla: false);

        SurecSonucu r;
        try
        {
            r = await Calistir(false).ConfigureAwait(false);
            if (!r.Iptal && p.SeekUs > 0 && r.Hata.IndexOf("could not seek", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                // Motor konuma gidemediyse olduğu yerden okur ve parçanın başı eksik kalır: dosya baştan okunarak yeniden kesilir.
                Gunluk.Yaz("Konuma gidilemedi, dosya baştan okunuyor.");
                Cikti.Sil(gecici);
                r = await Calistir(true).ConfigureAwait(false);
            }
        }
        catch
        {
            Cikti.Sil(gecici);
            throw;
        }

        if (r.Iptal || iptal.IsCancellationRequested)
        {
            Cikti.Sil(gecici);
            throw new OperationCanceledException(iptal);
        }

        if (r.Kod != 0 || !File.Exists(gecici))
        {
            Cikti.Sil(gecici);
            Gunluk.Yaz("Kesim hatası: " + r.Hata);
            throw new VideoHatasi(Hatalar.Yazma(r.Hata));
        }

        if (r.Hata.Trim().Length > 0)
        {
            Gunluk.Yaz("Kesim notu: " + (r.Hata.Length > 1500 ? r.Hata.Substring(0, 1500) + "…" : r.Hata));
        }

        string son;
        try
        {
            son = Cikti.Yerlestir(gecici, hedef);
        }
        catch
        {
            Cikti.Sil(gecici); // yerine konamadıysa yarım dosya geride kalmasın
            throw;
        }

        ilerleme?.Report(1);
        return new KesimSonucu { Yol = son, Boyut = new FileInfo(son).Length, Sure = saat.Elapsed, Plan = p };
    }
}

/// <summary>Çıktı dosyası: biçim (kaynakla aynı kap), ad (aslının yanına, var olanın üzerine yazmadan), yarım dosya.</summary>
internal static class Cikti
{
    public static (string Bicim, string Uzanti) Bicim(Video v)
    {
        var uz = Path.GetExtension(v.Yol).ToLowerInvariant();
        var kap = v.KapAdi.Split(',');
        if (v.Mov)
        {
            return uz switch
            {
                ".mp4" or ".m4v" => ("mp4", uz),
                ".3gp" or ".3g2" or ".m4a" => ("mp4", ".mp4"),
                _ => ("mov", ".mov"),
            };
        }

        if (kap.Contains("matroska"))
        {
            return uz == ".webm" ? ("webm", ".webm") : ("matroska", ".mkv");
        }

        if (kap.Contains("mpegts"))
        {
            return ("mpegts", uz is ".ts" or ".mts" or ".m2ts" ? uz : ".ts");
        }

        if (kap.Contains("avi"))
        {
            return ("avi", ".avi");
        }

        return ("matroska", ".mkv");
    }

    /// <summary>"ad_kırp.mov"; birden çok parçada "ad_kırp1.mov", "ad_kırp2.mov"; varsa "_2", "_3"...</summary>
    public static string Ad(Video v, string klasor, int sira, int toplam)
    {
        var (_, uz) = Bicim(v);
        var kok = Path.GetFileNameWithoutExtension(v.Yol) + "_kırp" + (toplam > 1 ? sira.ToString(CultureInfo.InvariantCulture) : "");
        return BosAd(klasor, kok, uz);
    }

    public static string BosAd(string klasor, string kok, string uzanti)
    {
        var yol = Path.Combine(klasor, kok + uzanti);
        for (var i = 2; File.Exists(yol) || Directory.Exists(yol); i++)
        {
            yol = Path.Combine(klasor, kok + "_" + i.ToString(CultureInfo.InvariantCulture) + uzanti);
        }

        return yol;
    }

    public static string GeciciAd(string hedef)
    {
        using var bu = System.Diagnostics.Process.GetCurrentProcess();
        var id = bu.Id.ToString("x", CultureInfo.InvariantCulture);
        return Path.Combine(Path.GetDirectoryName(hedef) ?? "", Path.GetFileNameWithoutExtension(hedef) + "." + id + ".part" + Path.GetExtension(hedef));
    }

    /// <summary>Biten dosyayı yerine koyar; ad bu arada alındıysa üzerine yazmaz, sıradaki boş adı kullanır.</summary>
    public static string Yerlestir(string gecici, string hedef)
    {
        var klasor = Path.GetDirectoryName(hedef) ?? "";
        var kok = Path.GetFileNameWithoutExtension(hedef);
        var uz = Path.GetExtension(hedef);
        for (var deneme = 0; deneme < 50; deneme++)
        {
            var yol = deneme == 0 ? hedef : BosAd(klasor, kok, uz);
            try
            {
                File.Move(gecici, yol);
                return yol;
            }
            catch (IOException) when (File.Exists(yol))
            {
                // ad alındı; bir sonrakini dene
            }
        }

        throw new IOException("Kaydedilen dosyaya ad verilemedi.");
    }

    /// <summary>Doğrulamayı geçemeyen çıktı silinmez, "ad.dogrulanamadi.uz" adıyla saklanır (yeni yolu döner).</summary>
    public static string DogrulanamayaniSakla(string yol)
    {
        var klasor = Path.GetDirectoryName(yol) ?? "";
        var hedef = BosAd(klasor, Path.GetFileNameWithoutExtension(yol) + ".dogrulanamadi", Path.GetExtension(yol));
        try
        {
            File.Move(yol, hedef);
            return hedef;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Gunluk.Hata("Doğrulanamayan çıktının adı değiştirilemedi", ex);
            return yol;
        }
    }

    /// <summary>Klasöre yazılabiliyor mu (küçük bir deneme dosyası açılıp silinir).</summary>
    public static bool Yazilabilir(string klasor)
    {
        try
        {
            if (!Directory.Exists(klasor))
            {
                return false;
            }

            var deneme = Path.Combine(klasor, ".relios-kirp-" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".tmp");
            using (new FileStream(deneme, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose))
            {
            }

            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return false;
        }
    }

    public static void Sil(string yol)
    {
        try
        {
            if (File.Exists(yol))
            {
                File.Delete(yol);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Gunluk.Hata("Yarım dosya silinemedi", ex);
        }
    }

    /// <summary>Çıktının yaklaşık boyutu: parçanın süresine düşen dosya payı + anahtar kareden önceki kısım + %5.</summary>
    public static long TahminiBoyut(Video v, KesimPlani p)
    {
        if (v.Sure <= 0)
        {
            return v.Boyut;
        }

        var bas = v.Saniye(p.AnahtarDamga);
        var bit = p.SonaKadar ? v.Saniye(v.SonDamga) : v.Saniye(p.GercekSon) + 0.5;
        var oran = Math.Max(0, Math.Min(1, (bit - bas) / v.Sure));
        return (long)(v.Boyut * oran * 1.05) + 1024 * 1024;
    }
}
