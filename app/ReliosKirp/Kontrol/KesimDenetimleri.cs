using System.Security.Cryptography;
using ReliosKirp.Cekirdek;

namespace ReliosKirp.Kontrol;

/// <summary>Motor ve kesim denetimleri (pencere gerektirmez).</summary>
internal static class KesimDenetimleri
{
    // ------------------------------------------------------------------ motor

    public static void Motor_(Rapor r)
    {
        var asm = typeof(Motor).Assembly;
        Motor.Hazirla();
        r.Dogru(Motor.Hazir && File.Exists(Motor.Ffmpeg) && File.Exists(Motor.Ffprobe), "motor açıldı: " + Motor.Klasor);
        foreach (var (kaynak, yol) in new[] { ("motor/ffmpeg.exe", Motor.Ffmpeg), ("motor/ffprobe.exe", Motor.Ffprobe) })
        {
            r.Esit(Ozet(File.ReadAllBytes(yol)), KaynakOzeti(asm, kaynak), Path.GetFileName(yol) + " programın içindekiyle bayt bayt aynı");
            try
            {
                using (new FileStream(yol, FileMode.Open, FileAccess.Write, FileShare.ReadWrite))
                {
                }

                r.Hata(Path.GetFileName(yol) + " program açıkken değiştirilebiliyor");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                r.Dogru(true, Path.GetFileName(yol) + " program açıkken değiştirilemiyor (kilitli)");
            }
        }

        // Bozulan motor dosyası bir sonraki açılışta onarılır.
        var ffmpeg = Motor.Ffmpeg;
        Motor.Sifirla();
        File.WriteAllBytes(ffmpeg, new byte[] { 1, 2, 3 });
        Motor.Hazirla();
        r.Dogru(Ozet(File.ReadAllBytes(Motor.Ffmpeg)) == KaynakOzeti(asm, "motor/ffmpeg.exe"), "bozulan motor dosyası yeniden açılışta onarılıyor");
        var lisans = Path.Combine(Motor.Klasor!, "lisanslar");
        r.Dogru(Directory.Exists(lisans) && Directory.GetFiles(lisans).Length >= 3, "lisanslar motorun yanında (" +
                                                                                    (Directory.Exists(lisans) ? Directory.GetFiles(lisans).Length : 0).ToString(CultureInfo.InvariantCulture) + " dosya)");

        var surum = Calistir(Motor.Ffmpeg, "-hide_banner", "-version");
        r.Dogru(surum.Contains("9.0.3") && surum.Contains("relios-kirp"), "motor sürümü FFmpeg 9.0.3 (kendi derlememiz): " + surum.Split('\n')[0].Trim());
        var yapi = Calistir(Motor.Ffmpeg, "-hide_banner", "-buildconf");
        r.Dogru(yapi.Contains("--disable-network") && yapi.Contains("--disable-autodetect"), "motor ağsız derlenmiş (--disable-network, --disable-autodetect)");
        r.Dogru(!yapi.Contains("--enable-gpl") && !yapi.Contains("--enable-nonfree"), "motor LGPL (GPL / nonfree parça yok)");
        var protokol = Calistir(Motor.Ffmpeg, "-hide_banner", "-protocols");
        var (girdi, cikti) = Protokoller(protokol);
        r.Dogru(girdi.SetEquals(new[] { "file", "pipe" }) && cikti.SetEquals(new[] { "file", "pipe" }),
            "motorda yalnızca dosya ve boru protokolü var (girdi: " + string.Join(",", girdi) + "; çıktı: " + string.Join(",", cikti) + ")");
        var probeProtokol = Protokoller(Calistir(Motor.Ffprobe, "-hide_banner", "-protocols"));
        r.Dogru(probeProtokol.Girdi.SetEquals(new[] { "file", "pipe" }), "okuyucuda da yalnızca dosya ve boru protokolü var");

        var kod = Calistir(Motor.Ffmpeg, "-hide_banner", "-decoders");
        foreach (var d in new[] { "h264", "hevc", "libdav1d", "vp9", "vp8", "prores", "mpeg2video", "mpeg4", "mjpeg", "dnxhd", "aac", "opus", "mp3float", "ac3", "eac3", "flac", "vorbis", "alac", "pcm_s16le", "pcm_s24le" })
        {
            r.Dogru(Satirda(kod, d), "çözücü var: " + d);
        }

        var yazici = Calistir(Motor.Ffmpeg, "-hide_banner", "-muxers");
        foreach (var m in new[] { "mov", "mp4", "matroska", "webm", "mpegts", "avi", "rawvideo", "s16le", "framemd5", "null" })
        {
            r.Dogru(Satirda(yazici, m), "yazıcı var: " + m);
        }

        var suzgec = Calistir(Motor.Ffmpeg, "-hide_banner", "-filters");
        foreach (var f in new[] { "scale", "fps", "format", "aresample", "transpose", "hflip", "vflip" })
        {
            r.Dogru(Satirda(suzgec, f), "süzgeç var: " + f);
        }

        // Ağ adresi verilse de motor açamaz.
        var ag = Calistir(Motor.Ffprobe, "-v", "error", "-i", "http://127.0.0.1:9/x.mp4"); // ag-denetimi: motor bu adresi acamamali
        r.Dogru(ag.IndexOf("Protocol not found", StringComparison.OrdinalIgnoreCase) >= 0 || ag.IndexOf("No such file", StringComparison.OrdinalIgnoreCase) >= 0 ||
                ag.IndexOf("Invalid argument", StringComparison.OrdinalIgnoreCase) >= 0,
            "ağ adresi açılamıyor: " + ag.Trim().Replace("\r", " ").Replace("\n", " "));
    }

    private static (HashSet<string> Girdi, HashSet<string> Cikti) Protokoller(string metin)
    {
        var g = new HashSet<string>();
        var c = new HashSet<string>();
        HashSet<string>? su = null;
        foreach (var ham in metin.Split('\n'))
        {
            var s = ham.Trim();
            if (s.StartsWith("Input", StringComparison.OrdinalIgnoreCase))
            {
                su = g;
            }
            else if (s.StartsWith("Output", StringComparison.OrdinalIgnoreCase))
            {
                su = c;
            }
            else if (s.Length > 0 && su is not null && !s.StartsWith("Supported", StringComparison.OrdinalIgnoreCase))
            {
                su.Add(s);
            }
        }

        return (g, c);
    }

