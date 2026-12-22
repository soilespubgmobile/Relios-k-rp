using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ReliosKirp.Cekirdek;

namespace ReliosKirp.Arayuz;

/// <summary>Bir parçanın kayıt durumu (parça listesinde gösterilir).</summary>
internal sealed class ParcaKaydi
{
    public string Metin { get; set; } = "";

    public string Renk { get; set; } = "Yazi3";

    public bool Suruyor { get; set; }

    public double? Oran { get; set; }

    public string? Yol { get; set; }

    public string? Ayrinti { get; set; }

    public bool Tamam { get; set; }

    /// <summary>Parçanın dosyada kapsadığı aralık, işaretlenenden farklıysa (listede gösterilir); değilse null.</summary>
    public string? Dosyada { get; set; }
}

/// <summary>Kaydetme: her parça için plan → kesim → doğrulama; biri olmazsa ötekiler yine kaydedilir.</summary>
internal sealed partial class AnaPencere
{
    private readonly Dictionary<KesimParcasi, ParcaKaydi> _kayitlar = new();
    private readonly Dictionary<KesimParcasi, int> _parcaNo = new();
    private int _enBuyukNo;
    private bool _kaydediliyor;
    private CancellationTokenSource? _kayitIptal;
    private bool _kapanacak;
    private bool _kapandi;
    private bool _kayitBekliyor;
    private string? _sonKayit;

    internal bool Kaydediliyor => _kaydediliyor;

    internal IReadOnlyDictionary<KesimParcasi, ParcaKaydi> Kayitlar => _kayitlar;

    internal string DurumMetni => _durumYazi.Text;

    /// <summary>Denetimler için: Kaydet düğmesinde yazan.</summary>
    internal string KaydetMetni => ((TextBlock)((StackPanel)_kaydetDugme.Content).Children[1]).Text;

    /// <summary>Listede ve zaman çizelgesinde görünen numaralar (dosya adındakiyle aynı; bkz. <see cref="KayitKurali.Numaralar"/>).</summary>
    private int[] ParcaNumaralari() => KayitKurali.Numaralar(_parcalar, _parcaNo, _enBuyukNo);

    /// <summary>Denetimler için: listede görünen numaralar.</summary>
    internal IReadOnlyList<int> ListeNumaralari => ParcaNumaralari();

    /// <summary>Denetimler için: "Video aç" düğmesine basılabiliyor mu.</summary>
    internal bool AcDugmesiAcik => _acDugme.IsEnabled;

    /// <summary>Denetimler için: kayıt yerinde yazan.</summary>
    internal string KayitYeriMetni => _kayitYeriYazi.Text;

