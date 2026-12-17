using System.Runtime.InteropServices;

namespace ReliosKirp.Cekirdek;

/// <summary>Önizleme sesinin çalındığı yer; oynatmanın saati odur. Windows'un ses çıkışı (<see cref="SesCikisi"/>); denetimlerde sahtesi.</summary>
internal interface ISesCikisi : IDisposable
{
    /// <summary>Çalınan örnek sayısı (<see cref="SesCikisi.Hz"/>).</summary>
    long Calinan { get; }

    /// <summary>Çalmaya başlar (açılınca duraklatılmış bekler).</summary>
    void Baslat();

    /// <summary>Akıştaki sesi (48 kHz s16le stereo) çalar; ilk tamponlar hazır olunca <paramref name="ilkTampon"/>; çalınması bitince döner.</summary>
    Task CalAsync(Stream akis, Action? ilkTampon, CancellationToken iptal);
}

/// <summary>
/// Önizleme sesi: Windows'un kendi ses çıkışı (waveOut; 48 kHz, 16 bit, stereo). Saat olarak çalınan örnek sayısı kullanılır,
/// görüntü buna göre gösterilir. Ses aygıtı yoksa açılmaz (önizleme sessiz sürer).
/// </summary>
internal sealed class SesCikisi : ISesCikisi
{
    public const int Hz = 48000;
    private const int KareBayt = 4;
    private const int TamponSayisi = 6;
    private const int TamponOrnek = Hz / 20; // 50 ms
    private const int BaslikBoyu = 48; // WAVEHDR (x64)
    private const uint WhdrDone = 1;
    private readonly IntPtr[] _basliklar = new IntPtr[TamponSayisi];
    private readonly IntPtr[] _veriler = new IntPtr[TamponSayisi];
    private readonly bool[] _yazildi = new bool[TamponSayisi];
    private readonly object _kilit = new();
    private IntPtr _aygit;
    private long _sarmaOnce;
    private uint _sonKonum;
    private bool _kapali;

    private SesCikisi(IntPtr aygit)
    {
        _aygit = aygit;
        for (var i = 0; i < TamponSayisi; i++)
        {
            _basliklar[i] = Marshal.AllocHGlobal(BaslikBoyu);
            _veriler[i] = Marshal.AllocHGlobal(TamponOrnek * KareBayt);
            for (var o = 0; o < BaslikBoyu; o += 8)
            {
                Marshal.WriteInt64(_basliklar[i], o, 0);
            }
        }
    }

    /// <summary>Ses aygıtı açılamazsa null (ör. aygıt yok).</summary>
    public static SesCikisi? Ac()
    {
        var f = new WaveFormatEx
        {
            FormatTag = 1,
            Kanal = 2,
            OrnekHizi = Hz,
            SaniyeBayt = Hz * KareBayt,
            Blok = KareBayt,
            Bit = 16,
            Ek = 0,
        };
        var r = waveOutOpen(out var h, WaveMapper, ref f, IntPtr.Zero, IntPtr.Zero, 0);
        if (r != 0 || h == IntPtr.Zero)
        {
            Gunluk.Yaz("Ses çıkışı açılamadı (" + r.ToString(CultureInfo.InvariantCulture) + "); önizleme sessiz.");
            return null;
        }

        _ = waveOutPause(h); // saat, görüntü hazır olunca başlar
        return new SesCikisi(h);
    }

    /// <summary>Çalınan örnek sayısı (aygıtın sayacı 32 bitte sarar; burada sarmalar eklenir).</summary>
    public long Calinan
    {
        get
        {
            lock (_kilit)
            {
                if (_kapali)
                {
                    return _sarmaOnce + _sonKonum;
                }

                var t = new MmTime { Tur = 2 }; // TIME_SAMPLES
                if (waveOutGetPosition(_aygit, ref t, (uint)Marshal.SizeOf<MmTime>()) != 0 || (t.Tur != 2 && t.Tur != 4))
                {
                    return _sarmaOnce + _sonKonum;
                }

                if (t.Tur == 4)
                {
                    t.Deger /= KareBayt; // aygıt örnek yerine bayt verdi
                }

                if (t.Deger < _sonKonum && _sonKonum - t.Deger > 0x80000000u)
                {
                    _sarmaOnce += 0x100000000L;
                }

                _sonKonum = t.Deger;
                return _sarmaOnce + t.Deger;
            }
        }
    }

    public void Baslat()
    {
        lock (_kilit)
        {
            if (!_kapali)
            {
                _ = waveOutRestart(_aygit);
            }
        }
    }

    /// <summary>i. tampon kullanılabilir mi (çalınması bittiyse başlığı bırakılır); ses kapandıysa null.</summary>
    private bool? Bosaldi(int i)
    {
        lock (_kilit)
        {
            if (_kapali)
            {
                return null;
            }

            if (_yazildi[i])
            {
                if ((unchecked((uint)Marshal.ReadInt32(_basliklar[i], 24)) & WhdrDone) == 0)
                {
                    return false;
                }

                _ = waveOutUnprepareHeader(_aygit, _basliklar[i], BaslikBoyu);
                _yazildi[i] = false;
            }

            return true;
        }
    }