    private static bool Satirda(string liste, string ad) =>
        liste.Split('\n').Any(s =>
        {
            var p = s.Trim().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            return p.Length >= 2 && (p[1] == ad || p[1].Split(',').Contains(ad));
        });

    private static string Calistir(string exe, params string[] arg)
    {
        var r = Surec.CalistirAsync(exe, arg, CancellationToken.None).GetAwaiter().GetResult();
        return r.Cikti + "\n" + r.Hata;
    }

    private static string KaynakOzeti(System.Reflection.Assembly asm, string ad)
    {
        using var s = asm.GetManifestResourceStream(ad)!;
        using var ms = new MemoryStream();
        s.CopyTo(ms);
        return Ozet(ms.ToArray());
    }

    private static string Ozet(byte[] b)
    {
        using var sha = SHA256.Create();
        return string.Concat(sha.ComputeHash(b).Select(x => x.ToString("x2", CultureInfo.InvariantCulture)));
    }

    // ------------------------------------------------------------------ kesim

    /// <summary>
    /// Her deneme videosunda: baştan, ortadan, sondan, tam anahtar kareden ve rastgele parçalar kesilir; program kendi doğrulamasını
    /// yapar, ayrıca çıktının çözülen kareleri (MD5) ve MOV/MP4'te bütün ses izlerinin her örneği aslıyla bağımsız karşılaştırılır.
    /// </summary>
    public static async Task KesimAsync(Rapor r, string videolar, bool yerel = false)
    {
        if (!yerel)
        {
            Motor.Hazirla();
        }

        var cikis = Path.Combine(Klasorler.Kok, "çıktı ğüşıöç");
        Directory.CreateDirectory(cikis);
        var dosyalar = Directory.GetFiles(videolar).OrderBy(x => x, StringComparer.Ordinal).ToList();
        r.Dogru(dosyalar.Count >= 15, "deneme videoları: " + dosyalar.Count.ToString(CultureInfo.InvariantCulture));
        var rnd = new Random(11);
        foreach (var yol in dosyalar)
        {
            var ad = Path.GetFileName(yol);
            if (ad.StartsWith("ek_", StringComparison.Ordinal))
            {
                continue; // motorun çözemediği kodekler: kareleri çözülerek karşılaştırılamaz; kendi denetimi var (EkDurumlarAsync)
            }

            Video v;
            try
            {
                v = await Inceleme.AcAsync(yol, CancellationToken.None);
            }
            catch (VideoHatasi ex)
            {
                var beklenen = ad.StartsWith("r_", StringComparison.Ordinal) || ad.StartsWith("p_", StringComparison.Ordinal);
                r.Dogru(beklenen && TurkceVeTemiz(ex.Message), ad + ": açılamadı (beklenen: " + beklenen + "): " + ex.Message);
                continue;
            }

            if (ad.StartsWith("r_", StringComparison.Ordinal) || ad.StartsWith("p_", StringComparison.Ordinal))
            {
                r.Hata(ad + ": açılmamalıydı");
                continue;
            }

            var hepsi = await Inceleme.PaketOkuAsync(yol, "V:0", null, false, CancellationToken.None, v.EksikDamgaDoldur);
            var kareler = hepsi.Select(p => p.Pts).Distinct().OrderBy(x => x).ToList();
            var n = kareler.Count;
            // Sondan bir önceki kareye kadar: B-kareli videoda temiz bitiş dosyanın son karelerine dayanır (son kare gösterim sırasında
            // sonda değildir).
            var durumlar = new List<(int Bas, int Son)>
            {
                (0, Math.Min(n - 1, 40)), (n / 3, n / 2), (Math.Max(0, n - 50), n - 1), (n / 4, n - 1), (Math.Max(0, n - 40), Math.Max(1, n - 2)),
            };
            for (var i = 0; i < 3; i++)
            {
                var x = rnd.Next(0, Math.Max(1, n - 10));
                durumlar.Add((x, rnd.Next(x + 1, Math.Min(n, x + 300))));
            }

            // Anahtar karelerin gösterim sırasındaki yeri. B-kareli AVI'de paketlerin damgası çözme sırasıdır (açık GOP'ta anahtar kare
            // kendinden sonra gelen birkaç kareden sonra gösterilir): aslı çözülüp her karenin hangi paketten çıktığına bakılır.
            var anahtarYerleri = v.GosterimSirasiCozulerek
                ? await AnahtarKareYerleriAsync(yol)
                : hepsi.Where(p => p.Anahtar).Select(p => kareler.BinarySearch(p.Pts)).Distinct().OrderBy(x => x).ToList();

            // Tam anahtar karede başlayan parçalar (Shift + → ile gidilen yer): sesin önceki paketlerinin de alınması gereken durum.
            var anahtarlar = anahtarYerleri.Where(x => x > 0 && x < n - 12).ToList();
            if (anahtarlar.Count > 0)
            {
                durumlar.Add((anahtarlar[0], Math.Min(n - 1, anahtarlar[0] + 20)));
                var x = anahtarlar[rnd.Next(anahtarlar.Count)];
                durumlar.Add((x, rnd.Next(x + 1, Math.Min(n, x + 300))));
            }

            var asilSesler = new List<float[]>();
            for (var i = 0; v.TamBaslangic && i < v.Sesler.Count; i++)
            {
                asilSesler.Add(await SesCozAsync(yol, i));
            }

            var kaynakOzetleri = await KareOzetleriAsync(yol);
            r.Dogru(kaynakOzetleri.Count == n, ad + ": kare sayısı (paket " + n.ToString(CultureInfo.InvariantCulture) + ", çözülen " +
                                               kaynakOzetleri.Count.ToString(CultureInfo.InvariantCulture) + ")");
            await OnizlemeyiDenetleAsync(r, ad, v, yol, kareler, anahtarYerleri, hepsi.Where(p => p.Anahtar).Select(p => p.Pts).ToList());
            foreach (var (si, ei) in durumlar)
            {
                var bas = kareler[si];
                var bit = ei + 1 < n ? kareler[ei + 1] : v.SonDamga;
                var saat = System.Diagnostics.Stopwatch.StartNew();
                try
                {
                    var plan = await Kesim.PlanlaAsync(v, bas, bit, CancellationToken.None);
                    var hedef = Cikti.BosAd(cikis, Path.GetFileNameWithoutExtension(yol) + "_" + si.ToString(CultureInfo.InvariantCulture) + "-" +
                                                   ei.ToString(CultureInfo.InvariantCulture), Cikti.Bicim(v).Uzanti);
                    var sonuc = await Kesim.KesAsync(v, plan, hedef, null, CancellationToken.None);
                    var d = await Dogrulama.DogrulaAsync(v, plan, sonuc.Yol, CancellationToken.None);
                    var cozulen = await KareOzetleriAsync(sonuc.Yol);
                    // Başlangıç işaretli kapta parça işaretlenen karede başlar; içi yenilenen videoda (zh_) plan onu, görüntünün düzgün
                    // başladığı daha önceki kareye alabilir (en çok bir anahtar kare aralığı kadar).
                    var planBasi = kareler.BinarySearch(plan.BasDamga);
                    var onceAlindi = plan.IstenenBas is not null;
                    var basDogru = planBasi == si ? !onceAlindi
                        : onceAlindi && ad.StartsWith("zh_", StringComparison.Ordinal) && planBasi >= 0 && planBasi < si && si - planBasi <= 61 && plan.IstenenBas == bas;
                    var ilkKare = v.TamBaslangic ? planBasi : anahtarYerleri.Where(x => x <= si).DefaultIfEmpty(0).Max();
                    var (ok, msg) = Bagimsiz(kaynakOzetleri, cozulen, ilkKare, ei);
                    if (!basDogru)
                    {
                        ok = false;
                        msg += "; plan beklenmeyen karede başlıyor (" + planBasi.ToString(CultureInfo.InvariantCulture) + ")";
                    }
                    else if (onceAlindi)
                    {
                        msg += "; başlangıç " + (si - planBasi).ToString(CultureInfo.InvariantCulture) + " kare öne alındı";
                    }

                    // Parça, görünen son karenin bitişinde biter (ses oraya kadar): plandan bağımsız olarak karelerin sırasından.
                    if (!plan.SonaKadar && !v.GosterimSirasiCozulerek)
                    {
                        var sonSira = kareler.BinarySearch(plan.GercekSon);
                        var bitis = sonSira >= 0 && sonSira + 1 < n ? v.Tb.MikroAsagi(kareler[sonSira + 1]) - v.Tb.MikroAsagi(plan.BasDamga) : -1;
                        if (plan.BitisUs != bitis || plan.BitisUs < plan.SureUs)
                        {
                            ok = false;
                            msg += "; parçanın bitişi son karenin bitişi değil (" + (plan.BitisUs ?? -1).ToString(CultureInfo.InvariantCulture) + " / " + bitis.ToString(CultureInfo.InvariantCulture) + ")";
                        }
                    }

                    for (var i = 0; i < asilSesler.Count; i++)
                    {
                        var (sesOk, sesMsg) = BagimsizSes(v, plan, i, asilSesler[i], await SesCozAsync(sonuc.Yol, i));
                        ok &= sesOk;
                        msg += "; " + sesMsg;
                    }

                    var parca = Directory.GetFiles(cikis, "*.part*");
                    r.Dogru(d.Tamam && ok && parca.Length == 0,
                        ad + " kare " + si.ToString(CultureInfo.InvariantCulture) + "-" + ei.ToString(CultureInfo.InvariantCulture) + " (" +
                        saat.ElapsedMilliseconds.ToString(CultureInfo.InvariantCulture) + " ms, sonda fazla " + plan.SondaFazla.ToString(CultureInfo.InvariantCulture) +
                        "): " + d.Ozet + " | bağımsız: " + msg + (parca.Length > 0 ? " | yarım dosya kaldı" : ""));
                }
                catch (Exception ex) when (ex is VideoHatasi or MotorHatasi or DogrulamaHatasi or IOException)
                {
                    r.Hata(ad + " kare " + si.ToString(CultureInfo.InvariantCulture) + "-" + ei.ToString(CultureInfo.InvariantCulture) + ": " + ex.GetType().Name + ": " + ex.Message);
                }
            }
        }

        await OzelDurumlarAsync(r, videolar, cikis);
    }

