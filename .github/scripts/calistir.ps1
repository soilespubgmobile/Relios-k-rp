# Relios Kirp denetimlerini calistirir (GitHub Actions). Sure dolarsa program kapatilir; rapor satirlari gunluge yazilir.
function Calistir([string[]]$Arg, [string]$Rapor, [int]$Dakika, [string]$Exe = 'out/Relios Kirp.exe') {
  $argumanlar = @($Arg | ForEach-Object { if ($_ -match '\s') { '"' + $_ + '"' } else { $_ } }) -join ' '
  $p = Start-Process -FilePath $Exe -ArgumentList $argumanlar -PassThru
  $null = $p.Handle
  $bitti = $p.WaitForExit($Dakika * 60000)
  if (-not $bitti) {
    Write-Host "HATA: $Dakika dakikada bitmedi; program kapatiliyor."
    try { $p.Kill() } catch { Write-Host "Kapatilamadi: $_" }
  }

  if (Test-Path $Rapor) {
    Get-Content $Rapor -Encoding utf8 | ForEach-Object { Write-Host $_ }
  } else {
    Write-Host 'HATA: rapor yazilmadi'
  }

  if (-not $bitti) { return 9 }
  return $p.ExitCode
}
