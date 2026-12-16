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
                if (!File.Exists(hedef))
                {
                    using var k = asm.GetManifestResourceStream(ad)!;
                    using var f = File.Create(hedef);
                    k.CopyTo(f);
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
    }

    private static void Ac(System.Reflection.Assembly asm, string kaynak, string hedef, string ozet)
    {
        for (var deneme = 0; deneme < 2; deneme++)
        {
            if (File.Exists(hedef))
            {
                var fs = new FileStream(hedef, FileMode.Open, FileAccess.Read, FileShare.Read);
                if (Ozet(fs) == ozet)
                {
                    AcikDosyalar.Add(fs); // program açıkken değiştirilemesin
                    return;
                }

                fs.Dispose();
                File.Delete(hedef);
            }

            var gecici = hedef + "." + Guid.NewGuid().ToString("N").Substring(0, 8) + ".yeni";
            using (var k = asm.GetManifestResourceStream(kaynak) ?? throw new MotorHatasi("Programın içinde motor yok: " + kaynak))
            using (var f = new FileStream(gecici, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                k.CopyTo(f);
                f.Flush(true);
            }

            File.Move(gecici, hedef);
        }

        throw new MotorHatasi("Motor doğrulanamadı (" + Path.GetFileName(hedef) + ").");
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