    private static bool TurkceVeTemiz(string m) =>
        m.Length > 10 && m.IndexOf("0x", StringComparison.OrdinalIgnoreCase) < 0 && m.IndexOf("Exception", StringComparison.Ordinal) < 0 &&
        m.IndexOf("ffmpeg", StringComparison.OrdinalIgnoreCase) < 0 && m.IndexOf("ffprobe", StringComparison.OrdinalIgnoreCase) < 0;

    private static async Task OzelDurumlarAsync(Rapor r, string videolar, string cikis)
    {
        // Türkçe karakterli, boşluklu yol.
        var kaynak = Path.Combine(videolar, "a_h264_bf3.mov");
        if (!File.Exists(kaynak))
        {
            r.Hata("a_h264_bf3.mov yok");
            return;
        }

        var tr = Path.Combine(Klasorler.Kok, "Kaynak klasör ğüşıöç ĞÜŞİÖÇ");
        Directory.CreateDirectory(tr);
        var trVideo = Path.Combine(tr, "Çekim — 1 (son) ş.mov");
        File.Copy(kaynak, trVideo, true);
        var v = await Inceleme.AcAsync(trVideo, CancellationToken.None);
        var p = await Kesim.PlanlaAsync(v, v.Damga(2.0), v.Damga(4.0), CancellationToken.None);
        var s1 = await Kesim.KesAsync(v, p, Cikti.Ad(v, tr, 1, 1), null, CancellationToken.None);
        var d1 = await Dogrulama.DogrulaAsync(v, p, s1.Yol, CancellationToken.None);
        r.Dogru(d1.Tamam && Path.GetFileName(s1.Yol) == "Çekim — 1 (son) ş_kırp.mov", "Türkçe karakterli, boşluklu yol: " + Path.GetFileName(s1.Yol) + " · " + d1.Ozet);
        var s2 = await Kesim.KesAsync(v, p, Cikti.Ad(v, tr, 1, 1), null, CancellationToken.None);
        r.Dogru(Path.GetFileName(s2.Yol) == "Çekim — 1 (son) ş_kırp_2.mov" && new FileInfo(s1.Yol).Length == s2.Boyut,
            "aynı ad var: üzerine yazılmadı, ikinci dosya _2 (" + Path.GetFileName(s2.Yol) + ")");

        // İptal: yarım dosya kalmaz.
        using (var cts = new CancellationTokenSource())
        {
            var uzun = await Inceleme.AcAsync(Path.Combine(videolar, "o_1080p60.mov"), CancellationToken.None);
            var pu = await Kesim.PlanlaAsync(uzun, uzun.IlkDamga, uzun.SonDamga, CancellationToken.None);
            var ilerleme = new Progress<double>(_ => cts.Cancel());
            try
            {
                cts.CancelAfter(150);
                await Kesim.KesAsync(uzun, pu, Cikti.Ad(uzun, cikis, 1, 1), ilerleme, cts.Token);
                r.Dogru(true, "iptal: kesim iptalden önce bitti (dosya tam)");
            }
            catch (OperationCanceledException)
            {
                r.Dogru(true, "iptal edildi");
            }

            await Task.Delay(300);
            r.Dogru(Directory.GetFiles(cikis, "*.part*").Length == 0, "iptalden sonra yarım dosya kalmadı");
        }

        // Yalnızca ses ve bozuk dosya: anlaşılır Türkçe ileti.
        foreach (var (dosya, beklenen) in new[] { ("p_yalniz_ses.m4a", "görüntü"), ("r_bozuk.mp4", "okunamadı"), ("p_xvid_paketli.avi", "XviD") })
        {
            try
            {
                await Inceleme.AcAsync(Path.Combine(videolar, dosya), CancellationToken.None);
                r.Hata(dosya + " açılmamalıydı");
            }
            catch (VideoHatasi ex)
            {
                r.Dogru(ex.Message.IndexOf(beklenen, StringComparison.OrdinalIgnoreCase) >= 0 && TurkceVeTemiz(ex.Message), dosya + ": " + ex.Message);
            }
        }

        // Var olmayan dosya.
        try
        {
            await Inceleme.AcAsync(Path.Combine(videolar, "yok.mp4"), CancellationToken.None);
            r.Hata("olmayan dosya açılmamalıydı");
        }
        catch (Exception ex) when (ex is VideoHatasi or FileNotFoundException or IOException)
        {
            r.Dogru(TurkceVeTemiz(ex.Message), "olmayan dosya: " + ex.Message);
        }

        await EkDurumlarAsync(r, videolar, cikis);
        await OynatmaSaatiAsync(r, videolar);
    }

