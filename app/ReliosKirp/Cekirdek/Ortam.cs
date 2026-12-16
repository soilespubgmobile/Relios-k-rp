using Microsoft.Win32;

namespace ReliosKirp.Cekirdek;

internal static class Ortam
{
    private static readonly Lazy<int> DerlemeDegeri = new(() =>
    {
        try
        {
            using var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
            return int.TryParse(k?.GetValue("CurrentBuildNumber") as string, NumberStyles.Integer, CultureInfo.InvariantCulture, out var d) ? d : 0;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            return 0;
        }
    });

    /// <summary>Windows derleme numarası (Windows 11: 22000 ve üstü).</summary>
    public static int Derleme => DerlemeDegeri.Value;

    public static bool Win11 => Derleme >= 22000;

    /// <summary>GitHub denetimlerinde çalışıyor (pencere kendi başına soru sormaz, ses aygıtı aranmaz).</summary>
    public static bool Denetimde { get; set; }
}
