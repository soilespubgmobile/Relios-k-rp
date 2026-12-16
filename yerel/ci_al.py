#!/usr/bin/env python3
"""GitHub iş günlüğünden base64 blokları çıkarır: RESIM-BASLA ad uzunluk / R|... / RESIM-BITTI ve
EXE-BASLA ad uzunluk sha256 / E|... / EXE-BITTI. Kullanım: ci_al.py <günlük> <klasör>"""
import base64, hashlib, os, re, sys

gunluk, klasor = sys.argv[1], sys.argv[2]
os.makedirs(klasor, exist_ok=True)
ad = None; tur = None; parca = []; sha = None
for satir in open(gunluk, encoding='utf-8', errors='replace'):
    # GitHub günlük satırları: "<iş>\t<adım>\t<zaman> <metin>" ya da "<zaman> <metin>"
    # GitHub günlüğünün bazı satırlarında (parçaların başında) zaman damgasından önce BOM (U+FEFF) var.
    metin = satir.rstrip('\n').split('\t')[-1].lstrip('\ufeff')
    metin = re.sub(r'^\d{4}-\d\d-\d\dT[\d:.]+Z ', '', metin)
    if metin.startswith('RESIM-BASLA ') or metin.startswith('EXE-BASLA '):
        p = metin.split()
        tur = 'R' if metin.startswith('RESIM') else 'E'
        ad = p[1]; parca = []; sha = p[3] if tur == 'E' and len(p) > 3 else None
    elif ad and metin.startswith(tur + '|'):
        parca.append(metin[2:])
    elif ad and (metin.startswith('RESIM-BITTI') or metin.startswith('EXE-BITTI')):
        veri = base64.b64decode(''.join(parca))
        yol = os.path.join(klasor, ad)
        open(yol, 'wb').write(veri)
        h = hashlib.sha256(veri).hexdigest()
        print(yol, len(veri), h, ('SHA uyuyor' if sha and sha == h else ('SHA UYMUYOR ' + sha if sha else '')))
        ad = None
