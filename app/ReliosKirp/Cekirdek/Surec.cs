using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace ReliosKirp.Cekirdek;

internal sealed class SurecSonucu
{
    public int Kod { get; set; }

    public string Cikti { get; set; } = "";

    /// <summary>Hata çıktısının ilk 20 ve son 60 satırı.</summary>
    public string Hata { get; set; } = "";

    public bool Iptal { get; set; }
}

/// <summary>Motoru (video okuyucu / yazıcı) çalıştırır: çıktıyı okur, iptalde kapatır. Program kapanınca motor da kapanır (Windows'ta iş nesnesi).</summary>
internal static class Surec
{
    public static async Task<SurecSonucu> CalistirAsync(
        string exe,
        IReadOnlyList<string> argumanlar,
        CancellationToken iptal,
        Action<string>? satir = null,
        bool ciktiTopla = true,
        bool dusukOncelik = false,
        Func<Stream, Task>? ikili = null)
    {
        iptal.ThrowIfCancellationRequested();
        var psi = new ProcessStartInfo
        {
            FileName = exe,
            Arguments = Arguman.Birlestir(argumanlar),
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = false,
            StandardOutputEncoding = new UTF8Encoding(false),
            StandardErrorEncoding = new UTF8Encoding(false),
        };
        var p = new Process { StartInfo = psi, EnableRaisingEvents = true };
        var sonuc = new SurecSonucu();
        var ilkHatalar = new List<string>();
        var hataKuyrugu = new Queue<string>();
        var hataKilit = new object();
        p.ErrorDataReceived += (_, e) =>
        {
            if (e.Data is null)
            {
                return;
            }

            lock (hataKilit)
            {
                if (ilkHatalar.Count < 20)
                {
                    ilkHatalar.Add(e.Data);
                    return;
                }

                hataKuyrugu.Enqueue(e.Data);
                while (hataKuyrugu.Count > 60)
                {
                    hataKuyrugu.Dequeue();
                }
            }
        };

        try
        {
            if (!p.Start())
            {
                throw new MotorHatasi("Motor başlatılamadı.");
            }
        }
        catch (Win32Exception ex)
        {
            throw new MotorHatasi("Motor başlatılamadı: " + ex.Message);
        }

        IsNesnesi.Ekle(p);
        if (dusukOncelik)
        {
            try
            {
                p.PriorityClass = ProcessPriorityClass.BelowNormal;
            }
            catch (Exception ex) when (ex is InvalidOperationException or Win32Exception or NotSupportedException)
            {
                // önemsiz
            }
        }

        p.BeginErrorReadLine();
        using var kayit = iptal.Register(() =>
        {
            sonuc.Iptal = true;
            try
            {
                if (!p.HasExited)
                {
                    p.Kill();
                }
            }
            catch (Exception ex) when (ex is InvalidOperationException or Win32Exception or NotSupportedException)
            {
                // zaten kapandı
            }
        });

        try
        {
            if (ikili is not null)
            {
                await ikili(p.StandardOutput.BaseStream).ConfigureAwait(false);
                // Okuyucu erken bıraktıysa motor yazmaya çalışırken takılmasın.
                try
                {
                    var tampon = new byte[65536];
                    while (await p.StandardOutput.BaseStream.ReadAsync(tampon, 0, tampon.Length).ConfigureAwait(false) > 0)
                    {
                    }
                }
                catch (Exception ex) when (ex is IOException or ObjectDisposedException)
                {
                }
            }
            else
            {
                var sb = ciktiTopla ? new StringBuilder() : null;
                string? s;
                while ((s = await p.StandardOutput.ReadLineAsync().ConfigureAwait(false)) is not null)
                {
                    sb?.AppendLine(s);
                    satir?.Invoke(s);
                }

                sonuc.Cikti = sb?.ToString() ?? "";
            }
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException)
        {
            if (!sonuc.Iptal)
            {
                Oldur(p);
                throw new MotorHatasi("Motorun çıktısı okunamadı: " + ex.Message);
            }
        }
        catch
        {
            Oldur(p); // okuyan taraf vazgeçtiyse motor arkada açık kalmaz
            throw;
        }

        await Task.Run(() => p.WaitForExit()).ConfigureAwait(false);
        sonuc.Kod = p.ExitCode;
        lock (hataKilit)
        {
            sonuc.Hata = string.Join("\n", ilkHatalar.Concat(hataKuyrugu));
        }

        p.Dispose();
        if (sonuc.Iptal || iptal.IsCancellationRequested)
        {
            sonuc.Iptal = true;
        }

        return sonuc;
    }

