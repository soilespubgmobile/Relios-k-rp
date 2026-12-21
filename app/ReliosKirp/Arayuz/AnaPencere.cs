using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using ReliosKirp.Cekirdek;

namespace ReliosKirp.Arayuz;

/// <summary>Kaydedilecek bir parça: kesin kare damgaları (başlangıç dahil, bitiş hariç).</summary>
internal sealed class KesimParcasi
{
    public long Bas { get; set; }

    public long Bit { get; set; }
}

/// <summary>
/// Ana pencere: solda önizleme, oynatma düğmeleri ve zaman çizelgesi; sağda parçalar ve kayıt.
/// Görüntü ve ses hiçbir zaman yeniden kodlanmaz; önizleme yalnızca gösterir.
/// </summary>
internal sealed partial class AnaPencere : Window
{
    private readonly Ayarlar _ayarlar;
    private readonly Oynatici _oynatici = new();
    private readonly TextBlock _altBaslik;
    private readonly Border _ekranKart;
    private readonly Image _ekran;
    private readonly FrameworkElement _bosEkran;
    private readonly Border _ekranYazisi;
    private readonly TextBlock _ekranYazisiMetin;
    private readonly TextBlock _dosyaAdi;
    private readonly TextBlock _dosyaBilgisi;
    private readonly StackPanel _sesSecimi;
    private readonly TextBlock _zamanYazi;
    private readonly TextBlock _toplamYazi;
    private readonly TextBlock _oynatSimge;
    private readonly Button _oynatDugme;
    private readonly List<Button> _videoDugmeleri = new();
    private readonly Button _girisDugme;
    private readonly Button _cikisDugme;
    private readonly Button _ekleDugme;
    private readonly ZamanCizelgesi _cizelge;
    private readonly TextBlock _parcaSayisi;
    private readonly StackPanel _parcaListesi;
    private readonly FrameworkElement _parcaBos;
    private readonly Border _secimKutusu;
    private readonly TextBlock _secimYazi;
    private readonly TextBlock _kayitYeriYazi;
    private readonly TextBlock _kipNotu;
    private readonly Button _kaydetDugme;
    private readonly Button _iptalDugme;
    private readonly Button _klasorDugme;
    private readonly Button _degistirDugme;
    private readonly TextBlock _durumYazi;
    private readonly DispatcherTimer _boyutZamanlayici;
    private readonly List<KesimParcasi> _parcalar = new();
    private WriteableBitmap? _bitmap;
    private Video? _v;
    private KareDizini? _dizin;
    private SesDalgasi? _dalga;
    private CancellationTokenSource? _dalgaIptal;
    private int _sesIzi;
    private double _konum;
    private long? _konumDamga;
    private long? _giris;
    private long? _cikis;
    private bool _cizimBagli;

    public AnaPencere(Ayarlar ayarlar)
    {
        _ayarlar = ayarlar;
        Parca.PencereyiHazirla(this, Sabitler.Ad, boyutlanir: true);
        Width = 1240;
        Height = 820;
        MinWidth = 980;
        MinHeight = 660;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        AllowDrop = true;

        _altBaslik = Parca.Yazi("", 13, "Yazi4");
        _altBaslik.MaxWidth = 520;

        // ---------- Sol: başlık satırı ----------
        _dosyaAdi = Parca.Yazi("Video seçilmedi", 15, "Yazi1", kalin: true);
        _dosyaBilgisi = Parca.Yazi("Kayıpsız kırpma: görüntü ve ses yeniden kodlanmaz.", 12.5, "Yazi3");
        var adlar = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
        adlar.Children.Add(_dosyaAdi);
        adlar.Children.Add(_dosyaBilgisi);
        var acDugme = Parca.Dugme("Video aç", "KucukIkincil", (_, _) => _ = VideoSecAsync(), Parca.SAc);
        acDugme.ToolTip = "Bir video seç (Ctrl + O). Videoyu pencereye sürükleyip bırakabilirsin.";
        _sesSecimi = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Visibility = Visibility.Collapsed };
        var ust = new DockPanel { LastChildFill = true, Margin = new Thickness(0, 0, 0, 12) };
        DockPanel.SetDock(acDugme, Dock.Left);
        DockPanel.SetDock(_sesSecimi, Dock.Right);
        ust.Children.Add(acDugme);
        ust.Children.Add(_sesSecimi);
        ust.Children.Add(adlar);

