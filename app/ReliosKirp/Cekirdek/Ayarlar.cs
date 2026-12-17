namespace ReliosKirp.Cekirdek;

/// <summary>
/// Kullanıcının seçimleri (yalnızca kendi klasöründe, düz metin): kayıt yeri. Okunamazsa ya da bozuksa fabrika ayarıyla açılır.
/// </summary>
internal sealed class Ayarlar
{
    /// <summary>Boşsa parçalar videonun yanına kaydedilir.</summary>
    public string KayitYeri { get; set; } = "";

    public static string Yol => Path.Combine(Klasorler.Kok, "ayarlar.txt");

    public static Ayarlar Oku(string? yol = null)
    {
        var a = new Ayarlar();
        try
        {
            var dosya = yol ?? Yol;
            if (!File.Exists(dosya))
            {
                return a;
            }

            foreach (var satir in File.ReadAllLines(dosya, new UTF8Encoding(false)))
            {
                var i = satir.IndexOf('=');
                if (i <= 0)
                {
                    continue;
                }

                var ad = satir.Substring(0, i).Trim();
                var deger = satir.Substring(i + 1).Trim();
                // Önce geçersiz karakter: .NET Framework'te Path.IsPathRooted geçersiz karakterli yolda hata verir (eskiden bozuk
                // ayar dosyası programı hiç açtırmıyordu).
                if (ad == "KayitYeri" && (deger.Length == 0 || (deger.IndexOfAny(Path.GetInvalidPathChars()) < 0 && Path.IsPathRooted(deger))))
                {
                    a.KayitYeri = deger;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            Gunluk.Hata("Ayarlar okunamadı", ex);
            a = new Ayarlar();
        }

        return a;
    }

    public void Kaydet(string? yol = null)
    {
        var dosya = yol ?? Yol;
        var gecici = dosya + "." + Guid.NewGuid().ToString("N").Substring(0, 8) + ".yeni";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(dosya)!);
            File.WriteAllText(gecici, "KayitYeri=" + KayitYeri.Replace("\r", "").Replace("\n", "") + "\r\n", new UTF8Encoding(false));
            if (File.Exists(dosya))
            {
                File.Replace(gecici, dosya, null);
            }
            else
            {
                File.Move(gecici, dosya);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Gunluk.Hata("Ayarlar kaydedilemedi", ex);
        }
        finally
        {
            try
            {
                if (File.Exists(gecici))
                {
                    File.Delete(gecici); // yerine konamadıysa geçici dosya klasörde kalmasın
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // en iyi çabayla
            }
        }
    }
}