    // ------------------------------------------------------------------ 1.0.2: incelemede bulunan kusurlar

    /// <summary>
    /// 1.0.2'de düzeltilen kusurların denetimleri: motorun çözemediği kodekler, sessiz ses, bozulmuş parçalar (doğrulama, yanlış
    /// uyarı vermezken gerçek bozukluğu yine yakalamalı), kare boşluğu, iz adları, zaman kodu, içi yenilenen video, DVD sesi.
    /// </summary>
    private static async Task EkDurumlarAsync(Rapor r, string videolar, string cikis)
    {
        var ct = CancellationToken.None;
        var tr = CultureInfo.InvariantCulture;
        string Yol(string ad) => Path.Combine(videolar, ad);
        bool Var(string ad)
        {
            if (File.Exists(Yol(ad)))
            {
                return true;
            }

            r.Hata(ad + " yok");
            return false;
        }

        async Task<(Video V, KesimPlani P, string Yol, DogrulamaSonucu D)> KesAsync(string ad, double bas, double bit)
        {
            var v = await Inceleme.AcAsync(Yol(ad), ct);
            var kareler = (await Inceleme.PaketOkuAsync(Yol(ad), "V:0", null, false, ct, v.EksikDamgaDoldur)).Select(x => x.Pts).Distinct().OrderBy(x => x).ToList();
            long Kare(double t) => kareler.Last(x => x <= v.Damga(t));
            var p = await Kesim.PlanlaAsync(v, Kare(bas), Kare(bit), ct);
            var s = await Kesim.KesAsync(v, p, Cikti.BosAd(cikis, Path.GetFileNameWithoutExtension(ad) + "_ek", Cikti.Bicim(v).Uzanti), null, ct);
            return (v, p, s.Yol, await Dogrulama.DogrulaAsync(v, p, s.Yol, ct));
        }

        // Bozulmuş parça: motorun komut satırı değiştirilerek kesilir (yanlış kesilmiş parça), asıl plana göre doğrulanır.
        async Task<DogrulamaSonucu> BozukKesAsync(Video v, KesimPlani asil, string ad, List<string> arg)
        {
            var hedef = Cikti.BosAd(cikis, Path.GetFileNameWithoutExtension(v.Yol) + "_" + ad, Cikti.Bicim(v).Uzanti);
            var sonuc = await Surec.CalistirAsync(Motor.Ffmpeg, arg.Concat(new[] { "-n", hedef }).ToList(), ct);
            if (sonuc.Kod != 0 || !File.Exists(hedef))
            {
                return new DogrulamaSonucu { Tamam = true, Ozet = "bozuk parça üretilemedi: " + sonuc.Hata };
            }

            return await Dogrulama.DogrulaAsync(v, asil, hedef, ct);
        }

        // Ses izinin süzgecine ek bir bırakma koşulu ("-bsf:a:N noise=drop=…" hep vardır).
        List<string> SesBirak(Video v, KesimPlani p, int iz, string kosul)
        {
            var arg = Kesim.Argumanlar(v, p);
            var i = arg.IndexOf("-bsf:a:" + iz.ToString(tr));
            arg[i + 1] = "noise=drop=(" + arg[i + 1].Substring("noise=drop=".Length) + ")+" + kosul;
            return arg;
        }

        // Dosyanın ortasından (izlerin verisi) bir bayt değiştirilir.
        string BaytBoz(string yol)
        {
            var hedef = Cikti.BosAd(cikis, Path.GetFileNameWithoutExtension(yol) + "_bayt", Path.GetExtension(yol));
            var b = File.ReadAllBytes(yol);
            b[(int)(b.Length * 0.6)] ^= 0xFF;
            File.WriteAllBytes(hedef, b);
            return hedef;
        }

        void Yakalandi(DogrulamaSonucu d, string ad, string? beklenen = null) =>
            r.Dogru(!d.Tamam && (beklenen is null || d.Ozet.IndexOf(beklenen, StringComparison.Ordinal) >= 0), ad + " yakalanıyor: " + d.Ozet);

        // 1) Motorun çözemediği kodekler: parça kesilir, paketleri ve zamanları doğrulanır; çözülemeyen iz sonuçta yazılır. Eskiden
        //    her parça "doğrulanamadı" çıkıyordu. Bozulmuş parça yine yakalanır.
        foreach (var (ad, iz, goruntu) in new[]
                 {
                     ("ek_cineform.mov", "görüntü (cfhd)", false), ("ek_png.mov", "görüntü (png)", false),
                     ("ek_adpcm.mov", "1. ses izi (adpcm_ima_qt)", true), ("ek_tta.mkv", "1. ses izi (tta)", true),
                 })
        {
            if (!Var(ad))
            {
                continue;
            }

            var (v, p, yol, d) = await KesAsync(ad, 1.0, 3.0);
            r.Dogru(d.Tamam && d.GoruntuCozuldu == goruntu && d.Cozulemeyen.SequenceEqual(new[] { iz }) && d.Ozet.IndexOf("çözülerek denetlenmedi", StringComparison.Ordinal) > 0 &&
                    d.GoruntuPaketi >= 60, ad + ": motorun çözemediği kodekte parça doğrulanıyor: " + d.Ozet);
            Yakalandi(await Dogrulama.DogrulaAsync(v, p, BaytBoz(yol), ct), ad + ": bir baytı değişmiş parça");
            var kisa = Kesim.Argumanlar(v, new KesimPlani
            {
                BasDamga = p.BasDamga, BitDamga = p.BitDamga, AnahtarDamga = p.AnahtarDamga, SeekUs = p.SeekUs, OffsetUs = p.OffsetUs, SesSeekUs = p.SesSeekUs,
                SesOffsetUs = p.SesOffsetUs, SesEsikUs = p.SesEsikUs, SureUs = p.SureUs - 500_000, BitisUs = p.BitisUs - 500_000, GercekBas = p.GercekBas, GercekSon = p.GercekSon,
            });
            Yakalandi(await BozukKesAsync(v, p, "kisa", kisa), ad + ": yarım saniye erken biten parça");
        }

        // 2) Sessiz ses izi: paketleri birbirinin aynısı. Doğru parça doğrulanır (genel döngüde de); yanlış kesilmiş parça yakalanır.
        foreach (var ad in new[] { "za_sessiz_ses.mp4", "zb_sessiz_opus.mkv", "zc_obs_sessiz_iz.mov" })
        {
            if (!Var(ad))
            {
                continue;
            }

            // Kısa parça, ikisi de anahtar olmayan karede: eskiden doğrulanamayan durum.
            var (v, p, yol, d) = await KesAsync(ad, 4.2, 7.4);
            var sessizIz = v.Sesler.Count - 1;
            r.Dogru(d.Tamam && d.SesPaketi > 100, ad + ": sessiz ses izli kısa parça doğrulanıyor: " + d.Ozet);
            Yakalandi(await Dogrulama.DogrulaAsync(v, p, BaytBoz(yol), ct), ad + ": bir baytı değişmiş parça");
            var bit = (p.BitisUs!.Value / 1e6 - 0.5).ToString("0.000000", tr);
            Yakalandi(await BozukKesAsync(v, p, "gec", SesBirak(v, p, sessizIz, "lt(pts*tb\\,0.5)")), ad + ": sessiz sesi yarım saniye geç başlayan parça", "başında eksik");
            Yakalandi(await BozukKesAsync(v, p, "erken", SesBirak(v, p, sessizIz, "gte(pts*tb\\," + bit + ")")), ad + ": sessiz sesi yarım saniye erken biten parça", "sonuna kadar gitmiyor");
            if (v.TamBaslangic)
            {
                // Ses 10 ms kaydırılır (ses, ikinci girdiden okunur: onun kaydırması değişir).
                var arg = Kesim.Argumanlar(v, p);
                var i = arg.LastIndexOf("-itsoffset");
                arg[i + 1] = Arguman.Mikro(p.SesOffsetUs + 10_000);
                Yakalandi(await BozukKesAsync(v, p, "kayik", arg), ad + ": sessiz sesi 10 ms kaymış parça");
            }
        }

        // 3) Kareler arasında uzun boşluk: sonraki / önceki kare boşluğun ötesinde de bulunur.
        if (Var("ze_kare_boslugu.mp4"))
        {
            var v = await Inceleme.AcAsync(Yol("ze_kare_boslugu.mp4"), ct);
            var kareler = (await Inceleme.PaketOkuAsync(v.Yol, "V:0", null, false, ct)).Select(x => x.Pts).Distinct().OrderBy(x => x).ToList();
            var once = kareler.Last(x => v.Saniye(x) < 10);
            var sonra = kareler.First(x => x > once);
            var dz = new KareDizini(v);
            await dz.HazirlaAsync(v.Saniye(once) + 0.5, ct);
            r.Dogru(v.Saniye(sonra) - v.Saniye(once) > 20 && dz.Sonraki(once) is null, "kare boşluğu: komşu pencerelerde sonraki kare yok (boşluk " +
                                                                                          (v.Saniye(sonra) - v.Saniye(once)).ToString("0.0", tr) + " sn)");
            r.Esit(await dz.SonrakiAsync(once, ct), (long?)sonra, "kare boşluğu: sonraki kare boşluğun ötesinde bulunuyor");
            var dz2 = new KareDizini(v);
            r.Esit(await dz2.OncekiAsync(sonra, ct), (long?)once, "kare boşluğu: önceki kare boşluğun gerisinde bulunuyor");
            var dz3 = new KareDizini(v);
            r.Esit(await dz3.KareAsync(20.0, ct), (long?)once, "kare boşluğu: boşluğun içindeki zamanda gösterilen kare, boşluktan önceki kare");
            r.Dogru(await dz3.SonrakiAsync(kareler[kareler.Count - 1], ct) is null && await dz3.OncekiAsync(kareler[0], ct) is null &&
                    await dz3.KareAsync(0, ct) == kareler[0], "kare boşluğu: son kareden sonrası ve ilk kareden öncesi yok");
        }

        // 4) MOV / MP4'te iz adları parçaya taşınır (eskiden kayboluyordu; pencere de adı hiç göstermiyordu).
        foreach (var (ad, adlar) in new[] { ("f_cok_ses.mov", new[] { "Masaustu", "Mikrofon", "Muzik" }), ("zc_obs_sessiz_iz.mov", new[] { "Masaustu", "Mikrofon" }) })
        {
            if (!Var(ad))
            {
                continue;
            }

            var (v, _, yol, d) = await KesAsync(ad, 2.0, 5.0);
            var c = await Inceleme.AcAsync(yol, ct);
            r.Dogru(d.Tamam && v.Sesler.Select(x => x.Ad).SequenceEqual(adlar) && c.Sesler.Select(x => x.Ad).SequenceEqual(adlar),
                ad + ": ses izlerinin adları parçada duruyor: " + string.Join(", ", c.Sesler.Select(x => x.Ad ?? "-")));
        }

        // 5) Zaman kodu: parçanın zaman kodu, parçanın ilk karesinin zaman kodu (eskiden her parça videonun başındaki kodla başlıyordu).
        foreach (var (ad, bas, beklenen) in new[] { ("zf_zaman_kodu.mov", 2.4, "01:00:02:10"), ("zg_zaman_kodu_atlamali.mov", 3.003, "01:00:01;00") })
        {
            if (!Var(ad))
            {
                continue;
            }

            var (v, p, yol, d) = await KesAsync(ad, bas, bas + 3);
            var c = await Inceleme.AcAsync(yol, ct);
            r.Dogru(d.Tamam && c.ZamanKodu == beklenen, ad + ": parçanın zaman kodu " + (c.ZamanKodu ?? "-") + " (aslı " + (v.ZamanKodu ?? "-") + ", parça " +
                                                         Math.Round(v.Saniye(p.BasDamga) * v.KareHizi).ToString(tr) + ". kareden; beklenen " + beklenen + ")");
        }

        // 6) İçi yenilenen video: işaretlenen kare "anahtar" kareden hemen sonraysa parça, görüntünün düzgün başladığı yerden başlatılır.
        if (Var("zh_ic_yenileme.mp4"))
        {
            var (v, p, _, d) = await KesAsync("zh_ic_yenileme.mp4", 14.0 + 10 / 30.0, 15.5);
            r.Dogru(d.Tamam && p.IstenenBas is not null && p.BasDamga < p.IstenenBas && v.Tb.Saniye(p.IstenenBas.Value - p.BasDamga) < 2.1,
                "içi yenilenen video: parça işaretlenenden " + (p.IstenenBas is null ? "-" : Math.Round(v.Tb.Saniye(p.IstenenBas.Value - p.BasDamga) * v.KareHizi).ToString(tr)) +
                " kare önce başlatıldı ve doğrulandı: " + d.Ozet);
            var (_, p2, _, d2) = await KesAsync("zh_ic_yenileme.mp4", 13.9, 15.5);
            r.Dogru(d2.Tamam && p2.IstenenBas is null, "içi yenilenen video: görüntünün düzgün olduğu karede parça tam işaretlenen karede başlıyor");
        }

        // 7) DVD (VOB) + sıkıştırılmamış ses: eskiden kesilemiyordu (MKV onu olduğu gibi saklayamaz); aynı örneklerle yazılır.
        foreach (var (ad, kodek) in new[] { ("zi_dvd_pcm16.vob", "pcm_s16le"), ("zi2_dvd_pcm24.vob", "pcm_f32le") })
        {
            if (!Var(ad))
            {
                continue;
            }

            var (_, _, yol, d) = await KesAsync(ad, 3.2, 6.0);
            var c = await Inceleme.AcAsync(yol, ct);
            r.Dogru(d.Tamam && d.PcmIzi == 1 && c.Sesler.Count == 1 && c.Sesler[0].Kodek == kodek, ad + ": DVD sesi " + (c.Sesler.Count > 0 ? c.Sesler[0].Kodek : "-") + " olarak yazıldı: " + d.Ozet);
        }
    }

