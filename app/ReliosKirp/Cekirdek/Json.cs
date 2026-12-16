namespace ReliosKirp.Cekirdek;

/// <summary>Küçük JSON okuyucu (motorun bilgi çıktısı için). Nesne: Dictionary, dizi: List, sayı: double, metin: string.</summary>
internal static class Json
{
    public static object? Oku(string metin)
    {
        var i = 0;
        var deger = Deger(metin, ref i);
        Bosluk(metin, ref i);
        if (i != metin.Length)
        {
            throw new FormatException("JSON sonunda fazladan karakter var.");
        }

        return deger;
    }

    private static void Bosluk(string s, ref int i)
    {
        while (i < s.Length && (s[i] == ' ' || s[i] == '\t' || s[i] == '\r' || s[i] == '\n'))
        {
            i++;
        }
    }

    private static object? Deger(string s, ref int i)
    {
        Bosluk(s, ref i);
        if (i >= s.Length)
        {
            throw new FormatException("JSON beklenmedik biçimde bitti.");
        }

        var c = s[i];
        switch (c)
        {
            case '{':
                return Nesne(s, ref i);
            case '[':
                return Dizi(s, ref i);
            case '"':
                return Metin(s, ref i);
            case 't':
                Bekle(s, ref i, "true");
                return true;
            case 'f':
                Bekle(s, ref i, "false");
                return false;
            case 'n':
                Bekle(s, ref i, "null");
                return null;
            default:
                return Sayi(s, ref i);
        }
    }

    private static void Bekle(string s, ref int i, string kelime)
    {
        if (string.CompareOrdinal(s, i, kelime, 0, kelime.Length) != 0)
        {
            throw new FormatException("JSON'da beklenmeyen değer.");
        }

        i += kelime.Length;
    }

    private static Dictionary<string, object?> Nesne(string s, ref int i)
    {
        var d = new Dictionary<string, object?>(StringComparer.Ordinal);
        i++;
        Bosluk(s, ref i);
        if (i < s.Length && s[i] == '}')
        {
            i++;
            return d;
        }

        while (true)
        {
            Bosluk(s, ref i);
            var ad = Metin(s, ref i);
            Bosluk(s, ref i);
            if (i >= s.Length || s[i] != ':')
            {
                throw new FormatException("JSON'da ':' bekleniyordu.");
            }

            i++;
            d[ad] = Deger(s, ref i);
            Bosluk(s, ref i);
            if (i < s.Length && s[i] == ',')
            {
                i++;
                continue;
            }

            if (i < s.Length && s[i] == '}')
            {
                i++;
                return d;
            }

            throw new FormatException("JSON'da ',' ya da '}' bekleniyordu.");
        }
    }

    private static List<object?> Dizi(string s, ref int i)
    {
        var l = new List<object?>();
        i++;
        Bosluk(s, ref i);
        if (i < s.Length && s[i] == ']')
        {
            i++;
            return l;
        }

        while (true)
        {
            l.Add(Deger(s, ref i));
            Bosluk(s, ref i);
            if (i < s.Length && s[i] == ',')
            {
                i++;
                continue;
            }

            if (i < s.Length && s[i] == ']')
            {
                i++;
                return l;
            }

            throw new FormatException("JSON'da ',' ya da ']' bekleniyordu.");
        }
    }

    private static string Metin(string s, ref int i)
    {
        if (i >= s.Length || s[i] != '"')
        {
            throw new FormatException("JSON'da metin bekleniyordu.");
        }

        i++;
        var sb = new StringBuilder();
        while (i < s.Length)
        {
            var c = s[i++];
            if (c == '"')
            {
                return sb.ToString();
            }

            if (c != '\\')
            {
                sb.Append(c);
                continue;
            }

            if (i >= s.Length)
            {
                break;
            }

            var e = s[i++];
            switch (e)
            {
                case '"': sb.Append('"'); break;
                case '\\': sb.Append('\\'); break;
                case '/': sb.Append('/'); break;
                case 'b': sb.Append('\b'); break;
                case 'f': sb.Append('\f'); break;
                case 'n': sb.Append('\n'); break;
                case 'r': sb.Append('\r'); break;
                case 't': sb.Append('\t'); break;
                case 'u':
                    if (i + 4 > s.Length)
                    {
                        throw new FormatException("JSON'da yarım \\u kaçışı.");
                    }

                    sb.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                    i += 4;
                    break;
                default:
                    throw new FormatException("JSON'da geçersiz kaçış.");
            }
        }

        throw new FormatException("JSON metni kapanmadı.");
    }

    private static double Sayi(string s, ref int i)
    {
        var bas = i;
        while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0)
        {
            i++;
        }

        if (i == bas)
        {
            throw new FormatException("JSON'da beklenmeyen karakter.");
        }

        return double.Parse(s.Substring(bas, i - bas), NumberStyles.Float, CultureInfo.InvariantCulture);
    }

    // Okuma kolaylıkları
    public static Dictionary<string, object?>? Nesne(object? o, string ad) =>
        o is Dictionary<string, object?> d && d.TryGetValue(ad, out var v) ? v as Dictionary<string, object?> : null;

    public static List<object?> Liste(object? o, string ad) =>
        o is Dictionary<string, object?> d && d.TryGetValue(ad, out var v) && v is List<object?> l ? l : new List<object?>();

    public static string? Yazi(object? o, string ad)
    {
        if (o is not Dictionary<string, object?> d || !d.TryGetValue(ad, out var v) || v is null)
        {
            return null;
        }

        return v switch
        {
            string m => m,
            double x => x.ToString("R", CultureInfo.InvariantCulture),
            bool b => b ? "true" : "false",
            _ => null,
        };
    }

    public static double? Sayi(object? o, string ad)
    {
        var y = Yazi(o, ad);
        return y is not null && double.TryParse(y, NumberStyles.Float, CultureInfo.InvariantCulture, out var x) ? x : null;
    }

    public static long? Tam(object? o, string ad)
    {
        var y = Yazi(o, ad);
        return y is not null && long.TryParse(y, NumberStyles.Integer, CultureInfo.InvariantCulture, out var x) ? x : null;
    }
}
