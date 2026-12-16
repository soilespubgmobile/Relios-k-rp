using ReliosKirp.Cekirdek;
namespace Harness;
internal static class Dene
{
    // her video icin verilen kare araliklarini keser, programin kendi dogrulamasini yazar
    public static async Task<int> Calistir(string klasor, string cikis, int adet)
    {
        Directory.CreateDirectory(cikis);
        var rnd = new Random(5);
        int kotu = 0, top = 0;
        foreach (var yol in Directory.GetFiles(klasor).OrderBy(x => x, StringComparer.Ordinal))
        {
            var v = await Inceleme.AcAsync(yol, CancellationToken.None);
            var kareler = (await Inceleme.PaketOkuAsync(yol, "V:0", null, false, CancellationToken.None, v.EksikDamgaDoldur)).Select(p => p.Pts).Distinct().OrderBy(x => x).ToList();
            var anahtar = (await Inceleme.PaketOkuAsync(yol, "V:0", null, false, CancellationToken.None, v.EksikDamgaDoldur)).Where(p => p.Anahtar).Select(p => p.Pts).ToList();
            var baslar = new List<int> { 0 };
            baslar.AddRange(anahtar.Skip(1).Take(3).Select(a => kareler.IndexOf(a)));
            for (var i = 0; i < adet; i++) baslar.Add(rnd.Next(0, kareler.Count - 20));
            foreach (var b in baslar)
            {
                var e = Math.Min(kareler.Count - 1, b + rnd.Next(15, 400));
                var bit = e + 1 < kareler.Count ? kareler[e + 1] : v.SonDamga;
                var plan = await Kesim.PlanlaAsync(v, kareler[b], bit, CancellationToken.None);
                var s = await Kesim.KesAsync(v, plan, Cikti.BosAd(cikis, Path.GetFileNameWithoutExtension(yol) + "_" + b + "-" + e, Cikti.Bicim(v).Uzanti), null, CancellationToken.None);
                var d = await Dogrulama.DogrulaAsync(v, plan, s.Yol, CancellationToken.None);
                top++;
                if (!d.Tamam) kotu++;
                Console.WriteLine((d.Tamam ? "OK   " : "HATA ") + Path.GetFileName(yol) + " " + b + "-" + e + (anahtar.Contains(kareler[b]) ? " [anahtar karede]" : "") + ": " + d.Ozet);
            }
        }
        Console.WriteLine("toplam " + top + ", kotu " + kotu);
        return kotu;
    }
}
