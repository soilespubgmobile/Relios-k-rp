# Relios Kirp: kaynakta ag kodu taramasi (programin internete baglanan hicbir kodu olmamali).
# (Derlenmis dosyanin kullandigi turler ayrica birim denetiminde taranir: "AgKoduYok".)
$ErrorActionPreference = 'Stop'
$desenler = [ordered]@{
  'System.Net kullanimi (using)'        = '^\s*using\s+System\.(Net|Web)\b'
  'System.Net kullanimi (tam ad)'       = 'System\.(Net|Web)\.[A-Z]'
  'ag sinifi olusturma'                 = '\bnew\s+(HttpClient|WebClient|TcpClient|UdpClient|TcpListener|Socket|Ping|ClientWebSocket)\b'
  'ag sinifi cagrisi'                   = '(?<![\.\w])(HttpClient|WebClient|WebRequest|HttpWebRequest|TcpClient|UdpClient|TcpListener|NetworkInterface|ServicePointManager)\s*[\.\(]'
  'DNS sorgusu'                         = '(?<![\.\w])Dns\.(GetHost|Resolve|BeginGet)'
  'ag kitapligi (DllImport)'            = 'DllImport\(\s*"(ws2_32|wsock32|mswsock|winhttp|wininet|urlmon|iphlpapi)'
  'adres (http/ftp/ws)'                 = '(https?|ftp|wss?)://(?!schemas\.microsoft\.com/)'
  'ag araci calistirma'                 = '"(ping|curl|wget|nslookup|bitsadmin|certutil|powershell|pwsh|mshta|ftp|tftp|telnet|ssh)(\.exe)?["\s]'
}
$dosyalar = Get-ChildItem app -Recurse -File -Include *.cs, *.xaml, *.csproj, *.manifest, *.config, *.props, *.targets |
  Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' }
"Taranan dosya: $($dosyalar.Count)"
if ($dosyalar.Count -lt 20) { 'HATA: beklenen kaynak dosyalari bulunamadi'; exit 1 }
$bulunan = 0
foreach ($d in $dosyalar) {
  $no = 0
  foreach ($satir in (Get-Content $d.FullName -Encoding utf8)) {
    $no++
    # Motorun ag adresini reddettigini sinayan denetim satiri bilerek adres icerir (yalnizca bu isaretli satir).
    if ($satir -cmatch '// ag-denetimi: motor bu adresi acamamali') { continue }
    foreach ($ad in $desenler.Keys) {
      if ($satir -cmatch $desenler[$ad]) {
        $bulunan++
        "HATA | $ad | $($d.FullName.Substring($PWD.Path.Length + 1)):$no | $($satir.Trim())"
      }
    }
  }
}
$config = @(Get-ChildItem app -Recurse -File -Include *.config | Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' })
if ($config.Count -gt 0) { $bulunan++; "HATA | program yaninda ayar dosyasi olmamali: $($config.Name -join ', ')" }
if ($bulunan -gt 0) { "SONUC: $bulunan satirda ag kodu suphesi"; exit 1 }
'OK | kaynakta ag kodu yok (using System.Net, ag siniflari, ag kitapliklari, adresler, ag araclari tarandi)'
