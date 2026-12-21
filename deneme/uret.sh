#!/usr/bin/env bash
# Relios Kırp denemeleri için kaynak videolar (Ubuntu'nun FFmpeg'iyle; yalnızca deneme girdisi, programa girmez).
# Her biri bir durumu sınar: B-kareli H.264 (OBS benzeri MOV), B-karesiz MP4, açık GOP'lu HEVC, MKV + Opus, değişken kare hızı,
# çok ses izi + bölüm işaretleri, PCM ses, döndürülmüş video, AV1, VP9 WebM, ProRes, uzun GOP, sessiz video, MPEG-TS, 1080p60.
# Sonrakiler: AVI + MP3, parçalı MP4 (OBS'nin kaydı), gürültülü ses + B-karesiz MOV, geç başlayan ses, MP4 içinde Opus ve MP3, FLV, MPEG-2.
set -euo pipefail
OUT="${1:?klasor}"; mkdir -p "$OUT"; cd "$OUT"
F="ffmpeg -hide_banner -loglevel error -y"
V(){ echo "testsrc2=s=$1:r=$2:d=$3"; }
A(){ echo "sine=f=330:r=48000:d=$1,volume=0.4,tremolo=f=0.7:d=0.9"; }
cat > bolumler.txt <<'BOL'
;FFMETADATA1
[CHAPTER]
TIMEBASE=1/1000
START=0
END=6000
title=Giriş
[CHAPTER]
TIMEBASE=1/1000
START=6000
END=13000
title=Orta
[CHAPTER]
TIMEBASE=1/1000
START=13000
END=20000
title=Son
BOL
$F -f lavfi -i "$(V 640x360 60 20)" -f lavfi -i "$(A 20)" -map 0 -map 1 -c:v libx264 -preset veryfast -bf 3 -b_strategy 2 -g 120 -keyint_min 120 -sc_threshold 0 -pix_fmt yuv420p -c:a aac -b:a 160k a_h264_bf3.mov
$F -f lavfi -i "$(V 640x360 30 20)" -f lavfi -i "$(A 20)" -map 0 -map 1 -c:v libx264 -preset veryfast -bf 0 -g 60 -sc_threshold 0 -pix_fmt yuv420p -c:a aac -b:a 128k -movflags +faststart b_h264_bf0.mp4
$F -f lavfi -i "$(V 640x360 30 20)" -f lavfi -i "$(A 20)" -map 0 -map 1 -c:v libx265 -preset fast -x265-params "keyint=60:min-keyint=60:open-gop=1:bframes=4:log-level=error" -tag:v hvc1 -pix_fmt yuv420p -c:a aac -b:a 128k c_hevc_opengop.mp4
# Açık GOP'lu H.264 (bazı kodlayıcılar ve TV kayıtları): anahtar karenin ardından ondan önce gösterilen kareler gelir; çözücü anahtar kareden
# başlayınca zararsız "mmco" uyarısı yazar. Başlangıç işaretli (MP4) ve işaretsiz (TS) kap.
$F -f lavfi -i "$(V 640x360 25 12)" -f lavfi -i "$(A 12)" -map 0 -map 1 -c:v libx264 -preset veryfast -bf 3 -g 50 -keyint_min 50 -sc_threshold 0 -x264-params open-gop=1 -pix_fmt yuv420p -c:a aac -aac_pns 0 -b:a 128k c2_h264_acikgop.ts
$F -f lavfi -i "$(V 640x360 25 12)" -f lavfi -i "$(A 12)" -map 0 -map 1 -c:v libx264 -preset veryfast -bf 3 -g 50 -keyint_min 50 -sc_threshold 0 -x264-params open-gop=1 -pix_fmt yuv420p -c:a aac -aac_pns 0 -b:a 128k c3_h264_acikgop.mp4
$F -f lavfi -i "$(V 640x360 30 20)" -f lavfi -i "$(A 20)" -map 0 -map 1 -c:v libx264 -preset veryfast -bf 2 -g 60 -sc_threshold 0 -pix_fmt yuv420p -c:a libopus -b:a 96k d_h264_opus.mkv
$F -f lavfi -i "$(V 640x360 60 20)" -f lavfi -i "$(A 20)" -map 0 -map 1 -vf "select='not(between(t,4,6)*mod(n,3))'" -fps_mode vfr -c:v libx264 -preset veryfast -bf 2 -g 90 -pix_fmt yuv420p -c:a aac -b:a 128k e_vfr.mp4
$F -f lavfi -i "$(V 640x360 30 20)" -f lavfi -i "$(A 20)" -f lavfi -i "anoisesrc=c=pink:r=48000:d=20:a=0.2" -f lavfi -i "sine=f=880:r=48000:d=20" -i bolumler.txt -map 0 -map 1 -map 2 -map 3 -map_chapters 4 -c:v libx264 -preset veryfast -bf 2 -g 60 -pix_fmt yuv420p -c:a aac -b:a 128k -metadata:s:a:0 title=Masaustu -metadata:s:a:1 title=Mikrofon -metadata:s:a:2 title=Muzik f_cok_ses.mov
$F -f lavfi -i "$(V 640x360 60 20)" -f lavfi -i "$(A 20)" -map 0 -map 1 -c:v libx264 -preset veryfast -bf 2 -g 120 -sc_threshold 0 -pix_fmt yuv420p -c:a pcm_s16le g_pcm.mov
$F -display_rotation 90 -f lavfi -i "$(V 640x360 30 12)" -f lavfi -i "$(A 12)" -map 0 -map 1 -c:v libx264 -preset veryfast -bf 3 -g 60 -pix_fmt yuv420p -c:a aac h_donuk.mp4 2>/dev/null || \
  { $F -f lavfi -i "$(V 640x360 30 12)" -f lavfi -i "$(A 12)" -map 0 -map 1 -c:v libx264 -preset veryfast -bf 3 -g 60 -pix_fmt yuv420p -c:a aac -metadata:s:v:0 rotate=90 h_donuk.mp4; }
