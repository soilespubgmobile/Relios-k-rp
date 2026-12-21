namespace ReliosKirp.Cekirdek;

internal sealed class SesIzi
{
    public int Sira { get; set; }

    public string Kodek { get; set; } = "";

    public int Kanal { get; set; }

    public int Hz { get; set; }

    public string? Profil { get; set; }

    /// <summary>İzin adı (seçim kutusunda gösterilir): başlık etiketi; MOV / MP4'te iz adı ("name").</summary>
    public string? Ad { get; set; }

    /// <summary>
    /// MOV / MP4'te izin adı ("name" etiketi; OBS'nin "Masaüstü", "Mikrofon" adları). Motor bu adı okurken "name", yazarken "title" diye
    /// bekler: olduğu gibi kopyalanınca parçada kayboluyordu. Başlığı ("title") zaten olan izde null (o kendiliğinden kopyalanır).
    /// </summary>
    public string? TasinacakAd { get; set; }

    /// <summary>Çözülen örneklerin biçimi (s16, s32, flt…): sıkıştırılmamış sesin kaç bitle saklanabileceğini belirler.</summary>
    public string? OrnekBicimi { get; set; }

    /// <summary>İzin ilk örneğinin zamanı (saniye, dosyadaki zamanıyla).</summary>
    public double Baslangic { get; set; }

    /// <summary>Ses paketlerinin damgalarının zaman tabanı.</summary>
    public ZamanTabani Tb { get; set; }

    /// <summary>Sıkıştırılmamış ses: paketleri kap yeniden bölebilir, o yüzden örnekleri karşılaştırılır.</summary>
    public bool Pcm => Kodek.StartsWith("pcm_", StringComparison.Ordinal);
}

internal sealed class Bolum
{
    public double Bas { get; set; }

    public string Ad { get; set; } = "";
}

/// <summary>Paket (sıkıştırılmış kare): çözme sırasında; damgalar akışın zaman tabanında.</summary>
internal readonly struct Paket
{
    public Paket(long pts, long dts, bool anahtar, string? ozet = null)
    {
        Pts = pts;
        Dts = dts;
        Anahtar = anahtar;
        Ozet = ozet;
    }

    public long Pts { get; }

    public long Dts { get; }

    public bool Anahtar { get; }

    /// <summary>Paket verisinin MD5'i (yalnızca doğrulamada okunur).</summary>
    public string? Ozet { get; }
}

/// <summary>Açılan videonun bilgileri (motorun okuduğu).</summary>
internal sealed class Video
{
    public string Yol { get; set; } = "";

    public long Boyut { get; set; }

    /// <summary>Motorun kap adları (ör. "mov,mp4,m4a,3gp,3g2,mj2", "matroska,webm").</summary>
    public string KapAdi { get; set; } = "";

    /// <summary>Dosyanın başlangıç zamanı (mikrosaniye; çoğunlukla 0). Motorun konum parametreleri buna göredir.</summary>
    public long BaslangicUs { get; set; }

    public double Sure { get; set; }

    public string Kodek { get; set; } = "";

    public string? Profil { get; set; }

    public int Genislik { get; set; }

    public int Yukseklik { get; set; }

    /// <summary>Ekranda görünen boyut (döndürme ve en-boy oranı uygulanmış).</summary>
    public int GorunenGenislik { get; set; }

    public int GorunenYukseklik { get; set; }

    public double KareHizi { get; set; }

    /// <summary>Çözücünün kareleri kaç kare gecikmeyle verdiği (motorun "has_b_frames" değeri; B-karesiz videoda 0).</summary>
    public int Gecikme { get; set; }

    /// <summary>Kareler gösterim sırasından farklı sırada mı kodlanmış (B-kare).</summary>
    public bool BKareli => Gecikme > 0;

    public int Donus { get; set; }

    public ZamanTabani Tb { get; set; }

    /// <summary>Görüntünün ilk karesinin damgası.</summary>
    public long IlkDamga { get; set; }

    /// <summary>Görüntünün son karesinin bitişi (damga, hariç).</summary>
    public long SonDamga { get; set; }

    public List<SesIzi> Sesler { get; } = new();

    public int AltyaziSayisi { get; set; }

    public List<Bolum> Bolumler { get; } = new();

    /// <summary>Görüntü izinin MOV / MP4'teki adı (bkz. <see cref="SesIzi.TasinacakAd"/>); yoksa null.</summary>
    public string? TasinacakAd { get; set; }

