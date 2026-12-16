using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ReliosKirp.Cekirdek;

namespace ReliosKirp.Arayuz;

/// <summary>Soru / bilgi kutusu (Relios tarzı): başlık, açıklama, bir ya da iki düğme.</summary>
internal sealed class Kutu : Window
{
    public Kutu(string baslik, string aciklama, string evet, string? hayir = null, bool tehlike = false, bool uyari = false)
    {
        Parca.PencereyiHazirla(this, baslik);
        SizeToContent = SizeToContent.Height;
        Width = 440;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        var kok = new StackPanel { Margin = new Thickness(22, 6, 22, 20) };
        var bs = Parca.Yan(10, Parca.Simge(uyari || tehlike ? Parca.SUyari : Parca.SBilgi, 18, uyari || tehlike ? "Uyari" : "Vurgu"),
            Parca.Yazi(baslik, 17, "Yazi1", kalin: true, sar: true));
        kok.Children.Add(bs);
        var a = Parca.Yazi(aciklama, 13.5, "Yazi2", sar: true);
        a.Margin = new Thickness(0, 10, 0, 18);
        kok.Children.Add(a);
        var dugmeler = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        if (hayir is not null)
        {
            var h = Parca.Dugme(hayir, "KutuIkincil", (_, _) => { DialogResult = false; }, null);
            h.IsCancel = true;
            h.Margin = new Thickness(0, 0, 10, 0);
            dugmeler.Children.Add(h);
        }

        var e = Parca.Dugme(evet, tehlike ? "Tehlike" : "KutuBirincil", (_, _) => { DialogResult = true; }, null);
        e.Height = 40;
        e.IsDefault = true;
        dugmeler.Children.Add(e);
        kok.Children.Add(dugmeler);
        Content = Parca.Cerceve(this, kok, kucult: false);
        PreviewKeyDown += (_, k) =>
        {
            if (k.Key == Key.Escape)
            {
                DialogResult = false;
            }
        };
        Loaded += (_, _) => e.Focus();
    }

    /// <summary>Denetimlerde kutu açılmaz; son kutunun başlığı burada tutulur.</summary>
    public static string? SonKutu { get; private set; }

    /// <summary>Denetimlerde soruların yanıtı.</summary>
    public static bool DenetimYaniti { get; set; } = true;

    public static bool Sor(Window? sahip, string baslik, string aciklama, string evet, string hayir, bool tehlike = false)
    {
        if (Ortam.Denetimde)
        {
            SonKutu = baslik;
            Gunluk.Yaz("Kutu (denetim): " + baslik + " | " + aciklama);
            return DenetimYaniti;
        }

        var k = new Kutu(baslik, aciklama, evet, hayir, tehlike);
        if (sahip is { IsVisible: true })
        {
            k.Owner = sahip;
        }
        else
        {
            k.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }

        return k.ShowDialog() == true;
    }

    public static void Goster(Window? sahip, string baslik, string aciklama, bool uyari = false)
    {
        if (Ortam.Denetimde)
        {
            SonKutu = baslik;
            Gunluk.Yaz("Kutu (denetim): " + baslik + " | " + aciklama);
            return;
        }

        var k = new Kutu(baslik, aciklama, "Tamam", null, uyari: uyari);
        if (sahip is { IsVisible: true })
        {
            k.Owner = sahip;
        }
        else
        {
            k.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }

        k.ShowDialog();
    }
}
