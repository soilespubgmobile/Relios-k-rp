using ReliosKirp.Cekirdek;
using ReliosKirp.Kontrol;

namespace Harness;

/// <summary>Yerel deneme programı: harness birim|kesim|aralik ffmpeg ffprobe rapor [klasörler]. Kullanımı dene.sh'de.</summary>
internal static class Ana
{
    private static async Task<int> Main(string[] a)
    {
        var kok = Path.Combine(Path.GetTempPath(), "kirp-harness");
        if (Directory.Exists(kok))
        {
            Directory.Delete(kok, true);
        }

        Directory.CreateDirectory(kok);
        Klasorler.Kok = kok;
        Gunluk.Yol = Path.Combine(kok, "gunluk.txt");
        Motor.DenemeYollari(a[1], a[2]);
        if (a[0] == "aralik")
        {
            return await Dene.Calistir(Path.GetFullPath(a[4]), Path.GetFullPath(a[5]), a.Length > 6 ? int.Parse(a[6]) : 3);
        }

        var r = new Rapor(a[3]);
        if (a[0] == "birim")
        {
            BirimDenetimleri.Calistir(r);
        }
        else if (a[0] == "oynatma")
        {
            await KesimDenetimleri.OynatmaSaatiAsync(r, a[4]);
        }
        else
        {
            await KesimDenetimleri.KesimAsync(r, a[4], true);
        }

        r.Yaz(r.HataSayisi == 0 ? "SONUÇ: hepsi tamam (" + r.DogruSayisi + ")" : "SONUÇ: " + r.HataSayisi + " hata, " + r.DogruSayisi + " doğru");
        r.Kapat();
        return r.HataSayisi == 0 ? 0 : 1;
    }
}