    /// <summary>
    /// Önizleme oynatması, ses görüntüden önce bitince (u_gec_ses.mp4: ses 10,5 sn'de, görüntü 12 sn'de biter): saat sesin bittiği yerden
    /// duvar saatiyle sürer, sonraki kareler zamanında gösterilir, oynatma görüntünün sonunda biter. Eskiden sonraki karelerin zamanı ses
    /// süresi kadar kayıyordu: görüntü o kadar donuyor, oynatma o kadar geç bitiyordu. Ses aygıtının yerine saati duvar saati olan sahte
    /// çıkış konur (GitHub makinelerinde ses aygıtı yok); ses motordan gerçekten okunur.
    /// </summary>
    internal static async Task OynatmaSaatiAsync(Rapor r, string videolar)
    {
        var yol = Path.Combine(videolar, "u_gec_ses.mp4");
        if (!File.Exists(yol))
        {
            r.Hata("u_gec_ses.mp4 yok");
            return;
        }

        var v = await Inceleme.AcAsync(yol, CancellationToken.None);
        var son = v.Saniye(v.SonDamga);
        var bas = Math.Max(0, son - 3); // ses 1,5 sn sonra biter, görüntü 3 sn sürer
        using var o = new Oynatici { SesAcici = () => new SahteSes() };
        var bitti = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        o.Bitti += h => bitti.TrySetResult(h);
        o.Baslat(v, bas, 320, 180, 0);
        var saat = System.Diagnostics.Stopwatch.StartNew();
        double? ilk = null;
        double sonGosterim = 0, sonKare = bas, enBuyukAtlama = 0;
        var sayi = 0;
        while (!bitti.Task.IsCompleted && saat.Elapsed.TotalSeconds < 20)
        {
            var k = o.SiradakiKare();
            if (k is not null)
            {
                ilk ??= saat.Elapsed.TotalSeconds;
                sonGosterim = saat.Elapsed.TotalSeconds;
                enBuyukAtlama = Math.Max(enBuyukAtlama, k.Zaman - sonKare);
                sonKare = k.Zaman;
                sayi++;
                o.Birak(k);
            }

            await Task.Delay(4);
        }

        var hata = bitti.Task.IsCompleted ? await bitti.Task : "20 sn'de bitmedi";
        var sure = ilk is null ? 0 : sonGosterim - ilk.Value;
        var tr = CultureInfo.InvariantCulture;
        r.Dogru(hata is null && sayi >= 45 && sonKare >= son - 0.2 && sonKare <= son + 0.05 && enBuyukAtlama < 0.5 && sure < son - bas + 0.8,
            "oynatma, ses görüntüden önce bitince: " + sayi.ToString(tr) + " kare gösterildi, son kare " + sonKare.ToString("0.000", tr) + " sn (görüntü " +
            son.ToString("0.000", tr) + " sn), kareler arası en büyük atlama " + enBuyukAtlama.ToString("0.000", tr) + " sn, ilk kareden sona " +
            sure.ToString("0.00", tr) + " sn" + (hata is null ? "" : " | " + hata));
    }

