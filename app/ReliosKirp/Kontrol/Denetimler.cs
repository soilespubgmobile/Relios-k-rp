using ReliosKirp.Arayuz;
using ReliosKirp.Cekirdek;

namespace ReliosKirp.Kontrol;

/// <summary>
/// GitHub denetimleri (programın içinde; kullanıcıya görünmez):
///   --birim-kontrol &lt;rapor&gt;                       motor gerektirmeyen her şey
///   --motor-kontrol &lt;rapor&gt;                       gömülü motor: doğrulama, onarma, ağsız derleme, gereken parçalar
///   --kesim-kontrol &lt;rapor&gt; --videolar &lt;klasör&gt;   her deneme videosunda gerçek kesim + doğrulama + bağımsız kare karşılaştırması
///   --pencere-kontrol &lt;rapor&gt; --ekran &lt;klasör&gt; --videolar &lt;klasör&gt;   gerçek pencereyle uçtan uca + ekran görüntüleri
/// </summary>
internal static partial class Denetimler
{
    public static Exception? ArayuzHatasi { get; set; }

    public static string? Kip(string[] args)
    {
        foreach (var k in new[] { "birim", "motor", "kesim", "pencere" })
        {
            if (args.Any(a => string.Equals(a, "--" + k + "-kontrol", StringComparison.OrdinalIgnoreCase)))
            {
                return k;
            }
        }

        return null;
    }

    public static int Calistir(string kip, string[] args)
    {
        var rapor = new Rapor(Program.Arguman("--" + kip + "-kontrol") ?? kip + ".txt");
        // Denetimler kullanıcının klasörüne dokunmaz: geçici bir klasörde çalışır.
        var kok = Path.Combine(Path.GetTempPath(), "relios-kirp-denetim-" + kip + "-" + Guid.NewGuid().ToString("N").Substring(0, 8));
        Directory.CreateDirectory(kok);
        Klasorler.Kok = kok;
        Gunluk.Yol = Path.Combine(kok, "gunluk.txt");
        try
        {
            rapor.Yaz("Relios Kırp " + Sabitler.Surum + " · Windows derlemesi " + Ortam.Derleme.ToString(CultureInfo.InvariantCulture) +
                      " · dil " + CultureInfo.CurrentCulture.Name + " · " + kip);
            switch (kip)
            {
                case "birim":
                    Birim(rapor);
                    break;
                case "motor":
                    KesimDenetimleri.Motor_(rapor);
                    break;
                case "kesim":
                    Task.Run(() => KesimDenetimleri.KesimAsync(rapor, Program.Arguman("--videolar") ?? "videolar")).GetAwaiter().GetResult();
                    break;
                case "pencere":
                    PencereDenetimi(rapor, Program.Arguman("--ekran") ?? "ekran", Program.Arguman("--videolar") ?? "videolar");
                    break;
            }
        }
        catch (Exception ex)
        {
            rapor.Hata("Beklenmeyen: " + ex);
        }

        if (ArayuzHatasi is not null)
        {
            rapor.Hata("Arayüzde yakalanmamış hata: " + ArayuzHatasi);
        }

        try
        {
            if (File.Exists(Gunluk.Yol))
            {
                rapor.Yaz("---- günlük ----");
                foreach (var s in File.ReadAllLines(Gunluk.Yol!).Take(400))
                {
                    rapor.Yaz("GÜNLÜK | " + s);
                }
            }
        }
        catch (IOException)
        {
        }

        rapor.Yaz(rapor.HataSayisi == 0
            ? "SONUÇ: hepsi tamam (" + rapor.DogruSayisi.ToString(CultureInfo.InvariantCulture) + " denetim)"
            : "SONUÇ: " + rapor.HataSayisi.ToString(CultureInfo.InvariantCulture) + " hata, " + rapor.DogruSayisi.ToString(CultureInfo.InvariantCulture) + " doğru");
        rapor.Kapat();
        try
        {
            Directory.Delete(kok, true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }

        return rapor.HataSayisi == 0 ? 0 : 1;
    }

    // ------------------------------------------------------------------ birim

    private static void Birim(Rapor r)
    {
        BirimDenetimleri.Calistir(r);
        r.Esit(ZamanCizelgesi.Etiket(65, 10), "1:05", "cetvel etiketi 1:05");
        r.Esit(ZamanCizelgesi.Etiket(3725, 600), "1:02:05", "cetvel etiketi 1:02:05");
        r.Esit(ZamanCizelgesi.Etiket(1.25, 0.5), "0:01.2", "cetvel etiketi saniyenin onda biri");
        r.Esit(AnaPencere.KodekAdi("hevc"), "H.265", "kodek adı");
        r.Esit(AnaPencere.KodekAdi("pcm_s24le"), "PCM", "kodek adı PCM");
        AgKoduYok(r);
    }

    private static void AgKoduYok(Rapor r)
    {
        var exe = typeof(Denetimler).Assembly.Location;
        var ben = Encoding.ASCII.GetString(File.ReadAllBytes(exe));
        // Gömülü motor dosyaları (kendi derlememiz, ağsız) ayrı sayılır.
        var asm = typeof(Denetimler).Assembly;
        var motor = new StringBuilder();
        foreach (var ad in asm.GetManifestResourceNames().Where(a => a.StartsWith("motor/", StringComparison.Ordinal)))
        {
            using var s = asm.GetManifestResourceStream(ad)!;
            using var ms = new MemoryStream();
            s.CopyTo(ms);
            motor.Append(Encoding.ASCII.GetString(ms.ToArray()));
        }

        var m = motor.ToString();
        foreach (var yasak in new[] { "System.Net", "HttpClient", "WebClient", "WebRequest", "TcpClient", "UdpClient", "TcpListener", "System.Web", "Socket" })
        {
            var bende = Say(ben, yasak) - Say(m, yasak);
            r.Dogru(bende == 0, "programda ağ türü yok: " + yasak);
        }

        foreach (var kitaplik in new[] { "ws2_32", "wsock32", "mswsock", "winhttp", "wininet", "urlmon", "iphlpapi", "dnsapi" })
        {
            var bende = Say(ben.ToLowerInvariant(), kitaplik) - Say(m.ToLowerInvariant(), kitaplik);
            r.Dogru(bende == 0, "program ağ kitaplığı çağırmıyor: " + kitaplik);
        }
    }

    private static int Say(string metin, string aranan)
    {
        var n = 0;
        for (var i = metin.IndexOf(aranan, StringComparison.Ordinal); i >= 0; i = metin.IndexOf(aranan, i + aranan.Length, StringComparison.Ordinal))
        {
            n++;
        }

        return n;
    }
}
