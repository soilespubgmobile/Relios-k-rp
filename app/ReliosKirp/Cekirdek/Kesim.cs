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
/// başlangıç işareti (edit list) yazılır, oynatıcı tam işaretlenen kareden başlar. Bitiş, B-kare düzenini bozmayan ilk temiz
/// noktaya oturur (işaretlenen son kare her zaman içindedir; sonda en çok birkaç kare fazla olabilir, boşluk olmaz).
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

        // 1) Başlangıçtan önceki (ya da aynı) anahtar kare.
        long? anahtar = null;
        foreach (var geri in new[] { 12.0, 65.0, double.PositiveInfinity })
        {
            var bs = v.Saniye(bas);
            var l = await Inceleme.PaketlerAsync(v, double.IsInfinity(geri) ? 0 : bs - geri, bs + 0.5, iptal).ConfigureAwait(false);
            foreach (var pk in l)
            {
                if (pk.Anahtar && pk.Pts <= bas && (anahtar is null || pk.Pts > anahtar))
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

        return p;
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

    public static async Task<KesimSonucu> KesAsync(Video v, KesimPlani p, string hedef, IProgress<double>? ilerleme, CancellationToken iptal)
    {
        var (bicim, _) = Cikti.Bicim(v);
        var gecici = Cikti.GeciciAd(hedef);
        var arg = new List<string>
        {
            "-hide_banner", "-nostdin", "-loglevel", "error", "-progress", "pipe:1", "-nostats",
            "-ss", Arguman.Mikro(p.SeekUs), "-itsoffset", Arguman.Mikro(p.OffsetUs), "-i", v.Yol,
        };
        if (!p.SonaKadar && p.SureUs is not null)
        {
            arg.Add("-t");
            arg.Add(Arguman.Mikro(p.SureUs.Value));
        }

        arg.AddRange(new[] { "-map", "0:V:0", "-map", "0:a?", "-map", "0:s?" });
        if (bicim == "matroska")
        {
            arg.AddRange(new[] { "-map", "0:t?" });
        }

        arg.AddRange(new[] { "-c", "copy", "-map_metadata", "0", "-map_chapters", "0", "-max_muxing_queue_size", "9999" });
        if (bicim is "mov" or "mp4")
        {
            arg.AddRange(new[] { "-movflags", "+faststart" });
        }

        arg.AddRange(new[] { "-f", bicim, "-n", gecici });

        var toplamUs = p.SonaKadar ? (long)((v.Saniye(v.SonDamga) - v.Saniye(p.BasDamga)) * 1_000_000) : p.SureUs!.Value;
        var saat = System.Diagnostics.Stopwatch.StartNew();
        Gunluk.Yaz("Kesim: " + v.Yol + " -> " + hedef + " | " + string.Join(" ", arg.Skip(7).Take(6)));
        SurecSonucu r;
        try
        {
            r = await Surec.CalistirAsync(Motor.Ffmpeg, arg, iptal, s =>
            {
                if (s.StartsWith("out_time_us=", StringComparison.Ordinal) &&
                    long.TryParse(s.Substring(12), NumberStyles.Integer, CultureInfo.InvariantCulture, out var us) && toplamUs > 0)
                {
                    ilerleme?.Report(Math.Max(0, Math.Min(1, (double)us / toplamUs)));
                }
            }, ciktiTopla: false).ConfigureAwait(false);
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

        var son = Cikti.Yerlestir(gecici, hedef);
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
        var id = System.Diagnostics.Process.GetCurrentProcess().Id.ToString("x", CultureInfo.InvariantCulture);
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
