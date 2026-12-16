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