    /// <summary>Görüntü izindeki zaman kodu etiketi ("01:00:00:00"; kamera ve kurgu kayıtları); yoksa null.</summary>
    public string? ZamanKodu { get; set; }

    /// <summary>Dosyanın genel etiketlerindeki zaman kodu; yoksa null.</summary>
    public string? GenelZamanKodu { get; set; }

    public bool Mov => KapAdi.Split(',').Any(k => k is "mov" or "mp4");

    /// <summary>Başlangıç işareti (edit list) yazılabilen kap: başlangıç tam işaretlenen kareden olur.</summary>
    public bool TamBaslangic => Mov;

    /// <summary>Dizinsiz kap (konuma tam gidilemez; motor güvenli payla daha önceden başlar).</summary>
    public bool Dizinsiz => KapAdi.Split(',').Any(k => k is "mpegts" or "mpegtsraw" or "mpeg" or "mpegvideo" or "flv" or "h264" or "hevc" or "m4v" or "obu" or "ivf");

    /// <summary>
    /// Gösterim damgası eksik paketler (MPEG-PS'de bazı karelerin başlığında damga yazmaz) çevresindeki paketlerden doldurulur.
    /// AVI'de hiçbir pakette gösterim damgası yoktur ve doldurma yanlış sonuç verir (her kare bir kare kayar): orada yapılmaz.
    /// </summary>
    public bool EksikDamgaDoldur => !KapAdi.Split(',').Any(k => k is "avi");

    /// <summary>
    /// Paketlerde gösterim damgası yok ve kareler gösterim sırasından farklı sırada (B-kareli AVI): bir paketin hangi anda gösterildiği
    /// ancak çözülerek bulunur (<see cref="Inceleme.GosterimZamanlariAsync"/>).
    /// </summary>
    public bool GosterimSirasiCozulerek => !EksikDamgaDoldur && BKareli;

    /// <summary>
    /// B-kareli AVI'de çözücünün kareye verdiği zaman (motorun konuma gidip kare seçtiği zaman), karenin gösterim sırasındaki yerinden
    /// <see cref="Gecikme"/> kare ileridedir (AVI'de her kare bir damga). Program kareleri gösterim sırasıyla numaralar: motora konum
    /// verirken bu kadar eklenir. Öbür videolarda 0.
    /// </summary>
    public long GosterimKaymasi => GosterimSirasiCozulerek ? Gecikme : 0;

    /// <summary>Bu videonun (ve kesilen parçasının) okunmasında motora verilen girdi ayarı.</summary>
    public string[] GirdiAyari => EksikDamgaDoldur ? new[] { "-fflags", "+genpts" } : Array.Empty<string>();

    public double Saniye(long damga) => Tb.Saniye(damga - IlkDamga);

    public long Damga(double saniye) => IlkDamga + Tb.DamgaYakin(saniye);
}

