using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ReliosKirp.Cekirdek;

namespace ReliosKirp.Arayuz;

/// <summary>Video açma, önizleme, oynatma, işaretleme ve parça listesi.</summary>
internal sealed partial class AnaPencere
{
    private CancellationTokenSource? _acmaIptal;
    private CancellationTokenSource? _kareIptal;
    private int _kareIstek;
    private int _kareKusak;
    private long? _siradakiKare;
    private Task? _kareIsi;
    private double? _bekleyenHizli;
    private bool _hizliCalisiyor;
    private readonly Queue<(Func<CancellationToken, Task> Is, TaskCompletionSource<bool> Bitti)> _adimlar = new();
    private bool _adimCalisiyor;
    private CancellationTokenSource _adimIptal = new();
    private long? _gosterilenDamga;
    private CancellationTokenSource? _anahtarIptal;

    /// <summary>Açık video (denetimler için).</summary>
    internal Video? Video => _v;

    internal IReadOnlyList<KesimParcasi> Parcalar => _parcalar;

    internal long? Giris => _giris;

    internal long? Cikis => _cikis;

    internal double KonumSaniye => _konum;

    internal long? KonumDamga => _konumDamga;

    internal bool KareVar => _bitmap is not null;

    /// <summary>Ekrandaki tam kare (yaklaşık ya da oynatma karesiyse boş; denetimler için).</summary>
    internal long? GosterilenDamga => _gosterilenDamga;

    internal SesDalgasi? Dalga => _dalga;

    internal ZamanCizelgesi Cizelge => _cizelge;

    internal bool Oynuyor => _oynatici.Oynuyor;

    /// <summary>Klavye sırasında bekleyen ya da uygulanan iş var mı (denetimler için).</summary>
    internal bool SiraCalisiyor => _adimCalisiyor;

    /// <summary>Oynat düğmesine basmak (denetimler için).</summary>
    internal void OynatDurdurDene() => OynatDugmesi();

    /// <summary>Dinlenen ses izini seçmek (denetimler için).</summary>
    internal void SesIziSecDene(int iz) => SesIziSec(iz);

    internal void KaydiDurdur() => _kayitIptal?.Cancel();

    /// <summary>
    /// Denetim için: kare dizini boşaltılır, dosyanın hiçbir yeri okunmamış gibi olur (adımların okuma penceresinin sınırına
    /// rastladığı durum denensin). Zaman çizelgesinin anahtar kare okuması da durur.
    /// </summary>
    internal void DiziniBosalt()
    {
        if (_v is null)
        {
            return;
        }

        _anahtarIptal?.Cancel();
        _dizin = new KareDizini(_v);
        _cizelge.Dizin = _dizin;
        _konumDamga = null;
    }

    private async Task VideoSecAsync()
    {
        if (_kaydediliyor)
        {
            return;
        }

        var d = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Video seç",
            Filter = "Videolar|*.mp4;*.mov;*.m4v;*.mkv;*.webm;*.avi;*.ts;*.mts;*.m2ts;*.3gp;*.3g2;*.flv;*.wmv;*.mpg;*.mpeg;*.vob;*.mxf;*.ogv|Bütün dosyalar|*.*",
            CheckFileExists = true,
            Multiselect = false,
        };
        if (_v is not null)
        {
            d.InitialDirectory = Path.GetDirectoryName(_v.Yol);
        }

