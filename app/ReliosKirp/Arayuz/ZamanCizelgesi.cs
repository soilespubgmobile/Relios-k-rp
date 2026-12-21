using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ReliosKirp.Cekirdek;

namespace ReliosKirp.Arayuz;

/// <summary>Kaydedilecek parça (videonun başına göre saniye; kesin kare damgaları pencerede tutulur).</summary>
internal sealed class ParcaGorunumu
{
    public double Bas { get; set; }

    public double Bit { get; set; }

    public int No { get; set; }
}

/// <summary>
/// Zaman çizelgesi: cetvel, küçük resimler, ses dalgası, parçalar, seçim, anahtar kareler ve oynatma imleci.
/// Tıklayıp sürükleyince imleç gider; Ctrl + tekerlek yakınlaştırır, tekerlek (yakınken) kaydırır.
/// </summary>
internal sealed class ZamanCizelgesi : FrameworkElement
{
    public const double Yukseklik = 176;
    private const double CetvelAlt = 24;
    private const double ResimUst = 26;
    private const double ResimH = 58;
    private const double DalgaUst = 88;
    private const double DalgaH = 38;
    private const double AnahtarUst = 130;
    private const double CubukUst = 150;
    private const double CubukH = 8;
    private const double YanPay = 10;
    private readonly DrawingVisual _taban = new();
    private readonly DrawingVisual _imlec = new();
    private readonly VisualCollection _cocuklar;
    private readonly Dictionary<long, BitmapSource> _resimler = new();
    private readonly HashSet<long> _olmayanResimler = new();
    private HashSet<long> _yuklenenResimler = new();
    private CancellationTokenSource? _resimIptal;
    private bool _yenilenecek;
    private bool _surukle;
    private bool _cubukSurukle;
    private double _cubukTut;

    public ZamanCizelgesi()
    {
        _cocuklar = new VisualCollection(this) { _taban, _imlec };
        Height = Yukseklik;
        Focusable = false;
        Cursor = Cursors.Hand;
        SizeChanged += (_, _) => Yenile();
    }

    public Video? Video { get; private set; }

    public SesDalgasi? Dalga { get; private set; }

    public KareDizini? Dizin { get; set; }

    public double Sure { get; private set; }

    public double Konum { get; private set; }

    public double? Giris { get; private set; }

    public double? Cikis { get; private set; }

    public IReadOnlyList<ParcaGorunumu> Parcalar { get; private set; } = Array.Empty<ParcaGorunumu>();

    /// <summary>Görünen aralığın başı ve sonu (saniye).</summary>
    public double G0 { get; private set; }

    public double G1 { get; private set; }

    /// <summary>Kullanıcı bir yere tıkladı ya da sürükledi (saniye, sürükleniyor mu).</summary>
    public event Action<double, bool>? KonumIstendi;

    /// <summary>Görünen aralık değişti (yakınlaştırma, kaydırma): pencere o aralığın anahtar karelerini okur.</summary>
    public event Action? GorunumDegisti;

    /// <summary>Denetimler için: görünen aralıkta çizilen anahtar kare çizgisi sayısı (çizgiler gösterilmeyecek kadar uzaksa 0).</summary>
    internal int AnahtarCizgisi => Dizin is null || G1 - G0 > 180 ? 0 : Dizin.Anahtarlar(G0, G1).Count;

    /// <summary>Küçük resim yükleyici (pencere verir): saniye, genişlik, yükseklik.</summary>
    public Func<double, int, int, CancellationToken, Task<BitmapSource?>>? ResimYukle { get; set; }

    public bool Yakin => Sure > 0 && G1 - G0 < Sure - 1e-6;

    /// <summary>Yüklenmekte olan küçük resimler bırakılır (pencere kapanınca motor boşuna çalışmasın).</summary>
    public void ResimleriBirak() => _resimIptal?.Cancel();

    /// <summary>Denetimler için: çözülemeyen sayılan küçük resim yeri sayısı.</summary>
    internal int OlmayanResimSayisi => _olmayanResimler.Count;

    /// <summary>Denetimler için: görünen bütün küçük resim yerleri dolu mu.</summary>
    internal bool ResimlerTamam => Video is not null && ActualWidth > 0 && ResimYerleri().All(x => _resimler.ContainsKey(ResimAnahtari(x.T)));

