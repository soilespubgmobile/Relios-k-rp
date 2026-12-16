namespace ReliosKirp.Cekirdek;

/// <summary>Komut satırı: Windows'un kuralıyla tırnaklama (CommandLineToArgvW) ve süreleri mikrosaniye kesinliğiyle yazma.</summary>
internal static class Arguman
{
    public static string Birlestir(IEnumerable<string> argumanlar) => string.Join(" ", argumanlar.Select(Tirnakla));

    public static string Tirnakla(string a)
    {
        if (a.Length > 0 && a.IndexOfAny(new[] { ' ', '\t', '\n', '\v', '"' }) < 0)
        {
            return a;
        }

        var sb = new StringBuilder("\"");
        for (var i = 0; i < a.Length; i++)
        {
            var ters = 0;
            while (i < a.Length && a[i] == '\\')
            {
                ters++;
                i++;
            }

            if (i == a.Length)
            {
                sb.Append('\\', ters * 2);
                break;
            }

            if (a[i] == '"')
            {
                sb.Append('\\', ters * 2 + 1).Append('"');
            }
            else
            {
                sb.Append('\\', ters).Append(a[i]);
            }
        }

        return sb.Append('"').ToString();
    }

    /// <summary>Mikrosaniye cinsinden süreyi motorun okuduğu biçimde yazar ("-12.345678"). Kültürden bağımsız.</summary>
    public static string Mikro(long us)
    {
        var eksi = us < 0;
        var m = eksi ? -us : us;
        return (eksi ? "-" : "") + (m / 1_000_000).ToString(CultureInfo.InvariantCulture) + "." + (m % 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
    }
}
