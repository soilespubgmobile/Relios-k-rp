using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using ReliosKirp.Cekirdek;

namespace ReliosKirp.Arayuz;

/// <summary>Arayüzün ortak parçaları (Relios Restore'la aynı tasarım dili): yazı, simge, kart, düğme, başlık çubuğu, çerçeve.</summary>
internal static class Parca
{
    // Segoe Fluent Icons (Windows 11) / Segoe MDL2 Assets (Windows 10): ikisinde de aynı kod noktaları.
    public const string SKalkan = "";
    public const string STamam = "";
    public const string SCarpi = "";
    public const string SUyari = "";
    public const string SGecmis = "";
    public const string SAyarlar = "";
    public const string SGeri = "";
    public const string SGuc = "";
    public const string SKucult = "";
    public const string SKapat = "";
    public const string SDonen = "";
    public const string SBilgi = "";
    public const string SMesaj = "";
    public const string SKlasor = "";
    public const string SSil = "";
    public const string SYenile = "";
    public const string SVarsayilan = "\uE7A7";
    public const string SKaydet = "\uE74E";
    public const string SFabrika = "\uE777";
    public const string SBuyut = "\uE922";
    public const string SGeriBoyut = "\uE923";
    public const string SVideo = "\uE714";
    public const string SAc = "\uE8E5";
    public const string SOynat = "\uE768";
    public const string SDuraklat = "\uE769";
    public const string SOnceki = "\uE892";
    public const string SSonraki = "\uE893";
    public const string SSol = "\uE76B";
    public const string SSag = "\uE76C";
    public const string SEkle = "\uE710";
    public const string SKes = "\uE8C6";
    public const string SBayrak = "\uE7C1";
    public const string SYakin = "\uE8A3";
    public const string SUzak = "\uE71F";
    public const string SSes = "\uE767";

    public static Brush F(string ad) => (Brush)Application.Current.FindResource(ad);

    public static Style Stil(string ad) => (Style)Application.Current.FindResource(ad);

    public static FontFamily YaziTipi => (FontFamily)Application.Current.FindResource("Yazi");

    public static FontFamily SimgeTipi => (FontFamily)Application.Current.FindResource("Simge");

    public static TextBlock Yazi(string metin, double boyut = 14, string renk = "Yazi1", bool kalin = false, bool sar = false)
    {
        var t = new TextBlock
        {
            Text = metin,
            FontSize = boyut,
            Foreground = F(renk),
            FontFamily = YaziTipi,
            FontWeight = kalin ? FontWeights.SemiBold : FontWeights.Normal,
            VerticalAlignment = VerticalAlignment.Center,
        };
        if (sar)
        {
            t.TextWrapping = TextWrapping.Wrap;
        }
        else
        {
            t.TextTrimming = TextTrimming.CharacterEllipsis;
        }

        return t;
    }

    public static TextBlock Simge(string glif, double boyut = 16, string renk = "Yazi2") => new()
    {
        Text = glif,
        FontFamily = SimgeTipi,
        FontSize = boyut,
        Foreground = F(renk),
        VerticalAlignment = VerticalAlignment.Center,
        HorizontalAlignment = HorizontalAlignment.Center,
    };

    public static Border Kart(UIElement icerik, string zemin = "Kart", string kenar = "Cizgi", double kose = 12, Thickness? dolgu = null) => new()
    {
        Background = F(zemin),
        BorderBrush = F(kenar),
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(kose),
        Padding = dolgu ?? new Thickness(18, 16, 18, 16),
        Margin = new Thickness(0, 0, 0, 12),
        Child = icerik,
        SnapsToDevicePixels = true,
    };