    public void VideoAyarla(Video? v, SesDalgasi? dalga)
    {
        _resimIptal?.Cancel();
        _resimler.Clear();
        _olmayanResimler.Clear();
        _yuklenenResimler = new HashSet<long>();
        if (Dalga is not null)
        {
            Dalga.Guncellendi -= DalgaGuncellendi;
        }

        Video = v;
        Dalga = dalga;
        if (dalga is not null)
        {
            dalga.Guncellendi += DalgaGuncellendi;
        }

        Sure = v is null ? 0 : Math.Max(0.001, v.Saniye(v.SonDamga));
        G0 = 0;
        G1 = Sure;
        Konum = 0;
        Giris = null;
        Cikis = null;
        Parcalar = Array.Empty<ParcaGorunumu>();
        Yenile();
        ImleciCiz();
    }

    public void KonumAyarla(double t)
    {
        Konum = Math.Max(0, Math.Min(Sure, t));
        // Oynarken imleç görünen aralıktan çıkarsa çizelge onu izler.
        if (Yakin && !_surukle && (Konum > G1 || Konum < G0))
        {
            var g = G1 - G0;
            Goster(Konum - g * 0.1, Konum + g * 0.9);
        }

        ImleciCiz();
    }

    public void SecimAyarla(double? giris, double? cikis)
    {
        Giris = giris;
        Cikis = cikis;
        Yenile();
    }

    public void ParcalariAyarla(IReadOnlyList<ParcaGorunumu> parcalar)
    {
        Parcalar = parcalar;
        Yenile();
    }

    public void Yakinlastir(double carpan, double? merkez = null)
    {
        if (Sure <= 0)
        {
            return;
        }

        var m = merkez ?? Konum;
        var g = Math.Max(EnKucukAralik, Math.Min(Sure, (G1 - G0) * carpan));
        var oran = G1 - G0 > 0 ? (m - G0) / (G1 - G0) : 0.5;
        oran = Math.Max(0, Math.Min(1, oran));
        Goster(m - g * oran, m - g * oran + g);
    }

    public void Tumu() => Goster(0, Sure);

    private double EnKucukAralik => Math.Min(Sure, Math.Max(2.0, Video is { KareHizi: > 0 } v ? 30.0 / v.KareHizi : 1.0));

    public void Goster(double a, double b)
    {
        var g = Math.Max(EnKucukAralik, Math.Min(Sure, b - a));
        if (a < 0)
        {
            a = 0;
        }

        if (a + g > Sure)
        {
            a = Math.Max(0, Sure - g);
        }

        var degisti = Math.Abs(G0 - a) > 1e-9 || Math.Abs(G1 - (a + g)) > 1e-9;
        G0 = a;
        G1 = a + g;
        Yenile();
        ImleciCiz();
        if (degisti)
        {
            GorunumDegisti?.Invoke();
        }
    }

    private double Genislik => Math.Max(1, ActualWidth - 2 * YanPay);

    private double X(double t) => YanPay + (t - G0) / Math.Max(1e-9, G1 - G0) * Genislik;

    private double T(double x) => G0 + (x - YanPay) / Genislik * (G1 - G0);

    protected override int VisualChildrenCount => _cocuklar.Count;

    protected override Visual GetVisualChild(int index) => _cocuklar[index];

    protected override HitTestResult HitTestCore(PointHitTestParameters hitTestParameters) =>
        new PointHitTestResult(this, hitTestParameters.HitPoint);

    private void DalgaGuncellendi()
    {
        Dispatcher.BeginInvoke(new Action(Yenile));
    }

    /// <summary>Tabanı (yeniden) çizer; çok sık çağrılırsa bir kez çizilir.</summary>
    public void Yenile()
    {
        if (_yenilenecek)
        {
            return;
        }

        _yenilenecek = true;
        Dispatcher.BeginInvoke(new Action(() =>
        {
            _yenilenecek = false;
            TabaniCiz();
            ResimleriYukle();
        }), System.Windows.Threading.DispatcherPriority.Render);
    }