$F -f lavfi -i "$(V 320x180 30 6)" -f lavfi -i "$(A 6)" -map 0 -map 1 -c:v libaom-av1 -cpu-used 8 -row-mt 1 -g 60 -b:v 300k -c:a aac i_av1.mp4
$F -f lavfi -i "$(V 640x360 30 12)" -f lavfi -i "$(A 12)" -map 0 -map 1 -c:v libvpx-vp9 -deadline realtime -cpu-used 8 -g 60 -b:v 600k -c:a libopus j_vp9.webm
$F -f lavfi -i "$(V 640x360 30 8)" -f lavfi -i "$(A 8)" -map 0 -map 1 -c:v prores_ks -profile:v 0 -c:a pcm_s24le k_prores.mov
$F -f lavfi -i "$(V 640x360 60 30)" -f lavfi -i "$(A 30)" -map 0 -map 1 -c:v libx264 -preset veryfast -bf 3 -g 600 -keyint_min 600 -sc_threshold 0 -pix_fmt yuv420p -c:a aac l_uzun_gop.mp4
$F -f lavfi -i "$(V 640x360 30 10)" -c:v libx264 -preset veryfast -bf 2 -g 60 -pix_fmt yuv420p m_sessiz.mp4
$F -f lavfi -i "$(V 640x360 30 12)" -f lavfi -i "$(A 12)" -map 0 -map 1 -c:v libx264 -preset veryfast -bf 2 -g 60 -pix_fmt yuv420p -c:a aac -f mpegts n_ts.ts
$F -f lavfi -i "$(V 1920x1080 60 10)" -f lavfi -i "$(A 10)" -map 0 -map 1 -c:v libx264 -preset veryfast -bf 3 -g 120 -keyint_min 120 -sc_threshold 0 -pix_fmt yuv420p -c:a aac -b:a 160k o_1080p60.mov
$F -f lavfi -i "$(A 8)" -c:a aac p_yalniz_ses.m4a
G(){ echo "anoisesrc=c=pink:r=$1:d=$2:a=0.5:seed=7"; }
$F -f lavfi -i "$(V 640x360 30 12)" -f lavfi -i "$(A 12)" -map 0 -map 1 -c:v mpeg4 -q:v 5 -bf 0 -g 60 -c:a libmp3lame -b:a 128k q_avi.avi
# AVI'de paketlerin gösterim damgası yok: B-kareli H.264 (parçanın sonu gösterim sırasına göre) ve sıkıştırılmamış ses (ses görüntüyle
# aynı anda başlamalı; AVI aradaki farkı saklayamaz).
$F -f lavfi -i "$(V 640x360 30 8)" -f lavfi -i "$(A 8)" -map 0 -map 1 -c:v libx264 -threads 4 -preset veryfast -bf 3 -g 60 -pix_fmt yuv420p -c:a libmp3lame -b:a 128k q2_avi_bkare.avi
$F -f lavfi -i "$(V 640x360 30 8)" -f lavfi -i "$(A 8)" -map 0 -map 1 -c:v mjpeg -q:v 4 -pix_fmt yuvj420p -c:a pcm_s16le q3_avi_pcm.avi
# Açık GOP'lu B-kareli AVI: XviD / DivX'in varsayılanı (anahtar kareden sonra gelen iki kare ondan önce gösterilir) ve H.264. Paketlenmiş
# B-kareli XviD açılmamalı (anlaşılır bir iletiyle).
$F -f lavfi -i "$(V 640x360 25 10)" -f lavfi -i "$(A 10)" -map 0 -map 1 -c:v mpeg4 -threads 1 -bf 2 -g 50 -q:v 4 -c:a libmp3lame -b:a 128k q4_avi_xvid_acikgop.avi
$F -f lavfi -i "$(V 640x360 25 10)" -f lavfi -i "$(A 10)" -map 0 -map 1 -c:v libx264 -threads 4 -preset veryfast -bf 3 -g 50 -keyint_min 50 -sc_threshold 0 -x264-params open-gop=1 -pix_fmt yuv420p -c:a libmp3lame -b:a 128k q5_avi_h264_acikgop.avi
$F -f lavfi -i "$(V 640x360 25 4)" -f lavfi -i "$(A 4)" -map 0 -map 1 -c:v libxvid -threads 1 -bf 2 -g 50 -q:v 4 -c:a libmp3lame -b:a 128k p_xvid_paketli.avi
$F -f lavfi -i "$(V 640x360 60 12)" -f lavfi -i "$(G 48000 12)" -map 0 -map 1 -c:v libx264 -preset veryfast -bf 2 -g 120 -sc_threshold 0 -pix_fmt yuv420p -c:a aac -b:a 160k -movflags +frag_keyframe+empty_moov+delay_moov s_parcali.mp4
$F -f lavfi -i "$(V 640x360 60 12)" -f lavfi -i "$(G 44100 12)" -map 0 -map 1 -c:v libx264 -preset veryfast -bf 0 -g 120 -sc_threshold 0 -pix_fmt yuv420p -c:a aac -b:a 96k t_gurultu.mov
$F -f lavfi -i "$(V 640x360 30 12)" -itsoffset 2.5 -f lavfi -i "$(A 8)" -map 0 -map 1 -c:v libx264 -preset veryfast -bf 0 -g 60 -sc_threshold 0 -pix_fmt yuv420p -c:a aac -b:a 128k u_gec_ses.mp4
$F -f lavfi -i "$(V 640x360 30 12)" -f lavfi -i "$(A 12)" -map 0 -map 1 -c:v libx264 -preset veryfast -bf 0 -g 60 -sc_threshold 0 -pix_fmt yuv420p -c:a libopus -b:a 128k v_opus.mp4
$F -f lavfi -i "$(V 640x360 30 12)" -f lavfi -i "$(G 44100 12)" -map 0 -map 1 -c:v libx264 -preset veryfast -bf 0 -g 60 -sc_threshold 0 -pix_fmt yuv420p -c:a libmp3lame -b:a 128k w_mp3.mp4
$F -f lavfi -i "$(V 640x360 30 12)" -f lavfi -i "$(A 12)" -map 0 -map 1 -c:v libx264 -preset veryfast -bf 2 -g 60 -sc_threshold 0 -pix_fmt yuv420p -c:a aac -ar 44100 -b:a 128k x_flv.flv
# MPEG-PS: 5 iş parçacığıyla kodlanınca iki karenin başlığında gösterim damgası olmaz (gerçek dosyalarda da olur); sabit tutulur ki her
# makinede aynı dosya çıksın.
$F -f lavfi -i "$(V 640x360 25 12)" -f lavfi -i "$(A 12)" -map 0 -map 1 -c:v mpeg2video -threads 5 -q:v 4 -bf 2 -g 15 -pix_fmt yuv420p -c:a mp2 -b:a 192k y_mpeg2.mpg
$F -f lavfi -i "$(V 640x360 30 12)" -f lavfi -i "$(A 12)" -map 0 -map 1 -c:v libx264 -preset veryfast -bf 2 -g 60 -sc_threshold 0 -pix_fmt yuv420p -c:a pcm_s16le z_pcm.mkv
# ---- 1.0.2: incelemede bulunan kusurların denemeleri ----
S(){ echo "anullsrc=r=48000:cl=stereo:d=$1"; }
# Sessiz ses izi: paketleri birbirinin aynısıdır (AAC'de birkaç bayt). Doğrulama, paketin aslındaki ilk benzeyen yerini değil beklenen
# yerini bulmalı (eskiden doğru parça "doğrulanamadı" çıkıyordu). OBS gibi: birinci iz sesli, ikincisi susturulmuş, adları var.
$F -f lavfi -i "$(V 640x360 30 16)" -f lavfi -i "$(S 16)" -map 0 -map 1 -c:v libx264 -preset veryfast -bf 2 -g 60 -sc_threshold 0 -pix_fmt yuv420p -c:a aac -b:a 128k za_sessiz_ses.mp4
$F -f lavfi -i "$(V 640x360 30 16)" -f lavfi -i "$(S 16)" -map 0 -map 1 -c:v libx264 -preset veryfast -bf 2 -g 60 -sc_threshold 0 -pix_fmt yuv420p -c:a libopus -b:a 96k zb_sessiz_opus.mkv
$F -f lavfi -i "$(V 640x360 60 16)" -f lavfi -i "$(A 16)" -f lavfi -i "$(S 16)" -map 0 -map 1 -map 2 -c:v libx264 -preset veryfast -bf 2 -g 120 -sc_threshold 0 -pix_fmt yuv420p -c:a aac -b:a 160k -metadata:s:a:0 title=Masaustu -metadata:s:a:1 title=Mikrofon zc_obs_sessiz_iz.mov
# Hiç değişmeyen görüntü: görüntü paketleri de yinelenir.
$F -f lavfi -i "smptebars=s=640x360:r=30:d=16" -f lavfi -i "$(A 16)" -map 0 -map 1 -c:v libx264 -preset veryfast -bf 2 -g 60 -sc_threshold 0 -pix_fmt yuv420p -c:a aac -b:a 128k zd_duran_goruntu.mp4
# Kareler arasında 25 sn boşluk (değişken kare hızı; duran ekran kaydı): ileri kare ve bitiş işareti boşluğun ötesindeki kareyi bulmalı.
$F -f lavfi -i "$(V 640x360 30 40)" -f lavfi -i "$(A 40)" -map 0 -map 1 -vf "select='lt(t,5)+gte(t,30)'" -fps_mode vfr -c:v libx264 -preset veryfast -bf 0 -g 60 -pix_fmt yuv420p -c:a aac -b:a 128k ze_kare_boslugu.mp4
# Zaman kodu izi (kamera ve kurgu kayıtları): parçanın zaman kodu parçanın ilk karesininki olmalı. İkincisi kare atlamalı (29,97).
$F -f lavfi -i "$(V 640x360 25 12)" -f lavfi -i "$(A 12)" -map 0 -map 1 -c:v libx264 -preset veryfast -bf 2 -g 50 -sc_threshold 0 -pix_fmt yuv420p -c:a aac -b:a 128k -timecode 01:00:00:00 zf_zaman_kodu.mov
$F -f lavfi -i "testsrc2=s=640x360:r=30000/1001:d=12" -f lavfi -i "$(A 12)" -map 0 -map 1 -c:v libx264 -preset veryfast -bf 0 -g 60 -sc_threshold 0 -pix_fmt yuv420p -c:a aac -b:a 128k -timecode "00:59:58;00" zg_zaman_kodu_atlamali.mov
# İçi yenilenen H.264 (IDR yalnızca başta; "anahtar" görünen kareler kurtarma noktası): parça, işaretlenen karenin gösterildiği bir
# kurtarma noktasından başlamalı.
$F -f lavfi -i "$(V 640x360 30 16)" -f lavfi -i "$(A 16)" -map 0 -map 1 -c:v libx264 -preset veryfast -bf 0 -g 60 -x264-params intra-refresh=1 -pix_fmt yuv420p -c:a aac -b:a 128k zh_ic_yenileme.mp4
# DVD (VOB) + sıkıştırılmamış ses: MKV'ye olduğu gibi konamaz; aynı örneklerle yazılır (16 bit ve 24 bit).
$F -f lavfi -i "$(V 720x576 25 10)" -f lavfi -i "$(A 10)" -map 0 -map 1 -c:v mpeg2video -q:v 5 -bf 2 -g 15 -pix_fmt yuv420p -c:a pcm_dvd -sample_fmt s16 -ac 2 -f vob zi_dvd_pcm16.vob
$F -f lavfi -i "$(V 720x576 25 10)" -f lavfi -i "$(A 10)" -map 0 -map 1 -c:v mpeg2video -q:v 5 -bf 2 -g 15 -pix_fmt yuv420p -c:a pcm_dvd -sample_fmt s32 -f vob zi2_dvd_pcm24.vob
# AVI: kareler arası kodlanmış görüntü (anahtar kare 2 sn'de bir) + sıkıştırılmamış ses. Parça anahtar kareden başlar; ses de tam oradan
# başlamalı (eskiden işaretlenen kareden başlıyor, parça doğrulanamıyordu; denemelerdeki öbür AVI'nin her karesi anahtar).
$F -f lavfi -i "$(V 640x360 30 10)" -f lavfi -i "$(A 10)" -map 0 -map 1 -c:v mpeg4 -q:v 5 -bf 0 -g 60 -c:a pcm_s16le q6_avi_mpeg4_pcm.avi
# Uzun video (260 sn, küçük): zaman çizelgesinde yakınlaştırınca imlecin gezmediği yerde de anahtar kare çizgileri çıkmalı.
$F -f lavfi -i "testsrc2=s=320x180:r=10:d=260" -f lavfi -i "sine=f=330:r=48000:d=260,volume=0.4" -map 0 -map 1 -c:v libx264 -preset veryfast -bf 2 -g 50 -keyint_min 50 -sc_threshold 0 -pix_fmt yuv420p -c:a aac -b:a 64k zj_uzun.mp4
# Motorda çözücüsü olmayan kodekler ("ek_": genel döngüye girmez, kendi denetimi var): kesilip paketleri doğrulanmalı, önizleme olmaz.
$F -f lavfi -i "$(V 640x360 30 6)" -f lavfi -i "$(A 6)" -map 0 -map 1 -c:v cfhd -pix_fmt yuv422p10le -c:a aac -b:a 128k ek_cineform.mov
$F -f lavfi -i "$(V 320x180 30 6)" -f lavfi -i "$(A 6)" -map 0 -map 1 -c:v png -pix_fmt rgb24 -c:a pcm_s16le ek_png.mov
$F -f lavfi -i "$(V 640x360 30 8)" -f lavfi -i "$(A 8)" -map 0 -map 1 -c:v libx264 -preset veryfast -bf 2 -g 60 -sc_threshold 0 -pix_fmt yuv420p -c:a adpcm_ima_qt ek_adpcm.mov
$F -f lavfi -i "$(V 640x360 30 8)" -f lavfi -i "$(A 8)" -map 0 -map 1 -c:v libx264 -preset veryfast -bf 2 -g 60 -sc_threshold 0 -pix_fmt yuv420p -c:a tta ek_tta.mkv
printf 'bu bir video değil\n' > r_bozuk.mp4
rm -f bolumler.txt
ls -la