    /// <summary>Ses aygıtının yerine: örnekleri duvar saatiyle "çalar" (aygıttaki gibi: Baslat'a kadar saat durur, kalanı çalınınca döner).</summary>
    private sealed class SahteSes : ISesCikisi
    {
        private readonly object _kilit = new();
        private System.Diagnostics.Stopwatch? _saat;
        private long _bayt;
        private bool _kapali;

        public long Calinan
        {
            get
            {
                lock (_kilit)
                {
                    return _saat is null ? 0 : Math.Min(_bayt / 4, (long)(_saat.Elapsed.TotalSeconds * SesCikisi.Hz));
                }
            }
        }

        private long Yazilan
        {
            get
            {
                lock (_kilit)
                {
                    return _bayt / 4;
                }
            }
        }

        private bool Kapali
        {
            get
            {
                lock (_kilit)
                {
                    return _kapali;
                }
            }
        }

        public void Baslat()
        {
            lock (_kilit)
            {
                _saat ??= System.Diagnostics.Stopwatch.StartNew();
            }
        }

        public async Task CalAsync(Stream akis, Action? ilkTampon, CancellationToken iptal)
        {
            var t = new byte[SesCikisi.Hz / 20 * 4];
            var ilk = true;
            int n;
            while ((n = await akis.ReadAsync(t, 0, t.Length, iptal).ConfigureAwait(false)) > 0)
            {
                lock (_kilit)
                {
                    _bayt += n;
                }

                if (ilk && Yazilan >= SesCikisi.Hz * 3 / 10)
                {
                    ilk = false;
                    ilkTampon?.Invoke();
                }
            }

            if (ilk)
            {
                ilkTampon?.Invoke();
            }

            while (!Kapali && Calinan < Yazilan)
            {
                await Task.Delay(5, iptal).ConfigureAwait(false);
            }
        }

