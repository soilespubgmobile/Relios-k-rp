namespace ReliosKirp.Cekirdek;

internal sealed class DogrulamaSonucu
{
    public bool Tamam { get; set; }

    public string Ozet { get; set; } = "";

    public int GoruntuPaketi { get; set; }

    public int SesPaketi { get; set; }

    public List<string> Ayrinti { get; } = new();
}

/// <summary>
/// Kaydedilen parçanın denetimi: (1) her görüntü ve ses paketi aslıyla bayt bayt aynı mı (MD5), (2) ilk ve son kare aslındaki
/// karelerle aynı mı (çözülerek), (3) baştaki ve sondaki birkaç saniye hatasız çözülüyor mu, (4) ses ilk karede başlıyor mu.
/// </summary>
internal static class Dogrulama
{
    public static async Task<DogrulamaSonucu> DogrulaAsync(Video v, KesimPlani p, string cikti, CancellationToken iptal)
    {
        var s = new DogrulamaSonucu();
        try
        {
            await DogrulaIcAsync(v, p, cikti, s, iptal).ConfigureAwait(false);
            s.Tamam = true;
            s.Ozet = "Doğrulandı: " + s.GoruntuPaketi.ToString("N0", CultureInfo.GetCultureInfo("tr-TR")) + " görüntü" +
                     (s.SesPaketi > 0 ? " ve " + s.SesPaketi.ToString("N0", CultureInfo.GetCultureInfo("tr-TR")) + " ses" : "") +
                     " paketi aslıyla bayt bayt aynı; ilk ve son kare aslıyla aynı.";
        }
        catch (DogrulamaHatasi ex)
        {
            s.Tamam = false;
            s.Ozet = ex.Message;
            s.Ayrinti.Add("HATA: " + ex.Message);
            Gunluk.Yaz("Doğrulama: " + cikti + ": " + ex.Message);
        }

        return s;
    }

