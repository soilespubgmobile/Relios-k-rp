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
}

/// <summary>Kaydetme: her parça için plan → kesim → doğrulama; biri olmazsa ötekiler yine kaydedilir.</summary>
internal sealed partial class AnaPencere
{
    private readonly Dictionary<KesimParcasi, ParcaKaydi> _kayitlar = new();
    private readonly Dictionary<KesimParcasi, int> _parcaNo = new();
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

    internal async Task<bool> KaydetAsync()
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

        var liste = Kaydedilecekler();
        if (liste.Count == 0)
        {
            return false;
        }

        if (_oynatici.Oynuyor)
        {
            _ = DuraklatAsync();
        }

        var klasor = KayitKlasoru();
        if (klasor is null || !Cikti.Yazilabilir(klasor))
        {
            if (Ortam.Denetimde)
            {
                Kutu.Goster(this, "Kayıt yerine yazılamıyor", klasor ?? "");
                return false;
            }

            Kutu.Goster(this, "Kayıt yerine yazılamıyor", (string.IsNullOrEmpty(_ayarlar.KayitYeri) ? "Videonun bulunduğu klasöre" : "Seçili klasöre") +
                                                          " kayıt izni yok. Parçaların kaydedileceği başka bir klasör seç.", uyari: true);
            var secilen = KlasorSecici.Sec(this, "Parçaların kaydedileceği klasör", null);
            if (secilen is null || !Cikti.Yazilabilir(secilen))
            {
                return false;
            }

            _ayarlar.KayitYeri = secilen;
            _ayarlar.Kaydet();
            klasor = secilen;
        }

        // Klasör sorulurken durum değişmiş olabilir: kaydedilecekler yeniden belirlenir.
        liste = Kaydedilecekler();
        if (liste.Count == 0)
        {
            return false;
        }

        // Seçim kaydediliyorsa o da listeye parça olarak girer (durumu görünsün).
        if (liste.Count == 1 && !_parcalar.Contains(liste[0]))
        {
            _parcalar.Add(liste[0]);
            _parcalar.Sort((a, b) => a.Bas.CompareTo(b.Bas));
            _giris = null;
            _cikis = null;
            ParcalariCizelgeye();
        }

        // Dosya adındaki numara: parçaların hepsi kaydedilirken listedeki sıra (1, 2, 3…). Yalnızca sonradan eklenen (ya da kaydedilememiş)
        // parça kaydedilirken öncekilerin numarası değişmez; yeni parça sıradaki numarayı alır (ilk iki parçadan sonra eklenen: 3).
        var tumu = _parcalar.ToList();
        foreach (var eski in _parcaNo.Keys.Where(x => !tumu.Contains(x)).ToList())
        {
            _parcaNo.Remove(eski);
        }

        if (liste.Count == tumu.Count)
        {
            for (var i = 0; i < tumu.Count; i++)
            {
                _parcaNo[tumu[i]] = i + 1;
            }
        }
        else
        {
            var sonNo = _parcaNo.Count > 0 ? _parcaNo.Values.Max() : 0;
            foreach (var p in liste.Where(x => !_parcaNo.ContainsKey(x)))
            {
                _parcaNo[p] = ++sonNo;
            }
        }

        var enBuyukNo = Math.Max(tumu.Count, _parcaNo.Values.Max());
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

                    var hedef = Cikti.Ad(v, klasor, _parcaNo[p], enBuyukNo);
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
            metin = (tamam > 0 ? tamam.ToString(CultureInfo.InvariantCulture) + " parça kaydedildi; " : "") + hata.ToString(CultureInfo.InvariantCulture) +
                    " parça kaydedilemedi. Nedeni parçanın altında yazıyor.";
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