/// <summary>Video okuma: genel bilgiler (hızlı) ve istenen aralıktaki paketler (konuma giderek; bütün dosya okunmaz).</summary>
internal static class Inceleme
{
    public static async Task<Video> AcAsync(string yol, CancellationToken iptal)
    {
        if (!File.Exists(yol))
        {
            throw new VideoHatasi("Dosya bulunamadı.");
        }

        var r = await Surec.CalistirAsync(Motor.Ffprobe, new[]
        {
            "-v", "error", "-show_format", "-show_streams", "-show_chapters", "-of", "json", yol,
        }, iptal).ConfigureAwait(false);
        iptal.ThrowIfCancellationRequested();
        if (r.Kod != 0 || string.IsNullOrWhiteSpace(r.Cikti))
        {
            throw new VideoHatasi(Hatalar.Okuma(r.Hata));
        }

        object? j;
        try
        {
            j = Json.Oku(r.Cikti);
        }
        catch (FormatException)
        {
            throw new VideoHatasi("Video okunamadı (bilgiler anlaşılamadı).");
        }

        var v = new Video { Yol = yol, Boyut = new FileInfo(yol).Length };
        var format = Json.Nesne(j, "format");
        v.KapAdi = Json.Yazi(format, "format_name") ?? "";
        v.BaslangicUs = (long)Math.Round((Json.Sayi(format, "start_time") ?? 0) * 1_000_000);
        v.Sure = Json.Sayi(format, "duration") ?? 0;

        Dictionary<string, object?>? goruntu = null;
        var sesSira = 0;
        foreach (var o in Json.Liste(j, "streams"))
        {
            var tur = Json.Yazi(o, "codec_type");
            if (tur == "video")
            {
                var kapak = Json.Tam(Json.Nesne(o, "disposition"), "attached_pic") == 1;
                if (!kapak && goruntu is null)
                {
                    goruntu = o as Dictionary<string, object?>;
                }
            }
            else if (tur == "audio")
            {
                var etiket = Json.Nesne(o, "tags");
                v.Sesler.Add(new SesIzi
                {
                    Sira = sesSira++,
                    Kodek = Json.Yazi(o, "codec_name") ?? "?",
                    Kanal = (int)(Json.Tam(o, "channels") ?? 0),
                    Hz = (int)(Json.Tam(o, "sample_rate") ?? 0),
                    Profil = Json.Yazi(o, "profile"),
                    Ad = Bos(Json.Yazi(etiket, "title")) ?? Bos(Json.Yazi(etiket, "name")),
                    TasinacakAd = Bos(Json.Yazi(etiket, "title")) is null ? Bos(Json.Yazi(etiket, "name")) : null,
                    OrnekBicimi = Json.Yazi(o, "sample_fmt"),
                    Baslangic = Json.Sayi(o, "start_time") ?? 0,
                    Tb = ZamanTabaniOku(Json.Yazi(o, "time_base")) ?? new ZamanTabani(1, 1_000_000),
                });
            }
            else if (tur == "subtitle")
            {
                v.AltyaziSayisi++;
            }
        }

        if (goruntu is null)
        {
            throw new VideoHatasi(v.Sesler.Count > 0 ? "Bu dosyada görüntü yok (yalnızca ses)." : "Bu dosyada görüntü yok.");
        }

        v.Kodek = Json.Yazi(goruntu, "codec_name") ?? "?";
        v.Profil = Json.Yazi(goruntu, "profile");
        var goruntuEtiket = Json.Nesne(goruntu, "tags");
        v.TasinacakAd = Bos(Json.Yazi(goruntuEtiket, "title")) is null ? Bos(Json.Yazi(goruntuEtiket, "name")) : null;
        v.ZamanKodu = Bos(Json.Yazi(goruntuEtiket, "timecode"));
        v.GenelZamanKodu = Bos(Json.Yazi(Json.Nesne(format, "tags"), "timecode"));
        v.Genislik = (int)(Json.Tam(goruntu, "width") ?? 0);
        v.Yukseklik = (int)(Json.Tam(goruntu, "height") ?? 0);
        v.KareHizi = Oran(Json.Yazi(goruntu, "avg_frame_rate")) ?? Oran(Json.Yazi(goruntu, "r_frame_rate")) ?? 0;
        v.Gecikme = (int)Math.Max(0, Math.Min(16, Json.Tam(goruntu, "has_b_frames") ?? 0));
        v.Tb = ZamanTabaniOku(Json.Yazi(goruntu, "time_base") ?? "1/1000") ?? throw new VideoHatasi("Video okunamadı (zaman tabanı geçersiz).");
        v.Donus = Donus(goruntu);
        var sar = Oran(Json.Yazi(goruntu, "sample_aspect_ratio")) ?? 1;
        if (sar <= 0 || double.IsNaN(sar))
        {
            sar = 1;
        }

        var gw = (int)Math.Round(v.Genislik * sar);
        var gh = v.Yukseklik;
        if (Math.Abs(v.Donus) % 180 == 90)
        {
            (gw, gh) = (gh, gw);
        }

        v.GorunenGenislik = Math.Max(1, gw);
        v.GorunenYukseklik = Math.Max(1, gh);

        var ilk = Json.Sayi(goruntu, "start_time");
        v.IlkDamga = ilk is null ? 0 : v.Tb.DamgaYakin(ilk.Value);
        var vs = Json.Sayi(goruntu, "duration");
        var sure = vs is > 0 ? vs.Value : v.Sure - ((ilk ?? 0) - v.BaslangicUs / 1e6);
        v.SonDamga = v.IlkDamga + v.Tb.DamgaYakin(Math.Max(0, sure));

        foreach (var c in Json.Liste(j, "chapters"))
        {
            v.Bolumler.Add(new Bolum
            {
                Bas = (Json.Sayi(c, "start_time") ?? 0) - (ilk ?? 0),
                Ad = Json.Yazi(Json.Nesne(c, "tags"), "title") ?? "",
            });
        }

        if (v.Genislik <= 0 || v.Yukseklik <= 0)
        {
            throw new VideoHatasi("Video okunamadı (görüntü boyutu yok).");
        }

        if (v.KapAdi.Split(',').Any(k => k is "avi") && v.Kodek == "mpeg4" && v.BKareli && await PaketliBKareAsync(yol, iptal).ConfigureAwait(false))
        {
            throw new VideoHatasi("Bu video eski bir XviD / DivX biçiminde (B-kareler paketlenmiş). Relios Kırp bu biçimi kayıpsız kesemiyor.");
        }

        return v;
    }

