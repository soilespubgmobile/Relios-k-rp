using System.Reflection;

namespace ReliosKirp.Cekirdek;

internal static class Sabitler
{
    public const string Ad = "Relios Kırp";

    /// <summary>Kullanıcının klasörü: %LOCALAPPDATA%\Relios Kırp (ayarlar, günlük, motor).</summary>
    public const string KlasorAdi = "Relios Kırp";

    public static string Surum
    {
        get
        {
            var v = typeof(Sabitler).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            if (string.IsNullOrEmpty(v))
            {
                v = typeof(Sabitler).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";
            }

            var arti = v!.IndexOf('+');
            return arti >= 0 ? v.Substring(0, arti) : v;
        }
    }
}