        if (d.ShowDialog(this) == true)
        {
            await VideoAcAsync(d.FileName);
        }
    }

    /// <summary>Videoyu açar (sürükle-bırak, "Video aç", komut satırı).</summary>
    internal async Task<bool> VideoAcAsync(string yol)
    {
        if (_kaydediliyor)
        {
            return false;
        }

        if (KaybolacakIs() is string kaybolacak && !Kutu.Sor(this, "Yeni video açılsın mı?", kaybolacak + " Yeni video açılınca silinir.", "Yeni videoyu aç", "Vazgeç"))
        {
            return false;
        }

        _oynatici.Durdur();
        CizimiBirak();
        _acmaIptal?.Cancel();
        var cts = new CancellationTokenSource();
        _acmaIptal = cts;
        EkranYazisi("Video açılıyor…");
        Video v;
        try
        {
            v = await Inceleme.AcAsync(yol, cts.Token);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (Exception ex)
        {
            if (ReferenceEquals(cts, _acmaIptal))
            {
                EkranYazisi(null);
            }

            Gunluk.Yaz("Video açılamadı: " + yol + " | " + ex.GetType().Name + ": " + ex.Message);
            Kutu.Goster(this, "Video açılamadı", ex is VideoHatasi or MotorHatasi or IOException or UnauthorizedAccessException ? ex.Message : "Video okunamadı.", uyari: true);
            return false;
        }

        if (cts.IsCancellationRequested)
        {
            return false;
        }

        if (_kaydediliyor)
        {
            EkranYazisi(null); // bu arada kayıt başladı: açık video yerinde kalır
            return false;
        }

        // Yeni video açıldı: eskisinin arkada süren işleri (ses dalgası, kareler) bırakılır.
        _kareIptal?.Cancel();
        ++_kareIstek;
        ++_kareKusak;
        _siradakiKare = null;
        _bekleyenHizli = null;
        AdimlariBirak();
        _v = v;
        _dizin = new KareDizini(v);
        var dalgaIptal = YeniDalga();
        _parcalar.Clear();
        _kayitlar.Clear();
        _parcaNo.Clear();
        _enBuyukNo = 0;
        _giris = null;
        _cikis = null;
        _konum = 0;
        _konumDamga = null;
        _sonKayit = null;
        _bitmap = null;
        _gosterilenDamga = null;
        _ekran.Source = null;
        _durumYazi.Visibility = Visibility.Collapsed;
        _klasorDugme.Visibility = Visibility.Collapsed;
        _sesIzi = v.Sesler.Count > 0 ? 0 : -1;
        _cizelge.Dizin = _dizin;
        _cizelge.VideoAyarla(v, _dalga);
        _altBaslik.Text = "·  " + Path.GetFileName(v.Yol);
        _dosyaAdi.Text = Path.GetFileName(v.Yol);
        _dosyaAdi.ToolTip = v.Yol;
        _dosyaBilgisi.Text = Bilgi(v);
        SesSecimiKur();
        Durumlar();
        Gunluk.Yaz("Video açıldı: " + v.Yol + " | " + v.KapAdi + " " + v.Kodek + " " + v.Genislik + "x" + v.Yukseklik + " " +
                   v.KareHizi.ToString("0.###", CultureInfo.InvariantCulture) + " fps, " + v.Sure.ToString("0.###", CultureInfo.InvariantCulture) + " sn");
        var ilk = GitAsync(0);
        _ = DalgaOkuAsync(v, dalgaIptal);
        _ = AnahtarlariOkuAsync();
        await ilk;
        if (ReferenceEquals(v, _v))
        {
            // Motorun çözemediği (çok eski ya da alışılmadık) bir kodekte bile kesme ve doğrulama çalışır; yalnızca önizleme olmaz.
            EkranYazisi(_bitmap is null ? "Bu videonun görüntüsü önizlenemiyor (" + KodekAdi(v.Kodek) + ")." : null);
        }

        return true;
    }

    /// <summary>Düğme ve tuşlardan başlatılan işler: motor o an okuyamazsa pencere etkilenmez, günlüğe yazılır.</summary>
    private static async Task Guvenle(Task islem)
    {
        try
        {
            await islem;
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex) when (ex is VideoHatasi or MotorHatasi or IOException)
        {
            Gunluk.Hata("Pencere", ex);
        }
    }

    /// <summary>
    /// Yeni ses dalgası (yeni video ya da başka ses izi): öncekinin arkada süren okuması bırakılır. Dalganın kendi iptali vardır: açılamayan
    /// bir dosyayı açmayı denemek açık videonun dalgasını yarıda bırakmaz (eskiden açma ile aynı iptali kullanıyordu), ses izi değişince
    /// önceki izin okuması arkada sürmez.
    /// </summary>
    private CancellationToken YeniDalga()
    {
        _dalgaIptal?.Cancel();
        var cts = new CancellationTokenSource();
        _dalgaIptal = cts;
        _dalga = new SesDalgasi();
        return cts.Token;
    }

    private async Task DalgaOkuAsync(Video v, CancellationToken iptal)
    {
        var dalga = _dalga;
        if (dalga is null)
        {
            return;
        }

        try
        {
            await dalga.OkuAsync(v, _sesIzi, iptal);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex) when (ex is VideoHatasi or MotorHatasi or IOException)
        {
            Gunluk.Yaz("Ses dalgası okunamadı: " + ex.Message);
        }
    }

    private static string Bilgi(Video v)
    {
        var p = new List<string>
        {
            v.GorunenGenislik.ToString(CultureInfo.InvariantCulture) + "×" + v.GorunenYukseklik.ToString(CultureInfo.InvariantCulture),
        };
        if (v.KareHizi > 0)
        {
            p.Add(v.KareHizi.ToString(v.KareHizi % 1 == 0 ? "0" : "0.##", CultureInfo.GetCultureInfo("tr-TR")) + " fps");
        }

        p.Add(KodekAdi(v.Kodek));
        if (v.Sesler.Count == 1)
        {
            p.Add(KodekAdi(v.Sesler[0].Kodek) + " ses");
        }
        else if (v.Sesler.Count > 1)
        {
            p.Add(v.Sesler.Count.ToString(CultureInfo.InvariantCulture) + " ses izi");
        }
        else
        {
            p.Add("ses yok");
        }

        p.Add(Sure.Yaz(v.Saniye(v.SonDamga), ms: false));
        p.Add(Sure.Boyut(v.Boyut));
        return string.Join("  ·  ", p);
    }

    internal static string KodekAdi(string k) => k switch
    {
        "h264" => "H.264",
        "hevc" => "H.265",
        "av1" => "AV1",
        "vp9" => "VP9",
        "vp8" => "VP8",
        "prores" => "ProRes",
        "mpeg2video" => "MPEG-2",
        "mpeg4" => "MPEG-4",
        "mjpeg" => "MJPEG",
        "dnxhd" => "DNxHD",
        "aac" => "AAC",
        "opus" => "Opus",
        "mp3" => "MP3",
        "ac3" => "AC-3",
        "eac3" => "E-AC-3",
        "flac" => "FLAC",
        "vorbis" => "Vorbis",
        "alac" => "ALAC",
        _ when k.StartsWith("pcm_", StringComparison.Ordinal) => "PCM",
        _ => k.ToUpperInvariant(),
    };

    private void SesSecimiKur()
    {
        _sesSecimi.Children.Clear();
        var v = _v;
        if (v is null || v.Sesler.Count < 2)
        {
            _sesSecimi.Visibility = Visibility.Collapsed;
            return;
        }

        _sesSecimi.Visibility = Visibility.Visible;
        _sesSecimi.Children.Add(new TextBlock { Text = "Dinlenen ses", FontSize = 12.5, Foreground = Parca.F("Yazi3"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
        var kap = new StackPanel { Orientation = Orientation.Horizontal };
        for (var i = 0; i < v.Sesler.Count && i < 8; i++)
        {
            var iz = v.Sesler[i];
            var sira = i;
            var r = new RadioButton
            {
                Style = Parca.Stil("Sekme"),
                Content = new TextBlock { Text = (i + 1).ToString(CultureInfo.InvariantCulture), VerticalAlignment = VerticalAlignment.Center },
                IsChecked = i == _sesIzi,
                Height = 30,
                Padding = new Thickness(11, 0, 11, 0),
                FontSize = 13,
                GroupName = "ses",
                Focusable = false,
                ToolTip = (i + 1).ToString(CultureInfo.InvariantCulture) + ". ses izi · " + KodekAdi(iz.Kodek) + " · " +
                          iz.Kanal.ToString(CultureInfo.InvariantCulture) + " kanal" + (string.IsNullOrEmpty(iz.Ad) ? "" : " · " + iz.Ad) +
                          "\nYalnızca dinlemek için; kaydedilen parçada bütün ses izleri olduğu gibi kalır.",
            };
            r.Checked += (_, _) => SesIziSec(sira);
            kap.Children.Add(r);
        }

        _sesSecimi.Children.Add(new Border { Background = Parca.F("Cip"), CornerRadius = new CornerRadius(8), Padding = new Thickness(3), Child = kap });
    }

    private void SesIziSec(int iz)
    {
        if (_v is null || iz == _sesIzi)
        {
            return;
        }

        _sesIzi = iz;
        var oynuyor = _oynatici.Oynuyor;
        if (oynuyor)
        {
            var t = _oynatici.Konum;
            _oynatici.Durdur();
            Oynat(t);
        }

        var dalgaIptal = YeniDalga();
        _cizelge.VideoAyarla(_v, _dalga);
        _cizelge.KonumAyarla(_konum);
        Durumlar();
        ParcalariCizelgeye();
        _ = DalgaOkuAsync(_v, dalgaIptal);
    }

    private void EkranYazisi(string? metin)
    {
        _ekranYazisiMetin.Text = metin ?? "";
        _ekranYazisi.Visibility = metin is null ? Visibility.Collapsed : Visibility.Visible;
    }

    // ---------------- Önizleme kareleri ----------------

    private (int W, int H) OnizlemeBoyu()
    {
        var v = _v!;
        var dpi = VisualTreeHelper.GetDpi(this);
        var w = Math.Max(160, (int)(_ekranKart.ActualWidth * dpi.DpiScaleX));
        var h = Math.Max(90, (int)(_ekranKart.ActualHeight * dpi.DpiScaleY));
        return Kareler.Sigdir(v, Math.Min(w, 1600), Math.Min(h, 900));
    }

    private void KareyiGoster(Kare k, long? damga = null)
    {
        _gosterilenDamga = damga;
        if (_bitmap is null || _bitmap.PixelWidth != k.Genislik || _bitmap.PixelHeight != k.Yukseklik)
        {
            _bitmap = new WriteableBitmap(k.Genislik, k.Yukseklik, 96, 96, PixelFormats.Bgr32, null);
            _ekran.Source = _bitmap;
        }

        _bitmap.WritePixels(new Int32Rect(0, 0, k.Genislik, k.Yukseklik), k.Bgra, k.Genislik * 4, 0);
    }

    /// <summary>Tam kareye gider: istenen zamandaki (ya da hemen önceki) kare gösterilir; imleç ona oturur.</summary>
    internal async Task GitAsync(double t, bool ekraniBekle = true)
    {
        var v = _v;
        var dizin = _dizin;
        if (v is null || dizin is null)
        {
            return;
        }

        var istek = ++_kareIstek;
        _kareIptal?.Cancel();
        var cts = new CancellationTokenSource();
        _kareIptal = cts;
        t = Math.Max(0, Math.Min(_cizelge.Sure, t));
        try
        {
            // İstenen zamandaki kare: kareler arasında uzun boşluk varsa (değişken kare hızı) boşluğun başındaki kare.
            var bulunan = await dizin.KareAsync(t, cts.Token);
            if (istek != _kareIstek || !ReferenceEquals(v, _v))
            {
                return;
            }

            var d = bulunan ?? v.IlkDamga;
            _konumDamga = d;
            _konum = v.Saniye(d);
            _cizelge.KonumAyarla(_konum);
            ZamanYaz();
            _siradakiKare = d;
            if (_kareIsi is null || _kareIsi.IsCompleted)
            {
                _kareIsi = KareleriGosterAsync();
            }

            if (ekraniBekle)
            {
                await _kareIsi;
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex) when (ex is VideoHatasi or MotorHatasi or IOException)
        {
            Gunluk.Yaz("Kare gösterilemedi: " + ex.Message);
        }
    }

    /// <summary>
    /// İstenen son kareyi gösterir. Kareler hızlı istenirse (ok tuşu basılı tutulunca) çözülmekte olan bitirilip gösterilir, sonra en
    /// son istenene geçilir: ekran tuş bırakılana kadar donmaz.
    /// </summary>
    private async Task KareleriGosterAsync()
    {
        while (_siradakiKare is long d && _v is { } v)
        {
            _siradakiKare = null;
            var kusak = _kareKusak;
            var (w, h) = OnizlemeBoyu();
            try
            {
                var kare = await Kareler.AlAsync(v, d, w, h, false, CancellationToken.None, _dizin?.OncekiAnahtar(d + 1));
                if (kare is not null && kusak == _kareKusak && ReferenceEquals(v, _v))
                {
                    KareyiGoster(kare, d);
                }
            }
            catch (Exception ex) when (ex is MotorHatasi or IOException)
            {
                Gunluk.Yaz("Kare gösterilemedi: " + ex.Message);
            }
        }
    }

    /// <summary>Sürüklerken: en yakın anahtar kare hızla gösterilir (bekleyen istekler birleştirilir).</summary>
    private void HizliGoster(double t)
    {
        if (_v is null)
        {
            return;
        }

        _kareIptal?.Cancel();
        ++_kareIstek;
        ++_kareKusak;
        _siradakiKare = null;
        AdimlariBirak();
        _konum = Math.Max(0, Math.Min(_cizelge.Sure, t));
        _konumDamga = null;
        _cizelge.KonumAyarla(_konum);
        ZamanYaz();
        _bekleyenHizli = _konum;
        if (!_hizliCalisiyor)
        {
            _ = HizliDonguAsync();
        }
    }

    private async Task HizliDonguAsync()
    {
        _hizliCalisiyor = true;
        try
        {
            while (_bekleyenHizli is double t && _v is { } v)
            {
                _bekleyenHizli = null;
                var (w, h) = OnizlemeBoyu();
                var kusak = _kareKusak;
                try
                {
                    var kare = await Kareler.AlAsync(v, v.Damga(t), w, h, true, CancellationToken.None);
                    // Sürüklerken gelen her kare gösterilir; bırakılınca (tam kare istenince) geç kalan hızlı kare onun üstüne yazmaz.
                    if (kare is not null && ReferenceEquals(v, _v) && !_oynatici.Oynuyor && (kusak == _kareKusak || _konumDamga is null))
                    {
                        KareyiGoster(kare);
                    }
                }
                catch (Exception ex) when (ex is MotorHatasi or IOException)
                {
                    Gunluk.Yaz("Hızlı kare: " + ex.Message);
                }
            }
        }
        finally
        {
            _hizliCalisiyor = false;
        }
    }

    private void CizelgeKonumIstendi(double t, bool surukleniyor)
    {
        if (_v is null)
        {
            return;
        }

        if (_oynatici.Oynuyor)
        {
            _oynatici.Durdur();
            CizimiBirak();
        }

        if (surukleniyor)
        {
            HizliGoster(t);
        }
        else
        {
            _bekleyenHizli = null;
            ++_kareKusak;
            AdimlariBirak();
            _ = GitAsync(t);
        }
    }

    /// <summary>
    /// Zaman çizelgesinde görünen aralığın anahtar kareleri okunur (çizgileri için). Video açılınca ve görünen aralık her değiştiğinde
    /// (yakınlaştırma, kaydırma; <paramref name="gecikmeli"/>: art arda değişimler bitince). Eskiden yalnızca video açılınca okunuyordu:
    /// 200 sn'den uzun videoda yakınlaştırınca çizgiler yalnızca imlecin gezdiği yerlerde çıkıyordu.
    /// </summary>
    private async Task AnahtarlariOkuAsync(bool gecikmeli = false)
    {
        var dizin = _dizin;
        if (dizin is null)
        {
            return;
        }

        _anahtarIptal?.Cancel();
        var cts = new CancellationTokenSource();
        _anahtarIptal = cts;
        try
        {
            if (gecikmeli)
            {
                await Task.Delay(200, cts.Token);
            }

            await dizin.HazirlaAraligiAsync(_cizelge.G0, _cizelge.G1, cts.Token);
            if (!cts.IsCancellationRequested)
            {
                _cizelge.Yenile();
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex) when (ex is VideoHatasi or MotorHatasi or IOException)
        {
            Gunluk.Yaz("Anahtar kareler okunamadı: " + ex.Message);
        }
    }

    private Task<BitmapSource?> KucukResimAsync(double t, int w, int h, CancellationToken iptal)
    {
        var v = _v;
        if (v is null)
        {
            return Task.FromResult<BitmapSource?>(null);
        }

        // Kutunun en-boy oranı videonunkinden farklıysa resim kutuyu dolduracak boyda alınır.
        var (rw, rh) = Kareler.Sigdir(v, Math.Max(w, (int)Math.Ceiling(h * (double)v.GorunenGenislik / v.GorunenYukseklik)), Math.Max(h, (int)Math.Ceiling(w * (double)v.GorunenYukseklik / v.GorunenGenislik)));
        return Task.Run(async () =>
        {
            var k = await Kareler.AlAsync(v, v.Damga(t), rw, rh, true, iptal).ConfigureAwait(false);
            if (k is null)
            {
                return (BitmapSource?)null;
            }

            var b = BitmapSource.Create(k.Genislik, k.Yukseklik, 96, 96, PixelFormats.Bgr32, null, k.Bgra, k.Genislik * 4);
            b.Freeze();
            return b;
        }, iptal);
    }

    private void ZamanYaz()
    {
        _zamanYazi.Text = Sure.Yaz(_konum);
        _toplamYazi.Text = "  /  " + Sure.Yaz(_cizelge.Sure);
    }

    // ---------------- Oynatma ----------------

    /// <summary>Oynat düğmesi: fareyle basılınca bekleyen klavye işleri bırakılır, hemen oynatılır / duraklatılır.</summary>
    private void OynatDugmesi()
    {
        AdimlariBirak();
        _ = Guvenle(OynatDurdurAsync());
    }

    /// <summary>Oynatır ya da duraklatır; duraklatınca imlecin kareye oturması bitince tamamlanır (Boşluk sıradan çağırır).</summary>
    private Task OynatDurdurAsync()
    {
        if (_v is null)
        {
            return Task.CompletedTask;
        }

        if (_oynatici.Oynuyor)
        {
            return DuraklatAsync();
        }

        Oynat(_konum >= _cizelge.Sure - 0.05 ? 0 : _konum);
        return Task.CompletedTask;
    }

    private void Oynat(double t)
    {
        if (_v is null)
        {
            return;
        }

        _kareIptal?.Cancel();
        ++_kareIstek;
        ++_kareKusak;
        _siradakiKare = null;
        _bekleyenHizli = null;
        var (w, h) = OnizlemeBoyu();
        // Oynatırken önizleme biraz küçük çözülür (işlemciyi yormasın).
        if (w * h > 1280 * 720)
        {
            (w, h) = Kareler.Sigdir(_v, 1280, 720);
        }

        _oynatici.Baslat(_v, t, w, h, _sesIzi, _dizin?.OncekiAnahtar(_v.Damga(t) + 1));
        _konumDamga = null;
        if (!_cizimBagli)
        {
            CompositionTarget.Rendering += Cizim;
            _cizimBagli = true;
        }

        _oynatSimge.Text = Parca.SDuraklat;
        System.Windows.Automation.AutomationProperties.SetName(_oynatDugme, "Duraklat");
    }

    private Task DuraklatAsync()
    {
        var t = _oynatici.Konum;
        _oynatici.Durdur();
        CizimiBirak();
        return GitAsync(t, ekraniBekle: false);
    }

    private void CizimiBirak()
    {
        if (_cizimBagli)
        {
            CompositionTarget.Rendering -= Cizim;
            _cizimBagli = false;
        }

        _oynatSimge.Text = Parca.SOynat;
        System.Windows.Automation.AutomationProperties.SetName(_oynatDugme, "Oynat");
    }

    private void Cizim(object? sender, EventArgs e)
    {
        var kare = _oynatici.SiradakiKare();
        if (kare is not null)
        {
            KareyiGoster(kare);
            _oynatici.Birak(kare);
        }

        if (_oynatici.Oynuyor)
        {
            _konum = Math.Min(_cizelge.Sure, _oynatici.Konum);
            _cizelge.KonumAyarla(_konum);
            ZamanYaz();
        }
    }

    private void OynatmaBitti(string? hata)
    {
        if (_oynatici.Oynuyor)
        {
            return; // eski oynatmanın haberi geç geldi: bu arada yenisi başladı, ona dokunulmaz
        }

        CizimiBirak();
        if (hata is not null)
        {
            Kutu.Goster(this, "Önizleme durdu", hata, uyari: true);
        }

        // Klavye sırasındaki bir iş imleci zaten kareye oturtuyor; ikinci bir istek onun adımını iptal etmesin.
        if (!_adimCalisiyor && !_kapandi)
        {
            _ = GitAsync(Math.Min(_konum, _cizelge.Sure));
        }
    }

    // ---------------- Kare kare ----------------

    private async Task<long?> SuAnkiKareAsync()
    {
        if (_v is null || _dizin is null)
        {
            return null;
        }

        if (_oynatici.Oynuyor)
        {
            var t = _oynatici.Konum;
            _oynatici.Durdur();
            CizimiBirak();
            await GitAsync(t, ekraniBekle: false);
        }
        else if (_konumDamga is null)
        {
            await GitAsync(_konum, ekraniBekle: false);
        }

        return _konumDamga;
    }

    // ---------------- Klavye sırası ----------------
    //
    // Klavyeyle yapılan her iş (← →, Shift + ← →, I, O, Enter, Esc, Home / End, Boşluk) ve aynı işi gören düğmeler tek sıraya girer,
    // basıldıkları sırayla tek tek uygulanır. Dosyanın o kısmı okunurken basılanlar kaybolmaz, birbirini iptal etmez: ok tuşuna kaç kez
    // basıldıysa imleç tam o kadar kare gider, I ondan önce basılan okların vardığı kareyi işaretler, Enter o işaretlerle parça ekler.
    // Ekran ara kareleri beklemez, en son kareye yetişir. Fareyle başka yere gidilince (zaman çizelgesi, parça satırı, oynat düğmesi)
    // ya da yeni video açılınca bekleyenler bırakılır, süren okuma durdurulur. Bir iş okunamazsa hata onu isteyene gider, bekleyenler
    // bırakılır (imlecin nerede olduğu belirsizken işaret konmasın).

    /// <summary>İşi sıraya koyar. Dönen görev iş uygulanınca true, iş bırakıldıysa false olur; işin hatası buradan gelir.</summary>
    private Task<bool> SirayaKoy(Func<CancellationToken, Task> is_)
    {
        var bitti = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        _adimlar.Enqueue((is_, bitti));
        if (!_adimCalisiyor)
        {
            _adimCalisiyor = true;
            _ = SirayiIsleAsync();
        }

        return bitti.Task;
    }

    private async Task SirayiIsleAsync()
    {
        try
        {
            while (_adimlar.Count > 0)
            {
                var (is_, bitti) = _adimlar.Dequeue();
                try
                {
                    await is_(_adimIptal.Token);
                    bitti.TrySetResult(true);
                }
                catch (OperationCanceledException)
                {
                    bitti.TrySetResult(false);
                }
                catch (Exception ex)
                {
                    bitti.TrySetException(ex);
                    AdimlariBirak();
                }
            }
        }
        finally
        {
            _adimCalisiyor = false;
        }
    }

    /// <summary>Bekleyen klavye işleri bırakılır, süren okuma durdurulur: başka yere gidildi, yeni video açıldı ya da pencere kapandı.</summary>
    private void AdimlariBirak()
    {
        var eski = _adimIptal;
        _adimIptal = new CancellationTokenSource();
        eski.Cancel();
        while (_adimlar.Count > 0)
        {
            _adimlar.Dequeue().Bitti.TrySetResult(false);
        }
    }

    /// <summary>Ekran en son istenen kareyi gösterene kadar bekler.</summary>
    private async Task EkranYetissinAsync()
    {
        if (_kareIsi is { IsCompleted: false } ekran)
        {
            await ekran;
        }
    }

    /// <summary>Bir kare ileri / geri (←, →); görev, adım uygulanıp ekran ona yetişince biter.</summary>
    internal Task KareAdimAsync(int yon) => AdimAsync(yon, false);

    /// <summary>Önceki / sonraki anahtar kare (Shift + ←, Shift + →).</summary>
    internal Task AnahtarAdimAsync(int yon) => AdimAsync(yon, true);

    private async Task AdimAsync(int yon, bool anahtar)
    {
        if (_v is null || yon == 0)
        {
            return;
        }

        var y = Math.Sign(yon);
        if (await SirayaKoy(iptal => anahtar ? TekAnahtarAdimAsync(y, iptal) : TekKareAdimAsync(y, iptal)))
        {
            await EkranYetissinAsync();
        }
    }

    private async Task TekKareAdimAsync(int yon, CancellationToken iptal)
    {
        var d = await SuAnkiKareAsync();
        var v = _v;
        var dizin = _dizin;
        if (d is null || v is null || dizin is null || iptal.IsCancellationRequested)
        {
            return;
        }

        await dizin.HazirlaAsync(v.Saniye(d.Value) + yon * 0.5, iptal);
        // Okuma sürerken başka yere gidildiyse, video değiştiyse ya da oynatma başladıysa adım atılmaz.
        if (!ReferenceEquals(v, _v) || !ReferenceEquals(dizin, _dizin) || _oynatici.Oynuyor || iptal.IsCancellationRequested)
        {
            return;
        }

        // Komşu kare okunan pencerelerde yoksa (kareler arasında 20 sn'den uzun boşluk) aranan yöne doğru okunarak bulunur; eskiden
        // öyle bir boşluğun başında ileri kare tuşu hiç ilerlemiyordu.
        var buradan = _konumDamga ?? d.Value;
        var yeni = yon > 0 ? await dizin.SonrakiAsync(buradan, iptal) : await dizin.OncekiAsync(buradan, iptal);
        if (!ReferenceEquals(v, _v) || !ReferenceEquals(dizin, _dizin) || _oynatici.Oynuyor || iptal.IsCancellationRequested)
        {
            return;
        }

        if (yeni is not null)
        {
            await GitAsync(v.Saniye(yeni.Value), ekraniBekle: false);
        }
    }

    private async Task TekAnahtarAdimAsync(int yon, CancellationToken iptal)
    {
        var d = await SuAnkiKareAsync();
        var v = _v;
        var dizin = _dizin;
        if (d is null || v is null || dizin is null || iptal.IsCancellationRequested)
        {
            return;
        }

        long? yeni = null;
        var t = v.Saniye(d.Value);
        // Anahtar kare uzakta olabilir: aranan yön genişletilerek okunur.
        foreach (var adim in new[] { 10.0, 30.0, 120.0, 600.0 })
        {
            await dizin.HazirlaAraligiAsync(yon > 0 ? t : Math.Max(0, t - adim), yon > 0 ? t + adim : t, iptal, enCok: 600);
            if (!ReferenceEquals(v, _v) || !ReferenceEquals(dizin, _dizin) || _oynatici.Oynuyor || iptal.IsCancellationRequested)
            {
                return;
            }

            yeni = yon > 0 ? dizin.SonrakiAnahtar(d.Value) : dizin.OncekiAnahtar(d.Value);
            if (yeni is not null || (yon < 0 && t - adim <= 0) || (yon > 0 && t + adim >= _cizelge.Sure))
            {
                break;
            }
        }

        await GitAsync(yeni is not null ? v.Saniye(yeni.Value) : (yon > 0 ? _cizelge.Sure : 0), ekraniBekle: false);
    }

    /// <summary>Başa / sona git (Home, End).</summary>
    private Task<bool> UcaGitAsync(bool sona) => SirayaKoy(async iptal =>
    {
        if (_oynatici.Oynuyor)
        {
            _oynatici.Durdur();
            CizimiBirak();
        }

        if (!iptal.IsCancellationRequested)
        {
            await GitAsync(sona ? _cizelge.Sure : 0, ekraniBekle: false);
        }
    });

    // ---------------- İşaretler ve parçalar ----------------

    /// <summary>Başlangıcı imlecin karesine koyar (I, "Başlangıç"): sıradaki işlerden sonra, onların vardığı kareye.</summary>
    internal Task GirisIsaretleAsync() => _v is null ? Task.CompletedTask : SirayaKoy(GirisiKoyAsync);

    /// <summary>Bitişi imlecin karesine koyar, o kare dahil (O, "Bitiş").</summary>
    internal Task CikisIsaretleAsync() => _v is null ? Task.CompletedTask : SirayaKoy(CikisiKoyAsync);

    /// <summary>Seçimi parçalara ekler (Enter, "Parça ekle"): sıradaki işaretler konduktan sonra.</summary>
    internal Task ParcaEkleAsync() => _v is null ? Task.CompletedTask : SirayaKoy(_ =>
    {
        ParcaEkle();
        return Task.CompletedTask;
    });

    /// <summary>Seçimi kaldırır (Esc, seçim kutusundaki ×).</summary>
    internal Task SecimiKaldirAsync() => SirayaKoy(_ =>
    {
        SecimiKaldir();
        return Task.CompletedTask;
    });

    private async Task GirisiKoyAsync(CancellationToken iptal)
    {
        var d = await SuAnkiKareAsync();
        if (d is null || _kaydediliyor || iptal.IsCancellationRequested)
        {
            return;
        }

        _giris = d;
        if (_cikis is not null && _cikis <= _giris)
        {
            _cikis = null;
        }

        Durumlar();
    }

    private async Task CikisiKoyAsync(CancellationToken iptal)
    {
        var d = await SuAnkiKareAsync();
        var v = _v;
        var dizin = _dizin;
        if (d is null || v is null || dizin is null || _kaydediliyor || iptal.IsCancellationRequested)
        {
            return;
        }

        // Bitiş, imlecin üstündeki kareyi de içerir: parçanın sonu bir sonraki karenin başıdır. Sonraki kare uzaktaysa (kareler arasında
        // uzun boşluk) okunarak bulunur; eskiden öyle bir yerde bitiş videonun sonuna konuyordu. Yalnızca son karede videonun sonudur.
        var sonraki = await dizin.SonrakiAsync(d.Value, iptal);
        if (!ReferenceEquals(v, _v) || !ReferenceEquals(dizin, _dizin) || _kaydediliyor || iptal.IsCancellationRequested)
        {
            return;
        }

        _cikis = sonraki ?? v.SonDamga;
        if (_giris is not null && _giris >= _cikis)
        {
            _giris = null;
        }

        Durumlar();
    }

    private void ParcaEkle()
    {
        if (_v is null || _kaydediliyor || (_giris is null && _cikis is null))
        {
            return;
        }

        var p = new KesimParcasi { Bas = _giris ?? _v.IlkDamga, Bit = _cikis ?? _v.SonDamga };
        if (p.Bit <= p.Bas)
        {
            return;
        }

        if (_parcalar.Count >= 99)
        {
            Kutu.Goster(this, "Parça sınırı", "En çok 99 parça eklenebilir.", uyari: true);
            return;
        }

        _parcalar.Add(p);
        _parcalar.Sort((a, b) => a.Bas.CompareTo(b.Bas));
        _giris = null;
        _cikis = null;
        Durumlar();
        ParcalariCizelgeye();
    }

    private void ParcaSil(KesimParcasi p)
    {
        if (_kaydediliyor)
        {
            return;
        }

        _parcalar.Remove(p);
        _kayitlar.Remove(p);
        _parcaNo.Remove(p);
        Durumlar();
        ParcalariCizelgeye();
    }

    private void SecimiKaldir()
    {
        _giris = null;
        _cikis = null;
        Durumlar();
    }

    private void ParcalariCizelgeye()
    {
        var v = _v;
        if (v is null)
        {
            _cizelge.ParcalariAyarla(Array.Empty<ParcaGorunumu>());
            return;
        }

        // Numara, dosyanın adındaki numaradır (listede de aynısı).
        var no = ParcaNumaralari();
        _cizelge.ParcalariAyarla(_parcalar.Select((p, i) => new ParcaGorunumu { Bas = v.Saniye(p.Bas), Bit = v.Saniye(p.Bit), No = no[i] }).ToList());
    }

    private void ParcaListesiniYaz()
    {
        _parcaListesi.Children.Clear();
        var v = _v;
        _parcaBos.Visibility = _parcalar.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        _parcaSayisi.Text = _parcalar.Count == 0 ? "" : _parcalar.Count.ToString(CultureInfo.InvariantCulture) + " parça · " +
            Sure.Kisa(_parcalar.Sum(p => v is null ? 0 : v.Saniye(p.Bit) - v.Saniye(p.Bas)));
        if (v is null)
        {
            return;
        }

        var numaralar = ParcaNumaralari();
        for (var i = 0; i < _parcalar.Count; i++)
        {
            var p = _parcalar[i];
            var no = new Border
            {
                Width = 24,
                Height = 24,
                CornerRadius = new CornerRadius(12),
                Background = Parca.F("VurguZemin"),
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 1, 10, 0),
                Child = new TextBlock
                {
                    Text = numaralar[i].ToString(CultureInfo.InvariantCulture),
                    FontSize = 12,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = Parca.F("Vurgu"),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                },
            };
            var ust = Parca.Yazi(Sure.Yaz(v.Saniye(p.Bas)) + "  →  " + Sure.Yaz(v.Saniye(p.Bit)), 13.5, "Yazi1");
            Typography.SetNumeralAlignment(ust, FontNumeralAlignment.Tabular);
            var alt = Parca.Yazi(Sure.Kisa(v.Saniye(p.Bit) - v.Saniye(p.Bas)), 12.5, "Yazi3");
            var durum = ParcaDurumu(i);
            var yazilar = new StackPanel();
            yazilar.Children.Add(ust);
            yazilar.Children.Add(durum ?? alt);
            var sil = KucukSimgeDugmesi(Parca.SSil, "Parçayı kaldır", () => ParcaSil(p));
            sil.IsEnabled = !_kaydediliyor;
            sil.VerticalAlignment = VerticalAlignment.Top;
            var satir = new DockPanel { Margin = new Thickness(0, 0, 0, 0) };
            DockPanel.SetDock(no, Dock.Left);
            DockPanel.SetDock(sil, Dock.Right);
            satir.Children.Add(no);
            satir.Children.Add(sil);
            satir.Children.Add(yazilar);
            var kap = new Border
            {
                Padding = new Thickness(8, 8, 4, 8),
                CornerRadius = new CornerRadius(8),
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand,
                Child = satir,
                ToolTip = "Başına git",
            };
            kap.MouseEnter += (_, _) => kap.Background = Parca.F("Kart2");
            kap.MouseLeave += (_, _) => kap.Background = Brushes.Transparent;
            kap.MouseLeftButtonUp += (_, e) =>
            {
                if (e.OriginalSource is DependencyObject o && Ust<Button>(o) is not null)
                {
                    return;
                }

                if (_oynatici.Oynuyor)
                {
                    _oynatici.Durdur();
                    CizimiBirak();
                }

                AdimlariBirak();
                _ = GitAsync(v.Saniye(p.Bas));
            };
            _parcaListesi.Children.Add(kap);
        }
    }

    private static T? Ust<T>(DependencyObject o) where T : DependencyObject
    {
        for (var d = o; d is not null; d = d is Visual || d is System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d))
        {
            if (d is T t)
            {
                return t;
            }
        }

        return null;
    }

    // ---------------- Klavye ----------------

    private void TusaBasildi(object sender, KeyEventArgs e)
    {
        if (Keyboard.FocusedElement is TextBox)
        {
            return;
        }

        var ctrl = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
        var shift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;
        var tus = e.Key == Key.System ? e.SystemKey : e.Key;
        if (ctrl && tus == Key.O)
        {
            _ = VideoSecAsync();
            e.Handled = true;
            return;
        }

        if (ctrl && tus == Key.S)
        {
            _ = KaydetAsync(klavyeden: true);
            e.Handled = true;
            return;
        }

        if (_v is null || ctrl)
        {
            return;
        }

        // Bunların hepsi klavye sırasına girer: basıldıkları sırayla uygulanır (yukarıdaki "Klavye sırası").
        switch (tus)
        {
            case Key.Space:
                _ = Guvenle(SirayaKoy(_ => OynatDurdurAsync()));
                break;
            case Key.Left:
                _ = Guvenle(shift ? AnahtarAdimAsync(-1) : KareAdimAsync(-1));
                break;
            case Key.Right:
                _ = Guvenle(shift ? AnahtarAdimAsync(1) : KareAdimAsync(1));
                break;
            case Key.Home:
                _ = Guvenle(UcaGitAsync(sona: false));
                break;
            case Key.End:
                _ = Guvenle(UcaGitAsync(sona: true));
                break;
            case Key.I:
                _ = Guvenle(GirisIsaretleAsync());
                break;
            case Key.O:
                _ = Guvenle(CikisIsaretleAsync());
                break;
            case Key.Enter:
                _ = Guvenle(ParcaEkleAsync());
                break;
            case Key.Escape:
                _ = Guvenle(SecimiKaldirAsync());
                break;
            case Key.Add:
            case Key.OemPlus:
                _cizelge.Yakinlastir(1 / 1.6);
                break;
            case Key.Subtract:
            case Key.OemMinus:
                _cizelge.Yakinlastir(1.6);
                break;
            default:
                return;
        }

        e.Handled = true;
    }
}
