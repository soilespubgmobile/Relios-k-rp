namespace ReliosKirp.Cekirdek;

/// <summary>
/// Önizleme oynatıcısı: motor görüntüyü (önizleme boyutunda) ve sesi ayrı ayrı çözer; ses saat olur, görüntü ona göre gösterilir.
/// Duraklatınca motor kapatılır; yeniden oynatınca kaldığı yerden başlatılır. Kırpılan dosyaya etkisi yoktur.
/// </summary>
internal sealed class Oynatici : IDisposable
{
    private const int KuyrukBoyu = 6;
    private readonly object _kilit = new();
    private readonly Queue<Kare> _kuyruk = new();
    private readonly System.Collections.Concurrent.ConcurrentBag<byte[]> _havuz = new();
    private readonly SemaphoreSlim _bos = new(KuyrukBoyu, KuyrukBoyu);
    private CancellationTokenSource? _cts;
    private ISesCikisi? _ses;
    private System.Diagnostics.Stopwatch? _saat;

    /// <summary>Oynatmanın başladığı yer (saniye). Oynarken değişmez: kareler de buna göre zamanlanır.</summary>
    private double _bas;

    /// <summary>Ses görüntüden önce bittiyse o ana kadar çalınan süre (saniye): saat oradan duvar saatiyle sürer.</summary>
    private double _sesSuresi;
    private bool _goruntuHazir;
    private bool _sesHazir;
    private bool _basladi;
    private bool _goruntuBitti;
    private bool _sesBitti;
    private bool _sesSaati;
    private int _kusak;

    public bool Oynuyor { get; private set; }

    /// <summary>Yalnızca denetimler: ses aygıtının yerine konan çıkış (ses aygıtı olmayan makinede de oynatmanın saati denensin).</summary>
    internal Func<ISesCikisi?>? SesAcici { get; set; }

    /// <summary>Oynatma bitince (videonun sonu) ya da motor hata verince.</summary>
    public event Action<string?>? Bitti;

    /// <summary>Saatin gösterdiği yer (saniye, videonun başına göre).</summary>
    public double Konum
    {
        get
        {
            lock (_kilit)
            {
                if (!Oynuyor || !_basladi)
                {
                    return _bas;
                }

                if (_sesSaati && _ses is not null)
                {
                    return _bas + (double)_ses.Calinan / SesCikisi.Hz;
                }

                return _bas + _sesSuresi + (_saat?.Elapsed.TotalSeconds ?? 0);
            }
        }
    }

    /// <param name="anahtar">Başlangıçtaki karenin (ya da hemen öncesinin) anahtar karesi, biliniyorsa (bkz. Kareler.KonumArgumanlari).</param>
    public void Baslat(Video v, double t, int w, int h, int sesIzi, long? anahtar = null)
    {
        Durdur();
        var kusak = ++_kusak;
        var cts = new CancellationTokenSource();
        lock (_kilit)
        {
            _cts = cts;
            _bas = Math.Max(0, t);
            _sesSuresi = 0;
            _goruntuHazir = false;
            _sesHazir = sesIzi < 0 || v.Sesler.Count == 0 || (Ortam.Denetimde && SesAcici is null);
            _basladi = false;
            _goruntuBitti = false;
            _sesBitti = _sesHazir;
            _saat = null;
            Oynuyor = true;
            _ses = _sesHazir ? null : SesAcici is { } ac ? ac() : SesCikisi.Ac();
            _sesSaati = _ses is not null;
            if (_ses is null)
            {
                _sesHazir = true;
                _sesBitti = true;
            }
        }

        var ss = Kareler.KonumArgumanlari(v, v.Damga(_bas), anahtar);
        var fps = Math.Min(60, v.KareHizi > 1 ? v.KareHizi : 30);
        var fpsYazi = fps.ToString("0.###", CultureInfo.InvariantCulture);
        _ = Task.Run(() => GoruntuAsync(v, ss, fps, fpsYazi, w, h, kusak, cts.Token));
        var ses = _ses;
        if (ses is not null)
        {
            _ = Task.Run(() => SesAsync(v, ss, sesIzi, ses, kusak, cts.Token));
        }
    }

