#!/usr/bin/env bash
# Köşe durumları (CI'da yok; yalnızca yerel araştırma): WMV, OGV, MXF, altyazı, kapak resmi, geç başlayan görüntü, 29,97 / 120 fps,
# 10 bit HEVC, 5 karelik video, karışık ses izleri, FLAC, AC-3, AVCHD, AVI içinde MJPEG + PCM ve B-kareli H.264, düşük hızlı AAC.
set -uo pipefail
mkdir -p "${1:?klasor}"; cd "$1"
F="ffmpeg -hide_banner -loglevel error -y"
V(){ echo "testsrc2=s=$1:r=$2:d=$3"; }
A(){ echo "sine=f=330:r=48000:d=$1,volume=0.4,tremolo=f=0.7:d=0.9"; }
G(){ echo "anoisesrc=c=pink:r=$1:d=$2:a=0.5:seed=7"; }
# Gürültülü seste AAC'nin gürültü ikamesi (PNS) kapalı: açıkken çözücü o bantlara her çözmede, nereden başlandığına göre farklı
# rastgele gürültü koyar; bağımsız ses denetiminin örnek örnek karşılaştırması anlamsızlaşır (programın paket denetimini etkilemez).
NP="-aac_pns 0"
cat > alt.srt <<'S'
1
00:00:01,000 --> 00:00:03,500
Birinci altyazı

2
00:00:04,000 --> 00:00:06,000
İkinci altyazı ğüşıöç