    private static async Task DogrulaIcAsync(Video v, KesimPlani p, string cikti, DogrulamaSonucu s, CancellationToken iptal)
    {
        // Çıktının bilgileri: görüntü ve ses izleri yerinde mi.
        Video c;
        try
        {
            c = await Inceleme.AcAsync(cikti, iptal).ConfigureAwait(false);
        }
        catch (VideoHatasi ex)
        {
            throw new DogrulamaHatasi("Kaydedilen dosya okunamadı: " + ex.Message);
        }

        if (c.Sesler.Count != v.Sesler.Count)
        {
            throw new DogrulamaHatasi("Ses izi sayısı aslından farklı (" + c.Sesler.Count + " / " + v.Sesler.Count + ").");
        }

        // 1) Görüntü paketleri: kaydedilenin hepsi, aslındaki aynı sıradaki paketlerle bayt bayt aynı. Motor işaretlenen yerden
        // önceki bir anahtar kareden başladığı için aslının okunan aralığı, ilk paket bulunana kadar geriye genişletilir.
        var bit = p.SonaKadar ? double.PositiveInfinity : v.Saniye(p.GercekSon) + 2.5;
        var cg = await Inceleme.PaketOkuAsync(cikti, "V:0", null, true, iptal).ConfigureAwait(false);
        var (gsay, ilkPts, gsira, kg) = await AraliktaKarsilastirAsync(v, p, cg, bit, -1, "görüntü", iptal, p.SonaKadar).ConfigureAwait(false);
        s.GoruntuPaketi = gsay;
        if (!v.TamBaslangic)
        {
            p.GercekBas = ilkPts; // başlangıç işareti olmayan kapta görünen ilk kare, kopyalamanın başladığı anahtar karedir
        }

        s.Ayrinti.Add("Görüntü: " + s.GoruntuPaketi + " paket aslıyla aynı.");

        // 2) Ses paketleri (PCM'de paketler yeniden bölünebildiği için örnekler karşılaştırılır).
        for (var i = 0; i < v.Sesler.Count; i++)
        {
            if (v.Sesler[i].Kodek.StartsWith("pcm_", StringComparison.Ordinal))
            {
                continue;
            }

            var cs = await Inceleme.PaketOkuAsync(cikti, "a:" + i.ToString(CultureInfo.InvariantCulture), null, true, iptal).ConfigureAwait(false);
            if (cs.Count == 0)
            {
                continue; // çok kısa parçada ses paketi olmayabilir
            }

            s.SesPaketi += (await AraliktaKarsilastirAsync(v, p, cs, bit, i, "ses (" + (i + 1).ToString(CultureInfo.InvariantCulture) + ". iz)", iptal).ConfigureAwait(false)).Sayi;
        }

        // 3) Zamanlar: kopyalanan her paketin zamanı aslındakiyle aynı kaydırmayla mı (MOV/MP4'te kaydırma tam işaretlenen karenin
        //    zamanı: işaretlenen kare 0'a, öncesi eksiye düşer ve başlangıç işaretiyle gizlenir). Oynatıcının (motorun) gösterdiği
        //    ilk karenin zamanı 0 mı; son karenin zamanı beklenen mi.
        var tol = Math.Max(2e-6, 1.5 * Math.Max((double)c.Tb.Pay / c.Tb.Payda, (double)v.Tb.Pay / v.Tb.Payda));
        var kayma = v.TamBaslangic ? v.Tb.Saniye(p.BasDamga) : v.Tb.Saniye(kg[gsira].Pts) - c.Tb.Saniye(cg[0].Pts);
        for (var i = 0; i < cg.Count; i++)
        {
            if (Math.Abs(c.Tb.Saniye(cg[i].Pts) + kayma - v.Tb.Saniye(kg[gsira + i].Pts)) > tol)
            {
                throw new DogrulamaHatasi("Kaydedilen karelerin zamanları aslındakilerle uyuşmuyor.");
            }
        }

        var yariKare = 0.5 / (v.KareHizi > 0 ? v.KareHizi : 30);
        if (v.TamBaslangic)
        {
            var ilk = await IlkKareZamaniAsync(cikti, iptal).ConfigureAwait(false);
            if (ilk is null || Math.Abs(ilk.Value) > yariKare)
            {
                throw new DogrulamaHatasi("Başlangıç işareti işaretlenen kareyi göstermiyor.");
            }
        }

        if (!p.SonaKadar)
        {
            var sonKaynak = cg.Max(x => x.Pts);
            var sonSn = c.Tb.Saniye(sonKaynak) + kayma;
            if (Math.Abs(sonSn - v.Tb.Saniye(p.GercekSon)) > Math.Max(yariKare, tol))
            {
                throw new DogrulamaHatasi("Son karenin zamanı beklenenden farklı.");
            }
        }

        s.Ayrinti.Add("Başlangıç ve bitiş doğru.");

        // 4) Baştaki ve sondaki 3 saniye hatasız çözülüyor mu (dizinsiz kapta ya da kısa parçada dosyanın tamamı).
        if (v.Dizinsiz || c.Sure <= 30)
        {
            await HatasizCozAsync(cikti, null, iptal).ConfigureAwait(false);
        }
        else
        {
            await HatasizCozAsync(cikti, false, iptal).ConfigureAwait(false);
            await HatasizCozAsync(cikti, true, iptal).ConfigureAwait(false);
        }
        s.Ayrinti.Add("Baş ve son hatasız çözülüyor.");

        // 5) Ses tam işaretlenen kareden başlıyor mu (başlangıç işaretli kapta): ilk 2 saniyenin örnekleri aslıyla aynı.
        if (v.TamBaslangic && v.Sesler.Count > 0)
        {
            var sc = await SesOrnekleriAsync(cikti, null, iptal).ConfigureAwait(false);
            var sk = await SesOrnekleriAsync(v.Yol, Konum(v, p.BasDamga), iptal).ConfigureAwait(false);
            var sesKayma = Hizala(sc, sk);
            if (sesKayma is null)
            {
                throw new DogrulamaHatasi("Ses aslıyla aynı hizada değil.");
            }

            s.Ayrinti.Add("Ses ilk karede başlıyor" + (sesKayma.Value == 0 ? "" : " (" + sesKayma.Value + " örnek)") + ".");
        }
    }