        public void Dispose()
        {
            lock (_kilit)
            {
                _kapali = true;
            }
        }
    }

    /// <summary>
    /// Önizleme: programın bir kare için gösterdiği görüntü, aslının gösterim sırasındaki aynı karesi mi. Dosyanın başı (motor B-kareli
    /// videoda konumu geri alır), anahtar karelerin çevresi (açık GOP'ta önce gösterilen kareler), ortası ve sonu.
    /// </summary>
    private static async Task OnizlemeyiDenetleAsync(Rapor r, string ad, Video v, string yol, List<long> kareler, List<int> anahtarYerleri, List<long> anahtarDamgalari)
    {
        const int W = 64, H = 36;
        var n = kareler.Count;
        var asil = await KareOzetleriAsync(yol, "scale=" + W + ":" + H + ":flags=bilinear,format=bgra");
        if (asil.Count != n)
        {
            r.Hata(ad + ": önizleme denetimi için kareler sayılamadı (" + asil.Count.ToString(CultureInfo.InvariantCulture) + " / " + n.ToString(CultureInfo.InvariantCulture) + ")");
            return;
        }

        var yerler = new[] { 0, 1, 2, n / 2, n - 2, n - 1 }
            .Concat(anahtarYerleri.Where(x => x > 0).Take(3).SelectMany(x => new[] { x - 3, x - 2, x - 1, x, x + 1 }))
            .Where(x => x >= 0 && x < n).Distinct().OrderBy(x => x).ToList();
        var yanlis = new List<string>();
        using var md5 = MD5.Create();
        foreach (var i in yerler)
        {
            // Pencere gibi: karenin (ya da hemen öncesinin) anahtar karesi, kare dizininden.
            var anahtar = anahtarDamgalari.Where(x => x <= kareler[i]).Select(x => (long?)x).DefaultIfEmpty(null).Max();
            var k = await Kareler.AlAsync(v, kareler[i], W, H, false, CancellationToken.None, anahtar);
            var ozet = k is null ? "" : BitConverter.ToString(md5.ComputeHash(k.Bgra)).Replace("-", "").ToLowerInvariant();
            if (ozet != asil[i])
            {
                var bulunan = asil.IndexOf(ozet);
                yanlis.Add(i.ToString(CultureInfo.InvariantCulture) + "→" + (bulunan < 0 ? "?" : bulunan.ToString(CultureInfo.InvariantCulture)));
            }
        }

        r.Dogru(yanlis.Count == 0, ad + ": önizleme " + yerler.Count.ToString(CultureInfo.InvariantCulture) + " yerde istenen kareyi gösteriyor" +
                                   (yanlis.Count > 0 ? " — yanlış (istenen→gösterilen): " + string.Join(" ", yanlis) : ""));
    }

    /// <summary>Anahtar paketlerden çıkan karelerin gösterim sırasındaki yerleri (aslının tamamı çözülür).</summary>
    private static async Task<List<int>> AnahtarKareYerleriAsync(string yol)
    {
        var anahtarYer = new HashSet<string>();
        var l = new List<int>();
        var sira = 0;
        await Surec.CalistirAsync(Motor.Ffprobe, new[]
        {
            "-v", "error", "-select_streams", "V:0", "-show_packets", "-show_frames", "-show_entries", "packet=pos,flags:frame=pkt_pos", "-of", "csv", yol,
        }, CancellationToken.None, s =>
        {
            var p = s.Split(',');
            if (p.Length >= 3 && p[0] == "packet" && p[2].IndexOf('K') >= 0)
            {
                anahtarYer.Add(p[1]);
            }
            else if (p.Length >= 2 && p[0] == "frame")
            {
                if (anahtarYer.Contains(p[1]))
                {
                    l.Add(sira);
                }

                sira++;
            }
        }, ciktiTopla: false).ConfigureAwait(false);
        return l;
    }

    private static async Task<List<string>> KareOzetleriAsync(string yol, string? suzgec = null)
    {
        var arg = new List<string> { "-hide_banner", "-nostdin", "-loglevel", "error", "-i", yol, "-map", "0:V:0" };
        if (suzgec is not null)
        {
            arg.AddRange(new[] { "-vf", suzgec });
        }

        arg.AddRange(new[] { "-f", "framemd5", "-" });
        var sonuc = await Surec.CalistirAsync(Motor.Ffmpeg, arg, CancellationToken.None).ConfigureAwait(false);
        var l = new List<string>();
        foreach (var s in sonuc.Cikti.Split('\n'))
        {
            var t = s.Trim();
            if (t.Length > 0 && t[0] != '#')
            {
                l.Add(t.Split(',').Last().Trim());
            }
        }

        return l;
    }