    private static string[] Birlestir(params string[][] parcalar) => parcalar.SelectMany(x => x).ToArray();

    /// <summary>Gösterilen kareyi geri verir: belleği sonraki karede yeniden kullanılır (saniyede yüzlerce MB ayrılmasın).</summary>
    public void Birak(Kare k)
    {
        if (_havuz.Count < KuyrukBoyu + 2)
        {
            _havuz.Add(k.Bgra);
        }
    }

    /// <summary>Gösterilme zamanı gelmiş en son kare (daha eskiler atılır); yoksa null. Gösterildikten sonra Birak'a verilir.</summary>
    public Kare? SiradakiKare()
    {
        Kare? son = null;
        var bitti = false;
        lock (_kilit)
        {
            if (!Oynuyor)
            {
                return null;
            }

            if (!_basladi)
            {
                if (_goruntuHazir && _sesHazir)
                {
                    BaslatSaati();
                }
                else
                {
                    return null;
                }
            }
        }

        var konum = Konum;
        lock (_kilit)
        {
            while (_kuyruk.Count > 0 && _kuyruk.Peek().Zaman <= konum + 0.004)
            {
                if (son is not null)
                {
                    Birak(son);
                }

                son = _kuyruk.Dequeue();
                _bos.Release();
            }

            if (_kuyruk.Count == 0 && _goruntuBitti && _sesBitti)
            {
                bitti = true;
            }
        }

        if (bitti)
        {
            var b = son?.Zaman;
            Durdur(b ?? Konum);
            Bitti?.Invoke(null);
        }

        return son;
    }

    public void Durdur() => Durdur(Konum);

    /// <summary>Oynatmayı durdurur; kusak verilirse yalnızca o oynatmayı (arkadaki bir iş bu arada başlatılan yenisini durdurmasın).</summary>
    private bool Durdur(double konum, int? kusak = null)
    {
        CancellationTokenSource? cts;
        ISesCikisi? ses;
        lock (_kilit)
        {
            if (!Oynuyor || (kusak is not null && kusak != _kusak))
            {
                return false;
            }

            _bas = konum;
            Oynuyor = false;
            cts = _cts;
            _cts = null;
            ses = _ses;
            _ses = null;
            while (_kuyruk.Count > 0)
            {
                _kuyruk.Dequeue();
                _bos.Release();
            }
        }

        cts?.Cancel();
        ses?.Dispose();
        return true;
    }

    private void BaslatSaati()
    {
        _basladi = true;
        if (_sesSaati && _ses is not null)
        {
            _ses.Baslat();
        }
        else
        {
            _saat = System.Diagnostics.Stopwatch.StartNew();
        }
    }