    private static async Task<(int Sayi, long IlkPts, int Sira, List<Paket> Kaynak)> AraliktaKarsilastirAsync(Video v, KesimPlani p, List<Paket> cikti, double bit, int akis, string ne, CancellationToken iptal, bool sonaKadar = false)
    {
        var bas = v.Saniye(p.AnahtarDamga);
        DogrulamaHatasi? son = null;
        foreach (var geri in new[] { 3.0, 15.0, 65.0, double.PositiveInfinity })
        {
            var kaynak = await Inceleme.PaketlerAsync(v, double.IsInfinity(geri) ? 0 : bas - geri, bit, iptal, ozetli: true, akis: akis).ConfigureAwait(false);
            try
            {
                var (sayi, ilkPts, sira) = Karsilastir(cikti, kaynak, ne, sonaKadar);
                return (sayi, ilkPts, sira, kaynak);
            }
            catch (DogrulamaHatasi ex)
            {
                son = ex;
                if (kaynak.Any(x => x.Ozet == cikti[0].Ozet) || bas - geri <= 0)
                {
                    break; // ilk paket bulundu ama dizi tutmuyor: genişletmek bir şey değiştirmez
                }
            }
        }

        throw son ?? new DogrulamaHatasi("Kaydedilen " + ne + " paketleri aslıyla karşılaştırılamadı.");
    }

    /// <summary>Kaydedilen paketler aslındaki ardışık paketlerle aynı mı; aynı paket sayısını döndürür.</summary>
    internal static (int Sayi, long IlkPts, int Sira) Karsilastir(List<Paket> cikti, List<Paket> kaynak, string ne, bool sonaKadar = false)
    {
        if (cikti.Count == 0)
        {
            throw new DogrulamaHatasi("Kaydedilen dosyada " + ne + " paketi yok.");
        }

        var ilk = cikti[0].Ozet;
        for (var j = 0; j < kaynak.Count; j++)
        {
            if (kaynak[j].Ozet != ilk || j + cikti.Count > kaynak.Count)
            {
                continue;
            }

            var esit = true;
            for (var i = 0; i < cikti.Count; i++)
            {
                if (cikti[i].Ozet != kaynak[j + i].Ozet)
                {
                    esit = false;
                    break;
                }
            }

            if (esit && sonaKadar && j + cikti.Count != kaynak.Count)
            {
                throw new DogrulamaHatasi("Kaydedilen " + ne + " videonun sonuna kadar gitmiyor.");
            }

            if (esit)
            {
                return (cikti.Count, kaynak[j].Pts, j);
            }
        }

        throw new DogrulamaHatasi("Kaydedilen " + ne + " paketleri aslıyla bayt bayt aynı değil.");
    }

    private static string Konum(Video v, long damga) => Arguman.Mikro(Math.Max(0, v.Tb.MikroAsagi(damga) - v.BaslangicUs));

