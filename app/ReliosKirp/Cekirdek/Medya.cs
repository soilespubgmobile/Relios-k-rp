namespace ReliosKirp.Cekirdek;

/// <summary>Çözülmüş kare (BGRA, 32 bit).</summary>
internal sealed class Kare
{
    public Kare(int genislik, int yukseklik, byte[] bgra, double zaman)
    {
        Genislik = genislik;
        Yukseklik = yukseklik;
        Bgra = bgra;
        Zaman = zaman;
    }

    public int Genislik { get; }

    public int Yukseklik { get; }

    public byte[] Bgra { get; }

    /// <summary>Videonun başına göre saniye.</summary>
    public double Zaman { get; }
}

/// <summary>Önizleme kareleri ve küçük resimler (motor çözer, program yalnızca gösterir).</summary>
internal static class Kareler
{
    /// <summary>Görünen en-boy oranını koruyarak kutuya sığan çift sayılı boyut.</summary>
    public static (int W, int H) Sigdir(Video v, int enCokW, int enCokH)
    {
        enCokW = Math.Max(16, enCokW);
        enCokH = Math.Max(16, enCokH);
        var oran = (double)v.GorunenGenislik / v.GorunenYukseklik;
        var w = Math.Min(enCokW, v.GorunenGenislik);
        var h = (int)Math.Round(w / oran);
        if (h > enCokH)
        {
            h = Math.Min(enCokH, v.GorunenYukseklik);
            w = (int)Math.Round(h * oran);
        }

        return (Math.Max(2, w / 2 * 2), Math.Max(2, h / 2 * 2));
    }

    /// <summary>
    /// Damgası verilen kare. <paramref name="hizli"/> ise en yakın önceki anahtar kare (küçük resim için; çok hızlı), değilse tam kare.
    /// </summary>
    public static async Task<Kare?> AlAsync(Video v, long damga, int w, int h, bool hizli, CancellationToken iptal)
    {
        var arg = new List<string> { "-hide_banner", "-nostdin", "-v", "error" };
        if (hizli)
        {
            arg.Add("-noaccurate_seek");
        }

        arg.AddRange(new[]
        {
            "-ss", Arguman.Mikro(Math.Max(0, v.Tb.MikroAsagi(damga) - v.BaslangicUs)), "-i", v.Yol, "-map", "0:V:0", "-frames:v", "1",
            "-vf", "scale=" + w.ToString(CultureInfo.InvariantCulture) + ":" + h.ToString(CultureInfo.InvariantCulture) + ":flags=bilinear,format=bgra",
            "-f", "rawvideo", "-",
        });
        var boy = w * h * 4;
        var tampon = new byte[boy];
        var okunan = 0;
        await Surec.CalistirAsync(Motor.Ffmpeg, arg, iptal, ikili: async akis =>
        {
            while (okunan < boy)
            {
                var n = await akis.ReadAsync(tampon, okunan, boy - okunan, iptal).ConfigureAwait(false);
                if (n <= 0)
                {
                    break;
                }

                okunan += n;
            }
        }).ConfigureAwait(false);
        return okunan == boy ? new Kare(w, h, tampon, v.Saniye(damga)) : null;
    }
}

/// <summary>Kare zamanları (ileri / geri kare, anahtar kareler): istenen yerin çevresi okunur, saklanır.</summary>
internal sealed class KareDizini
{
    private const double Pencere = 10;
    private readonly Video _v;
    private readonly SortedSet<long> _kareler = new();
    private readonly SortedSet<long> _anahtarlar = new();
    private readonly HashSet<long> _okunan = new();
    private readonly object _kilit = new();

    public KareDizini(Video v)
    {
        _v = v;
    }

    public async Task HazirlaAsync(double saniye, CancellationToken iptal)
    {
        var p = (long)Math.Floor(Math.Max(0, saniye) / Pencere);
        foreach (var i in new[] { p, p - 1, p + 1 })
        {
            if (i < 0 || i * Pencere > _v.Saniye(_v.SonDamga))
            {
                continue;
            }

            lock (_kilit)
            {
                if (_okunan.Contains(i))
                {
                    continue;
                }
            }

            var l = await Inceleme.PaketlerAsync(_v, i * Pencere, (i + 1) * Pencere + 0.5, iptal).ConfigureAwait(false);
            lock (_kilit)
            {
                foreach (var pk in l)
                {
                    _kareler.Add(pk.Pts);
                    if (pk.Anahtar)
                    {
                        _anahtarlar.Add(pk.Pts);
                    }
                }

                _okunan.Add(i);
            }
        }
    }

    /// <summary>Verilen aralığın bütün pencereleri (zaman çizelgesindeki anahtar kare çizgileri, anahtar kare arama); daha uzunsa okunmaz.</summary>
    public async Task HazirlaAraligiAsync(double bas, double bit, CancellationToken iptal, double enCok = 200)
    {
        if (bit - bas > enCok + 1e-6)
        {
            return;
        }

        for (var i = (long)Math.Floor(Math.Max(0, bas) / Pencere); i * Pencere <= bit && !iptal.IsCancellationRequested; i++)
        {
            bool okundu;
            lock (_kilit)
            {
                okundu = _okunan.Contains(i);
            }

            if (okundu || i * Pencere > _v.Saniye(_v.SonDamga))
            {
                continue;
            }

            var l = await Inceleme.PaketlerAsync(_v, i * Pencere, (i + 1) * Pencere + 0.5, iptal).ConfigureAwait(false);
            lock (_kilit)
            {
                foreach (var pk in l)
                {
                    _kareler.Add(pk.Pts);
                    if (pk.Anahtar)
                    {
                        _anahtarlar.Add(pk.Pts);
                    }
                }

                _okunan.Add(i);
            }
        }
    }

