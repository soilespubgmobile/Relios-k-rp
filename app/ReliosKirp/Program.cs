using System.Windows;
using ReliosKirp.Arayuz;
using ReliosKirp.Cekirdek;

namespace ReliosKirp;

/// <summary>
/// Giriş noktası. Kipler:
///   (yok) [video]     pencere (verilen video açılır: "Birlikte aç" ya da exe'nin üstüne bırakma)
///   --birim-kontrol, --motor-kontrol, --kesim-kontrol, --pencere-kontrol: GitHub denetimleri
/// Programın internete bağlanan hiçbir kodu yoktur; kurulum gerektirmez, yalnızca kullanıcının kendi klasörüne yazar.
/// </summary>
internal static class Program
{
    internal static string[] Argumanlar = Array.Empty<string>();

    [STAThread]
    private static int Main(string[] args)
    {
        Argumanlar = args;
        try
        {
            var denetim = Kontrol.Denetimler.Kip(args);
            if (denetim is not null)
            {
                Ortam.Denetimde = true;
                return Kontrol.Denetimler.Calistir(denetim, args);
            }

            Gunluk.Yaz("Relios Kırp " + Sabitler.Surum + " açıldı.");
            var app = Uygulama();
            try
            {
                Motor.Hazirla();
            }
            catch (Exception ex) when (ex is MotorHatasi or IOException or UnauthorizedAccessException)
            {
                Gunluk.Hata("Motor", ex);
                Kutu.Goster(null, "Relios Kırp açılamadı", "Programın video motoru hazırlanamadı: " + ex.Message +
                                                          "\n\nProgramı yeniden indirip yeniden açmayı dene.", uyari: true);
                return 2;
            }

            var pencere = new AnaPencere(Ayarlar.Oku());
            var video = args.FirstOrDefault(a => !a.StartsWith("--", StringComparison.Ordinal) && File.Exists(a));
            if (video is not null)
            {
                pencere.Loaded += (_, _) => _ = pencere.VideoAcAsync(Path.GetFullPath(video));
            }

            app.ShutdownMode = ShutdownMode.OnMainWindowClose;
            return app.Run(pencere);
        }
        catch (Exception ex)
        {
            Gunluk.Hata("Program", ex);
            if (!Ortam.Denetimde && Environment.UserInteractive)
            {
                MessageBox.Show("Relios Kırp beklenmedik bir hatayla karşılaştı:\n\n" + ex.GetBaseException().Message +
                                "\n\nAyrıntı günlüğe yazıldı: " + Gunluk.Yol, Sabitler.Ad, MessageBoxButton.OK, MessageBoxImage.Error);
            }

            return 1;
        }
    }

    internal static string? Arguman(string ad)
    {
        for (var i = 0; i < Argumanlar.Length - 1; i++)
        {
            if (string.Equals(Argumanlar[i], ad, StringComparison.OrdinalIgnoreCase))
            {
                return Argumanlar[i + 1];
            }
        }

        return null;
    }

    internal static Application Uygulama()
    {
        if (Application.Current is { } mevcut)
        {
            return mevcut;
        }

        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Resources.MergedDictionaries.Add(new Tema());
        app.DispatcherUnhandledException += (_, e) =>
        {
            Gunluk.Hata("Arayüz", e.Exception);
            e.Handled = true;
            if (Ortam.Denetimde)
            {
                Kontrol.Denetimler.ArayuzHatasi = e.Exception;
                return;
            }

            MessageBox.Show("Relios Kırp'ta beklenmedik bir hata oldu:\n\n" + e.Exception.GetBaseException().Message +
                            "\n\nAyrıntı günlüğe yazıldı.", Sabitler.Ad, MessageBoxButton.OK, MessageBoxImage.Warning);
        };
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            Gunluk.Hata("Arka plan", e.Exception);
            e.SetObserved();
        };
        return app;
    }
}
