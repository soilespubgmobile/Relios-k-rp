namespace ReliosKirp.Cekirdek;

internal sealed class DogrulamaSonucu
{
    public bool Tamam { get; set; }

    public string Ozet { get; set; } = "";

    public int GoruntuPaketi { get; set; }

    public int SesPaketi { get; set; }

    /// <summary>Örnekleri karşılaştırılan (sıkıştırılmamış) ses izi sayısı.</summary>
    public int PcmIzi { get; set; }

    /// <summary>Görüntü çözülerek de denetlendi mi (motorda çözücüsü olmayan kodekte hayır: yalnızca paketler ve zamanlar).</summary>
    public bool GoruntuCozuldu { get; set; } = true;

    /// <summary>Motorun çözemediği için çözülerek denetlenemeyen izler ("görüntü (cfhd)", "2. ses izi (tta)").</summary>
    public List<string> Cozulemeyen { get; } = new();

    public List<string> Ayrinti { get; } = new();
}

/// <summary>
/// Kaydedilen parçanın denetimi: (1) her görüntü ve ses paketi aslıyla bayt bayt aynı mı (MD5; sıkıştırılmamış seste her örnek),
/// (2) her paketin zamanı aslıyla aynı kaydırmayla mı (görüntü ile ses birbirine göre kaymamış), (3) parça doğru karede başlayıp
/// bitiyor, ses başı ve sonu eksiksiz mi, (4) baştaki ve sondaki birkaç saniye hatasız çözülüyor mu. Motorda çözücüsü olmayan kodekte
/// (CineForm, PNG, bazı kamera ve telefon ses biçimleri) çözülerek yapılan denetimler o izde yapılamaz: paketleri ve zamanları yine
/// birebir denetlenir, sonuçta hangi izin çözülerek denetlenemediği yazılır (eskiden öyle her parça "doğrulanamadı" çıkıyordu).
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
                     " paketi aslıyla bayt bayt aynı" + (s.PcmIzi > 0 ? "; sıkıştırılmamış ses örnek örnek aynı" : "") +
                     (s.GoruntuCozuldu ? "; ilk ve son kare aslıyla aynı." : "; ilk ve son karenin zamanı aslıyla aynı.") +
                     (s.Cozulemeyen.Count > 0 ? " Bu programın çözemediği iz çözülerek denetlenmedi (paketleri aslıyla aynı): " + string.Join(", ", s.Cozulemeyen) + "." : "");
        }
        catch (Exception ex) when (ex is DogrulamaHatasi or VideoHatasi or MotorHatasi or IOException or UnauthorizedAccessException)
        {
            // Doğrulama yapılamadıysa parça "doğrulandı" sayılmaz (nedeni kullanıcıya yazılır, dosya ayrı adla saklanır).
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

        var sesYeri = await SesleriEslestirAsync(v, p, c, iptal).ConfigureAwait(false);

        // 1) Görüntü paketleri: kaydedilenin hepsi, aslındaki aynı sıradaki paketlerle bayt bayt aynı. Motor işaretlenen yerden
        // önceki bir anahtar kareden başladığı için aslının okunan aralığı, ilk paket bulunana kadar geriye genişletilir.
        var bit = p.SonaKadar ? double.PositiveInfinity : v.Saniye(Math.Max(p.GercekSon, p.BitDamga)) + 2.5;
        var cg = await Inceleme.PaketOkuAsync(cikti, "V:0", null, true, iptal, v.EksikDamgaDoldur).ConfigureAwait(false);
        var tol = Math.Max(2e-6, 1.5 * Math.Max(c.Tb.Saniye(1), v.Tb.Saniye(1)));
        // Parçanın ilk paketinin aslında beklenen yeri: başlangıç işaretli kapta zamanından (işaretlenen kare 0), öbürlerinde planlanan
        // anahtar kare. Birbirinin aynısı paketlerde (hiç değişmeyen görüntü) aslındaki ilk benzeyen yer başka bir yer olabilir.
        Func<Paket, double?>? gYakinlik = null;
        if (cg.Count > 0)
        {
            var ilkCikti = c.Tb.Saniye(cg[0].Pts) + v.Tb.Saniye(p.BasDamga);
            gYakinlik = v.TamBaslangic
                ? x => Yakin(v.Tb.Saniye(x.Pts), ilkCikti, tol)
                : x => x.Pts == p.AnahtarDamga ? 0 : (double?)null;
        }

        var (gsay, ilkPts, gsira, kg, gyer) = await AraliktaKarsilastirAsync(v, p, cg, bit, -1, "görüntü", iptal, p.SonaKadar, gYakinlik).ConfigureAwait(false);
        s.GoruntuPaketi = gsay;
        IstenenlerVarMi(kg, gyer, p);
        if (!v.TamBaslangic)
        {
            p.GercekBas = ilkPts; // başlangıç işareti olmayan kapta görünen ilk kare, kopyalamanın başladığı anahtar karedir
        }

        s.Ayrinti.Add("Görüntü: " + s.GoruntuPaketi + " paket aslıyla aynı.");

        // 2) Zamanlar: kopyalanan her paketin zamanı aslındakiyle aynı kaydırmayla mı (MOV/MP4'te kaydırma tam işaretlenen karenin
        //    zamanı: işaretlenen kare 0'a, öncesi eksiye düşer ve başlangıç işaretiyle gizlenir). Oynatıcının (motorun) gösterdiği
        //    ilk karenin zamanı 0 mı; son karenin zamanı beklenen mi.
        var kayma = v.TamBaslangic ? v.Tb.Saniye(p.BasDamga) : v.Tb.Saniye(kg[gsira].Pts) - c.Tb.Saniye(cg[0].Pts);
        ZamanlariKarsilastir(cg, c.Tb, kg, gyer, v.Tb, kayma, tol, "karelerin");

        // 3) Ses: aynı denetim her izde (paketler + zamanlar + baş ve son). PCM'de paketleri kap yeniden bölebilir: örnekler karşılaştırılır.
        for (var i = 0; i < v.Sesler.Count; i++)
        {
            var ne = "ses (" + (i + 1).ToString(CultureInfo.InvariantCulture) + ". iz)";
            var yeri = sesYeri[i];
            if (yeri < 0)
            {
                s.Ayrinti.Add((i + 1).ToString(CultureInfo.InvariantCulture) + ". ses izinde bu aralıkta ses yok.");
                continue;
            }

            var sesCozulur = await Motor.CozebilirAsync(v.Sesler[i].Kodek, iptal).ConfigureAwait(false) &&
                             await Motor.CozebilirAsync(c.Sesler[yeri].Kodek, iptal).ConfigureAwait(false);
            if (!sesCozulur)
            {
                s.Cozulemeyen.Add((i + 1).ToString(CultureInfo.InvariantCulture) + ". ses izi (" + v.Sesler[i].Kodek + ")");
            }

            // Çözülemeyen sıkıştırılmamış ses de paket paket karşılaştırılır (örnekleri okunamaz).
            if (v.Sesler[i].Pcm && sesCozulur)
            {
                await PcmKarsilastirAsync(v, p, cikti, c, i, yeri, kayma, ne, iptal).ConfigureAwait(false);
                s.PcmIzi++;
                continue;
            }

            var cs = await Inceleme.PaketOkuAsync(cikti, "a:" + yeri.ToString(CultureInfo.InvariantCulture), null, true, iptal, v.EksikDamgaDoldur).ConfigureAwait(false);
            if (cs.Count == 0)
            {
                if ((await SesPaketiVarAsync(v, p, i, iptal).ConfigureAwait(false)).Kesin)
                {
                    throw new DogrulamaHatasi("Kaydedilen dosyada " + ne + " yok.");
                }

                continue; // çok kısa parçada ya da aslında ses olmayan yerde paket olmayabilir
            }

            // Beklenen yer: görüntüyle aynı kaydırma. Sessiz seste paketler birbirinin aynısıdır (AAC'de birkaç bayt): aslındaki ilk
            // benzeyen yer parçanın yeri değildir; eskiden öyle bir izde doğru parça "zamanları uyuşmuyor" diye doğrulanamıyordu.
            var ctbSes = c.Sesler[yeri].Tb;
            var ktbSes = v.Sesler[i].Tb;
            var sesTol = SesTol(v, ctbSes, ktbSes);
            var ilkSesCikti = ctbSes.Saniye(cs[0].Pts) + kayma;
            var (say, _, sira, ks, _) = await AraliktaKarsilastirAsync(v, p, cs, bit, i, ne, iptal, false, x => Yakin(ktbSes.Saniye(x.Pts), ilkSesCikti, sesTol)).ConfigureAwait(false);
            s.SesPaketi += say;
            SesiDenetle(v, p, i, c.Sesler[yeri].Tb, cs, ks, sira, kayma, c.Tb.Saniye(cg.Min(x => x.Pts)), ne);
        }

        if (v.Sesler.Count > 0)
        {
            s.Ayrinti.Add("Ses: " + v.Sesler.Count.ToString(CultureInfo.InvariantCulture) + " iz görüntüyle aynı hizada; başı ve sonu eksiksiz.");
        }

        var yariKare = 0.5 / (v.KareHizi > 0 ? v.KareHizi : 30);
        s.GoruntuCozuldu = await Motor.CozebilirAsync(c.Kodek, iptal).ConfigureAwait(false);
        if (!s.GoruntuCozuldu)
        {
            s.Cozulemeyen.Insert(0, "görüntü (" + c.Kodek + ")");
        }

        if (v.TamBaslangic && s.GoruntuCozuldu)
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

        // 4) Baştaki ve sondaki 3 saniye hatasız çözülüyor mu (dizinsiz kapta ya da kısa parçada dosyanın tamamı). Motorun çözemediği
        //    iz bu denetime girmez (çözücüsü yok diye hata verirdi); öbür izler yine çözülür.
        var cozulenSesler = new List<int>();
        for (var i = 0; i < c.Sesler.Count; i++)
        {
            if (await Motor.CozebilirAsync(c.Sesler[i].Kodek, iptal).ConfigureAwait(false))
            {
                cozulenSesler.Add(i);
            }
        }

        var izler = new List<string>();
        if (s.GoruntuCozuldu)
        {
            izler.AddRange(new[] { "-map", "0:V:0" });
        }

        if (cozulenSesler.Count == c.Sesler.Count)
        {
            izler.AddRange(new[] { "-map", "0:a?" });
        }
        else
        {
            foreach (var i in cozulenSesler)
            {
                izler.AddRange(new[] { "-map", "0:a:" + i.ToString(CultureInfo.InvariantCulture) });
            }
        }

        if (!s.GoruntuCozuldu && cozulenSesler.Count == 0)
        {
            s.Ayrinti.Add("Çözülerek denetlenebilen iz yok (" + string.Join(", ", s.Cozulemeyen) + ").");
            return;
        }

        if (v.Dizinsiz || c.Sure <= 30)
        {
            await HatasizCozAsync(cikti, null, izler, iptal).ConfigureAwait(false);
        }
        else
        {
            await HatasizCozAsync(cikti, false, izler, iptal).ConfigureAwait(false);
            await HatasizCozAsync(cikti, true, izler, iptal).ConfigureAwait(false);
        }

        s.Ayrinti.Add(s.Cozulemeyen.Count == 0 ? "Baş ve son hatasız çözülüyor." : "Baş ve son hatasız çözülüyor (çözülerek denetlenmeyen: " + string.Join(", ", s.Cozulemeyen) + ").");
    }

    /// <summary>
    /// Aslındaki her ses izinin parçadaki sırası. Aralığında hiç ses paketi olmayan iz (geç başlayan, erken biten ses) kaba yazılmaz:
    /// onun yeri -1'dir, kalanlar sırasıyla eşleşir. Sesi olan bir iz parçada yoksa hata.
    /// </summary>
    private static async Task<int[]> SesleriEslestirAsync(Video v, KesimPlani p, Video c, CancellationToken iptal)
    {
        var n = v.Sesler.Count;
        if (c.Sesler.Count == n)
        {
            return Enumerable.Range(0, n).ToArray();
        }

        var var = new List<(bool Kesin, bool Belki)>();
        for (var i = 0; i < n; i++)
        {
            var.Add(await SesPaketiVarAsync(v, p, i, iptal).ConfigureAwait(false));
        }

        foreach (var sec in new Func<(bool Kesin, bool Belki), bool>[] { x => x.Kesin, x => x.Belki })
        {
            if (var.Count(sec) == c.Sesler.Count)
            {
                var sira = 0;
                return var.Select(x => sec(x) ? sira++ : -1).ToArray();
            }
        }

        throw new DogrulamaHatasi("Ses izi sayısı aslından farklı (" + c.Sesler.Count.ToString(CultureInfo.InvariantCulture) + " / " + n.ToString(CultureInfo.InvariantCulture) + ").");
    }

    /// <summary>Aslında, parçanın aralığında bu izin ses paketi var mı (Kesin: görünen aralıkta; Belki: baştaki gizli payla birlikte).</summary>
    private static async Task<(bool Kesin, bool Belki)> SesPaketiVarAsync(Video v, KesimPlani p, int iz, CancellationToken iptal)
    {
        var bas = v.Tb.Saniye(p.BasDamga);
        var gizli = v.Tb.Saniye(p.AnahtarDamga) - 0.3;
        var son = KesimSonu(v, p);
        var l = await Inceleme.PaketlerAsync(v, Math.Max(0, v.Saniye(p.AnahtarDamga) - 1), p.SonaKadar ? double.PositiveInfinity : v.Saniye(p.GercekSon) + 1, iptal, akis: iz).ConfigureAwait(false);
        var z = l.Select(x => v.Sesler[iz].Tb.Saniye(x.Pts)).ToList();
        return (z.Any(t => t >= bas && t < son - 0.05), z.Any(t => t >= gizli && t < son + 0.05));
    }

    /// <summary>
    /// Kullanıcının işaretlediği aralıktaki her kare parçada mı (kesim planından bağımsız). Kopyalanan paketler aslında ardışıktır
    /// (çözme sırası): dışarıda kalan hiçbir paketin karesi işaretlenen aralıkta olmamalı.
    /// </summary>
    internal static void IstenenlerVarMi(List<Paket> kaynak, int sira, int sayi, KesimPlani p) =>
        IstenenlerVarMi(kaynak, Enumerable.Range(sira, sayi).ToArray(), p);

    /// <summary><paramref name="yerler"/>: kaydedilen her paketin aslındaki sırası (artan).</summary>
    internal static void IstenenlerVarMi(List<Paket> kaynak, IReadOnlyList<int> yerler, KesimPlani p)
    {
        var icinde = new bool[kaynak.Count];
        foreach (var y in yerler)
        {
            icinde[y] = true;
        }

        var ilk = yerler.Count > 0 ? yerler[0] : kaynak.Count;
        for (var i = 0; i < kaynak.Count; i++)
        {
            if (!icinde[i] && kaynak[i].Pts >= p.BasDamga && kaynak[i].Pts < p.BitDamga)
            {
                throw new DogrulamaHatasi(i < ilk ? "Parçanın başındaki kareler eksik." : "Parçanın sonundaki kareler eksik.");
            }
        }
    }

    /// <summary>Parçanın kesildiği yer (saniye, aslının damgalarıyla); sona kadar giden parçada sonsuz.</summary>
    private static double KesimSonu(Video v, KesimPlani p) =>
        p.SonaKadar || p.SureUs is null ? double.PositiveInfinity : v.Tb.Saniye(p.BasDamga) + (p.BitisUs ?? p.SureUs.Value) / 1e6;

    /// <summary>İki zaman payın içinde aynıysa aralarındaki fark, değilse null (bkz. <see cref="Karsilastir"/>).</summary>
    private static double? Yakin(double a, double b, double tol)
    {
        var f = Math.Abs(a - b);
        return f <= tol ? f : null;
    }

    /// <summary>Ses paketlerinin zamanındaki pay: başlangıç işaretli kapta damgalar örnek kesinliğindedir; öbür kaplar milisaniyeye ya da 90 kHz'e yuvarlar.</summary>
    private static double SesTol(Video v, ZamanTabani ctb, ZamanTabani ktb)
    {
        var birim = Math.Max(ctb.Saniye(1), ktb.Saniye(1));
        return v.TamBaslangic ? Math.Max(2e-6, 1.5 * birim) : Math.Max(0.003, 3 * birim);
    }

    /// <summary>Kaydedilen her paketin zamanı, aslındaki karşılığının zamanıyla aynı kaydırmayla mı.</summary>
    internal static void ZamanlariKarsilastir(List<Paket> cikti, ZamanTabani ciktiTb, List<Paket> kaynak, int sira, ZamanTabani kaynakTb, double kayma, double tol, string neyin) =>
        ZamanlariKarsilastir(cikti, ciktiTb, kaynak, Enumerable.Range(sira, cikti.Count).ToArray(), kaynakTb, kayma, tol, neyin);

    /// <summary><paramref name="yerler"/>: kaydedilen her paketin aslındaki sırası.</summary>
    internal static void ZamanlariKarsilastir(List<Paket> cikti, ZamanTabani ciktiTb, List<Paket> kaynak, IReadOnlyList<int> yerler, ZamanTabani kaynakTb, double kayma, double tol, string neyin)
    {
        for (var i = 0; i < cikti.Count; i++)
        {
            if (Math.Abs(ciktiTb.Saniye(cikti[i].Pts) + kayma - kaynakTb.Saniye(kaynak[yerler[i]].Pts)) > tol)
            {
                throw new DogrulamaHatasi("Kaydedilen " + neyin + " zamanları aslındakilerle uyuşmuyor.");
            }
        }
    }

    /// <summary>
    /// Sesin hizası (görüntüyle aynı kaydırma), başı (ilk görünen karede ses var) ve sonu (kesim noktasına kadar sürüyor).
    /// Aslında zaten ses olmayan yer (geç başlayan, erken biten ya da boşluklu iz) eksik sayılmaz.
    /// </summary>
    internal static void SesiDenetle(Video v, KesimPlani p, int iz, ZamanTabani ctb, List<Paket> cs, List<Paket> ks, int sira, double kayma, double ilkGoruntu, string ne)
    {
        var ktb = v.Sesler[iz].Tb;
        var tol = SesTol(v, ctb, ktb);
        ZamanlariKarsilastir(cs, ctb, ks, sira, ktb, kayma, tol, "sesin (" + (iz + 1).ToString(CultureInfo.InvariantCulture) + ". iz)");

        double Asil(int i) => ktb.Saniye(ks[i].Pts);
        var gorunen = kayma + (v.TamBaslangic ? 0 : ilkGoruntu); // parçada görünen ilk karenin aslındaki zamanı
        if (sira > 0 && Asil(sira) > gorunen + (v.TamBaslangic ? tol : 0.1) && Asil(sira) - Asil(sira - 1) < 0.3)
        {
            throw new DogrulamaHatasi("Kaydedilen " + ne + " parçanın başında eksik.");
        }

        var sonraki = sira + cs.Count;
        var son = KesimSonu(v, p);
        if (sonraki < ks.Count && Asil(sonraki) < son - 0.05)
        {
            throw new DogrulamaHatasi("Kaydedilen " + ne + " parçanın sonuna kadar gitmiyor.");
        }

        // Parça görünen son karenin bitişinde biter: ondan sonra başlayan ses paketi olmamalı (son paket en çok kendi boyu kadar taşar).
        if (p.BitisUs is not null && !double.IsInfinity(son) && cs.Count > 0 && Asil(sonraki - 1) > son + Math.Max(tol, 0.003))
        {
            throw new DogrulamaHatasi("Kaydedilen " + ne + " parçanın sonundan sonra da sürüyor.");
        }
    }

    /// <summary>Sıkıştırılmamış sesin bütün örnekleri aslıyla, doğru yerinde ve birebir aynı mı.</summary>
    private static async Task PcmKarsilastirAsync(Video v, KesimPlani p, string cikti, Video c, int iz, int yeri, double kayma, string ne, CancellationToken iptal)
    {
        var kanal = Math.Max(1, v.Sesler[iz].Kanal);
        var hz = v.Sesler[iz].Hz > 0 ? v.Sesler[iz].Hz : 48000;
        // Çıktının ilk örneğinin aslındaki yeri. Kabın yuvarlaması kadar (MOV/MP4'te 2 örnek, öbürlerinde 3 ms) pay bırakılır.
        var pay = v.TamBaslangic ? 2 : (int)Math.Ceiling(hz * 0.003);
        var ilkSes = c.Sesler[yeri].Baslangic + kayma;
        var yer = ilkSes - v.BaslangicUs / 1e6 - (double)pay / hz;
        var konum = Math.Max(0, yer - 1);
        var basi = konum > 0 ? new[] { "-ss", Arguman.Mikro((long)(konum * 1e6)) } : Array.Empty<string>();
        konum = konum > 0 ? (long)(konum * 1e6) / 1e6 : 0;
        var kesit = "atrim=start=" + Arguman.Mikro((long)Math.Round(Math.Max(0, yer - konum) * 1e6)) + ":duration=" + Arguman.Mikro((long)((c.Sure + 2) * 1e6));
        string[] Arg(string[] onceki, string yol, int sira, string[] suzgec) => new[] { "-hide_banner", "-nostdin", "-v", "error" }.Concat(onceki)
            .Concat(new[] { "-i", yol, "-map", "0:a:" + sira.ToString(CultureInfo.InvariantCulture) }).Concat(suzgec).Concat(new[] { "-c:a", "pcm_f32le", "-f", "f32le", "-" }).ToArray();

        var k = new OrnekKarsilastirici(kanal * 4, 2 * pay);
        SurecSonucu? asil = null;
        var kayit = await Surec.CalistirAsync(Motor.Ffmpeg, Arg(Array.Empty<string>(), cikti, yeri, Array.Empty<string>()), iptal, ikili: async a =>
        {
            asil = await Surec.CalistirAsync(Motor.Ffmpeg, Arg(basi, v.Yol, iz, new[] { "-af", kesit }), iptal, ikili: b => k.CalistirAsync(a, b, iptal)).ConfigureAwait(false);
        }).ConfigureAwait(false);
        iptal.ThrowIfCancellationRequested();
        if (kayit.Kod != 0 || asil is null || asil.Kod != 0)
        {
            // Okunamayan ses "aynı" sayılmaz: doğrulama yapılamadı.
            Gunluk.Yaz("Ses örnekleri okunamadı: " + kayit.Hata + " " + asil?.Hata);
            throw new DogrulamaHatasi("Kaydedilen " + ne + " okunamadı.");
        }

        if (!k.Ayni)
        {
            throw new DogrulamaHatasi("Kaydedilen " + ne + " aslıyla örnek örnek aynı değil.");
        }

        // Baş ve son: aslında ses varken parçada olmayan yer kalmamalı (paket boyu kadar pay: 0,15 sn).
        if (ilkSes > v.Tb.Saniye(p.GercekBas) + 0.15 && (await Inceleme.PaketlerAsync(v, Math.Max(0, v.Saniye(p.GercekBas) - 1), v.Saniye(p.GercekBas) + 0.1, iptal, akis: iz).ConfigureAwait(false))
            .Any(x => v.Sesler[iz].Tb.Saniye(x.Pts) >= v.Tb.Saniye(p.GercekBas) && v.Sesler[iz].Tb.Saniye(x.Pts) < ilkSes - 0.05))
        {
            throw new DogrulamaHatasi("Kaydedilen " + ne + " parçanın başında eksik.");
        }

        if (k.AsilSurdu && ilkSes + (double)k.Kare / hz < KesimSonu(v, p) - 0.15)
        {
            throw new DogrulamaHatasi("Kaydedilen " + ne + " parçanın sonuna kadar gitmiyor.");
        }
    }

    private static async Task<(int Sayi, long IlkPts, int Sira, List<Paket> Kaynak, int[] Yerler)> AraliktaKarsilastirAsync(Video v, KesimPlani p, List<Paket> cikti, double bit, int akis, string ne, CancellationToken iptal, bool sonaKadar = false, Func<Paket, double?>? yakinlik = null)
    {
        if (cikti.Count == 0)
        {
            throw new DogrulamaHatasi("Kaydedilen dosyada " + ne + " yok.");
        }

        var bas = v.Saniye(p.AnahtarDamga);
        DogrulamaHatasi? son = null;
        foreach (var geri in new[] { 3.0, 15.0, 65.0, double.PositiveInfinity })
        {
            var kaynak = await Inceleme.PaketlerAsync(v, double.IsInfinity(geri) ? 0 : bas - geri, bit, iptal, ozetli: true, akis: akis).ConfigureAwait(false);
            try
            {
                // Görüntüde kesim, başlangıç anahtar karesinden önce gösterilen anahtar olmayan kareleri bırakır (açık GOP; Kesim).
                var (sayi, ilkPts, sira, yerler) = Karsilastir(cikti, kaynak, ne, sonaKadar, akis < 0 ? p.AnahtarDamga : null, yakinlik);
                return (sayi, ilkPts, sira, kaynak, yerler);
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

    /// <summary>
    /// Kaydedilen paketler aslındaki ardışık paketlerle bayt bayt aynı mı: (paket sayısı, ilk paketin damgası, aslındaki sırası, her paketin
    /// aslındaki sırası). <paramref name="oncesiBirakilan"/> verilirse ilk paketten sonra gelen, damgası bundan küçük anahtar olmayan
    /// paketler aslında atlanır: kesim onları bırakır (açık GOP'ta başlangıçtan önce gösterilen kareler; hepsi, istisnasız).
    /// <paramref name="yakinlik"/>: aslındaki bir paketin, parçanın ilk paketinin beklenen yerine uzaklığı (beklenen yerde değilse null).
    /// Birbirinin aynısı paketlerde (sessiz ses, hiç değişmeyen görüntü) dizi aslında birden çok yerde bulunur: önce beklenen yerdekiler
    /// (en yakından başlayarak), sonra kalanlar denenir. Bu yalnızca aynı baytların hangi yerinin sayılacağını seçer: baytları ya da
    /// sırası aslından farklı bir parça yine hiçbir yerde bulunamaz; zamanları sonradan ayrıca denetlenir.
    /// </summary>
    internal static (int Sayi, long IlkPts, int Sira, int[] Yerler) Karsilastir(List<Paket> cikti, List<Paket> kaynak, string ne, bool sonaKadar = false, long? oncesiBirakilan = null,
        Func<Paket, double?>? yakinlik = null)
    {
        if (cikti.Count == 0)
        {
            throw new DogrulamaHatasi("Kaydedilen dosyada " + ne + " paketi yok.");
        }

        var ilk = cikti[0].Ozet;
        var adaylar = new List<int>();
        for (var j = 0; j + cikti.Count <= kaynak.Count; j++)
        {
            if (kaynak[j].Ozet == ilk)
            {
                adaylar.Add(j);
            }
        }

        if (yakinlik is not null && adaylar.Count > 1)
        {
            var yakin = adaylar.Select(j => (Yer: j, Uzaklik: yakinlik(kaynak[j]))).Where(x => x.Uzaklik is not null)
                .OrderBy(x => x.Uzaklik!.Value).ThenBy(x => x.Yer).Select(x => x.Yer).ToList();
            if (yakin.Count > 0)
            {
                var once = new HashSet<int>(yakin);
                adaylar = yakin.Concat(adaylar.Where(j => !once.Contains(j))).ToList();
            }
        }

        var sonaGitmeyen = false;
        foreach (var j in adaylar)
        {
            var yerler = Eslestir(cikti, kaynak, j, oncesiBirakilan);
            if (yerler is null)
            {
                continue;
            }

            if (sonaKadar && yerler[yerler.Length - 1] != kaynak.Count - 1)
            {
                sonaGitmeyen = true; // aynı baytlar videonun sonunda da olabilir (sessiz ses): öbür yerlere de bakılır
                continue;
            }

            return (cikti.Count, kaynak[j].Pts, j, yerler);
        }

        throw new DogrulamaHatasi(sonaGitmeyen ? "Kaydedilen " + ne + " videonun sonuna kadar gitmiyor." : "Kaydedilen " + ne + " paketleri aslıyla bayt bayt aynı değil.");
    }

    /// <summary>Çıktının paketleri aslında j'den başlayarak sırayla (bırakılması gerekenler atlanarak) bulunuyorsa yerleri; yoksa null.</summary>
    private static int[]? Eslestir(List<Paket> cikti, List<Paket> kaynak, int j, long? oncesiBirakilan)
    {
        bool Birakilir(Paket x) => oncesiBirakilan is long sinir && !x.Anahtar && x.Pts < sinir;
        var yerler = new int[cikti.Count];
        var k = j;
        for (var i = 0; i < cikti.Count; i++)
        {
            if (i > 0)
            {
                k++;
                while (k < kaynak.Count && Birakilir(kaynak[k]))
                {
                    k++;
                }
            }

            if (k >= kaynak.Count || cikti[i].Ozet != kaynak[k].Ozet)
            {
                return null;
            }

            yerler[i] = k;
        }

        return yerler;
    }

    /// <summary>Motorun gösterdiği ilk karenin zamanı (saniye, dosyadaki zamanıyla); okunamazsa null.</summary>
    private static async Task<double?> IlkKareZamaniAsync(string yol, CancellationToken iptal)
    {
        var (zaman, kod) = await Inceleme.IlkKareSatiriAsync(new[]
        {
            "-hide_banner", "-nostdin", "-v", "error", "-copyts", "-i", yol, "-map", "0:V:0", "-frames:v", "1",
            "-fps_mode", "passthrough", "-f", "framemd5", "-",
        }, iptal).ConfigureAwait(false);
        return kod == 0 ? zaman : null;
    }

    /// <summary>
    /// Çözme denetimi: son null ise dosyanın tamamı, false ise ilk 3 saniye, true ise son 3 saniye. <paramref name="izler"/>: çözülecek
    /// izlerin "-map" seçimleri (motorun çözebildikleri).
    /// </summary>
    private static async Task HatasizCozAsync(string yol, bool? son, IReadOnlyList<string> izler, CancellationToken iptal)
    {
        var arg = new List<string> { "-hide_banner", "-nostdin", "-v", "error" };
        arg.AddRange(son == true ? new[] { "-sseof", "-3" } : Array.Empty<string>());
        arg.AddRange(new[] { "-i", yol });
        arg.AddRange(izler);
        if (son == false)
        {
            arg.AddRange(new[] { "-t", "3" });
        }

        // Kareler dosyanın kendi zaman tabanıyla sayılır (yoksa yuvarlanan damgalar hata gibi görünür).
        arg.AddRange(new[] { "-enc_time_base", "demux", "-f", "null", "-" });
        var r = await Surec.CalistirAsync(Motor.Ffmpeg, arg, iptal).ConfigureAwait(false);
        iptal.ThrowIfCancellationRequested();
        if (r.Kod != 0 || r.Hata.Split('\n').Any(x => x.Trim().Length > 0 && !x.StartsWith("[null @", StringComparison.Ordinal) && !ZararsizUyari(x)))
        {
            Gunluk.Yaz("Çözme denetimi: " + r.Hata);
            throw new DogrulamaHatasi((son is null ? "Kaydedilen dosya" : son.Value ? "Sondaki kareler" : "Baştaki kareler") + " hatasız çözülemedi.");
        }
    }

    /// <summary>
    /// Kareleri doğru çözülen dosyada da çıkan uyarı: açık GOP'ta (H.264) anahtar kareden çözmeye başlayınca, o karenin bırakmak istediği
    /// önceki kare zaten yoktur ("mmco: unref short failure"). Başlangıçtan ve her konuma gidişte görülür; görüntüyü etkilemez.
    /// </summary>
    internal static bool ZararsizUyari(string satir) => satir.IndexOf("mmco: unref short failure", StringComparison.Ordinal) >= 0;
}

/// <summary>
/// İki ham ses akışını (aynı kare boyu) baştan sona karşılaştırır: a'nın bütün kareleri b'de, en çok <c>pay</c> kare ileride, kesintisiz
/// ve birebir bulunmalı. Kayma baştan bilinmez (kaplar zamanı yuvarlar): olası bütün kaymalar birlikte denenir, tutmayan elenir.
/// </summary>
internal sealed class OrnekKarsilastirici
{
    private const int Blok = 16384;
    private const int EnAzSurme = 4800; // bundan kısa kalan (0,1 sn) "sürüyordu" sayılmaz
    private readonly int _kareBoyu;
    private readonly int _pay;
    private readonly List<int> _adaylar;

    public OrnekKarsilastirici(int kareBoyu, int pay)
    {
        _kareBoyu = kareBoyu;
        _pay = pay;
        _adaylar = Enumerable.Range(0, pay + 1).ToList();
    }

    /// <summary>a'nın karşılaştırılan kare sayısı.</summary>
    public long Kare { get; private set; }

    public bool Ayni => _adaylar.Count > 0;

    /// <summary>a bittikten sonra b'de daha ses vardı.</summary>
    public bool AsilSurdu { get; private set; }

    public async Task CalistirAsync(Stream a, Stream b, CancellationToken iptal)
    {
        var blokBayt = Blok * _kareBoyu;
        var payBayt = _pay * _kareBoyu;
        var ta = new byte[blokBayt];
        var tb = new byte[blokBayt + payBayt];
        var dolu = await DoldurAsync(b, tb, 0, iptal).ConfigureAwait(false); // b'nin a ile aynı yerden başlayan penceresi (pay kadar uzun)
        while (_adaylar.Count > 0)
        {
            var n = await DoldurAsync(a, ta, 0, iptal).ConfigureAwait(false);
            n -= n % _kareBoyu;
            if (n == 0)
            {
                AsilSurdu = dolu > payBayt + EnAzSurme * _kareBoyu;
                return;
            }

            // Sessizlik her kaymada tutar: aday elenmez, zaman da harcanmaz.
            if (_adaylar.Count == 1 || dolu < n + payBayt || !Sifir(ta, n) || !Sifir(tb, n + payBayt))
            {
                var m = n;
                _adaylar.RemoveAll(k => !Esit(ta, tb, k * _kareBoyu, m, dolu));
            }

            Kare += n / _kareBoyu;
            var kalan = Math.Max(0, dolu - n);
            Buffer.BlockCopy(tb, dolu - kalan, tb, 0, kalan);
            dolu = await DoldurAsync(b, tb, kalan, iptal).ConfigureAwait(false);
            if (n < blokBayt)
            {
                AsilSurdu = dolu > payBayt + EnAzSurme * _kareBoyu;
                return;
            }
        }
    }

    private static bool Esit(byte[] a, byte[] b, int kayma, int n, int dolu)
    {
        if (kayma + n > dolu)
        {
            return false;
        }

        for (var i = 0; i < n; i++)
        {
            if (a[i] != b[i + kayma])
            {
                return false;
            }
        }

        return true;
    }

    private static bool Sifir(byte[] t, int n)
    {
        for (var i = 0; i < n; i++)
        {
            if (t[i] != 0)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Tamponu dolana ya da akış bitene kadar okur; dolu bayt sayısını döndürür.</summary>
    private static async Task<int> DoldurAsync(Stream s, byte[] t, int dolu, CancellationToken iptal)
    {
        while (dolu < t.Length)
        {
            var r = await s.ReadAsync(t, dolu, t.Length - dolu, iptal).ConfigureAwait(false);
            if (r <= 0)
            {
                break;
            }

            dolu += r;
        }

        return dolu;
    }
}

internal sealed class DogrulamaHatasi : Exception
{
    public DogrulamaHatasi(string mesaj)
        : base(mesaj)
    {
    }
}