    /// <summary>Ses izinin tamamı (kendi hızında ve kanal sayısıyla, yuvarlamasız); geç başlayan izin başı ve boşluklar sessizlikle dolar.</summary>
    private static async Task<float[]> SesCozAsync(string yol, int iz)
    {
        using var ms = new MemoryStream();
        await Surec.CalistirAsync(Motor.Ffmpeg, new[]
        {
            // Tek iş parçacığıyla: motor, kareleri paralel çözen ses çözücülerinde (ALAC) başlangıç işaretinin atlattığı örnekleri
            // atlamıyor (dosya doğru; yalnızca ölçüm şaşar).
            "-hide_banner", "-nostdin", "-loglevel", "error", "-threads", "1", "-i", yol, "-map", "0:a:" + iz.ToString(CultureInfo.InvariantCulture),
            "-af", "aresample=async=1:first_pts=0", "-c:a", "pcm_f32le", "-f", "f32le", "-",
        }, CancellationToken.None, ikili: async akis => await akis.CopyToAsync(ms).ConfigureAwait(false)).ConfigureAwait(false);
        var f = new float[ms.Length / 4];
        Buffer.BlockCopy(ms.GetBuffer(), 0, f, 0, f.Length * 4);
        return f;
    }

    /// <summary>
    /// Çıktının sesi, aslının işaretlenen yerden başlayan örnekleriyle ilk örnekten son örneğe aynı mı (en çok 1 örnek kayma). PCM'de fark
    /// 0 olmalı. Sıkıştırılmış seste çözücünün kendisi nereden başlandığına göre çok az değişir (AAC'nin ürettiği dolgu gürültüsü,
    /// Opus'un sönen belleği): duyulamayacak fark (-74 dB) kabul edilir. Paketlerin aynılığı zaten MD5 ile denetleniyor.
    /// </summary>
    private static (bool Ok, string Mesaj) BagimsizSes(Video v, KesimPlani p, int iz, float[] asil, float[] cikti)
    {
        var ad = "ses " + (iz + 1).ToString(CultureInfo.InvariantCulture);
        var hz = v.Sesler[iz].Hz;
        var kanal = Math.Max(1, v.Sesler[iz].Kanal);
        var yer = (long)Math.Round((v.Tb.Saniye(p.BasDamga) - v.BaslangicUs / 1e6) * hz);
        var n = cikti.Length / kanal;
        // Ses, parçada görünen son karenin bitişine (ya da aslındaki sesin sonuna) kadar sürmeli; ondan en çok bir paket taşabilir.
        var beklenen = Math.Max(0, Math.Min(p.SonaKadar ? long.MaxValue : (long)((p.BitisUs ?? p.SureUs!.Value) / 1e6 * hz), asil.Length / kanal - yer));
        if (n == 0 && asil.Skip((int)(yer * kanal)).Take((int)(beklenen * kanal)).All(x => x == 0))
        {
            return (true, ad + ": aslında da bu aralıkta ses yok");
        }

        // Sona kadar giden parçada beklenen, aslının çözülen son örneğidir (AAC'de çözücünün sondaki yarım paketi ölçüme girer): pay geniş.
        if (n < beklenen - (p.SonaKadar ? hz / 20 : hz / 200))
        {
            return (false, ad + " kısa: " + n.ToString(CultureInfo.InvariantCulture) + " örnek (beklenen " + beklenen.ToString(CultureInfo.InvariantCulture) + ")");
        }

        if (!p.SonaKadar && n > beklenen + hz / 8)
        {
            return (false, ad + " uzun: " + n.ToString(CultureInfo.InvariantCulture) + " örnek (beklenen " + beklenen.ToString(CultureInfo.InvariantCulture) + ")");
        }

        var sinir = v.Sesler[iz].Pcm ? 0f : 0.0002f;
        var enAz = float.MaxValue;
        var enAzYer = 0;
        var enAzKayma = 0;
        foreach (var k in new[] { 0, 1, -1 })
        {
            var enBuyuk = 0f;
            var enBuyukYer = 0;
            var ilk = (yer + k) * kanal;
            for (var i = 0; i < n * kanal; i++)
            {
                var j = ilk + i;
                var f = Math.Abs(cikti[i] - (j >= 0 && j < asil.Length ? asil[j] : 0f));
                if (f > enBuyuk)
                {
                    enBuyuk = f;
                    enBuyukYer = i / kanal;
                }
            }

            if (enBuyuk < enAz)
            {
                (enAz, enAzYer, enAzKayma) = (enBuyuk, enBuyukYer, k);
            }
        }

        var ok = enAz <= sinir;
        return (ok, ad + ": " + n.ToString(CultureInfo.InvariantCulture) + " örnek (son kareye kadar " + beklenen.ToString(CultureInfo.InvariantCulture) + ") " + (ok && enAz == 0 ? "aynı" : "en büyük fark " + enAz.ToString("0.000000", CultureInfo.InvariantCulture) +
            " (örnek " + enAzYer.ToString(CultureInfo.InvariantCulture) + ", kayma " + enAzKayma.ToString(CultureInfo.InvariantCulture) + ")"));
    }

    /// <summary>Çıktının çözülen kareleri aslının ardışık çözülen kareleri mi; tam beklenen karede başlıyor, sonu eksik değil mi.</summary>
    internal static (bool Ok, string Mesaj) Bagimsiz(List<string> kaynak, List<string> cikti, int si, int ei)
    {
        if (cikti.Count == 0)
        {
            return (false, "çıktıda kare yok");
        }

        // Önce beklenen yer: hiç değişmeyen görüntüde kareler birbirinin aynısıdır, dizi aslında birden çok yerde bulunur.
        foreach (var j in new[] { si }.Concat(Enumerable.Range(0, Math.Max(0, kaynak.Count - cikti.Count + 1))))
        {
            if (j < 0 || j + cikti.Count > kaynak.Count || kaynak[j] != cikti[0])
            {
                continue;
            }

            var esit = true;
            for (var i = 0; i < cikti.Count; i++)
            {
                if (kaynak[j + i] != cikti[i])
                {
                    esit = false;
                    break;
                }
            }

            if (!esit)
            {
                continue;
            }

            var son = j + cikti.Count - 1;
            var basOk = j == si;
            var sonOk = son >= ei && son <= ei + 6;
            return (basOk && sonOk, "kare " + j.ToString(CultureInfo.InvariantCulture) + ".." + son.ToString(CultureInfo.InvariantCulture) +
                                    " (istenen " + si.ToString(CultureInfo.InvariantCulture) + ".." + ei.ToString(CultureInfo.InvariantCulture) + ")");
        }

        return (false, "çıktının kareleri aslında ardışık bulunamadı");
    }
}
