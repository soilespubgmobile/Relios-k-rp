#!/usr/bin/env bash
# Relios Kırp motoru: FFmpeg (LGPL, ağ desteği derlenmez) + dav1d, Windows 64 bit, statik.
# Ubuntu'da mingw-w64 ile çapraz derlenir. Çıktı: motor/_cikti/{ffmpeg.exe, ffprobe.exe, lisanslar}.
set -euo pipefail
cd "$(dirname "$0")"
. ./SURUMLER
KOK="$PWD/_derleme"
CIKTI="$PWD/_cikti"
rm -rf "$KOK" "$CIKTI"
mkdir -p "$KOK/kaynak" "$KOK/kur" "$CIKTI/lisanslar"
HEDEF=x86_64-w64-mingw32

cek() { # depo etiket commit klasör
  git -c advice.detachedHead=false clone --quiet --depth 1 --branch "$2" "$1" "$4"
  local c; c="$(git -C "$4" rev-parse HEAD)"
  [[ "$c" == "$3" ]] || { echo "HATA: $4 commit'i beklenen değil: $c (beklenen $3)"; exit 1; }
  echo "OK | $(basename "$4") $2 $c"
}
cek "$FFMPEG_DEPO" "$FFMPEG_ETIKET" "$FFMPEG_COMMIT" "$KOK/kaynak/ffmpeg"
cek "$DAV1D_DEPO" "$DAV1D_ETIKET" "$DAV1D_COMMIT" "$KOK/kaynak/dav1d"

# dav1d (meson, çapraz)
cat > "$KOK/capraz.txt" <<CAPRAZ
[binaries]
c = '$HEDEF-gcc'
ar = '$HEDEF-ar'
strip = '$HEDEF-strip'
windres = '$HEDEF-windres'
pkg-config = 'pkg-config'
[host_machine]
system = 'windows'
cpu_family = 'x86_64'
cpu = 'x86_64'
endian = 'little'
CAPRAZ
meson setup "$KOK/dav1d-derle" "$KOK/kaynak/dav1d" --cross-file "$KOK/capraz.txt" --prefix "$KOK/kur" \
  --libdir lib --default-library static --buildtype release -Denable_tools=false -Denable_tests=false -Denable_examples=false
ninja -C "$KOK/dav1d-derle" install

# FFmpeg: yalnızca okuma, kopyalayarak yazma ve önizleme için gerekenler. Ağ (protokoller, ağ kitaplıkları) yok.
DEMUX=mov,matroska,mpegts,mpegps,avi,flv,asf,mxf,wav,w64,aiff,mp3,aac,ac3,eac3,flac,ogg,h264,hevc,ivf,obu,m4v,mpegvideo,dv,nut
MUX=mov,mp4,matroska,webm,mpegts,avi,nut,null,framemd5,framecrc,md5,rawvideo,pcm_s16le,pcm_f32le,wav
DEC=h264,hevc,libdav1d,vp8,vp9,mpeg4,h263,mpeg1video,mpeg2video,prores,mjpeg,dnxhd,dvvideo,rawvideo,qtrle,v210,ffv1,utvideo,huffyuv,vc1,wmv3
DEC=$DEC,aac,aac_latm,ac3,eac3,mp3,mp3float,mp2,mp2float,opus,vorbis,flac,alac,dca,truehd,wmav2
# Eski dosyalar (WMV, OGV, FLV, DivX 3) da önizlenebilsin.
DEC=$DEC,theora,wmv1,wmv2,msmpeg4v1,msmpeg4v2,msmpeg4v3,flv,vp6,vp6a,vp6f,wmav1,wmapro,adpcm_ms,adpcm_ima_wav
DEC=$DEC,pcm_s16le,pcm_s16be,pcm_s24le,pcm_s24be,pcm_s32le,pcm_s32be,pcm_f32le,pcm_f32be,pcm_f64le,pcm_u8,pcm_s8,pcm_alaw,pcm_mulaw,pcm_bluray,pcm_dvd
ENC=rawvideo,wrapped_avframe,pcm_s16le,pcm_f32le
PARSE=h264,hevc,av1,vp8,vp9,mpeg4video,mpegvideo,mjpeg,h263,vc1,dnxhd,aac,aac_latm,ac3,mpegaudio,opus,vorbis,flac,dca
BSF=h264_mp4toannexb,hevc_mp4toannexb,aac_adtstoasc,extract_extradata,vp9_superframe,vp9_superframe_split,av1_frame_split,av1_frame_merge,dump_extradata,null,setts,mpeg4_unpack_bframes,pcm_rechunk,noise
FILT=scale,format,fps,setpts,asetpts,aresample,aformat,null,anull,trim,atrim,select,aselect,transpose,hflip,vflip,rotate,pad,crop,copy

