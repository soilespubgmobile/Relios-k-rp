#!/usr/bin/env bash
# Relios Kırp motorunun Linux karşılığı (yalnızca yerel deneme): ../motor/derle.sh ile aynı kaynak, aynı commit, aynı parça listesi.
# Kullanım: bash yerel/motor.sh [çalışma klasörü]   → <klasör>/ffmpeg-derle/{ffmpeg,ffprobe}   (ilk seferde 3-4 dk)
# Gerekenler: gcc make nasm ninja pkg-config meson (apt-get install -y meson ninja-build nasm pkg-config)
set -euo pipefail
DEPO="$(cd "$(dirname "$0")/.." && pwd)"
K="${1:-/home/claude/calisma}"; mkdir -p "$K/kaynak" "$K/kur"; K="$(cd "$K" && pwd)"; KUR="$K/kur"
. "$DEPO/motor/SURUMLER"
cek() {
  [ -d "$4" ] || git -c advice.detachedHead=false clone --quiet --depth 1 --branch "$2" "$1" "$4"
  [ "$(git -C "$4" rev-parse HEAD)" = "$3" ] || { echo "HATA: $4 commit'i beklenen değil"; exit 1; }
}
cek "$FFMPEG_DEPO" "$FFMPEG_ETIKET" "$FFMPEG_COMMIT" "$K/kaynak/ffmpeg"
cek "$DAV1D_DEPO" "$DAV1D_ETIKET" "$DAV1D_COMMIT" "$K/kaynak/dav1d"
if [ ! -f "$KUR/lib/pkgconfig/dav1d.pc" ]; then
  meson setup "$K/dav1d-derle" "$K/kaynak/dav1d" --prefix "$KUR" --libdir lib --default-library static --buildtype release \
    -Denable_tools=false -Denable_tests=false -Denable_examples=false >/dev/null
  ninja -C "$K/dav1d-derle" install >/dev/null
fi
eval "$(grep -E '^(DEMUX|MUX|DEC|ENC|PARSE|BSF|FILT)=' "$DEPO/motor/derle.sh")"
mkdir -p "$K/ffmpeg-derle"; cd "$K/ffmpeg-derle"
PKG_CONFIG_PATH="$KUR/lib/pkgconfig" "$K/kaynak/ffmpeg/configure" --prefix="$KUR" --pkg-config-flags=--static \
  --disable-everything --disable-autodetect --disable-network --disable-doc --disable-debug \
  --disable-ffplay --disable-avdevice --disable-hwaccels --enable-static --disable-shared \
  --enable-ffmpeg --enable-ffprobe --enable-swscale --enable-swresample --enable-avfilter \
  --enable-libdav1d --enable-pthreads \
  --enable-protocol=file,pipe --enable-demuxer="$DEMUX" --enable-muxer="$MUX" --enable-decoder="$DEC" \
  --enable-encoder="$ENC" --enable-parser="$PARSE" --enable-bsf="$BSF" --enable-filter="$FILT" \
  --extra-cflags="-I$KUR/include" --extra-ldflags="-L$KUR/lib" --extra-version=relios-kirp > configure.txt 2>&1 || { tail -30 configure.txt; exit 1; }
make -j"$(nproc)" ffmpeg ffprobe > make.txt 2>&1 || { tail -40 make.txt; exit 1; }
./ffmpeg -hide_banner -version | head -1
