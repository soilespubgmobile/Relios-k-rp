namespace ReliosKirp.Kontrol;

/// <summary>Denetim raporu: "OK | ..." / "HATA | ..." satırları (GitHub günlüğünde okunur).</summary>
internal sealed class Rapor
{
    private readonly StreamWriter _w;
    private readonly object _kilit = new();

    public Rapor(string yol)
    {
        var tam = Path.GetFullPath(yol);
        Directory.CreateDirectory(Path.GetDirectoryName(tam)!);
        _w = new StreamWriter(new FileStream(tam, FileMode.Create, FileAccess.Write, FileShare.Read), new UTF8Encoding(false)) { AutoFlush = true };
    }

    public int HataSayisi { get; private set; }

    public int DogruSayisi { get; private set; }

    public void Yaz(string s)
    {
        lock (_kilit)
        {
            _w.WriteLine(s);
        }
    }

    public void Hata(string s)
    {
        lock (_kilit)
        {
            HataSayisi++;
            _w.WriteLine("HATA | " + s);
        }
    }

    public void Dogru(bool kosul, string ad)
    {
        if (kosul)
        {
            lock (_kilit)
            {
                DogruSayisi++;
                _w.WriteLine("OK | " + ad);
            }
        }
        else
        {
            Hata(ad);
        }
    }

    public void Esit<T>(T gelen, T beklenen, string ad)
    {
        var esit = EqualityComparer<T>.Default.Equals(gelen, beklenen);
        Dogru(esit, ad + (esit ? "" : " (gelen: " + gelen + ", beklenen: " + beklenen + ")"));
    }

    public void Kapat() => _w.Dispose();
}
