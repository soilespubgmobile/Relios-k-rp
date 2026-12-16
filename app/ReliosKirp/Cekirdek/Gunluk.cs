namespace ReliosKirp.Cekirdek;

/// <summary>Günlük: %LOCALAPPDATA%\Relios Kırp\gunluk.txt (1 MB'ı geçince .eski olur). Yazılamazsa sessizce geçilir.</summary>
internal static class Gunluk
{
    private static readonly object Kilit = new();
    private static string? _yol;

    public static string? Yol
    {
        get => _yol ??= Klasorler.Dosya("gunluk.txt");
        set => _yol = value;
    }

    public static void Yaz(string metin)
    {
        var yol = Yol;
        if (yol is null)
        {
            return;
        }

        lock (Kilit)
        {
            try
            {
                var fi = new FileInfo(yol);
                if (fi.Exists && fi.Length > 1024 * 1024)
                {
                    var eski = yol + ".eski";
                    if (File.Exists(eski))
                    {
                        File.Delete(eski);
                    }

                    File.Move(yol, eski);
                }

                File.AppendAllText(yol, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture) + " " + metin + Environment.NewLine, new UTF8Encoding(false));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // günlük yazılamazsa program sürer
            }
        }
    }

    public static void Hata(string nerede, Exception ex) => Yaz("HATA " + nerede + ": " + ex.GetType().Name + ": " + ex.Message);
}

/// <summary>Kullanıcının klasörü (%LOCALAPPDATA%\Relios Kırp). Programa yalnızca bu kullanıcı yazar.</summary>
internal static class Klasorler
{
    private static string? _kok;

    public static string Kok
    {
        get
        {
            if (_kok is null)
            {
                var yerel = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (string.IsNullOrEmpty(yerel))
                {
                    yerel = Path.GetTempPath();
                }

                _kok = Path.Combine(yerel, Sabitler.KlasorAdi);
            }

            return _kok;
        }

        set => _kok = value;
    }

    public static string? Dosya(string ad)
    {
        try
        {
            Directory.CreateDirectory(Kok);
            return Path.Combine(Kok, ad);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return null;
        }
    }
}