        // ---------- Sol: önizleme ----------
        _ekran = new Image { Stretch = Stretch.Uniform, SnapsToDevicePixels = true };
        RenderOptions.SetBitmapScalingMode(_ekran, BitmapScalingMode.HighQuality);
        _bosEkran = BosEkran();
        _ekranYazisiMetin = Parca.Yazi("", 13, "Yazi2");
        _ekranYazisi = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(220, 0x15, 0x1A, 0x21)),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(14, 8, 14, 8),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Child = _ekranYazisiMetin,
            Visibility = Visibility.Collapsed,
        };
        var ekranIc = new Grid();
        ekranIc.Children.Add(_ekran);
        ekranIc.Children.Add(_bosEkran);
        ekranIc.Children.Add(_ekranYazisi);
        _ekranKart = new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(0x07, 0x09, 0x0D)),
            BorderBrush = Parca.F("Cizgi"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Child = new KirpanIzgara { Yaricap = 11, Children = { ekranIc } },
            SnapsToDevicePixels = true,
        };

        // ---------- Sol: oynatma satırı ----------
        _zamanYazi = Parca.Yazi("0:00.000", 17, "Yazi1", kalin: true);
        _zamanYazi.FontFamily = new FontFamily("Segoe UI Variable Text, Segoe UI");
        Typography.SetNumeralAlignment(_zamanYazi, FontNumeralAlignment.Tabular);
        _toplamYazi = Parca.Yazi(" / 0:00.000", 13, "Yazi3");
        Typography.SetNumeralAlignment(_toplamYazi, FontNumeralAlignment.Tabular);
        var zaman = Parca.Yan(0, _zamanYazi, _toplamYazi);
        zaman.VerticalAlignment = VerticalAlignment.Center;

        _oynatSimge = Parca.Simge(Parca.SOynat, 16, "VurguYazi");
        _oynatDugme = new Button { Style = Parca.Stil("Birincil"), Content = _oynatSimge, Width = 52, Height = 40, Padding = new Thickness(0), ToolTip = "Oynat / duraklat (Boşluk)" };
        _oynatDugme.Click += (_, _) => OynatDugmesi();
        System.Windows.Automation.AutomationProperties.SetName(_oynatDugme, "Oynat");
        var oynatma = Parca.Yan(6,
            SimgeDugmesi(Parca.SOnceki, "Önceki anahtar kare (Shift + ←)", () => _ = Guvenle(AnahtarAdimAsync(-1))),
            SimgeDugmesi(Parca.SSol, "Önceki kare (←)", () => _ = Guvenle(KareAdimAsync(-1))),
            _oynatDugme,
            SimgeDugmesi(Parca.SSag, "Sonraki kare (→)", () => _ = Guvenle(KareAdimAsync(1))),
            SimgeDugmesi(Parca.SSonraki, "Sonraki anahtar kare (Shift + →)", () => _ = Guvenle(AnahtarAdimAsync(1))));
        oynatma.HorizontalAlignment = HorizontalAlignment.Center;
        _videoDugmeleri.Add(_oynatDugme);

        _girisDugme = Parca.Dugme("Başlangıç", "KucukIkincil", (_, _) => _ = Guvenle(GirisIsaretleAsync()), Parca.SBayrak);
        _girisDugme.ToolTip = "Parçanın başlangıcı: imlecin olduğu kare (I)";
        _cikisDugme = Parca.Dugme("Bitiş", "KucukIkincil", (_, _) => _ = Guvenle(CikisIsaretleAsync()), Parca.SBayrak);
        _cikisDugme.ToolTip = "Parçanın bitişi: imlecin olduğu kare dahil (O)";
        _ekleDugme = Parca.Dugme("Parça ekle", "KucukBirincil", (_, _) => _ = Guvenle(ParcaEkleAsync()), Parca.SEkle);
        _ekleDugme.ToolTip = "Seçimi parçalara ekle (Enter)";
        var isaret = Parca.Yan(8, _girisDugme, _cikisDugme, _ekleDugme);
        isaret.HorizontalAlignment = HorizontalAlignment.Left;
        _videoDugmeleri.AddRange(new[] { _girisDugme, _cikisDugme });

        var tasima = new Grid { Margin = new Thickness(0, 12, 0, 0) };
        zaman.HorizontalAlignment = HorizontalAlignment.Left;
        tasima.Children.Add(zaman);
        tasima.Children.Add(oynatma);

        // ---------- Sol: zaman çizelgesi ----------
        _cizelge = new ZamanCizelgesi();
        _cizelge.KonumIstendi += CizelgeKonumIstendi;
        _cizelge.GorunumDegisti += () => _ = AnahtarlariOkuAsync(gecikmeli: true);
        _cizelge.ResimYukle = KucukResimAsync;
        var yakin = Parca.Yan(4,
            KucukSimgeDugmesi(Parca.SUzak, "Uzaklaştır (Ctrl + tekerlek)", () => _cizelge.Yakinlastir(1.6)),
            KucukSimgeDugmesi(Parca.SYakin, "Yakınlaştır (Ctrl + tekerlek)", () => _cizelge.Yakinlastir(1 / 1.6)),
            Parca.Dugme("Tümü", "Sade", (_, _) => _cizelge.Tumu()));
        ((Button)yakin.Children[2]).Height = 28;
        ((Button)yakin.Children[2]).FontSize = 12.5;
        var cizelgeIpucu = Parca.Yazi("Tıkla ya da sürükle: git  ·  ← →: kare kare  ·  Shift + ← →: anahtar kare  ·  I / O: başlangıç / bitiş  ·  Enter: parça ekle", 12, "Yazi4");
        cizelgeIpucu.Margin = new Thickness(10, 4, 6, 0);
        var cizelgeUst = new DockPanel { Margin = new Thickness(8, 0, 4, 8) };
        yakin.VerticalAlignment = VerticalAlignment.Center;
        DockPanel.SetDock(yakin, Dock.Right);
        cizelgeUst.Children.Add(yakin);
        cizelgeUst.Children.Add(isaret);
        var cizelgeYigin = new StackPanel();
        cizelgeYigin.Children.Add(cizelgeUst);
        cizelgeYigin.Children.Add(_cizelge);
        cizelgeYigin.Children.Add(cizelgeIpucu);
        var cizelgeKart = Parca.Kart(cizelgeYigin, dolgu: new Thickness(6, 10, 6, 10));
        cizelgeKart.Margin = new Thickness(0, 12, 0, 0);

        var sol = new Grid();
        sol.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        sol.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        sol.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        sol.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Grid.SetRow(ust, 0);
        Grid.SetRow(_ekranKart, 1);
        Grid.SetRow(tasima, 2);
        Grid.SetRow(cizelgeKart, 3);
        sol.Children.Add(ust);
        sol.Children.Add(_ekranKart);
        sol.Children.Add(tasima);
        sol.Children.Add(cizelgeKart);

        // ---------- Sağ: parçalar ----------
        _parcaSayisi = Parca.Yazi("", 13, "Yazi3");
        var parcaBaslik = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
        DockPanel.SetDock(_parcaSayisi, Dock.Right);
        parcaBaslik.Children.Add(_parcaSayisi);
        parcaBaslik.Children.Add(Parca.Yan(10, Parca.Simge(Parca.SKes, 16, "Vurgu"), Parca.Yazi("Parçalar", 15.5, "Yazi1", kalin: true)));
        _parcaListesi = new StackPanel();
        _parcaBos = Parca.Yazi("Henüz parça yok. Videoda başlangıcı (I) ve bitişi (O) işaretle, sonra \"Parça ekle\"ye bas. Her parça ayrı bir dosya olarak kaydedilir.", 13, "Yazi3", sar: true);
        _parcaBos.Margin = new Thickness(0, 2, 0, 8);
        var liste = new StackPanel();
        liste.Children.Add(_parcaBos);
        liste.Children.Add(_parcaListesi);
        var kaydirma = new ScrollViewer { Style = Parca.Stil("InceKaydirma"), Content = liste };
        _secimYazi = Parca.Yazi("", 13, "Yazi2", sar: true);
        var secimKaldir = KucukSimgeDugmesi(Parca.SKapat, "Seçimi kaldır (Esc)", () => _ = Guvenle(SecimiKaldirAsync()));
        var secimSatiri = new DockPanel();
        DockPanel.SetDock(secimKaldir, Dock.Right);
        secimSatiri.Children.Add(secimKaldir);
        secimSatiri.Children.Add(_secimYazi);
        _secimKutusu = new Border
        {
            Background = Parca.F("VurguZemin"),
            BorderBrush = Parca.F("VurguKenar"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12, 8, 6, 8),
            Margin = new Thickness(0, 10, 0, 0),
            Child = secimSatiri,
            Visibility = Visibility.Collapsed,
        };
        var parcaIc = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(parcaBaslik, Dock.Top);
        DockPanel.SetDock(_secimKutusu, Dock.Bottom);
        parcaIc.Children.Add(parcaBaslik);
        parcaIc.Children.Add(_secimKutusu);
        parcaIc.Children.Add(kaydirma);
        var parcaKart = Parca.Kart(parcaIc);
        parcaKart.Margin = new Thickness(0);

        // ---------- Sağ: kayıt ----------
        _kayitYeriYazi = Parca.Yazi("", 13, "Yazi2");
        _degistirDugme = Parca.Dugme("Değiştir", "KucukIkincil", (_, _) => KayitYeriSec());
        _degistirDugme.ToolTip = "Parçaların kaydedileceği klasör";
        var yerSatiri = new DockPanel { Margin = new Thickness(0, 4, 0, 0) };
        DockPanel.SetDock(_degistirDugme, Dock.Right);
        yerSatiri.Children.Add(_degistirDugme);
        _kayitYeriYazi.Margin = new Thickness(0, 0, 10, 0);
        yerSatiri.Children.Add(_kayitYeriYazi);
        _kipNotu = Parca.Yazi("", 12.5, "Yazi3", sar: true);
        _kipNotu.Margin = new Thickness(0, 12, 0, 14);
        _kaydetDugme = Parca.Dugme("Kaydet", "Birincil", (_, _) => _ = KaydetAsync(), Parca.SKaydet);
        _kaydetDugme.HorizontalAlignment = HorizontalAlignment.Stretch;
        _kaydetDugme.HorizontalContentAlignment = HorizontalAlignment.Center;
        _iptalDugme = Parca.Dugme("Durdur", "Ikincil", (_, _) => _kayitIptal?.Cancel());
        _iptalDugme.Visibility = Visibility.Collapsed;
        _iptalDugme.HorizontalContentAlignment = HorizontalAlignment.Center;
        _durumYazi = Parca.Yazi("", 13, "Yazi2", sar: true);
        _durumYazi.Margin = new Thickness(0, 12, 0, 0);
        _durumYazi.Visibility = Visibility.Collapsed;
        _klasorDugme = Parca.Dugme("Klasörde göster", "KucukIkincil", (_, _) => KlasordeGoster(_sonKayit));
        _klasorDugme.Margin = new Thickness(0, 10, 0, 0);
        _klasorDugme.HorizontalAlignment = HorizontalAlignment.Left;
        _klasorDugme.Visibility = Visibility.Collapsed;
        var kayitIc = new StackPanel();
        kayitIc.Children.Add(Parca.Yazi("Kayıt yeri", 13, "Yazi3"));
        kayitIc.Children.Add(yerSatiri);
        kayitIc.Children.Add(_kipNotu);
        var dugmeler = new Grid();
        dugmeler.Children.Add(_kaydetDugme);
        dugmeler.Children.Add(_iptalDugme);
        kayitIc.Children.Add(dugmeler);
        kayitIc.Children.Add(_durumYazi);
        kayitIc.Children.Add(_klasorDugme);
        var kayitKart = Parca.Kart(kayitIc);
        kayitKart.Margin = new Thickness(0, 12, 0, 0);

        var sag = new Grid();
        sag.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        sag.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Grid.SetRow(parcaKart, 0);
        Grid.SetRow(kayitKart, 1);
        sag.Children.Add(parcaKart);
        sag.Children.Add(kayitKart);

        var kok = new Grid { Margin = new Thickness(16, 4, 16, 16) };
        kok.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        kok.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
        kok.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(344) });
        Grid.SetColumn(sol, 0);
        Grid.SetColumn(sag, 2);
        kok.Children.Add(sol);
        kok.Children.Add(sag);

        Content = Parca.Cerceve(this, kok, kucult: true, buyut: true, altBaslik: _altBaslik);

        _boyutZamanlayici = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
        _boyutZamanlayici.Tick += (_, _) =>
        {
            // Pencere boyu değişti: aynı kare yeni boyda yeniden çözülür. İmleç yerinden oynamaz; o an süren bir adımı da iptal etmez.
            _boyutZamanlayici.Stop();
            if (_v is null || _oynatici.Oynuyor)
            {
                return;
            }

            if (_konumDamga is long d)
            {
                _siradakiKare = d;
                if (_kareIsi is null || _kareIsi.IsCompleted)
                {
                    _kareIsi = KareleriGosterAsync();
                }
            }
            else if (!_adimCalisiyor)
            {
                _ = GitAsync(_konum);
            }
        };
        _ekranKart.SizeChanged += (_, _) =>
        {
            _boyutZamanlayici.Stop();
            _boyutZamanlayici.Start();
        };

        _oynatici.Bitti += hata => Dispatcher.BeginInvoke(new Action(() => OynatmaBitti(hata)));
        PreviewKeyDown += TusaBasildi;
        DragOver += (_, e) =>
        {
            e.Effects = SuruklenenDosya(e) is not null && !_kaydediliyor ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
        };
        Drop += (_, e) =>
        {
            var dosya = SuruklenenDosya(e);
            if (dosya is not null && !_kaydediliyor)
            {
                Activate();
                _ = VideoAcAsync(dosya);
            }
        };
        Closing += Kapaniyor;
        Closed += (_, _) =>
        {
            _kapandi = true;
            AdimlariBirak();
            _acmaIptal?.Cancel();
            _dalgaIptal?.Cancel();
            _kareIptal?.Cancel();
            _anahtarIptal?.Cancel();
            _cizelge.ResimleriBirak();
            _oynatici.Dispose();
        };
        Durumlar();
    }

    private static string? SuruklenenDosya(DragEventArgs e) =>
        e.Data.GetDataPresent(DataFormats.FileDrop) && e.Data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } d && File.Exists(d[0]) ? d[0] : null;

    private FrameworkElement BosEkran()
    {
        var y = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        var simge = new Border
        {
            Width = 64,
            Height = 64,
            CornerRadius = new CornerRadius(32),
            Background = Parca.F("Cip"),
            HorizontalAlignment = HorizontalAlignment.Center,
            Child = Parca.Simge(Parca.SVideo, 26, "Vurgu"),
        };
        y.Children.Add(simge);
        var b = Parca.Yazi("Videoyu buraya sürükle", 19, "Yazi1", kalin: true);
        b.HorizontalAlignment = HorizontalAlignment.Center;
        b.Margin = new Thickness(0, 16, 0, 6);
        y.Children.Add(b);
        var a = Parca.Yazi("Parçalar aslıyla bayt bayt aynı kopyalanır: görüntü ve ses yeniden kodlanmaz, kalite kaybı olmaz.", 13.5, "Yazi3", sar: true);
        a.TextAlignment = TextAlignment.Center;
        a.MaxWidth = 420;
        a.HorizontalAlignment = HorizontalAlignment.Center;
        y.Children.Add(a);
        var d = Parca.Dugme("Video seç", "Birincil", (_, _) => _ = VideoSecAsync(), Parca.SAc);
        d.HorizontalAlignment = HorizontalAlignment.Center;
        d.Margin = new Thickness(0, 20, 0, 0);
        y.Children.Add(d);
        return y;
    }

    private Button SimgeDugmesi(string glif, string ipucu, Action tik)
    {
        var b = new Button { Style = Parca.Stil("Ikincil"), Content = Parca.Simge(glif, 14, "Yazi1"), Width = 40, Height = 40, Padding = new Thickness(0), ToolTip = ipucu };
        b.Click += (_, _) => tik();
        System.Windows.Automation.AutomationProperties.SetName(b, ipucu);
        _videoDugmeleri.Add(b);
        return b;
    }

    private static Button KucukSimgeDugmesi(string glif, string ipucu, Action tik)
    {
        var b = new Button { Style = Parca.Stil("Sade"), Content = Parca.Simge(glif, 12, "Yazi2"), Width = 30, Height = 28, Padding = new Thickness(0), ToolTip = ipucu };
        b.Click += (_, _) => tik();
        System.Windows.Automation.AutomationProperties.SetName(b, ipucu);
        return b;
    }

    /// <summary>Düğmelerin açık / kapalı olması ve yazılar (durum değişince çağrılır).</summary>
    private void Durumlar()
    {
        var var = _v is not null;
        foreach (var b in _videoDugmeleri)
        {
            b.IsEnabled = var;
        }

        _bosEkran.Visibility = var ? Visibility.Collapsed : Visibility.Visible;
        _ekran.Visibility = var ? Visibility.Visible : Visibility.Collapsed;
        var secim = _giris is not null || _cikis is not null;
        _ekleDugme.IsEnabled = var && !_kaydediliyor && secim;
        _girisDugme.IsEnabled = var && !_kaydediliyor;
        _cikisDugme.IsEnabled = var && !_kaydediliyor;
        _degistirDugme.IsEnabled = !_kaydediliyor;
        _kayitYeriYazi.Text = KayitYeriAdi();
        _kayitYeriYazi.ToolTip = KayitKlasoru() ?? "Videonun bulunduğu klasör";

        var kaydedilecek = Kaydedilecekler();
        _kaydetDugme.IsEnabled = var && kaydedilecek.Count > 0 && !_kaydediliyor;
        var secimKaydi = kaydedilecek.Count == 1 && !_parcalar.Contains(kaydedilecek[0]);
        var yeniden = !secimKaydi && kaydedilecek.Count > 0 && kaydedilecek.All(KayitYerinde); // hepsi kaydedilmiş: yeniden kaydedilir
        var kaydetMetni = kaydedilecek.Count switch
        {
            0 => "Kaydet",
            1 => secimKaydi ? "Seçimi kaydet" : yeniden ? "Parçayı yeniden kaydet" : "Parçayı kaydet",
            _ => kaydedilecek.Count.ToString(CultureInfo.InvariantCulture) + (yeniden ? " parçayı yeniden kaydet" : " parçayı kaydet"),
        };
        ((TextBlock)((StackPanel)_kaydetDugme.Content).Children[1]).Text = kaydetMetni;
        _kaydetDugme.ToolTip = kaydedilecek.Count == 0
            ? (var ? "Önce başlangıcı (I) ve bitişi (O) işaretle." : "Önce bir video aç.")
            : yeniden
                ? "Parçalar kaydedildi. Yeniden kaydedilirse yeni dosyalar yazılır; var olanların üzerine yazılmaz. (Ctrl + S)"
                : "Kaydet (Ctrl + S)";
        _kaydetDugme.Visibility = _kaydediliyor ? Visibility.Collapsed : Visibility.Visible;
        _iptalDugme.Visibility = _kaydediliyor ? Visibility.Visible : Visibility.Collapsed;

        if (_v is null)
        {
            _kipNotu.Text = "Kayıpsız: parçalar aslıyla bayt bayt aynı kopyalanır, kaydedildikten sonra doğrulanır.";
        }
        else if (_v.TamBaslangic)
        {
            _kipNotu.Text = "Kayıpsız: görüntü ve ses aslıyla bayt bayt aynı kopyalanır ve kaydedildikten sonra doğrulanır. Parça tam işaretlediğin karede başlar.";
        }
        else
        {
            _kipNotu.Text = "Kayıpsız: görüntü ve ses aslıyla bayt bayt aynı kopyalanır ve kaydedildikten sonra doğrulanır. Bu biçimde parça, işaretlediğin karenin hemen önceki anahtar karesinden başlar.";
        }

        // Seçim kutusu
        if (var && secim)
        {
            var a = _giris ?? _v!.IlkDamga;
            var b = _cikis ?? _v!.SonDamga;
            _secimKutusu.Visibility = Visibility.Visible;
            _secimYazi.Text = "Seçim: " + Sure.Yaz(_v!.Saniye(a)) + " → " + Sure.Yaz(_v.Saniye(b)) +
                              (b > a ? "  ·  " + Sure.Kisa(_v.Saniye(b) - _v.Saniye(a)) : "");
        }
        else
        {
            _secimKutusu.Visibility = Visibility.Collapsed;
        }

        _cizelge.SecimAyarla(var && _giris is not null ? _v!.Saniye(_giris.Value) : null, var && _cikis is not null ? _v!.Saniye(_cikis.Value) : null);
        ParcaListesiniYaz();
    }

    /// <summary>
    /// Kaydet'e basınca kaydedilecekler. Kaydedilmemiş parça varsa yalnızca onlar: kaydedilip doğrulanmış, dosyası yerinde duran parça
    /// yeniden kaydedilmez (eskiden yeni bir parça ekleyip Kaydet'e basınca önceki parçalar da ikinci kez kaydediliyordu). Parçaların
    /// hepsi kaydedilmişse: yeni bir seçim varsa o, yoksa parçaların hepsi yeniden (düğmede "yeniden kaydet" yazar). Hiç parça yoksa seçim.
    /// </summary>
    private List<KesimParcasi> Kaydedilecekler()
    {
        if (_v is null)
        {
            return new List<KesimParcasi>();
        }

        var kalan = _parcalar.Where(p => !KayitYerinde(p)).ToList();
        if (kalan.Count > 0)
        {
            return kalan;
        }

        if (_parcalar.Count < 99 && (_giris is not null || _cikis is not null))
        {
            var p = new KesimParcasi { Bas = _giris ?? _v.IlkDamga, Bit = _cikis ?? _v.SonDamga };
            if (p.Bit > p.Bas)
            {
                return new List<KesimParcasi> { p };
            }
        }

        return _parcalar.ToList();
    }

    /// <summary>Parça bu oturumda kaydedilip doğrulandı ve dosyası hâlâ yerinde.</summary>
    private bool KayitYerinde(KesimParcasi p) => _kayitlar.TryGetValue(p, out var k) && k.Tamam && k.Yol is not null && File.Exists(k.Yol);

    /// <summary>Eklenen parçaların hepsi kaydedilip doğrulandı (kapatırken ve yeni video açarken sorulmaz).</summary>
    private bool HepsiKaydedildi => _parcalar.Count > 0 && _parcalar.All(p => _kayitlar.TryGetValue(p, out var k) && k.Tamam);

    private string? KayitKlasoru() =>
        !string.IsNullOrEmpty(_ayarlar.KayitYeri) ? _ayarlar.KayitYeri : (_v is null ? null : Path.GetDirectoryName(_v.Yol));

    private string KayitYeriAdi()
    {
        if (string.IsNullOrEmpty(_ayarlar.KayitYeri))
        {
            return "Videonun yanına";
        }

        return _ayarlar.KayitYeri;
    }

    private void KayitYeriSec()
    {
        var secilen = KlasorSecici.Sec(this, "Parçaların kaydedileceği klasör", KayitKlasoru());
        if (secilen is null)
        {
            return;
        }

        if (!Cikti.Yazilabilir(secilen))
        {
            Kutu.Goster(this, "Bu klasöre yazılamıyor", "Seçtiğin klasöre kayıt izni yok. Başka bir klasör seç.", uyari: true);
            return;
        }

        _ayarlar.KayitYeri = _v is not null && string.Equals(Path.GetFullPath(secilen).TrimEnd('\\'), Path.GetFullPath(Path.GetDirectoryName(_v.Yol)!).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)
            ? ""
            : secilen;
        _ayarlar.Kaydet();
        Durumlar();
    }

    private void Kapaniyor(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (_kaydediliyor)
        {
            e.Cancel = true; // kayıt durup yarım dosya silinince KaydetAsync kapatır
            if (_kapanacak || !Kutu.Sor(this, "Kayıt sürüyor", "Parçalar kaydediliyor. Durdurup kapatılsın mı? Yarım kalan parça silinir; bitmiş olanlar kalır.", "Durdur ve kapat", "Devam et", tehlike: true))
            {
                return;
            }

            if (!_kaydediliyor)
            {
                _ = Dispatcher.BeginInvoke(new Action(Close)); // soru açıkken kayıt bitti
                return;
            }

            _kapanacak = true;
            IsEnabled = false;
            _kayitIptal?.Cancel();
        }
        else if (_parcalar.Count > 0 && !HepsiKaydedildi && !_kapanacak && !Ortam.Denetimde)
        {
            if (!Kutu.Sor(this, "Parçalar kaydedilmedi", "İşaretlediğin parçalar henüz kaydedilmedi. Yine de kapatılsın mı?", "Kapat", "Vazgeç"))
            {
                e.Cancel = true;
            }
        }
    }
}
