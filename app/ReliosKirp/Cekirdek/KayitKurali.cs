namespace ReliosKirp.Cekirdek;

/// <summary>Kaydet'in neyi kaydedeceği.</summary>
internal sealed class KayitListesi<T>
    where T : class
{
    /// <summary>Kaydedilecekler (seçim de varsa en sonda).</summary>
    public List<T> Liste { get; } = new();

    /// <summary>İşaretlenmiş, parça olarak eklenmemiş seçim de kaydediliyor (kayıtta parça olarak eklenir).</summary>
    public bool SecimDahil { get; set; }

    /// <summary>Parçaların hepsi kaydedilmiş, yeni seçim yok: hepsi yeniden kaydedilir (yeni dosyalar; önce sorulur).</summary>
    public bool Yeniden { get; set; }
}

/// <summary>
/// Parça numarası ve Kaydet'in kaydedecekleri. Pencereden ayrı tutulur: kurallar Windows'suz da denetlenir (birim denetimi).
/// </summary>
internal static class KayitKurali
{
    /// <summary>En çok parça sayısı.</summary>
    public const int EnCokParca = 99;

    /// <summary>
    /// Parçaların numaraları (listedeki sırayla; liste zamana göre sıralı). Kaydedilmeye başlanmış parça numarasını korur: o numara
    /// dosyanın adındadır (<c>_kırp3</c>). Öbürleri, bu videoda verilmiş en büyük numaradan sonra listedeki sırayla numaralanır.
    /// Hiç kayıt yapılmamışsa numaralar sıradır (1, 2, 3…). Kaydedilen bir parça kaldırılsa da numarası yeniden verilmez.
    /// Listede ve zaman çizelgesinde görünen numara, dosyanın adındaki numaradır.
    /// </summary>
    public static int[] Numaralar<T>(IReadOnlyList<T> parcalar, IReadOnlyDictionary<T, int> verilen, int enBuyuk)
        where T : class
    {
        var sonuc = new int[parcalar.Count];
        var sonraki = enBuyuk;
        foreach (var n in verilen.Values)
        {
            sonraki = Math.Max(sonraki, n);
        }

        for (var i = 0; i < parcalar.Count; i++)
        {
            sonuc[i] = verilen.TryGetValue(parcalar[i], out var n) ? n : ++sonraki;
        }

        return sonuc;
    }

    /// <summary>
    /// Kaydet'e basınca kaydedilecekler. Kaydedilmemiş (ya da kaydedilememiş) parçalar, ve varsa işaretlenmiş seçim: seçim de parça
    /// olarak eklenip kaydedilir (eskiden kaydedilmemiş parça varken seçim sessizce dışarıda kalıyordu). Kaydedilip doğrulanmış parça
    /// yeniden kaydedilmez; dosyası sonradan taşınmış ya da silinmiş olsa da (eskiden yeni parçayla birlikte bir kez daha kaydediliyordu).
    /// Kaydedilecek bir şey kalmamışsa parçaların hepsi yeniden kaydedilir (<see cref="KayitListesi{T}.Yeniden"/>; önce sorulur).
    /// </summary>
    public static KayitListesi<T> Kaydedilecekler<T>(IReadOnlyList<T> parcalar, Func<T, bool> kaydedildi, T? secim)
        where T : class
    {
        var s = new KayitListesi<T>();
        foreach (var p in parcalar)
        {
            if (!kaydedildi(p))
            {
                s.Liste.Add(p);
            }
        }

        if (secim is not null && parcalar.Count < EnCokParca)
        {
            s.Liste.Add(secim);
            s.SecimDahil = true;
        }

        if (s.Liste.Count == 0 && parcalar.Count > 0)
        {
            s.Liste.AddRange(parcalar);
            s.Yeniden = true;
        }

        return s;
    }

    /// <summary>Kaydet düğmesinin yazısı.</summary>
    public static string DugmeYazisi<T>(KayitListesi<T> s)
        where T : class
    {
        var n = s.Liste.Count;
        if (n == 0)
        {
            return "Kaydet";
        }

        if (s.Yeniden)
        {
            return n == 1 ? "Parçayı yeniden kaydet" : n.ToString(CultureInfo.InvariantCulture) + " parçayı yeniden kaydet";
        }

        if (n == 1)
        {
            return s.SecimDahil ? "Seçimi kaydet" : "Parçayı kaydet";
        }

        return n.ToString(CultureInfo.InvariantCulture) + " parçayı kaydet";
    }

    /// <summary>
    /// Kayıt bittikten sonraki özet. Doğrulanamayan parçanın dosyası silinmez (adına ".dogrulanamadi" eklenir): o "kaydedilemedi" sayılmaz.
    /// </summary>
    public static string Ozet(int tamam, int dogrulanamadi, int kaydedilemedi)
    {
        var parcalar = new List<string>();
        if (tamam > 0)
        {
            parcalar.Add(tamam.ToString(CultureInfo.InvariantCulture) + " parça kaydedildi");
        }

        if (dogrulanamadi > 0)
        {
            parcalar.Add(dogrulanamadi.ToString(CultureInfo.InvariantCulture) + " parça doğrulanamadı (dosyası silinmedi, adında \"dogrulanamadi\" var)");
        }

        if (kaydedilemedi > 0)
        {
            parcalar.Add(kaydedilemedi.ToString(CultureInfo.InvariantCulture) + " parça kaydedilemedi");
        }

        return string.Join("; ", parcalar) + ". Nedeni parçanın altında yazıyor.";
    }
}