    private async Task GoruntuAsync(Video v, (string[] Girdi, long Hedef) ss, double fps, string fpsYazi, int w, int h, int kusak, CancellationToken iptal)
    {
        string? hata = null;
        try
        {
            var boy = w * h * 4;
            var i = 0;
            var hedef = ss.Hedef.ToString(CultureInfo.InvariantCulture);
            var sonuc = await Surec.CalistirAsync(Motor.Ffmpeg, Birlestir(new[] { "-hide_banner", "-nostdin", "-v", "error" }, ss.Girdi, new[]
            {
                "-i", v.Yol, "-map", "0:V:0", "-an", "-sn",
                // Konumdaki kareden başlar, zaman oradan sayılır (bkz. Kareler.KonumArgumanlari). start_time=0: değişken kare hızında
                // ilk kare gecikse de görüntü sesin gerisine ya da önüne düşmez.
                "-vf", "trim=start_pts=" + hedef + ",setpts=PTS-(" + hedef + "),fps=" + fpsYazi + ":start_time=0,scale=" +
                       w.ToString(CultureInfo.InvariantCulture) + ":" + h.ToString(CultureInfo.InvariantCulture) + ":flags=bilinear,format=bgra",
                "-f", "rawvideo", "-",
            }), iptal, ikili: async akis =>
            {
                while (!iptal.IsCancellationRequested)
                {
                    if (!_havuz.TryTake(out var tampon) || tampon.Length != boy)
                    {
                        tampon = new byte[boy];
                    }

                    var n = 0;
                    while (n < boy)
                    {
                        var r = await akis.ReadAsync(tampon, n, boy - n, iptal).ConfigureAwait(false);
                        if (r <= 0)
                        {
                            return;
                        }

                        n += r;
                    }

                    await _bos.WaitAsync(iptal).ConfigureAwait(false);
                    lock (_kilit)
                    {
                        if (kusak != _kusak || !Oynuyor)
                        {
                            _bos.Release();
                            return;
                        }

                        _kuyruk.Enqueue(new Kare(w, h, tampon, _bas + i / fps));
                        _goruntuHazir = true;
                    }

                    i++;
                }
            }).ConfigureAwait(false);
            if (!sonuc.Iptal && sonuc.Kod != 0 && i == 0)
            {
                hata = Hatalar.Okuma(sonuc.Hata);
            }
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex) when (ex is MotorHatasi or IOException or ObjectDisposedException)
        {
            hata = ex.Message;
        }

        lock (_kilit)
        {
            if (kusak != _kusak)
            {
                return;
            }

            _goruntuBitti = true;
            _goruntuHazir = true; // kare gelmese de saat başlasın (yoksa ses beklerdi)
        }

        if (hata is not null)
        {
            Gunluk.Yaz("Önizleme görüntüsü: " + hata);
            if (Durdur(Konum, kusak))
            {
                Bitti?.Invoke(hata);
            }
        }
    }

    private async Task SesAsync(Video v, (string[] Girdi, long Hedef) ss, int sesIzi, ISesCikisi ses, int kusak, CancellationToken iptal)
    {
        try
        {
            // Görüntünün ilk karesinin dosyadaki zamanından (örnek doğruluğuyla; zaman oradan sayılır).
            var basUs = v.Tb.MikroAsagi(ss.Hedef);
            var bas = Arguman.Mikro(basUs);
            var kes = basUs > 0 ? "atrim=start=" + bas + "," : "";
            await Surec.CalistirAsync(Motor.Ffmpeg, Birlestir(new[] { "-hide_banner", "-nostdin", "-v", "error" }, ss.Girdi, new[]
            {
                "-i", v.Yol, "-map", "0:a:" + sesIzi.ToString(CultureInfo.InvariantCulture),
                // Ses görüntüyle aynı anda başlar: geç başlayan izin başı ve izdeki boşluklar sessizlikle dolar.
                "-vn", "-sn", "-af", kes + "asetpts=PTS-(" + bas + ")/TB,aresample=async=1:first_pts=0",
                "-ac", "2", "-ar", SesCikisi.Hz.ToString(CultureInfo.InvariantCulture), "-f", "s16le", "-",
            }), iptal, ikili: akis => ses.CalAsync(akis, () =>
            {
                lock (_kilit)
                {
                    if (kusak == _kusak)
                    {
                        _sesHazir = true;
                    }
                }
            }, iptal)).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex) when (ex is MotorHatasi or IOException or ObjectDisposedException)
        {
            Gunluk.Yaz("Önizleme sesi: " + ex.Message);
        }

        lock (_kilit)
        {
            if (kusak == _kusak && Oynuyor)
            {
                // Ses görüntüden önce bittiyse saat, sesin bittiği yerden duvar saatiyle sürer. Başlangıç yeri (_bas) değişmez: sıradaki
                // kareler ona göre zamanlanır (eskiden _bas'a eklenince sonraki kareler ses süresi kadar geç gösteriliyor, görüntü donuyordu).
                if (_basladi && _sesSaati && _ses is not null)
                {
                    _sesSuresi = (double)_ses.Calinan / SesCikisi.Hz;
                    _saat = System.Diagnostics.Stopwatch.StartNew();
                }

                _sesSaati = false;
                _sesHazir = true;
                _sesBitti = true;
            }
        }
    }

    public void Dispose()
    {
        Durdur();
        _bos.Dispose();
    }
}