mkdir -p "$KOK/ffmpeg-derle"
cd "$KOK/ffmpeg-derle"
PKG_CONFIG_PATH="$KOK/kur/lib/pkgconfig" "$KOK/kaynak/ffmpeg/configure" \
  --prefix="$KOK/kur" --target-os=mingw32 --arch=x86_64 --cross-prefix="$HEDEF-" --enable-cross-compile \
  --pkg-config=pkg-config --pkg-config-flags=--static \
  --disable-everything --disable-autodetect --disable-network --disable-doc --disable-debug \
  --disable-ffplay --disable-avdevice --disable-hwaccels --enable-static --disable-shared \
  --enable-ffmpeg --enable-ffprobe --enable-swscale --enable-swresample --enable-avfilter \
  --enable-libdav1d --enable-w32threads \
  --enable-protocol=file,pipe --enable-demuxer=$DEMUX --enable-muxer=$MUX --enable-decoder=$DEC \
  --enable-encoder=$ENC --enable-parser=$PARSE --enable-bsf=$BSF --enable-filter=$FILT \
  --extra-cflags="-I$KOK/kur/include" --extra-ldflags="-L$KOK/kur/lib -static -Wl,--no-insert-timestamp" \
  --extra-version=relios-kirp
make -j"$(nproc)" ffmpeg.exe ffprobe.exe
"$HEDEF-strip" ffmpeg.exe ffprobe.exe
cp ffmpeg.exe ffprobe.exe "$CIKTI/"

# Ağ desteği gerçekten yok mu: yapılandırmada ağ desteği ve ağ protokolü bulunmamalı. FFmpeg 5.1'den beri bileşenler
# (protokoller dahil) config_components.h'de; ikisine birden bakılır.
YAPILANDIRMA="$(cat config.h config_components.h 2>/dev/null)"
if ! grep -qE '^#define CONFIG_NETWORK 0' <<<"$YAPILANDIRMA"; then
  echo "HATA: CONFIG_NETWORK 0 bulunamadı"; exit 1
fi
if grep -E '^#define CONFIG_[A-Z0-9_]+_PROTOCOL 1' <<<"$YAPILANDIRMA" | grep -vE 'CONFIG_(FILE|PIPE)_PROTOCOL 1'; then
  echo "HATA: motorda file ve pipe dışında protokol açık"; exit 1
fi
ACIK_PROTOKOL="$(grep -cE '^#define CONFIG_(FILE|PIPE)_PROTOCOL 1' <<<"$YAPILANDIRMA" || true)"
if [ "$ACIK_PROTOKOL" != "2" ]; then
  echo "HATA: file ve pipe protokolleri açık değil ($ACIK_PROTOKOL)"; exit 1
fi
echo "OK | motorda ağ desteği yok (CONFIG_NETWORK 0; açık protokoller yalnızca file ve pipe)"

# İstenen her parça gerçekten derlendi mi (yapılandırma adı yanlış yazılan parçayı uyarıyla atlar; burada derleme durur).
EKSIK=0
denetle() {
  local tur="$1" ad
  local -a adlar
  IFS=',' read -ra adlar <<<"$2"
  for ad in "${adlar[@]}"; do
    if ! grep -qE "^#define CONFIG_${ad^^}_${tur} 1" <<<"$YAPILANDIRMA"; then
      echo "HATA: istenen parça derlenmedi: $ad ($tur)"
      EKSIK=$((EKSIK + 1))
    fi
  done
}
denetle DEMUXER "$DEMUX"
denetle MUXER "$MUX"
denetle DECODER "$DEC"
denetle ENCODER "$ENC"
denetle PARSER "$PARSE"
denetle BSF "$BSF"
denetle FILTER "$FILT"
if [ "$EKSIK" -ne 0 ]; then exit 1; fi
echo "OK | istenen bütün parçalar derlendi"

cp "$KOK/kaynak/ffmpeg/COPYING.LGPLv2.1" "$CIKTI/lisanslar/FFmpeg-COPYING.LGPLv2.1.txt"
cp "$KOK/kaynak/ffmpeg/LICENSE.md" "$CIKTI/lisanslar/FFmpeg-LICENSE.md"
cp "$KOK/kaynak/dav1d/COPYING" "$CIKTI/lisanslar/dav1d-COPYING.txt"
{
  echo "FFmpeg $FFMPEG_ETIKET ($FFMPEG_COMMIT), LGPL 2.1 veya sonrası: https://ffmpeg.org"
  echo "dav1d $DAV1D_ETIKET ($DAV1D_COMMIT), BSD 2-Clause: https://code.videolan.org/videolan/dav1d"
  echo "Yapılandırma:"
  sed -n 's/^#define FFMPEG_CONFIGURATION //p' config.h
} > "$CIKTI/lisanslar/OKU.txt"
cd "$CIKTI"
sha256sum ffmpeg.exe ffprobe.exe | tee ozet.txt
ls -la