    /// <summary>
    /// AVI'deki MPEG-4 görüntüsünde B-kareler "paketlenmiş" mi (eski XviD / DivX: bir pakette iki kare, ardından boş bir yer tutucu).
    /// Paket sınırı kare sınırı olmadığı için böyle bir video paket paket kopyalanarak doğru kesilemez (parçalar çözülemiyordu). İşaret,
    /// motorun çözücüsünün de baktığı kullanıcı verisi: "DivX503b1393p" ya da "DivX5Build1234p" (sondaki p).
    /// </summary>
    private static async Task<bool> PaketliBKareAsync(string yol, CancellationToken iptal)
    {
        var veri = new List<byte>();
        var r = await Surec.CalistirAsync(Motor.Ffprobe, new[]
        {
            "-v", "error", "-select_streams", "V:0", "-read_intervals", "%+#3", "-show_streams", "-show_packets", "-show_data", "-of", "default", yol,
        }, iptal, s => VeriSatiri(s, veri), ciktiTopla: false).ConfigureAwait(false);
        iptal.ThrowIfCancellationRequested();
        return r.Kod == 0 && PaketliIsareti(veri);
    }

    /// <summary>Motorun onaltılık döküm satırı ("00000000: 0000 01b0 …  ....."): 10 karakterlik başlıktan sonraki 41 karakter.</summary>
    internal static void VeriSatiri(string s, List<byte> veri)
    {
        if (s.Length <= 10 || s[8] != ':' || s[9] != ' ' || !s.Take(8).All(Uri.IsHexDigit))
        {
            return;
        }

        var alan = s.Substring(10, Math.Min(41, s.Length - 10)).Replace(" ", "");
        for (var i = 0; i + 1 < alan.Length; i += 2)
        {
            if (byte.TryParse(alan.Substring(i, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var b))
            {
                veri.Add(b);
            }
        }
    }

    /// <summary>"DivX&lt;sürüm&gt;b&lt;yapı&gt;p" ya da "DivX&lt;sürüm&gt;Build&lt;yapı&gt;p" var mı (motorun çözücüsündeki denetimin aynısı).</summary>
    internal static bool PaketliIsareti(IReadOnlyList<byte> veri)
    {
        var m = new string(veri.Select(b => (char)b).ToArray());
        for (var i = m.IndexOf("DivX", StringComparison.Ordinal); i >= 0; i = m.IndexOf("DivX", i + 1, StringComparison.Ordinal))
        {
            var j = i + 4;
            if (!Rakamlar(m, ref j))
            {
                continue;
            }

            if (string.CompareOrdinal(m, j, "Build", 0, 5) == 0)
            {
                j += 5;
            }
            else if (j < m.Length && m[j] == 'b')
            {
                j++;
            }
            else
            {
                continue;
            }

            if (Rakamlar(m, ref j) && j < m.Length && m[j] == 'p')
            {
                return true;
            }
        }

        return false;

        static bool Rakamlar(string m, ref int j)
        {
            var bas = j;
            while (j < m.Length && m[j] >= '0' && m[j] <= '9')
            {
                j++;
            }

            return j > bas;
        }
    }

    /// <summary>
    /// [bas, bit] aralığındaki görüntü paketleri (saniye, videonun başına göre), çözme sırasıyla. Motor aralığın başından önceki bir
    /// anahtar kareden okumaya başlar. <paramref name="ozetli"/> ise her paketin MD5'i de okunur.
    /// </summary>
    public static Task<List<Paket>> PaketlerAsync(Video v, double bas, double bit, CancellationToken iptal, bool ozetli = false, string? yol = null, int akis = -1)
    {
        // Bitişi boş bırakılan aralık ("12%") motorun bazı sürümlerinde rastgele hiç okumuyor: bitiş her zaman açıkça yazılır.
        var a = v.Tb.Saniye(v.IlkDamga) + Math.Max(0, bas);
        var b = v.Tb.Saniye(v.IlkDamga) + (double.IsInfinity(bit) || bit > v.Saniye(v.SonDamga) + 3600 ? v.Saniye(v.SonDamga) + 3600 : bit);
        var aralik = (bas <= 0 ? "" : a.ToString("0.000000", CultureInfo.InvariantCulture)) + "%" + b.ToString("0.000000", CultureInfo.InvariantCulture);
        return PaketOkuAsync(yol ?? v.Yol, akis < 0 ? "V:0" : "a:" + akis.ToString(CultureInfo.InvariantCulture), aralik, ozetli, iptal, v.EksikDamgaDoldur);
    }

    /// <summary>
    /// Paketleri okur. <paramref name="damgaDoldur"/>: eksik gösterim damgaları motorca çevredeki paketlerden doldurulur
    /// (aslı ile ondan kesilen parça aynı ayarla okunmalı; <see cref="Video.EksikDamgaDoldur"/>).
    /// </summary>
    public static async Task<List<Paket>> PaketOkuAsync(string yol, string secim, string? aralik, bool ozetli, CancellationToken iptal, bool damgaDoldur = true)
    {
        var arg = new List<string>
        {
            "-v", "error", "-select_streams", secim,
            "-show_entries", ozetli ? "packet=pts,dts,flags,data_hash" : "packet=pts,dts,flags",
            "-of", "csv=p=0",
        };
        if (ozetli)
        {
            arg.Add("-show_data_hash");
            arg.Add("md5");
        }

        if (!string.IsNullOrEmpty(aralik) && aralik != "%")
        {
            arg.Add("-read_intervals");
            arg.Add(aralik!);
        }

        if (damgaDoldur)
        {
            arg.Add("-fflags");
            arg.Add("+genpts");
        }

        arg.Add(yol);
        var liste = new List<Paket>();
        var r = await Surec.CalistirAsync(Motor.Ffprobe, arg, iptal, s =>
        {
            var p = Satir(s, ozetli);
            if (p is not null)
            {
                liste.Add(p.Value);
            }
        }, ciktiTopla: false).ConfigureAwait(false);
        iptal.ThrowIfCancellationRequested();
        if (r.Kod != 0)
        {
            throw new VideoHatasi(Hatalar.Okuma(r.Hata));
        }

        return Doldur(liste);
    }

    /// <summary>
    /// Aslında <paramref name="anahtar"/> damgalı anahtar kareden çözmeye başlanınca motorun gösterdiği ilk karenin zamanı (saniye,
    /// dosyadaki zamanıyla); ölçülemezse null. Olağan videoda anahtar karenin kendisidir; içi yenilenen (IDR'siz) kayıtta görüntü
    /// düzelene kadarki kareler gösterilmez (bkz. Kesim.GosterilenAnahtarAsync).
    /// </summary>
    public static async Task<double?> IlkGosterilenAsync(Video v, long anahtar, CancellationToken iptal)
    {
        var us = Math.Max(0, v.Tb.MikroAsagi(anahtar) - v.BaslangicUs);
        var arg = new List<string> { "-hide_banner", "-nostdin", "-v", "error" };
        arg.AddRange(v.GirdiAyari);
        arg.AddRange(new[]
        {
            "-copyts", "-noaccurate_seek", "-ss", Arguman.Mikro(us), "-i", v.Yol, "-map", "0:V:0",
            "-vf", "trim=start_pts=" + anahtar.ToString(CultureInfo.InvariantCulture), "-frames:v", "1", "-fps_mode", "passthrough", "-f", "framemd5", "-",
        });
        var (zaman, kod) = await IlkKareSatiriAsync(arg, iptal).ConfigureAwait(false);
        return kod == 0 ? zaman : null;
    }

    /// <summary>"framemd5" çıktısındaki ilk karenin zamanı (saniye) ve motorun çıkış kodu.</summary>
    internal static async Task<(double? Zaman, int Kod)> IlkKareSatiriAsync(IReadOnlyList<string> arg, CancellationToken iptal)
    {
        double? zaman = null;
        long tbPay = 0, tbPayda = 0;
        var r = await Surec.CalistirAsync(Motor.Ffmpeg, arg, iptal, s =>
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
        return (zaman, r.Kod);
    }

    /// <summary>
    /// B-kareli AVI'de paketlerin gösterim zamanı (paketlerde yazmaz): aralık çözülür, her kare hangi paketten çıktıysa (dosyadaki
    /// yerinden) o paketin gösterim zamanı olur. Çözücü kareleri <see cref="Video.Gecikme"/> kare gecikmeyle verdiği için zamanlar o
    /// kadar geri alınır (karenin gösterim sırasındaki yeri; AVI'de her kare bir damga). Eşleşmeyen paket olduğu gibi kalır.
    /// </summary>
    public static async Task<List<Paket>> GosterimZamanlariAsync(Video v, List<Paket> paketler, double bas, double bit, CancellationToken iptal)
    {
        if (paketler.Count == 0)
        {
            return paketler;
        }

        var a = v.Tb.Saniye(v.IlkDamga) + Math.Max(0, bas);
        var b = v.Tb.Saniye(v.IlkDamga) + (double.IsInfinity(bit) ? v.Saniye(v.SonDamga) + 3600 : bit);
        var aralik = (bas <= 0 ? "" : a.ToString("0.000000", CultureInfo.InvariantCulture)) + "%" + b.ToString("0.000000", CultureInfo.InvariantCulture);
        var yerdenDts = new Dictionary<long, long>();
        var kareler = new List<(long Yer, long? Zaman, bool Anahtar)>();
        var r = await Surec.CalistirAsync(Motor.Ffprobe, new[]
        {
            "-v", "error", "-select_streams", "V:0", "-read_intervals", aralik, "-show_packets", "-show_frames",
            "-show_entries", "packet=pos,dts:frame=pkt_pos,best_effort_timestamp,key_frame", "-of", "csv", v.Yol,
        }, iptal, s =>
        {
            var p = s.Split(',');
            if (p.Length >= 3 && p[0] == "packet" && long.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var dts) &&
                long.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var yer))
            {
                yerdenDts[yer] = dts;
            }
            else if (p.Length >= 4 && p[0] == "frame" && long.TryParse(p[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out var kyer))
            {
                // Çözücü boşaltılırken (dosyanın ya da aralığın sonunda) verilen karelerin zamanı yazmaz (N/A).
                kareler.Add((kyer, long.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var zaman) ? zaman : null, p[1].Trim() == "1"));
            }
        }, ciktiTopla: false).ConfigureAwait(false);
        iptal.ThrowIfCancellationRequested();
        if (r.Kod != 0)
        {
            Gunluk.Yaz("Gösterim zamanları okunamadı: " + r.Hata);
            return paketler;
        }

        var dtsdenZaman = GosterimZamanlari(yerdenDts, kareler, v.Gecikme);
        return dtsdenZaman is null ? paketler : paketler.Select(x => dtsdenZaman.TryGetValue(x.Dts, out var z) ? new Paket(z, x.Dts, x.Anahtar, x.Ozet) : x).ToList();
    }

