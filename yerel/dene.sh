#!/usr/bin/env bash
# Programın çekirdeğini (pencere hariç) yerel motorla dener. Önce: bash yerel/motor.sh
#   bash yerel/dene.sh birim                         motorsuz birim denetimleri
#   bash yerel/dene.sh kesim <video klasörü>         CI'daki kesim denetiminin aynısı (videolar: bash deneme/uret.sh <klasör>)
#   bash yerel/dene.sh oynatma <video klasörü>       önizleme oynatmasının saati (sahte ses çıkışıyla; u_gec_ses.mp4)
#   bash yerel/dene.sh aralik <video klasörü> <çıktı klasörü> [rastgele adet]   her videoda baş + anahtar kareler + rastgele yerler
# Ortam: CALISMA (varsayılan /home/claude/calisma). Rapor: $CALISMA/rapor.txt, günlük: /tmp/kirp-harness/gunluk.txt
set -euo pipefail
Y="$(cd "$(dirname "$0")" && pwd)"; K="${CALISMA:-/home/claude/calisma}"; M="$K/ffmpeg-derle"
mkdir -p "$K"
( cd "$Y/harness" && dotnet build -c Release -nologo -v q 2>&1 | grep -E ' error |Error\(s\)' | sort -u )
R="$K/rapor.txt"; KIP="${1:?birim | kesim | oynatma | aralik}"; shift
KOD=0; dotnet "$Y/harness/bin/Release/net10.0/harness.dll" "$KIP" "$M/ffmpeg" "$M/ffprobe" "$R" "$@" || KOD=$?
if [ "$KIP" != "aralik" ]; then grep '^HATA' "$R" || true; tail -1 "$R"; fi
exit $KOD