    /// <summary>Motorun gösterdiği ilk karenin zamanı (saniye, dosyadaki zamanıyla); okunamazsa null.</summary>
    private static async Task<double?> IlkKareZamaniAsync(string yol, CancellationToken iptal)
    {
        double? zaman = null;
        long tbPay = 0, tbPayda = 0;
        var r = await Surec.CalistirAsync(Motor.Ffmpeg, new[]
        {
            "-hide_banner", "-nostdin", "-v", "error", "-copyts", "-i", yol, "-map", "0:V:0", "-frames:v", "1",
            "-fps_mode", "passthrough", "-f", "framemd5", "-",
        }, iptal, s =>
        {
            if (s.StartsWith("#tb 0:", StringComparison.Ordinal))
            {
                var t = s.Substring(6).Trim().Split('/');
                if (t.Length == 2)
                {
                    long.TryParse(t[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out tbPay);
                    long.TryParse(t[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out tbPayda);
                }
            }
            else if (zaman is null && s.Length > 0 && s[0] != '#')
            {
                var p = s.Split(',');
                if (p.Length >= 3 && tbPayda > 0 && long.TryParse(p[2].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var pts))
                {
                    zaman = (double)pts * tbPay / tbPayda;
                }
            }
        }, ciktiTopla: false).ConfigureAwait(false);
        iptal.ThrowIfCancellationRequested();
        return r.Kod == 0 ? zaman : null;
    }

    /// <summary>Çözme denetimi: son null ise dosyanın tamamı, false ise ilk 3 saniye, true ise son 3 saniye.</summary>
    private static async Task HatasizCozAsync(string yol, bool? son, CancellationToken iptal)
    {
        var arg = new List<string> { "-hide_banner", "-nostdin", "-v", "error" };
        arg.AddRange(son == true ? new[] { "-sseof", "-3" } : Array.Empty<string>());
        arg.AddRange(new[] { "-i", yol, "-map", "0:V:0", "-map", "0:a?" });
        if (son == false)
        {
            arg.AddRange(new[] { "-t", "3" });
        }

        arg.AddRange(new[] { "-f", "null", "-" });
        var r = await Surec.CalistirAsync(Motor.Ffmpeg, arg, iptal).ConfigureAwait(false);
        iptal.ThrowIfCancellationRequested();
        if (r.Kod != 0 || r.Hata.Trim().Length > 0)
        {
            Gunluk.Yaz("Çözme denetimi: " + r.Hata);
            throw new DogrulamaHatasi((son is null ? "Kaydedilen dosya" : son.Value ? "Sondaki kareler" : "Baştaki kareler") + " hatasız çözülemedi.");
        }
    }

    private static async Task<byte[]> SesOrnekleriAsync(string yol, string? konum, CancellationToken iptal)
    {
        var arg = new List<string> { "-hide_banner", "-nostdin", "-v", "error" };
        if (konum is not null)
        {
            arg.AddRange(new[] { "-ss", konum });
        }

        arg.AddRange(new[] { "-i", yol, "-map", "0:a:0", "-t", "2", "-ac", "2", "-ar", "48000", "-f", "s16le", "-" });
        using var ms = new MemoryStream();
        var r = await Surec.CalistirAsync(Motor.Ffmpeg, arg, iptal, ikili: async akis => await akis.CopyToAsync(ms).ConfigureAwait(false)).ConfigureAwait(false);
        iptal.ThrowIfCancellationRequested();
        if (r.Kod != 0)
        {
            // Okunamayan ses "aynı" sayılmaz: doğrulama yapılamadı.
            Gunluk.Yaz("Ses örnekleri okunamadı (" + Path.GetFileName(yol) + "): " + r.Hata);
            throw new DogrulamaHatasi("Ses örnekleri okunamadı.");
        }

        return ms.ToArray();
    }

    /// <summary>İki ses parçası (s16le, 2 kanal) en çok ±4 örnek kaymayla aynı mı; kayma ya da null.</summary>
    internal static int? Hizala(byte[] a, byte[] b)
    {
        if (a.Length < 4 * 4800 || b.Length < 4 * 4800)
        {
            return a.Length == 0 && b.Length == 0 ? 0 : null;
        }

        // ilk 10 ms ve son 10 ms karşılaştırılmaz (kodlayıcı çerçeve sınırı); arası birebir aynı olmalı.
        foreach (var k in new[] { 0, 1, -1, 2, -2, 3, -3, 4, -4 })
        {
            var ofs = k * 4;
            var bas = 480 * 4;
            var uzun = Math.Min(a.Length, b.Length) - bas * 2 - 16;
            if (uzun <= 0)
            {
                return null;
            }

            var esit = true;
            for (var i = 0; i < uzun; i++)
            {
                var ia = bas + i;
                var ib = bas + i + ofs;
                if (ib < 0 || ib >= b.Length || a[ia] != b[ib])
                {
                    esit = false;
                    break;
                }
            }

            if (esit)
            {
                return k;
            }
        }

        return null;
    }
}

internal sealed class DogrulamaHatasi : Exception
{
    public DogrulamaHatasi(string mesaj)
        : base(mesaj)
    {
    }
}