    /// <summary>
    /// Çözme damgasından gösterim zamanına (<see cref="GosterimZamanlariAsync"/>). <paramref name="kareler"/> çözücünün verdiği sırayla
    /// (gösterim sırası): kare hangi paketten çıktı (dosyadaki yer), çözücünün zamanı (yoksa null), anahtar mı. Aralıkta çözülmüş anahtar
    /// kare yoksa null. Zaman, çözücünün zamanından <paramref name="gecikme"/> geri alınır: kapalı GOP'ta anahtar kare kendi sırasında
    /// gösterilir; açık GOP'ta ondan sonra gelip ondan önce gösterilen kareler (aralığın başında çözülemezler) kadar sonra.
    /// </summary>
    internal static Dictionary<long, long>? GosterimZamanlari(IReadOnlyDictionary<long, long> yerdenDts, IReadOnlyList<(long Yer, long? Zaman, bool Anahtar)> kareler, long gecikme)
    {
        long? kayma = null;
        long ilkDts = 0;
        foreach (var k in kareler)
        {
            if (k.Anahtar && k.Zaman is not null && yerdenDts.TryGetValue(k.Yer, out var d))
            {
                kayma = gecikme;
                ilkDts = d;
                break;
            }
        }

        if (kayma is null)
        {
            return null;
        }

        var dtsdenZaman = new Dictionary<long, long>();
        var verilen = new HashSet<long>();
        foreach (var k in kareler)
        {
            if (k.Zaman is long z && yerdenDts.TryGetValue(k.Yer, out var d))
            {
                dtsdenZaman[d] = z - kayma.Value;
                verilen.Add(z - kayma.Value);
            }
        }

        // Zamanı yazmayan kareler (çözücünün en son verdikleri): kareler gösterim sırasıyla geldiği için her birine, öncekinin
        // zamanından büyük ve henüz hiçbir kareye verilmemiş en küçük çözme damgası verilir. Dosyanın sonunda bu tam doğrudur (her
        // paketin karesi çözülmüştür; gösterim zamanları çözme damgalarıyla aynı kümedir). Eskiden bu kareler çözme damgasıyla kalıyordu:
        // B-kareli AVI'yi sona yakın bir yerde bitirince son kareler sırasız sanılıp biri dışarıda kalabiliyordu.
        var bos = yerdenDts.Values.Where(d => d >= ilkDts && !verilen.Contains(d)).Distinct().OrderBy(d => d).ToList();
        var onceki = long.MinValue;
        foreach (var k in kareler)
        {
            if (!yerdenDts.TryGetValue(k.Yer, out var d))
            {
                continue;
            }

            if (k.Zaman is long z)
            {
                onceki = Math.Max(onceki, z - kayma.Value);
                continue;
            }

            var i = bos.FindIndex(x => x > onceki);
            if (i >= 0 && !dtsdenZaman.ContainsKey(d))
            {
                dtsdenZaman[d] = bos[i];
                onceki = bos[i];
                bos.RemoveAt(i);
            }
        }

        // Karesi hiç çıkmayan paketler (açık GOP'ta aralığın başındaki anahtar kareden sonra gelip ondan önce gösterilenler; önceki
        // kareler olmadan çözülemezler): kalan zamanlar sırayla verilir (anahtar karenin hemen öncesi).
        foreach (var d in yerdenDts.Values.Where(x => x >= ilkDts && !dtsdenZaman.ContainsKey(x)).Distinct().OrderBy(x => x).ToList())
        {
            if (bos.Count == 0)
            {
                break;
            }

            dtsdenZaman[d] = bos[0];
            bos.RemoveAt(0);
        }

        return dtsdenZaman;
    }

