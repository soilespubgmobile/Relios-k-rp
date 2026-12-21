namespace ReliosKirp.Cekirdek;

/// <summary>Zaman damgası çevirileri. Damgalar akışın zaman tabanında (pay/payda saniye) tam sayıdır.</summary>
internal readonly struct ZamanTabani
{
    public ZamanTabani(long pay, long payda)
    {
        if (pay <= 0 || payda <= 0)
        {
            throw new ArgumentException("Geçersiz zaman tabanı.");
        }

        Pay = pay;
        Payda = payda;
    }

    public long Pay { get; }

    public long Payda { get; }

    public double Saniye(long d) => (double)d * Pay / Payda;

    /// <summary>Damgayı aşağı yuvarlayarak mikrosaniyeye çevirir (taşmadan).</summary>
    public long MikroAsagi(long d) => BolAsagi(Carp(d, Pay, 1_000_000), Payda);

    public long DamgaYakin(double saniye) => (long)Math.Round(saniye * Payda / Pay);

    private static decimal Carp(long d, long pay, long carpan) => (decimal)d * pay * carpan;

    private static long BolAsagi(decimal a, long b) => (long)decimal.Floor(a / b);
}

internal static class Sure
{
    /// <summary>"1:02:03.250" ya da "2:03.250" biçimi (milisaniyeyle).</summary>
    public static string Yaz(double saniye, bool ms = true)
    {
        if (double.IsNaN(saniye) || double.IsInfinity(saniye))
        {
            return "—";
        }

        var eksi = saniye < 0;
        var t = Math.Abs(saniye);
        var toplamMs = (long)Math.Round(t * 1000);
        var sa = toplamMs / 3_600_000;
        var dk = toplamMs / 60_000 % 60;
        var sn = toplamMs / 1000 % 60;
        var mili = toplamMs % 1000;
        var sb = new StringBuilder();
        if (eksi)
        {
            sb.Append('-');
        }

        if (sa > 0)
        {
            sb.Append(sa.ToString(CultureInfo.InvariantCulture)).Append(':').Append(dk.ToString("D2", CultureInfo.InvariantCulture));
        }
        else
        {
            sb.Append(dk.ToString(CultureInfo.InvariantCulture));
        }

        sb.Append(':').Append(sn.ToString("D2", CultureInfo.InvariantCulture));
        if (ms)
        {
            sb.Append('.').Append(mili.ToString("D3", CultureInfo.InvariantCulture));
        }

        return sb.ToString();
    }

    /// <summary>"2 dk 25 sn", "1 sa 4 dk", "0,8 sn".</summary>
    public static string Kisa(double saniye)
    {
        var tr = CultureInfo.GetCultureInfo("tr-TR");
        if (saniye < 10)
        {
            return saniye.ToString("0.#", tr) + " sn";
        }

        var s = (long)Math.Round(saniye);
        if (s < 60)
        {
            return s.ToString(CultureInfo.InvariantCulture) + " sn";
        }

        if (s < 3600)
        {
            return (s / 60).ToString(CultureInfo.InvariantCulture) + " dk" + (s % 60 > 0 ? " " + (s % 60).ToString(CultureInfo.InvariantCulture) + " sn" : "");
        }

        return (s / 3600).ToString(CultureInfo.InvariantCulture) + " sa" + (s / 60 % 60 > 0 ? " " + (s / 60 % 60).ToString(CultureInfo.InvariantCulture) + " dk" : "");
    }

    /// <summary>"4,2 GB", "210 MB", "980 KB".</summary>
    public static string Boyut(long bayt)
    {
        var tr = CultureInfo.GetCultureInfo("tr-TR");
        if (bayt >= 1024L * 1024 * 1024)
        {
            return (bayt / (1024.0 * 1024 * 1024)).ToString(bayt >= 100L * 1024 * 1024 * 1024 ? "0" : "0.#", tr) + " GB";
        }

        if (bayt >= 1024 * 1024)
        {
            return (bayt / (1024.0 * 1024)).ToString("0", tr) + " MB";
        }

        return Math.Max(1, (long)Math.Ceiling(bayt / 1024.0)).ToString(CultureInfo.InvariantCulture) + " KB";
    }
}

/// <summary>Zaman kodu ("SS:DD:SN:KK"; kare atlamalı kodda son ayraç ";") hesabı: parçanın ilk karesinin zaman kodu.</summary>
internal static class ZamanKoduHesabi
{
    /// <summary>
    /// Zaman kodunu <paramref name="kare"/> kare ilerletir (aynı yazımla). Kod anlaşılamıyorsa ya da kare hızı uygun değilse null
    /// (o zaman dosyadaki kod olduğu gibi kalır). Kare atlamalı kod (29,97 / 59,94 kare/sn) her dakikanın başında 2 / 4 kare numarası
    /// atlar (10'un katı dakikalar hariç).
    /// </summary>
    public static string? Ilerlet(string kod, long kare, double kareHizi)
    {
        var k = (kod ?? "").Trim();
        if (k.Length < 11 || kare < 0 || !(kareHizi > 0.5) || kareHizi > 500)
        {
            return null;
        }

        var parca = k.Split(':', ';', '.');
        if (parca.Length != 4 || parca.Any(x => x.Length < 2 || x.Length > 3 || !x.All(c => c >= '0' && c <= '9')))
        {
            return null;
        }

        var ayrac = k[k.Length - parca[3].Length - 1];
        var atlamali = ayrac is ';' or '.';
        var taban = (long)Math.Round(kareHizi);
        long s = int.Parse(parca[0], CultureInfo.InvariantCulture), d = int.Parse(parca[1], CultureInfo.InvariantCulture),
            sn = int.Parse(parca[2], CultureInfo.InvariantCulture), kk = int.Parse(parca[3], CultureInfo.InvariantCulture);
        if (taban < 1 || d > 59 || sn > 59 || kk >= taban || (atlamali && taban is not (30 or 60)))
        {
            return null;
        }

        var atla = atlamali ? taban / 15 : 0; // 30'da 2, 60'ta 4
        var dakika = s * 60 + d;
        var sira = ((s * 60 + d) * 60 + sn) * taban + kk - atla * (dakika - dakika / 10);
        var gun = 24 * 3600 * taban - atla * (24 * 60 - 24 * 6);
        sira = (sira + kare) % gun;
        if (atlamali)
        {
            var onDakika = taban * 600 - atla * 9;
            var birDakika = taban * 60 - atla;
            var onluk = sira / onDakika;
            var kalan = sira % onDakika;
            sira += atla * 9 * onluk + (kalan > atla ? atla * ((kalan - atla) / birDakika) : 0);
        }

        var yk = sira % taban;
        var ysn = sira / taban % 60;
        var yd = sira / (taban * 60) % 60;
        var ys = sira / (taban * 3600) % 24;
        string Iki(long x) => x.ToString("00", CultureInfo.InvariantCulture);
        return Iki(ys) + ":" + Iki(yd) + ":" + Iki(ysn) + ayrac + yk.ToString(parca[3].Length == 3 ? "000" : "00", CultureInfo.InvariantCulture);
    }
}