    /// <summary>
    /// Kaydet. <paramref name="klavyeden"/>: Ctrl + S. Parçaların hepsi kaydedilmiş ve yeni seçim yoksa Ctrl + S hiçbir şey kaydetmez
    /// (alışkanlıkla basılınca kopyalar yazılmasın; eskiden yazılıyordu); düğmeye basınca önce sorulur.
    /// </summary>
    internal async Task<bool> KaydetAsync(bool klavyeden = false)
    {
        if (_v is null || _kaydediliyor || _kayitBekliyor || _kapandi)
        {
            return false;
        }

        // Kaydet'ten önce basılan tuşların işi (I, O, Enter…) bitsin: kaydedilen, onların işaretlediğidir. Hataları onları isteyene gider.
        // Bu arada fareyle başka yere gidildiyse, yeni video açıldıysa ya da pencere kapandıysa o tuşlar bırakılmıştır: kayıt da başlamaz.
        if (_adimCalisiyor)
        {
            bool uygulandi;
            _kayitBekliyor = true;
            try
            {
                uygulandi = await SirayaKoy(_ => Task.CompletedTask);
            }
            finally
            {
                _kayitBekliyor = false;
            }

            if (!uygulandi || _kapandi || _kaydediliyor)
            {
                Gunluk.Yaz("Kayıt başlamadı: ondan önce basılan tuşların işi bırakıldı.");
                return false;
            }
        }

        var v = _v;
        if (v is null)
        {
            return false;
        }

        var secim = Kaydedilecekler();
        if (secim.Liste.Count == 0)
        {
            return false;
        }

        if (secim.Yeniden)
        {
            if (klavyeden)
            {
                _durumYazi.Text = "Parçaların hepsi kaydedildi. Yeni kopyalarını kaydetmek istersen \"yeniden kaydet\" düğmesine bas.";
                _durumYazi.Foreground = Parca.F("Yazi2");
                _durumYazi.Visibility = Visibility.Visible;
                return false;
            }

            if (!Kutu.Sor(this, "Parçalar zaten kaydedildi", "Kaydedilen parçaların yeni kopyaları yazılsın mı? Var olan dosyaların üzerine yazılmaz; yeni dosyaların adının sonuna \"_2\" gibi bir ek gelir.",
                    "Yeni kopyaları kaydet", "Vazgeç"))
            {
                return false;
            }
        }

        if (_oynatici.Oynuyor)
        {
            _ = DuraklatAsync();
        }

        var klasor = KayitKlasoru();
        if (klasor is null || !Cikti.Yazilabilir(klasor))
        {
            // Klasör hiç yoksa (çıkarılmış bir disk, silinmiş klasör) bu söylenir; izin yoksa o. Başka bir klasör seçilirse yalnızca bu kayıtta
            // kullanılır: eskiden seçilen klasör kalıcı oluyor, sonraki videolar da oraya kaydediliyordu.
            var yok = klasor is not null && !Directory.Exists(klasor);
            var baslik = yok ? "Kayıt klasörü bulunamadı" : "Kayıt yerine yazılamıyor";
            if (Ortam.Denetimde)
            {
                Kutu.Goster(this, baslik, klasor ?? "");
                return false;
            }

            var neden = yok
                ? "Kayıt klasörü bulunamadı: " + klasor + ". Çıkarılmış bir diskte ya da silinmiş olabilir."
                : (string.IsNullOrEmpty(_ayarlar.KayitYeri) ? "Videonun bulunduğu klasöre" : "Seçili klasöre") + " kayıt izni yok.";
            Kutu.Goster(this, baslik, neden + " Bu kayıt için başka bir klasör seç. Kayıt yerini kalıcı olarak \"Değiştir\" ile değiştirebilirsin.", uyari: true);
            var secilen = KlasorSecici.Sec(this, "Bu kaydın klasörü", null);
            if (secilen is null || !Cikti.Yazilabilir(secilen))
            {
                return false;
            }

            klasor = secilen;
        }

        // Klasör sorulurken durum değişmiş olabilir: kaydedilecekler yeniden belirlenir ("yeniden" ise yalnızca sorulduysa).
        var yeniden = secim.Yeniden;
        secim = Kaydedilecekler();
        if (secim.Liste.Count == 0 || secim.Yeniden != yeniden)
        {
            return false;
        }

        var liste = secim.Liste;

        // Seçim de kaydediliyorsa listeye parça olarak girer (durumu ve numarası görünsün).
        if (secim.SecimDahil)
        {
            _parcalar.Add(liste[liste.Count - 1]);
            _parcalar.Sort((a, b) => a.Bas.CompareTo(b.Bas));
            _giris = null;
            _cikis = null;
            ParcalariCizelgeye();
        }

        // Dosya adındaki numara, listede görünen numaradır; kaydedilmeye başlanan parçanın numarası bundan sonra değişmez (öne yeni parça
        // eklense de). Eskiden liste sırayı gösteriyordu, dosya başka numarayla kaydediliyordu.
        var tumu = _parcalar.ToList();
        var numaralar = ParcaNumaralari();
        for (var i = 0; i < tumu.Count; i++)
        {
            if (liste.Contains(tumu[i]) && !_parcaNo.ContainsKey(tumu[i]))
            {
                _parcaNo[tumu[i]] = numaralar[i];
                _enBuyukNo = Math.Max(_enBuyukNo, numaralar[i]);
            }
        }

        // Listede kalan sıralama: dosya numarasına göre değil, listedeki (zaman) sırayla kaydedilir.
        liste = tumu.Where(liste.Contains).ToList();
        var cts = new CancellationTokenSource();
        _kayitIptal = cts;
        _kaydediliyor = true;
        foreach (var eski in _kayitlar.Keys.Where(x => !tumu.Contains(x)).ToList())
        {
            _kayitlar.Remove(eski);
        }

        foreach (var p in liste)
        {
            _kayitlar[p] = new ParcaKaydi { Metin = "Sırada", Renk = "Yazi3" };
        }

        _durumYazi.Visibility = Visibility.Collapsed;
        _klasorDugme.Visibility = Visibility.Collapsed;
        Durumlar();
        var tamam = 0;
        var hata = 0;
        var dogrulanamadi = 0;
        var durdu = false;
        long toplam = 0;
        var saat = System.Diagnostics.Stopwatch.StartNew();
        string? dogrulanmamis = null;
        Gunluk.Yaz("Kayıt başladı: " + liste.Count.ToString(CultureInfo.InvariantCulture) + " parça → " + klasor);
        try
        {
            for (var i = 0; i < liste.Count; i++)
            {
                var p = liste[i];
                var k = _kayitlar[p];
                if (cts.IsCancellationRequested)
                {
                    k.Metin = "Durduruldu";
                    k.Renk = "Yazi3";
                    continue;
                }

                try
                {
                    k.Metin = "Hazırlanıyor";
                    k.Suruyor = true;
                    k.Renk = "Yazi2";
                    ParcaListesiniYaz();
                    var plan = await Kesim.PlanlaAsync(v, p.Bas, p.Bit, cts.Token);
                    var gerekli = Cikti.TahminiBoyut(v, plan);
                    var bos = BosYer(klasor);
                    if (bos is not null && bos.Value < gerekli + 64L * 1024 * 1024)
                    {
                        throw new VideoHatasi("Diskte yer yok: yaklaşık " + Sure.Boyut(gerekli) + " gerekiyor, " + Sure.Boyut(bos.Value) + " boş.");
                    }

                    var hedef = Cikti.Ad(v, klasor, _parcaNo[p]);
                    k.Metin = "Kesiliyor";
                    k.Oran = 0;
                    ParcaListesiniYaz();
                    var ilerleme = new Progress<double>(o =>
                    {
                        if (_kaydediliyor && k.Suruyor && k.Oran is not null)
                        {
                            k.Oran = o;
                            ParcaListesiniYaz();
                        }
                    });
                    var sonuc = await Kesim.KesAsync(v, plan, hedef, ilerleme, cts.Token);
                    dogrulanmamis = sonuc.Yol;
                    k.Oran = null;
                    k.Metin = "Doğrulanıyor";
                    k.Yol = sonuc.Yol;
                    ParcaListesiniYaz();
                    var d = await Dogrulama.DogrulaAsync(v, plan, sonuc.Yol, cts.Token);
                    dogrulanmamis = null;
                    foreach (var a in d.Ayrinti)
                    {
                        Gunluk.Yaz("  " + a);
                    }

                    k.Suruyor = false;
                    if (d.Tamam)
                    {
                        tamam++;
                        toplam += sonuc.Boyut;
                        _sonKayit = sonuc.Yol;
                        k.Tamam = true;
                        k.Renk = "Iyi";
                        var (dBas, dSon) = Kesim.DosyadakiAralik(v, plan);
                        k.Dosyada = Kesim.AralikFarkli(plan, p.Bas) ? "Dosyada: " + Sure.Yaz(dBas) + "  →  " + Sure.Yaz(dSon) : null;
                        k.Metin = "Kaydedildi ve doğrulandı · " + Sure.Boyut(sonuc.Boyut);
                        k.Ayrinti = Path.GetFileName(sonuc.Yol) + "\n" + d.Ozet + (plan.SondaFazla > 0
                            ? "\nSonda " + plan.SondaFazla.ToString(CultureInfo.InvariantCulture) + " kare fazla (kayıpsız kesimin gereği; boşluk olmasın diye)."
                            : "") + (!v.TamBaslangic && plan.GercekBas != plan.BasDamga
                            ? "\nBaşlangıç: işaretlenenin hemen önceki anahtar karesi (" + Sure.Yaz(v.Saniye(plan.GercekBas)) + ")."
                            : "") + (plan.IstenenBas is not null
                            ? "\nBaşlangıç: işaretlenenden biraz önce (" + Sure.Yaz(v.Saniye(plan.BasDamga)) + "); bu videoda görüntü ancak oradan düzgün başlıyor."
                            : "");
                        Gunluk.Yaz("Parça " + _parcaNo[p].ToString(CultureInfo.InvariantCulture) + " tamam: " + sonuc.Yol + " (" + d.Ozet + ")");
                    }
                    else
                    {
                        hata++;
                        dogrulanamadi++;
                        var sakla = Cikti.DogrulanamayaniSakla(sonuc.Yol);
                        k.Yol = sakla;
                        k.Renk = "Fark";
                        k.Metin = "Doğrulanamadı";
                        k.Ayrinti = d.Ozet + "\nDosya silinmedi: " + Path.GetFileName(sakla);
                        Gunluk.Yaz("Parça " + _parcaNo[p].ToString(CultureInfo.InvariantCulture) + " doğrulanamadı: " + d.Ozet);
                    }
                }
                catch (OperationCanceledException)
                {
                    durdu = true;
                    k.Suruyor = false;
                    k.Oran = null;
                    k.Metin = "Durduruldu";
                    k.Renk = "Yazi3";
                    k.Yol = null;
                    if (dogrulanmamis is not null)
                    {
                        Cikti.Sil(dogrulanmamis); // doğrulama yarıda kaldı: doğrulanmamış parça geride bırakılmaz
                        dogrulanmamis = null;
                    }
                }
                catch (Exception ex)
                {
                    // Beklenmedik bir hata da olsa parça "sürüyor" görünmez, öteki parçalar kaydedilir.
                    hata++;
                    k.Suruyor = false;
                    k.Oran = null;
                    k.Yol = null;
                    k.Renk = "Fark";
                    k.Metin = "Kaydedilemedi";
                    k.Ayrinti = ex is VideoHatasi or MotorHatasi or DogrulamaHatasi or IOException or UnauthorizedAccessException
                        ? ex.Message
                        : "Beklenmedik bir hata oldu: " + ex.Message;
                    if (dogrulanmamis is not null)
                    {
                        // Doğrulanırken hata: dosya silinmez; parça "doğrulanamadı" sayılır.
                        dogrulanamadi++;
                        k.Metin = "Doğrulanamadı";
                        k.Yol = Cikti.DogrulanamayaniSakla(dogrulanmamis);
                        k.Ayrinti += "\nDosya silinmedi: " + Path.GetFileName(k.Yol);
                        dogrulanmamis = null;
                    }

                    Gunluk.Yaz("Parça " + _parcaNo[p].ToString(CultureInfo.InvariantCulture) + " kaydedilemedi: " + ex.GetType().Name + ": " + ex.Message);
                }

                ParcaListesiniYaz();
            }
        }
        finally
        {
            _kaydediliyor = false;
            _kayitIptal = null;
        }

        durdu |= cts.IsCancellationRequested;
        string metin;
        string renk;
        if (durdu)
        {
            metin = "Durduruldu." + (tamam > 0 ? " Biten " + tamam.ToString(CultureInfo.InvariantCulture) + " parça kaydedildi." : "");
            renk = "Uyari";
        }
        else if (hata == 0)
        {
            metin = (tamam == 1 ? "Parça" : tamam.ToString(CultureInfo.InvariantCulture) + " parça") +
                    " kaydedildi ve doğrulandı: görüntü ve ses aslıyla bayt bayt aynı. (" + Sure.Boyut(toplam) + ", " + Sure.Kisa(saat.Elapsed.TotalSeconds) + ")";
            renk = "Iyi";
        }
        else
        {
            metin = KayitKurali.Ozet(tamam, dogrulanamadi, hata - dogrulanamadi);
            renk = "Fark";
        }

        _durumYazi.Text = metin;
        _durumYazi.Foreground = Parca.F(renk);
        _durumYazi.Visibility = Visibility.Visible;
        _klasorDugme.Visibility = _sonKayit is not null && tamam > 0 ? Visibility.Visible : Visibility.Collapsed;
        Gunluk.Yaz("Kayıt bitti: " + metin);
        Durumlar();
        if (_kapanacak)
        {
            // Pencere kayıt sürerken kapatılmıştı: yarım dosya silindikten sonra kapanır.
            _ = Dispatcher.BeginInvoke(new Action(Close));
        }

        return hata == 0 && !durdu;
    }