    /// <summary>Saniyedeki (ya da hemen öncesindeki) kare.</summary>
    public long? Kare(double saniye)
    {
        var d = _v.Damga(saniye);
        lock (_kilit)
        {
            var alt = _kareler.GetViewBetween(long.MinValue, d);
            return alt.Count > 0 ? alt.Max : (_kareler.Count > 0 ? _kareler.Min : null);
        }
    }

    public long? Sonraki(long d)
    {
        lock (_kilit)
        {
            var ust = _kareler.GetViewBetween(d + 1, long.MaxValue);
            return ust.Count > 0 ? ust.Min : null;
        }
    }

    public long? Onceki(long d)
    {
        lock (_kilit)
        {
            var alt = _kareler.GetViewBetween(long.MinValue, d - 1);
            return alt.Count > 0 ? alt.Max : null;
        }
    }

    public long? SonrakiAnahtar(long d)
    {
        lock (_kilit)
        {
            var ust = _anahtarlar.GetViewBetween(d + 1, long.MaxValue);
            return ust.Count > 0 ? ust.Min : null;
        }
    }

    public long? OncekiAnahtar(long d)
    {
        lock (_kilit)
        {
            var alt = _anahtarlar.GetViewBetween(long.MinValue, d - 1);
            return alt.Count > 0 ? alt.Max : null;
        }
    }

    /// <summary>Aralıktaki anahtar karelerin zamanları (saniye; zaman çizelgesinde gösterilir).</summary>
    public List<double> Anahtarlar(double bas, double bit)
    {
        lock (_kilit)
        {
            return _anahtarlar.GetViewBetween(_v.Damga(bas), _v.Damga(bit)).Select(_v.Saniye).ToList();
        }
    }
}

/// <summary>Ses dalgası: bir ses izi düşük hızda çözülür, her 10 ms için en yüksek düzey saklanır (0..1).</summary>
internal sealed class SesDalgasi
{
    public const int SaniyedeKova = 100;
    private float[] _tepe = new float[0];

    public float[] Tepe => _tepe;

    public int Dolu { get; private set; }

    /// <summary>İlk kovanın videonun başına göre zamanı (saniye).</summary>
    public double Kayma { get; private set; }

    public bool Bitti { get; private set; }

    public event Action? Guncellendi;

    public async Task OkuAsync(Video v, int iz, CancellationToken iptal)
    {
        if (iz < 0 || iz >= v.Sesler.Count)
        {
            Bitti = true;
            return;
        }

        Kayma = v.Sesler[iz].Baslangic - v.Tb.Saniye(v.IlkDamga);
        var kova = (int)Math.Ceiling((v.Saniye(v.SonDamga) - Math.Min(0, Kayma) + 2) * SaniyedeKova) + 16;
        _tepe = new float[Math.Max(16, kova)];
        const int OrnekHz = 8000;
        const int KovaOrnek = OrnekHz / SaniyedeKova;
        var tampon = new byte[KovaOrnek * 2 * 64];
        var son = Environment.TickCount;
        await Surec.CalistirAsync(Motor.Ffmpeg, new[]
        {
            "-hide_banner", "-nostdin", "-v", "error", "-i", v.Yol, "-map", "0:a:" + iz.ToString(CultureInfo.InvariantCulture),
            "-ac", "1", "-ar", OrnekHz.ToString(CultureInfo.InvariantCulture), "-f", "s16le", "-",
        }, iptal, dusukOncelik: true, ikili: async akis =>
        {
            var tepe = 0;
            var say = 0;
            var artik = -1;
            while (true)
            {
                var n = await akis.ReadAsync(tampon, 0, tampon.Length, iptal).ConfigureAwait(false);
                if (n <= 0)
                {
                    break;
                }

                for (var i = 0; i < n; i++)
                {
                    int ornek;
                    if (artik < 0)
                    {
                        if (i + 1 < n)
                        {
                            ornek = (short)(tampon[i] | (tampon[i + 1] << 8));
                            i++;
                        }
                        else
                        {
                            artik = tampon[i];
                            continue;
                        }
                    }
                    else
                    {
                        ornek = (short)(artik | (tampon[i] << 8));
                        artik = -1;
                    }

                    var a = ornek < 0 ? -ornek : ornek;
                    if (a > tepe)
                    {
                        tepe = a;
                    }

                    if (++say == KovaOrnek)
                    {
                        if (Dolu < _tepe.Length)
                        {
                            _tepe[Dolu] = Math.Min(1f, tepe / 32768f);
                        }

                        Dolu++;
                        tepe = 0;
                        say = 0;
                    }
                }

                if (Environment.TickCount - son > 400)
                {
                    son = Environment.TickCount;
                    Guncellendi?.Invoke();
                }
            }
        }).ConfigureAwait(false);
        Bitti = true;
        Guncellendi?.Invoke();
    }
}
