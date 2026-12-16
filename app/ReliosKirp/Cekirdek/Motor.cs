using System.Security.Cryptography;

namespace ReliosKirp.Cekirdek;

/// <summary>
/// Programın içindeki motor (video okuyucu ve yazıcı): ilk kullanımda kullanıcının klasörüne açılır ve her açılışta
/// içindeki kopyayla bayt bayt aynı olduğu SHA-256 ile doğrulanır. Program açıkken dosyalar kilitli tutulur (değiştirilemez).
/// Motorun yolu dışarıdan (ortam değişkeni, kayıt, parametre) değiştirilemez; yalnızca denetimler aynı süreçte başka yol verir.
/// </summary>
internal static class Motor
{
    private static readonly object Kilit = new();
    private static readonly List<FileStream> AcikDosyalar = new();
    private static string? _ffmpeg;
    private static string? _ffprobe;

    public static string Ffmpeg => _ffmpeg ?? throw new MotorHatasi("Motor hazır değil.");

    public static string Ffprobe => _ffprobe ?? throw new MotorHatasi("Motor hazır değil.");

    public static bool Hazir => _ffmpeg is not null && _ffprobe is not null;

    public static string? Klasor { get; private set; }

    /// <summary>Yalnızca denetimler: motoru bırakır (dosyaların kilidi kalkar), sonraki Hazirla yeniden açar ve doğrular.</summary>
    internal static void Sifirla()
    {
        lock (Kilit)
        {
            foreach (var f in AcikDosyalar)
            {
                f.Dispose();
            }

            AcikDosyalar.Clear();
            _ffmpeg = null;
            _ffprobe = null;
            Klasor = null;
        }
    }

    /// <summary>Yalnızca denetimler: motorun başka bir kopyasını kullan (aynı süreç içinde).</summary>
    internal static void DenemeYollari(string ffmpeg, string ffprobe)
    {
        _ffmpeg = ffmpeg;
        _ffprobe = ffprobe;
    }

    public static void Hazirla()
    {
        lock (Kilit)
        {
            if (Hazir)
            {
                return;
            }

            // Aynı anda açılan kopyalar (Gezgin'de birden çok video seçip "Birlikte aç") motoru aynı yere birlikte açmaya çalışmasın:
            // sırayla. Beklenen kopya bitirince öteki onun açtığını doğrulayıp kullanır. Kilit alınamazsa da (60 sn) devam edilir.
            using var sira = new Mutex(false, @"Local\ReliosKirp.Motor");
            var alindi = false;
            try
            {
                try
                {
                    alindi = sira.WaitOne(TimeSpan.FromSeconds(60));
                }
                catch (AbandonedMutexException)
                {
                    alindi = true; // öteki kopya kapanmış; kilit artık bizim
                }

                HazirlaIc();
            }
            finally
            {
                if (alindi)
                {
                    sira.ReleaseMutex();
                }
            }
        }
    }

    private static void HazirlaIc()
    {
        var asm = typeof(Motor).Assembly;
        var ffmpegOzet = KaynakOzeti(asm, "motor/ffmpeg.exe");
        var ffprobeOzet = KaynakOzeti(asm, "motor/ffprobe.exe");
        var kok = Path.Combine(Klasorler.Kok, "motor");
        var klasor = Path.Combine(kok, ffmpegOzet.Substring(0, 16));
        Directory.CreateDirectory(klasor);
        var ffmpeg = Path.Combine(klasor, "ffmpeg.exe");
        var ffprobe = Path.Combine(klasor, "ffprobe.exe");
        Ac(asm, "motor/ffmpeg.exe", ffmpeg, ffmpegOzet);
        Ac(asm, "motor/ffprobe.exe", ffprobe, ffprobeOzet);

        var lisans = Path.Combine(klasor, "lisanslar");
        Directory.CreateDirectory(lisans);
        foreach (var ad in asm.GetManifestResourceNames().Where(a => a.StartsWith("lisans/", StringComparison.Ordinal)))
        {
            var hedef = Path.Combine(lisans, ad.Substring("lisans/".Length));
            try
            {
                if (!File.Exists(hedef))
                {
                    using var k = asm.GetManifestResourceStream(ad)!;
                    using var f = new FileStream(hedef, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                    k.CopyTo(f);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // lisans metinleri bilgi içindir; yazılamazsa (öbür kopya yazıyor) motor yine çalışır
            }
        }

        // Eski sürümlerin motor klasörleri (en iyi çabayla) silinir.
        foreach (var d in Directory.GetDirectories(kok))
        {
            if (!string.Equals(Path.GetFileName(d), Path.GetFileName(klasor), StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    Directory.Delete(d, true);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    // kullanımdaysa sonraki açılışta
                }
            }
        }

        Klasor = klasor;
        _ffmpeg = ffmpeg;
        _ffprobe = ffprobe;
        Gunluk.Yaz("Motor hazır: " + klasor);
    }

    private static void Ac(System.Reflection.Assembly asm, string kaynak, string hedef, string ozet)
    {
        IOException? sonHata = null;
        for (var deneme = 0; deneme < 4; deneme++)
        {
            if (deneme > 0)
            {
                Thread.Sleep(300 * deneme); // virüs tarayıcısı ya da öbür kopya dosyayı kısa süre tutuyor olabilir
            }

            string? gecici = null;
            try
            {
                if (File.Exists(hedef))
                {
                    var fs = new FileStream(hedef, FileMode.Open, FileAccess.Read, FileShare.Read);
                    var tutuldu = false;
                    try
                    {
                        if (Ozet(fs) == ozet)
                        {
                            AcikDosyalar.Add(fs); // program açıkken değiştirilemesin
                            tutuldu = true;
                            return;
                        }
                    }
                    finally
                    {
                        if (!tutuldu)
                        {
                            fs.Dispose();
                        }
                    }

                    File.Delete(hedef);
                }

                gecici = hedef + "." + Guid.NewGuid().ToString("N").Substring(0, 8) + ".yeni";
                using (var k = asm.GetManifestResourceStream(kaynak) ?? throw new MotorHatasi("Programın içinde motor yok: " + kaynak))
                using (var f = new FileStream(gecici, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    k.CopyTo(f);
                    f.Flush(true);
                }

                File.Move(gecici, hedef); // yerinde varsa (öbür kopya koydu) hata verir: sonraki turda o doğrulanır
                gecici = null;
            }
            catch (IOException ex)
            {
                sonHata = ex;
            }
            finally
            {
                if (gecici is not null)
                {
                    try
                    {
                        File.Delete(gecici);
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                    {
                        // en iyi çabayla
                    }
                }
            }
        }

        throw new MotorHatasi("Motor doğrulanamadı (" + Path.GetFileName(hedef) + ")" + (sonHata is null ? "." : ": " + sonHata.Message));
    }

    private static string KaynakOzeti(System.Reflection.Assembly asm, string kaynak)
    {
        using var k = asm.GetManifestResourceStream(kaynak) ?? throw new MotorHatasi("Programın içinde motor yok: " + kaynak);
        return Ozet(k);
    }

    private static string Ozet(Stream s)
    {
        using var sha = SHA256.Create();
        var h = sha.ComputeHash(s);
        s.Position = 0;
        return string.Concat(h.Select(b => b.ToString("x2", CultureInfo.InvariantCulture)));
    }
}