    public static StackPanel Yan(double ara, params UIElement[] ogeler)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal };
        for (var i = 0; i < ogeler.Length; i++)
        {
            if (i > 0 && ogeler[i] is FrameworkElement fe)
            {
                fe.Margin = new Thickness(ara, fe.Margin.Top, fe.Margin.Right, fe.Margin.Bottom);
            }

            sp.Children.Add(ogeler[i]);
        }

        return sp;
    }

    public static Button Dugme(string metin, string stil, RoutedEventHandler tik, string? simge = null)
    {
        // Yazı düğmenin ortasında dursun (şablondaki içerik alanı düğmenin bütün yüksekliğini kaplar).
        object icerik = new TextBlock { Text = metin, VerticalAlignment = VerticalAlignment.Center };
        if (simge is not null)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal };
            sp.Children.Add(new TextBlock { Text = simge, FontFamily = SimgeTipi, FontSize = 14, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center });
            sp.Children.Add(new TextBlock { Text = metin, VerticalAlignment = VerticalAlignment.Center });
            icerik = sp;
        }

        var b = new Button { Content = icerik, Style = Stil(stil) };
        b.Click += tik;
        System.Windows.Automation.AutomationProperties.SetName(b, metin);
        return b;
    }

    /// <summary>Dönen simge (işlem sürüyor).</summary>
    public static TextBlock Donen(double boyut = 14, string renk = "Vurgu")
    {
        var t = Simge(SDonen, boyut, renk);
        var don = new RotateTransform();
        t.RenderTransform = don;
        t.RenderTransformOrigin = new Point(0.5, 0.5);
        don.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(0, 360, TimeSpan.FromSeconds(1.1)) { RepeatBehavior = RepeatBehavior.Forever });
        return t;
    }

    public static ImageSource? UygulamaSimgesi(int boyut = 20)
    {
        try
        {
            var kod = new IconBitmapDecoder(new Uri("pack://application:,,,/Assets/relios-kirp.ico", UriKind.Absolute),
                BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            var en = kod.Frames.OrderBy(f => Math.Abs(f.PixelWidth - boyut * 2)).FirstOrDefault();
            return en;
        }
        catch (Exception ex) when (ex is IOException or NotSupportedException or FileFormatException or UriFormatException)
        {
            Gunluk.Hata("Uygulama simgesi", ex);
            return null;
        }
    }

    public static Image Logo(double boyut) => new()
    {
        Source = UygulamaSimgesi((int)boyut),
        Width = boyut,
        Height = boyut,
        VerticalAlignment = VerticalAlignment.Center,
        SnapsToDevicePixels = true,
    };

    /// <summary>Pencereye ortak görünüm: koyu zemin, yazı tipi, simge, kendi başlık çubuğu ve çerçevesi.</summary>
    public static void PencereyiHazirla(Window w, string baslik, bool boyutlanir = false)
    {
        w.Title = baslik;
        w.Foreground = F("Yazi1");
        w.FontFamily = YaziTipi;
        w.UseLayoutRounding = true;
        w.SnapsToDevicePixels = true;
        TextOptions.SetTextFormattingMode(w, TextFormattingMode.Ideal);
        var simge = UygulamaSimgesi(32);
        if (simge is not null)
        {
            w.Icon = simge;
        }

        WindowChrome.SetWindowChrome(w, new WindowChrome
        {
            CaptionHeight = 40,
            ResizeBorderThickness = new Thickness(boyutlanir ? 6 : 0),
            GlassFrameThickness = new Thickness(0, 0, 0, 1),
            CornerRadius = new CornerRadius(0),
            UseAeroCaptionButtons = false,
        });
        w.ResizeMode = boyutlanir ? ResizeMode.CanResize : ResizeMode.CanMinimize;
        w.Background = new SolidColorBrush(Color.FromRgb(0x05, 0x07, 0x0C)); // yalnızca köşelerin dışı
        w.SourceInitialized += (_, _) =>
        {
            PencereTemasi.OzelCerceve(w);
            if (boyutlanir)
            {
                PencereTemasi.EkranaSigdir(w);
            }
        };
    }

    /// <summary>Çerçeve: kenarlık + yuvarlak köşe (Windows 11'de 8 px) + üstte başlık çubuğu, altında içerik.</summary>
    public static Border Cerceve(Window w, UIElement icerik, bool kucult = true, bool buyut = false, UIElement? altBaslik = null)
    {
        var kose = Ortam.Win11 ? 8 : 0;
        var kok = new DockPanel { LastChildFill = true };
        var baslik = BaslikCubugu(w, kucult, buyut, altBaslik);
        DockPanel.SetDock(baslik, Dock.Top);
        kok.Children.Add(baslik);
        kok.Children.Add(icerik);
        var ic = new KirpanIzgara { Yaricap = Math.Max(0, kose - 1) };
        ic.Children.Add(kok);
        var dis = new Border
        {
            Background = F("Pencere"),
            BorderBrush = F("Cerceve"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(kose),
            Child = ic,
            SnapsToDevicePixels = true,
        };
        if (buyut)
        {
            // Ekranı kaplarken köşe yuvarlanmaz (Windows'un kendi pencereleri gibi).
            w.StateChanged += (_, _) =>
            {
                var buyuk = w.WindowState == WindowState.Maximized;
                dis.CornerRadius = new CornerRadius(buyuk ? 0 : kose);
                dis.BorderThickness = new Thickness(buyuk ? 0 : 1);
                ic.Yaricap = buyuk ? 0 : Math.Max(0, kose - 1);
                ic.Clip = null;
                ic.InvalidateArrange();
            };
        }

        return dis;
    }

    /// <summary>İnce başlık çubuğu (40 px): simge + "Relios Pass"; sağda küçült ve kapat.</summary>
    public static Grid BaslikCubugu(Window w, bool kucult, bool buyut = false, UIElement? altBaslik = null)
    {
        var g = new Grid { Height = 40, Background = Brushes.Transparent };
        var sol = altBaslik is null ? Yan(9, Logo(20), Yazi(Sabitler.Ad, 13, "Yazi3")) : Yan(9, Logo(20), Yazi(Sabitler.Ad, 13, "Yazi3"), altBaslik);
        sol.Margin = new Thickness(14, 0, 0, 0);
        sol.HorizontalAlignment = HorizontalAlignment.Left;
        g.Children.Add(sol);
        var sag = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        if (kucult)
        {
            sag.Children.Add(BaslikDugmesi(SKucult, "BaslikDugme", "Simge durumuna küçült", () => SystemCommands.MinimizeWindow(w)));
        }

        if (buyut)
        {
            var b = BaslikDugmesi(SBuyut, "BaslikDugme", "Ekranı kapla", () =>
            {
                if (w.WindowState == WindowState.Maximized)
                {
                    SystemCommands.RestoreWindow(w);
                }
                else
                {
                    SystemCommands.MaximizeWindow(w);
                }
            });
            w.StateChanged += (_, _) =>
            {
                ((TextBlock)b.Content).Text = w.WindowState == WindowState.Maximized ? SGeriBoyut : SBuyut;
                b.ToolTip = w.WindowState == WindowState.Maximized ? "Önceki boyut" : "Ekranı kapla";
            };
            sag.Children.Add(b);
        }

        sag.Children.Add(BaslikDugmesi(SKapat, "KapatDugme", "Kapat", () => SystemCommands.CloseWindow(w)));
        g.Children.Add(sag);
        return g;
    }

    private static Button BaslikDugmesi(string glif, string stil, string ad, Action tik)
    {
        var b = new Button { Style = Stil(stil), Content = Simge(glif, 10, "Yazi2"), ToolTip = ad };
        System.Windows.Automation.AutomationProperties.SetName(b, ad);
        WindowChrome.SetIsHitTestVisibleInChrome(b, true);
        b.Click += (_, _) => tik();
        return b;
    }
}

/// <summary>İçeriğini yuvarlak köşeye göre kırpan ızgara (Relios Restore'daki gibi; kırpma yerleşimde güncellenir).</summary>
internal sealed class KirpanIzgara : Grid
{
    private Size _son;

    public double Yaricap { get; set; }

    protected override Size ArrangeOverride(Size arrangeSize)
    {
        var s = base.ArrangeOverride(arrangeSize);
        if (Yaricap > 0 && (Clip is null || s != _son))
        {
            _son = s;
            Clip = new RectangleGeometry(new Rect(s), Yaricap, Yaricap);
        }
        else if (Yaricap <= 0 && Clip is not null)
        {
            Clip = null;
        }

        return s;
    }
}

/// <summary>Koyu başlık çubuğu ve Windows 11'de yuvarlak köşe (DwmSetWindowAttribute). Windows 10'da sessizce geçilir.</summary>
internal static class PencereTemasi
{
    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    public static void OzelCerceve(Window w)
    {
        var hwnd = new WindowInteropHelper(w).Handle;
        if (hwnd == IntPtr.Zero)
        {
            return;
        }

        try
        {
            var acik = 1;
            if (DwmSetWindowAttribute(hwnd, 20, ref acik, sizeof(int)) != 0)
            {
                DwmSetWindowAttribute(hwnd, 19, ref acik, sizeof(int));
            }

            var yuvarlak = 2; // DWMWCP_ROUND
            DwmSetWindowAttribute(hwnd, 33, ref yuvarlak, sizeof(int));
            var yok = unchecked((int)0xFFFFFFFE); // DWMWA_COLOR_NONE: kenarlığı program çizer
            DwmSetWindowAttribute(hwnd, 34, ref yok, sizeof(int));
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            // eski Windows
        }
    }

    /// <summary>Ekranı kaplarken pencere görev çubuğunun üstüne taşmasın ve kenarları ekranın dışında kalmasın (WM_GETMINMAXINFO).</summary>
    public static void EkranaSigdir(Window w)
    {
        var kaynak = HwndSource.FromHwnd(new WindowInteropHelper(w).Handle);
        kaynak?.AddHook((IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled) =>
        {
            if (msg == 0x0024) // WM_GETMINMAXINFO
            {
                var ekran = MonitorFromWindow(hwnd, 2);
                var bilgi = new MonitorBilgisi { Boy = Marshal.SizeOf<MonitorBilgisi>() };
                if (ekran != IntPtr.Zero && GetMonitorInfo(ekran, ref bilgi))
                {
                    var mm = Marshal.PtrToStructure<MinMaxBilgisi>(lParam);
                    mm.EnBuyukKonumX = bilgi.Is.Sol - bilgi.Ekran.Sol;
                    mm.EnBuyukKonumY = bilgi.Is.Ust - bilgi.Ekran.Ust;
                    mm.EnBuyukW = bilgi.Is.Sag - bilgi.Is.Sol;
                    mm.EnBuyukH = bilgi.Is.Alt - bilgi.Is.Ust;
                    Marshal.StructureToPtr(mm, lParam, false);
                }
            }

            return IntPtr.Zero;
        });
    }

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MonitorBilgisi lpmi);

    [StructLayout(LayoutKind.Sequential)]
    private struct Dortgen
    {
        public int Sol;
        public int Ust;
        public int Sag;
        public int Alt;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorBilgisi
    {
        public int Boy;
        public Dortgen Ekran;
        public Dortgen Is;
        public uint Bayrak;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MinMaxBilgisi
    {
        public int AyrilmisX;
        public int AyrilmisY;
        public int EnBuyukW;
        public int EnBuyukH;
        public int EnBuyukKonumX;
        public int EnBuyukKonumY;
        public int EnKucukIzW;
        public int EnKucukIzH;
        public int EnBuyukIzW;
        public int EnBuyukIzH;
    }
}