    private static void Oldur(Process p)
    {
        try
        {
            if (!p.HasExited)
            {
                p.Kill();
                p.WaitForExit(5000);
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or Win32Exception or NotSupportedException)
        {
            // zaten kapandı
        }
        finally
        {
            p.Dispose();
        }
    }
}

internal sealed class MotorHatasi : Exception
{
    public MotorHatasi(string mesaj)
        : base(mesaj)
    {
    }
}

/// <summary>Windows iş nesnesi: program kapanınca (çökse de) başlattığı motorlar da kapanır.</summary>
internal static class IsNesnesi
{
    private static IntPtr _is = IntPtr.Zero;
    private static bool _denendi;
    private static readonly object Kilit = new();

    public static void Ekle(Process p)
    {
        if (Environment.OSVersion.Platform != PlatformID.Win32NT)
        {
            return;
        }

        lock (Kilit)
        {
            if (!_denendi)
            {
                _denendi = true;
                _is = Olustur();
            }

            if (_is == IntPtr.Zero)
            {
                return;
            }

            try
            {
                AssignProcessToJobObject(_is, p.Handle);
            }
            catch (Exception ex) when (ex is InvalidOperationException or Win32Exception)
            {
                // süreç zaten kapandıysa
            }
        }
    }

    private static IntPtr Olustur()
    {
        var h = CreateJobObjectW(IntPtr.Zero, null);
        if (h == IntPtr.Zero)
        {
            return IntPtr.Zero;
        }

        var bilgi = new JOBOBJECT_EXTENDED_LIMIT_INFORMATION();
        bilgi.BasicLimitInformation.LimitFlags = 0x2000; // JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE
        var boy = Marshal.SizeOf(typeof(JOBOBJECT_EXTENDED_LIMIT_INFORMATION));
        var ptr = Marshal.AllocHGlobal(boy);
        try
        {
            Marshal.StructureToPtr(bilgi, ptr, false);
            if (!SetInformationJobObject(h, 9, ptr, (uint)boy))
            {
                CloseHandle(h);
                return IntPtr.Zero;
            }
        }
        finally
        {
            Marshal.FreeHGlobal(ptr);
        }

        return h;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct JOBOBJECT_BASIC_LIMIT_INFORMATION
    {
        public long PerProcessUserTimeLimit;
        public long PerJobUserTimeLimit;
        public uint LimitFlags;
        public UIntPtr MinimumWorkingSetSize;
        public UIntPtr MaximumWorkingSetSize;
        public uint ActiveProcessLimit;
        public UIntPtr Affinity;
        public uint PriorityClass;
        public uint SchedulingClass;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct IO_COUNTERS
    {
        public ulong ReadOperationCount;
        public ulong WriteOperationCount;
        public ulong OtherOperationCount;
        public ulong ReadTransferCount;
        public ulong WriteTransferCount;
        public ulong OtherTransferCount;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct JOBOBJECT_EXTENDED_LIMIT_INFORMATION
    {
        public JOBOBJECT_BASIC_LIMIT_INFORMATION BasicLimitInformation;
        public IO_COUNTERS IoInfo;
        public UIntPtr ProcessMemoryLimit;
        public UIntPtr JobMemoryLimit;
        public UIntPtr PeakProcessMemoryUsed;
        public UIntPtr PeakJobMemoryUsed;
    }

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr CreateJobObjectW(IntPtr attr, string? ad);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetInformationJobObject(IntPtr job, int sinif, IntPtr bilgi, uint boy);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AssignProcessToJobObject(IntPtr job, IntPtr surec);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr h);
}