3
00:00:08,000 --> 00:00:11,000
Üçüncü
S
$F -f lavfi -i "$(V 640x360 30 10)" -f lavfi -i "$(A 10)" -map 0 -map 1 -c:v wmv2 -b:v 1500k -g 60 -c:a wmav2 -b:a 128k a1.wmv || echo "wmv uretilemedi"
$F -f lavfi -i "$(V 640x360 30 10)" -f lavfi -i "$(A 10)" -map 0 -map 1 -c:v libtheora -b:v 1500k -g 60 -c:a libvorbis b1.ogv || echo "ogv uretilemedi"
$F -f lavfi -i "$(V 1280x720 25 8)" -f lavfi -i "$(A 8)" -map 0 -map 1 -c:v mpeg2video -b:v 8M -g 12 -bf 2 -pix_fmt yuv422p -c:a pcm_s16le c1.mxf || echo "mxf uretilemedi"
$F -f lavfi -i "$(V 640x360 30 12)" -f lavfi -i "$(A 12)" -i alt.srt -map 0 -map 1 -map 2 -c:v libx264 -preset veryfast -bf 2 -g 60 -pix_fmt yuv420p -c:a aac -c:s srt d1_altyazi.mkv
$F -f lavfi -i "$(V 640x360 30 12)" -f lavfi -i "$(A 12)" -i alt.srt -map 0 -map 1 -map 2 -c:v libx264 -preset veryfast -bf 2 -g 60 -pix_fmt yuv420p -c:a aac -c:s mov_text e1_altyazi.mp4
$F -f lavfi -i "color=red:s=320x320" -frames:v 1 kapak.png
$F -f lavfi -i "$(V 640x360 30 10)" -f lavfi -i "$(A 10)" -i kapak.png -map 0 -map 1 -map 2 -c:v:0 libx264 -preset veryfast -bf 2 -g 60 -pix_fmt yuv420p -c:a aac -c:v:1 png -disposition:v:1 attached_pic f1_kapak.mp4
$F -itsoffset 0.7 -f lavfi -i "$(V 640x360 30 10)" -f lavfi -i "$(G 48000 11)" -map 0 -map 1 -c:v libx264 -preset veryfast -bf 2 -g 60 -pix_fmt yuv420p -c:a aac $NP g1_gec_goruntu.mp4
$F -itsoffset 0.7 -f lavfi -i "$(V 640x360 30 10)" -f lavfi -i "$(G 48000 11)" -map 0 -map 1 -c:v libx264 -preset veryfast -bf 2 -g 60 -pix_fmt yuv420p -c:a aac $NP g2_gec_goruntu.mkv
$F -f lavfi -i "$(V 640x360 30000/1001 10)" -f lavfi -i "$(G 48000 10)" -map 0 -map 1 -c:v libx264 -preset veryfast -bf 3 -g 60 -pix_fmt yuv420p -c:a aac $NP h1_2997.mov
$F -f lavfi -i "$(V 640x360 120 6)" -f lavfi -i "$(G 48000 6)" -map 0 -map 1 -c:v libx264 -preset veryfast -bf 2 -g 240 -pix_fmt yuv420p -c:a aac $NP i1_120fps.mp4
$F -f lavfi -i "$(V 640x360 30 8)" -f lavfi -i "$(G 48000 8)" -map 0 -map 1 -c:v libx265 -preset ultrafast -x265-params "keyint=60:min-keyint=60:bframes=3:log-level=error" -pix_fmt yuv420p10le -tag:v hvc1 -c:a aac $NP j1_hevc10.mov
$F -f lavfi -i "$(V 640x360 30 1)" -f lavfi -i "$(A 1)" -map 0 -map 1 -frames:v 5 -c:v libx264 -preset veryfast -bf 2 -pix_fmt yuv420p -c:a aac -shortest k1_5kare.mp4
$F -f lavfi -i "$(V 640x360 30 8)" -f lavfi -i "$(A 8)" -f lavfi -i "$(G 48000 8)" -f lavfi -i "$(G 44100 8)" -map 0 -map 1 -map 2 -map 3 -c:v libx264 -preset veryfast -bf 0 -g 60 -pix_fmt yuv420p -c:a:0 aac -c:a:1 pcm_s24le -c:a:2 alac l1_karisik_ses.mov
$F -f lavfi -i "$(V 640x360 30 8)" -f lavfi -i "$(G 48000 8)" -map 0 -map 1 -c:v libx264 -preset veryfast -bf 2 -g 60 -pix_fmt yuv420p -c:a flac m1_flac.mkv
# AC-3'te ses tonlu (A): çözücü sıfır bitli bantlara rastgele titreşim (dither) ekler ve dizisi çözmenin başladığı yere bağlıdır;
# gürültülü seste bu fark örnek karşılaştırmasını bozar, tonlu seste duyulamayacak kadar küçük kalır.
$F -f lavfi -i "$(V 640x360 30 8)" -f lavfi -i "$(A 8)" -map 0 -map 1 -c:v libx264 -preset veryfast -bf 0 -g 60 -pix_fmt yuv420p -c:a ac3 -b:a 192k n1_ac3.mp4
$F -f lavfi -i "$(V 640x360 30 8)" -f lavfi -i "$(G 48000 8)" -map 0 -map 1 -c:v libx264 -preset veryfast -bf 2 -g 60 -pix_fmt yuv420p -c:a aac $NP -f mpegts -mpegts_m2ts_mode 1 o1_avchd.m2ts
$F -f lavfi -i "$(V 640x360 30 8)" -f lavfi -i "$(G 48000 8)" -map 0 -map 1 -c:v mjpeg -q:v 4 -pix_fmt yuvj420p -c:a pcm_s16le q1_mjpeg.avi
$F -f lavfi -i "$(V 640x360 30 8)" -f lavfi -i "$(G 48000 8)" -map 0 -map 1 -c:v libx264 -preset veryfast -bf 3 -g 60 -pix_fmt yuv420p -c:a libmp3lame s1_h264.avi
$F -f lavfi -i "$(V 640x360 30 8)" -f lavfi -i "$(G 48000 8)" -map 0 -map 1 -c:v libx264 -preset veryfast -bf 2 -g 60 -pix_fmt yuv420p -c:a aac $NP -b:a 48k t1_dusuk.mp4
rm -f alt.srt kapak.png