    private static long? BosYer(string klasor)
    {
        try
        {
            var kok = Path.GetPathRoot(Path.GetFullPath(klasor));
            if (string.IsNullOrEmpty(kok) || kok!.StartsWith(@"\\", StringComparison.Ordinal))
            {
                return null; // ağ klasörü: ölçülemez
            }

            return new DriveInfo(kok).AvailableFreeSpace;
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Parça satırının ikinci satırı: kayıt durumu (yoksa null: süre yazılır).</summary>
    private UIElement? ParcaDurumu(int sira)
    {
        if (sira >= _parcalar.Count || !_kayitlar.TryGetValue(_parcalar[sira], out var k))
        {
            return null;
        }

        // Simge solda, "Göster" sağda; yazı aradaki yere sığmazsa sonu "…" olur (tamamı ipucunda), düğme hiç kırpılmaz.
        var sp = new DockPanel { Margin = new Thickness(0, 2, 0, 0), LastChildFill = true };
        FrameworkElement? simge = null;
        if (k.Suruyor)
        {
            simge = Parca.Donen(12, "Vurgu");
        }
        else if (k.Tamam)
        {
            simge = Parca.Simge(Parca.STamam, 12, "Iyi");
        }
        else if (k.Renk == "Fark")
        {
            simge = Parca.Simge(Parca.SUyari, 12, "Fark");
        }

        if (simge is not null)
        {
            simge.Margin = new Thickness(0, 0, 6, 0);
            DockPanel.SetDock(simge, Dock.Left);
            sp.Children.Add(simge);
        }

        if (!k.Suruyor && k.Yol is not null && File.Exists(k.Yol))
        {
            var yol = k.Yol;
            var g = Parca.Dugme("Göster", "Sade", (_, _) => KlasordeGoster(yol));
            g.Height = 22;
            g.Padding = new Thickness(6, 0, 6, 0);
            g.FontSize = 12;
            g.Margin = new Thickness(6, -2, 0, 0);
            g.ToolTip = "Dosyayı Gezgin'de göster";
            DockPanel.SetDock(g, Dock.Right);
            sp.Children.Add(g);
        }

        var metin = k.Metin + (k.Oran is double o ? " %" + ((int)Math.Round(o * 100)).ToString(CultureInfo.InvariantCulture) : "");
        var yazi = Parca.Yazi(metin, 12.5, k.Renk);
        yazi.TextTrimming = TextTrimming.CharacterEllipsis;
        yazi.VerticalAlignment = VerticalAlignment.Center;
        sp.Children.Add(yazi);
        sp.ToolTip = k.Ayrinti ?? metin;

        var y = new StackPanel();
        y.Children.Add(sp);
        if (k.Oran is double oran)
        {
            var cubuk = new Grid { Height = 4, Margin = new Thickness(0, 6, 6, 2) };
            cubuk.Children.Add(new Border { Background = Parca.F("Cip"), CornerRadius = new CornerRadius(2) });
            cubuk.Children.Add(new Border
            {
                Background = Parca.F("Vurgu"),
                CornerRadius = new CornerRadius(2),
                HorizontalAlignment = HorizontalAlignment.Left,
                Width = 0,
                Tag = oran,
            });
            cubuk.SizeChanged += (_, _) => ((Border)cubuk.Children[1]).Width = Math.Max(4, cubuk.ActualWidth * oran);
            y.Children.Add(cubuk);
        }
        else if (k.Renk == "Fark" && k.Ayrinti is not null)
        {
            var a = Parca.Yazi(k.Ayrinti, 12, "Yazi3", sar: true);
            a.Margin = new Thickness(0, 3, 6, 0);
            y.Children.Add(a);
        }
        else if (k.Tamam && k.Dosyada is not null)
        {
            // Dosya işaretlenenden farklı bir aralığı kapsıyor (önceki anahtar kareden başlıyor ya da sonda birkaç kare fazla): listede
            // görünsün (eskiden yalnızca ipucundaydı).
            var a = Parca.Yazi(k.Dosyada, 12, "Yazi3");
            a.Margin = new Thickness(0, 3, 6, 0);
            a.TextTrimming = TextTrimming.CharacterEllipsis;
            a.ToolTip = "Kayıpsız kesimde parça bir anahtar kareden başlar ve temiz bir noktada biter; dosyadaki parça bu aralığı kapsar.";
            System.Windows.Documents.Typography.SetNumeralAlignment(a, FontNumeralAlignment.Tabular);
            y.Children.Add(a);
        }

        return y;
    }

    private static void KlasordeGoster(string? yol)
    {
        if (yol is null)
        {
            return;
        }

        try
        {
            var gezgin = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
            var arg = File.Exists(yol) ? "/select,\"" + yol + "\"" : "\"" + (Path.GetDirectoryName(yol) ?? yol) + "\"";
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(gezgin, arg) { UseShellExecute = false })?.Dispose();
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or IOException)
        {
            Gunluk.Hata("Klasörde göster", ex);
        }
    }
}