    private void TabaniCiz()
    {
        using var dc = _taban.RenderOpen();
        var w = ActualWidth;
        if (w <= 0)
        {
            return;
        }

        var kart2 = Parca.F("Kart2");
        var pencere = Parca.F("Pencere");
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, Yukseklik));
        var serit = new Rect(YanPay, ResimUst, Genislik, DalgaUst + DalgaH - ResimUst);
        dc.DrawRoundedRectangle(pencere, null, serit, 6, 6);
        if (Video is null || Sure <= 0)
        {
            return;
        }

        CetveliCiz(dc);
        dc.PushClip(new RectangleGeometry(serit, 6, 6));
        ResimleriCiz(dc);
        DalgayiCiz(dc);
        ParcalariCiz(dc);
        dc.Pop();
        AnahtarlariCiz(dc);
        if (Yakin)
        {
            var c = new Rect(YanPay, CubukUst, Genislik, CubukH);
            dc.DrawRoundedRectangle(kart2, null, c, 4, 4);
            var x0 = YanPay + G0 / Sure * Genislik;
            var x1 = YanPay + G1 / Sure * Genislik;
            dc.DrawRoundedRectangle(Parca.F("Kaydirma"), null, new Rect(x0, CubukUst, Math.Max(12, x1 - x0), CubukH), 4, 4);
        }
    }

    private static readonly double[] Adimlar = { 0.1, 0.2, 0.5, 1, 2, 5, 10, 15, 30, 60, 120, 300, 600, 900, 1800, 3600, 7200, 14400 };

    private void CetveliCiz(DrawingContext dc)
    {
        var sn = (G1 - G0) / Genislik; // piksel başına saniye
        var adim = Adimlar.FirstOrDefault(a => a / sn >= 84);
        if (adim <= 0)
        {
            adim = Adimlar[Adimlar.Length - 1];
        }

        var ince = new Pen(Parca.F("Cizgi"), 1);
        var kalem = new Pen(Parca.F("Kaydirma"), 1);
        var yazi = Parca.F("Yazi3");
        var dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var tip = new Typeface(Parca.YaziTipi, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        var kucuk = adim / 5;
        for (var t = Math.Floor(G0 / kucuk) * kucuk; t <= G1 + 1e-9; t += kucuk)
        {
            var x = Math.Round(X(t)) + 0.5;
            if (x < YanPay - 0.5 || x > YanPay + Genislik + 0.5)
            {
                continue;
            }

            var ana = Math.Abs(t / adim - Math.Round(t / adim)) < 1e-6;
            dc.DrawLine(ana ? kalem : ince, new Point(x, ana ? 14 : 18), new Point(x, CetvelAlt - 2));
            if (ana)
            {
                var ft = new FormattedText(Etiket(t, adim), CultureInfo.CurrentCulture, FlowDirection.LeftToRight, tip, 11, yazi, dpi);
                var tx = Math.Min(x + 4, YanPay + Genislik - ft.Width);
                dc.DrawText(ft, new Point(tx, 1));
            }
        }
    }

    internal static string Etiket(double t, double adim)
    {
        var ms = adim < 1;
        var ts = TimeSpan.FromSeconds(Math.Max(0, t) + (ms ? 0.00005 : 0.0005));
        var s = ts.TotalHours >= 1
            ? ((int)ts.TotalHours).ToString(CultureInfo.InvariantCulture) + ":" + ts.Minutes.ToString("00", CultureInfo.InvariantCulture) + ":" + ts.Seconds.ToString("00", CultureInfo.InvariantCulture)
            : ts.Minutes.ToString(CultureInfo.InvariantCulture) + ":" + ts.Seconds.ToString("00", CultureInfo.InvariantCulture);
        if (ms)
        {
            s += "." + (ts.Milliseconds / 100).ToString(CultureInfo.InvariantCulture);
        }

        return s;
    }

    private (double W, double H) ResimBoyu()
    {
        var v = Video!;
        var oran = (double)v.GorunenGenislik / v.GorunenYukseklik;
        var w = Math.Max(34, Math.Min(ResimH * 2.4, ResimH * oran));
        return (w, ResimH);
    }

    private long ResimAnahtari(double t) => (long)Math.Round(t * 1000);

    private IEnumerable<(double T, Rect Yer)> ResimYerleri()
    {
        var (rw, rh) = ResimBoyu();
        var adet = (int)Math.Ceiling(Genislik / rw);
        var sn = (G1 - G0) / Genislik;
        // Yuvalar zamana sabitlenir: kaydırınca resimler yer değiştirmez, yeniden yüklenmez.
        var yuvaSn = rw * sn;
        var ilk = Math.Floor(G0 / yuvaSn);
        for (var i = 0; i <= adet + 1; i++)
        {
            var t0 = (ilk + i) * yuvaSn;
            if (t0 > G1)
            {
                break;
            }

            var t = Math.Min(Sure - 0.001, t0 + yuvaSn / 2);
            yield return (Math.Max(0, t), new Rect(X(t0), ResimUst, rw, rh));
        }
    }

    private void ResimleriCiz(DrawingContext dc)
    {
        var bos = Parca.F("Kart2");
        foreach (var (t, yer) in ResimYerleri())
        {
            if (_resimler.TryGetValue(ResimAnahtari(t), out var r))
            {
                // Kutuyu doldur (taşanı kırp).
                var olcek = Math.Max(yer.Width / r.PixelWidth, yer.Height / r.PixelHeight);
                var iw = r.PixelWidth * olcek;
                var ih = r.PixelHeight * olcek;
                dc.PushClip(new RectangleGeometry(new Rect(yer.X, yer.Y, yer.Width - 1, yer.Height)));
                dc.DrawImage(r, new Rect(yer.X + (yer.Width - iw) / 2, yer.Y + (yer.Height - ih) / 2, iw, ih));
                dc.Pop();
            }
            else
            {
                dc.DrawRectangle(bos, null, new Rect(yer.X, yer.Y, yer.Width - 1, yer.Height));
            }
        }
    }

    private void ResimleriYukle()
    {
        if (Video is null || ResimYukle is null || ActualWidth <= 0)
        {
            return;
        }

        var istenen = ResimYerleri().Select(r => r.T).Where(t => !_resimler.ContainsKey(ResimAnahtari(t)) && !_olmayanResimler.Contains(ResimAnahtari(t))).ToList();
        // Çizelge başka bir nedenle (ses dalgası, seçim) yeniden çizildiyse süren yükleme baştan başlatılmaz.
        if (istenen.Count == 0 || istenen.All(t => _yuklenenResimler.Contains(ResimAnahtari(t))))
        {
            return;
        }

        _resimIptal?.Cancel();
        var cts = new CancellationTokenSource();
        _resimIptal = cts;
        var yuklenen = new HashSet<long>(istenen.Select(ResimAnahtari));
        _yuklenenResimler = yuklenen;
        var v = Video;
        var (rw, rh) = ResimBoyu();
        var dpi = VisualTreeHelper.GetDpi(this);
        var pw = (int)Math.Round(rw * dpi.DpiScaleX);
        var ph = (int)Math.Round(rh * dpi.DpiScaleY);
        // İmlecin yakınındakiler önce.
        var konum = Konum;
        istenen = istenen.OrderBy(t => Math.Abs(t - konum)).ToList();
        _ = Task.Run(async () =>
        {
            foreach (var t in istenen)
            {
                if (cts.IsCancellationRequested)
                {
                    return;
                }

                BitmapSource? r = null;
                try
                {
                    r = await ResimYukle(t, pw, ph, cts.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (Exception ex) when (ex is VideoHatasi or MotorHatasi or IOException)
                {
                    Gunluk.Yaz("Küçük resim: " + ex.Message);
                }

                if (cts.IsCancellationRequested)
                {
                    // Yükleme bırakıldı (kaydırıldı, yakınlaştırıldı, ses izi değişti): motor durdurulunca resim boş döner. O yer
                    // "çözülemeyen" sayılmaz, sonra yeniden istenir (eskiden şeritte orası hep boş kalıyordu).
                    return;
                }

                _ = Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (!ReferenceEquals(Video, v))
                    {
                        return;
                    }

                    yuklenen.Remove(ResimAnahtari(t));
                    if (r is null)
                    {
                        _olmayanResimler.Add(ResimAnahtari(t)); // çözülemeyen yer her çizimde yeniden denenmez
                        return;
                    }

                    if (_resimler.Count > 600)
                    {
                        _resimler.Clear();
                    }

                    _resimler[ResimAnahtari(t)] = r;
                    TabaniCiz();
                }));
            }
        });
    }

    private void DalgayiCiz(DrawingContext dc)
    {
        var d = Dalga;
        var orta = DalgaUst + DalgaH / 2;
        dc.DrawLine(new Pen(Parca.F("Cizgi"), 1), new Point(YanPay, Math.Round(orta) + 0.5), new Point(YanPay + Genislik, Math.Round(orta) + 0.5));
        if (d is null || d.Dolu == 0)
        {
            return;
        }

        var tepe = d.Tepe;
        var dolu = Math.Min(d.Dolu, tepe.Length);
        var g = new StreamGeometry();
        using (var ctx = g.Open())
        {
            var sutun = (int)Math.Ceiling(Genislik);
            var sn = (G1 - G0) / Genislik;
            for (var i = 0; i < sutun; i++)
            {
                var t0 = G0 + i * sn - d.Kayma;
                var k0 = (int)Math.Floor(t0 * SesDalgasi.SaniyedeKova);
                var k1 = Math.Max(k0 + 1, (int)Math.Floor((t0 + sn) * SesDalgasi.SaniyedeKova));
                if (k1 <= 0 || k0 >= dolu)
                {
                    continue;
                }

                var m = 0f;
                for (var k = Math.Max(0, k0); k < Math.Min(dolu, k1); k++)
                {
                    if (tepe[k] > m)
                    {
                        m = tepe[k];
                    }
                }

                // Kısık sesler de görünsün: kök ölçek.
                var h = Math.Max(0.6, Math.Sqrt(m) * (DalgaH / 2 - 2));
                var x = YanPay + i;
                ctx.BeginFigure(new Point(x, orta - h), true, true);
                ctx.LineTo(new Point(x + 1, orta - h), false, false);
                ctx.LineTo(new Point(x + 1, orta + h), false, false);
                ctx.LineTo(new Point(x, orta + h), false, false);
            }
        }

        g.Freeze();
        var renk = ((SolidColorBrush)Parca.F("Vurgu")).Color;
        dc.DrawGeometry(new SolidColorBrush(Color.FromArgb(150, renk.R, renk.G, renk.B)), null, g);
    }

    private void ParcalariCiz(DrawingContext dc)
    {
        var vurgu = ((SolidColorBrush)Parca.F("Vurgu")).Color;
        var dolgu = new SolidColorBrush(Color.FromArgb(34, vurgu.R, vurgu.G, vurgu.B));
        var kenar = new Pen(new SolidColorBrush(Color.FromArgb(200, vurgu.R, vurgu.G, vurgu.B)), 1);
        var dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var tip = new Typeface(Parca.YaziTipi, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
        var y0 = ResimUst;
        var y1 = DalgaUst + DalgaH;
        foreach (var p in Parcalar)
        {
            var a = X(p.Bas);
            var b = X(p.Bit);
            if (b < YanPay || a > YanPay + Genislik)
            {
                continue;
            }

            var r = new Rect(Math.Round(a) + 0.5, y0 + 0.5, Math.Max(1, Math.Round(b) - Math.Round(a)), y1 - y0 - 1);
            dc.DrawRectangle(dolgu, kenar, r);
            var ft = new FormattedText(p.No.ToString(CultureInfo.InvariantCulture), CultureInfo.CurrentCulture, FlowDirection.LeftToRight, tip, 11, Parca.F("VurguYazi"), dpi);
            var rozet = new Rect(r.X + 4, y0 + 4, Math.Max(16, ft.Width + 8), 16);
            if (rozet.Right <= r.Right + 2)
            {
                dc.DrawRoundedRectangle(Parca.F("Vurgu"), null, rozet, 8, 8);
                dc.DrawText(ft, new Point(rozet.X + (rozet.Width - ft.Width) / 2, rozet.Y + (16 - ft.Height) / 2));
            }
        }

        // Seçim (henüz parça olmamış başlangıç / bitiş).
        if (Giris is not null || Cikis is not null)
        {
            var a = X(Giris ?? 0);
            var b = X(Cikis ?? Sure);
            var secim = new SolidColorBrush(Color.FromArgb(60, vurgu.R, vurgu.G, vurgu.B));
            var r = new Rect(Math.Round(a), y0, Math.Max(1, Math.Round(b) - Math.Round(a)), y1 - y0);
            dc.DrawRectangle(secim, null, r);
            var kalin = new Pen(Parca.F("Vurgu"), 2);
            if (Giris is not null)
            {
                dc.DrawLine(kalin, new Point(r.Left + 1, y0), new Point(r.Left + 1, y1));
                Bayrak(dc, r.Left, true);
            }

            if (Cikis is not null)
            {
                dc.DrawLine(kalin, new Point(r.Right - 1, y0), new Point(r.Right - 1, y1));
                Bayrak(dc, r.Right, false);
            }
        }
    }

    private static void Bayrak(DrawingContext dc, double x, bool giris)
    {
        var g = new StreamGeometry();
        using (var ctx = g.Open())
        {
            var y = ResimUst;
            if (giris)
            {
                ctx.BeginFigure(new Point(x, y), true, true);
                ctx.LineTo(new Point(x + 9, y), true, false);
                ctx.LineTo(new Point(x, y + 9), true, false);
            }
            else
            {
                ctx.BeginFigure(new Point(x, y), true, true);
                ctx.LineTo(new Point(x - 9, y), true, false);
                ctx.LineTo(new Point(x, y + 9), true, false);
            }
        }

        g.Freeze();
        dc.DrawGeometry(Parca.F("Vurgu"), null, g);
    }

    private void AnahtarlariCiz(DrawingContext dc)
    {
        var dizin = Dizin;
        if (dizin is null || G1 - G0 > 180)
        {
            return;
        }

        var kalem = new Pen(Parca.F("Yazi4"), 1);
        foreach (var t in dizin.Anahtarlar(G0, G1))
        {
            var x = Math.Round(X(t)) + 0.5;
            dc.DrawLine(kalem, new Point(x, AnahtarUst), new Point(x, AnahtarUst + 6));
        }
    }

    public void ImleciCiz()
    {
        using var dc = _imlec.RenderOpen();
        if (Video is null || Sure <= 0 || ActualWidth <= 0)
        {
            return;
        }

        var x = Math.Round(X(Konum));
        if (x < YanPay - 1 || x > YanPay + Genislik + 1)
        {
            return;
        }

        var beyaz = Parca.F("Yazi1");
        dc.DrawRectangle(beyaz, null, new Rect(x - 1, 14, 2, AnahtarUst - 14 + 8));
        var g = new StreamGeometry();
        using (var ctx = g.Open())
        {
            ctx.BeginFigure(new Point(x - 6, 6), true, true);
            ctx.LineTo(new Point(x + 6, 6), true, false);
            ctx.LineTo(new Point(x + 6, 13), true, false);
            ctx.LineTo(new Point(x, 19), true, false);
            ctx.LineTo(new Point(x - 6, 13), true, false);
        }

        g.Freeze();
        dc.DrawGeometry(beyaz, null, g);
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        if (Video is null)
        {
            return;
        }

        var p = e.GetPosition(this);
        if (Yakin && p.Y >= CubukUst - 4)
        {
            var x0 = YanPay + G0 / Sure * Genislik;
            var x1 = YanPay + G1 / Sure * Genislik;
            _cubukSurukle = true;
            _cubukTut = p.X >= x0 && p.X <= x1 ? p.X - x0 : (x1 - x0) / 2;
            CubukGit(p.X);
            CaptureMouse();
            e.Handled = true;
            return;
        }

        _surukle = true;
        CaptureMouse();
        KonumIstendi?.Invoke(Math.Max(0, Math.Min(Sure, T(p.X))), true);
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var p = e.GetPosition(this);
        if (_cubukSurukle)
        {
            CubukGit(p.X);
        }
        else if (_surukle)
        {
            KonumIstendi?.Invoke(Math.Max(0, Math.Min(Sure, T(p.X))), true);
        }
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (_surukle)
        {
            _surukle = false;
            ReleaseMouseCapture();
            KonumIstendi?.Invoke(Math.Max(0, Math.Min(Sure, T(e.GetPosition(this).X))), false);
        }
        else if (_cubukSurukle)
        {
            _cubukSurukle = false;
            ReleaseMouseCapture();
        }
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        if (_surukle)
        {
            _surukle = false;
            KonumIstendi?.Invoke(Konum, false);
        }

        _cubukSurukle = false;
    }

    private void CubukGit(double x)
    {
        var g = G1 - G0;
        var bas = (x - _cubukTut - YanPay) / Genislik * Sure;
        Goster(bas, bas + g);
    }

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        base.OnMouseWheel(e);
        if (Video is null)
        {
            return;
        }

        if ((Keyboard.Modifiers & ModifierKeys.Control) != 0)
        {
            Yakinlastir(e.Delta > 0 ? 0.8 : 1.25, T(e.GetPosition(this).X));
        }
        else if (Yakin)
        {
            var g = G1 - G0;
            var kay = -e.Delta / 120.0 * g * 0.12;
            Goster(G0 + kay, G1 + kay);
        }
        else
        {
            Yakinlastir(e.Delta > 0 ? 0.8 : 1.25, T(e.GetPosition(this).X));
        }

        e.Handled = true;
    }
}