    /// <summary>"pts,dts,flags[,hash]" satırı. N/A olan damga sonra komşularından doldurulur (long.MinValue).</summary>
    internal static Paket? Satir(string s, bool ozetli)
    {
        var p = s.Split(',');
        if (p.Length < 3)
        {
            return null;
        }

        var pts = Sayi(p[0]);
        var dts = Sayi(p[1]);
        if (pts == long.MinValue && dts == long.MinValue)
        {
            return null;
        }

        string? ozet = null;
        if (ozetli)
        {
            // MD5:xxxxxxxx (bazı sürümlerde başında "MD5:" yazar)
            for (var i = 3; i < p.Length; i++)
            {
                var x = p[i].Trim();
                var iki = x.IndexOf(':');
                if (iki >= 0)
                {
                    x = x.Substring(iki + 1);
                }

                if (x.Length == 32)
                {
                    ozet = x;
                    break;
                }
            }
        }

        return new Paket(pts, dts, p[2].IndexOf('K') >= 0, ozet);
    }

    /// <summary>Boş ya da yalnızca boşluk olan etiket yok sayılır.</summary>
    private static string? Bos(string? s) => string.IsNullOrWhiteSpace(s) ? null : s;

    private static long Sayi(string s) => long.TryParse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var x) ? x : long.MinValue;

    /// <summary>Eksik damgaları doldurur: pts yoksa dts; dts yoksa sonraki bilinen dts'den geriye birer adım (yalnızca sıra için).</summary>
    internal static List<Paket> Doldur(List<Paket> l)
    {
        var sonuc = new List<Paket>(l.Count);
        var sonrakiDts = new long[l.Count];
        long bilinen = long.MinValue;
        var uzaklik = 0;
        for (var i = l.Count - 1; i >= 0; i--)
        {
            if (l[i].Dts != long.MinValue)
            {
                bilinen = l[i].Dts;
                uzaklik = 0;
                sonrakiDts[i] = bilinen;
            }
            else
            {
                uzaklik++;
                sonrakiDts[i] = bilinen == long.MinValue ? long.MinValue : bilinen - uzaklik;
            }
        }

        long onceki = long.MinValue;
        for (var i = 0; i < l.Count; i++)
        {
            var pts = l[i].Pts != long.MinValue ? l[i].Pts : l[i].Dts;
            var dts = l[i].Dts != long.MinValue ? l[i].Dts : sonrakiDts[i];
            if (dts == long.MinValue)
            {
                dts = onceki == long.MinValue ? pts : onceki + 1;
            }

            if (pts == long.MinValue)
            {
                pts = dts;
            }

            onceki = dts;
            sonuc.Add(new Paket(pts, dts, l[i].Anahtar, l[i].Ozet));
        }

        return sonuc;
    }

    /// <summary>"1/15360" biçimi; geçersizse null.</summary>
    private static ZamanTabani? ZamanTabaniOku(string? s)
    {
        var p = (s ?? "").Split('/');
        return p.Length == 2 && long.TryParse(p[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var pay) &&
               long.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var payda) && pay > 0 && payda > 0
            ? new ZamanTabani(pay, payda)
            : null;
    }

    private static double? Oran(string? s)
    {
        if (string.IsNullOrEmpty(s))
        {
            return null;
        }

        var p = s!.Split('/', ':');
        if (p.Length == 2 && double.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var a) &&
            double.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var b) && b != 0 && a > 0)
        {
            return a / b;
        }

        return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var x) && x > 0 ? x : null;
    }

    private static int Donus(Dictionary<string, object?> o)
    {
        foreach (var sd in Json.Liste(o, "side_data_list"))
        {
            var r = Json.Sayi(sd, "rotation");
            if (r is not null)
            {
                return ((int)Math.Round(r.Value) % 360 + 360) % 360;
            }
        }

        var t = Json.Tam(Json.Nesne(o, "tags"), "rotate");
        return t is null ? 0 : ((int)t.Value % 360 + 360) % 360;
    }
}