    /// <summary>Sesi i. tampona koyup çalma sırasına verir. Ses kapandıysa ya da aygıt almadıysa false.</summary>
    private bool Yaz(int i, byte[] ses, int n)
    {
        lock (_kilit)
        {
            if (_kapali)
            {
                return false;
            }

            Marshal.Copy(ses, 0, _veriler[i], n);
            var b = _basliklar[i];
            Marshal.WriteIntPtr(b, 0, _veriler[i]);
            Marshal.WriteInt32(b, 8, n);
            Marshal.WriteInt32(b, 12, 0);
            Marshal.WriteInt64(b, 16, 0);
            Marshal.WriteInt32(b, 24, 0);
            Marshal.WriteInt32(b, 28, 0);
            Marshal.WriteInt64(b, 32, 0);
            Marshal.WriteInt64(b, 40, 0);
            if (waveOutPrepareHeader(_aygit, b, BaslikBoyu) != 0)
            {
                return false;
            }

            if (waveOutWrite(_aygit, b, BaslikBoyu) != 0)
            {
                _ = waveOutUnprepareHeader(_aygit, b, BaslikBoyu);
                return false;
            }

            _yazildi[i] = true;
            return true;
        }
    }

    /// <summary>Akıştaki sesi (48 kHz s16le stereo) çalar; akış bitince, iptal edilince ya da ses kapatılınca döner.</summary>
    public async Task CalAsync(Stream akis, Action? ilkTampon, CancellationToken iptal)
    {
        var yerel = new byte[TamponOrnek * KareBayt];
        var ilk = true;
        var bitti = false;
        while (!bitti && !iptal.IsCancellationRequested)
        {
            for (var i = 0; i < TamponSayisi && !bitti; i++)
            {
                // Tampon boşalana kadar bekle.
                bool? bos;
                while ((bos = Bosaldi(i)) == false)
                {
                    await Task.Delay(5, iptal).ConfigureAwait(false);
                }

                if (bos is null)
                {
                    return;
                }

                var n = 0;
                while (n < yerel.Length)
                {
                    var r = await akis.ReadAsync(yerel, n, yerel.Length - n, iptal).ConfigureAwait(false);
                    if (r <= 0)
                    {
                        bitti = true;
                        break;
                    }

                    n += r;
                }

                n -= n % KareBayt;
                if (n == 0)
                {
                    break;
                }

                if (!Yaz(i, yerel, n))
                {
                    return;
                }

                if (ilk && (i == TamponSayisi - 1 || bitti))
                {
                    ilk = false;
                    ilkTampon?.Invoke();
                }
            }
        }

        if (ilk)
        {
            ilkTampon?.Invoke();
        }

        // Kalanlar çalınsın.
        for (var i = 0; i < TamponSayisi; i++)
        {
            while (Bosaldi(i) == false)
            {
                await Task.Delay(10, iptal).ConfigureAwait(false);
            }
        }
    }

    public void Dispose()
    {
        // Çalan iş parçacığı o sırada tampona yazıyor olabilir: bellek ancak kilit alınınca bırakılır, sonra kimse dokunmaz.
        lock (_kilit)
        {
            if (_kapali)
            {
                return;
            }

            _kapali = true;
            _ = waveOutReset(_aygit);
            for (var i = 0; i < TamponSayisi; i++)
            {
                if (_yazildi[i])
                {
                    _ = waveOutUnprepareHeader(_aygit, _basliklar[i], BaslikBoyu);
                }
            }

            _ = waveOutClose(_aygit);
            _aygit = IntPtr.Zero;
            for (var i = 0; i < TamponSayisi; i++)
            {
                Marshal.FreeHGlobal(_basliklar[i]);
                Marshal.FreeHGlobal(_veriler[i]);
            }
        }
    }

    private const uint WaveMapper = 0xFFFFFFFF;

    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    private struct WaveFormatEx
    {
        public ushort FormatTag;
        public ushort Kanal;
        public uint OrnekHizi;
        public uint SaniyeBayt;
        public ushort Blok;
        public ushort Bit;
        public ushort Ek;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct MmTime
    {
        public uint Tur;
        public uint Deger;
        public uint Dolgu;
    }

    [DllImport("winmm.dll")]
    private static extern int waveOutOpen(out IntPtr hwo, uint uDeviceID, ref WaveFormatEx pwfx, IntPtr dwCallback, IntPtr dwInstance, uint fdwOpen);

    [DllImport("winmm.dll")]
    private static extern int waveOutPrepareHeader(IntPtr hwo, IntPtr pwh, int cbwh);

    [DllImport("winmm.dll")]
    private static extern int waveOutUnprepareHeader(IntPtr hwo, IntPtr pwh, int cbwh);

    [DllImport("winmm.dll")]
    private static extern int waveOutWrite(IntPtr hwo, IntPtr pwh, int cbwh);

    [DllImport("winmm.dll")]
    private static extern int waveOutPause(IntPtr hwo);

    [DllImport("winmm.dll")]
    private static extern int waveOutRestart(IntPtr hwo);

    [DllImport("winmm.dll")]
    private static extern int waveOutReset(IntPtr hwo);

    [DllImport("winmm.dll")]
    private static extern int waveOutClose(IntPtr hwo);

    [DllImport("winmm.dll")]
    private static extern int waveOutGetPosition(IntPtr hwo, ref MmTime pmmt, uint cbmmt);
}