internal sealed class VideoHatasi : Exception
{
    public VideoHatasi(string mesaj)
        : base(mesaj)
    {
    }
}

/// <summary>Motorun İngilizce hata satırlarını Türkçe açıklamaya çevirir (başka program adı geçmez).</summary>
internal static class Hatalar
{
    public static string Okuma(string hata)
    {
        var h = hata ?? "";
        if (Icerir(h, "No such file") || Icerir(h, "does not exist"))
        {
            return "Dosya bulunamadı.";
        }

        if (Icerir(h, "Permission denied"))
        {
            return "Dosya açılamadı: erişim izni yok.";
        }

        if (Icerir(h, "Invalid data found") || Icerir(h, "moov atom not found") || Icerir(h, "could not find codec parameters"))
        {
            return "Video okunamadı: dosya bozuk ya da tamamlanmamış (kayıt yarıda kalmış olabilir).";
        }

        return "Video okunamadı." + (string.IsNullOrWhiteSpace(h) ? "" : " (" + Son(h) + ")");
    }

    public static string Yazma(string hata)
    {
        var h = hata ?? "";
        if (Icerir(h, "No space left") || Icerir(h, "disk full"))
        {
            return "Diskte yer kalmadı.";
        }

        if (Icerir(h, "Permission denied"))
        {
            return "Kaydedilemedi: bu klasöre yazma izni yok.";
        }

        // "Could not write header": kap, izlerden birinin kodeğini saklayamıyor (ör. DVD'nin sıkıştırılmamış sesi MKV'ye). Eskiden bu
        // durumda motorun İngilizce satırı olduğu gibi gösteriliyordu.
        if (Icerir(h, "Could not find tag for codec") || Icerir(h, "not supported in this container") || Icerir(h, "codec not currently supported") ||
            Icerir(h, "Could not write header") || Icerir(h, "incorrect codec parameters"))
        {
            return "Bu videodaki bir iz bu dosya türüne kayıpsız yazılamıyor.";
        }

        return "Kaydedilemedi." + (string.IsNullOrWhiteSpace(h) ? "" : " (" + Son(h) + ")");
    }

    private static bool Icerir(string h, string s) => h.IndexOf(s, StringComparison.OrdinalIgnoreCase) >= 0;

    private static string Son(string h)
    {
        var satirlar = h.Split('\n').Select(s => s.Trim()).Where(s => s.Length > 0).ToList();
        var s = satirlar.Count > 0 ? satirlar[satirlar.Count - 1] : "";
        return s.Length > 160 ? s.Substring(0, 160) + "…" : s;
    }
}
