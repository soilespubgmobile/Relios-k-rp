# Relios Kırp uygulama simgesi: koyu kare zemin (Relios paleti), iki mavi işaret (başlangıç / bitiş) ve aralarında seçili parça.
# Her boyut ayrı çizilir (küçük boyutlarda çizgiler tam piksele oturur). Kullanım: python3 uret_simge.py <çıktı.ico>
import sys
from PIL import Image, ImageDraw

KART = (0x15, 0x1A, 0x21, 255)
KENAR = (0x2A, 0x30, 0x3A, 255)
VURGU = (0x90, 0xAF, 0xFF, 255)
SECIM = (0x3A, 0x47, 0x64, 255)  # vurgu, kart zemininde (%30)


def ciz(s):
    k = 4  # 4 kat büyük çizip küçült (yumuşak kenar), küçük boyutlarda tam piksele oturt
    S = s * k
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    u = S / 256.0

    def R(v):
        # küçük boyutlarda koordinatı tam piksele (k'nın katına) yuvarla
        return round(v * u / k) * k if s <= 32 else round(v * u)

    pay = 0 if s <= 32 else R(9)
    kose = R(52) if s > 32 else max(k * 2, round(S * 0.2))
    d.rounded_rectangle([pay, pay, S - 1 - pay, S - 1 - pay], radius=kose, fill=KART, outline=KENAR, width=max(k, R(2)))
    # seçili parça
    d.rectangle([R(100), R(98), R(156) - 1, R(158) - 1], fill=SECIM)
    # başlangıç ve bitiş işaretleri: köşeli ayraçlar "[ ]"
    cub = max(k * (1 if s <= 20 else 2), R(18))
    ust, alt = R(56), R(200)
    kol = R(44)
    x0 = R(62)
    d.rectangle([x0, ust, x0 + cub - 1, alt - 1], fill=VURGU)
    d.rectangle([x0, ust, x0 + kol - 1, ust + cub - 1], fill=VURGU)
    d.rectangle([x0, alt - cub, x0 + kol - 1, alt - 1], fill=VURGU)
    x1 = R(194)
    d.rectangle([x1 - cub, ust, x1 - 1, alt - 1], fill=VURGU)
    d.rectangle([x1 - kol, ust, x1 - 1, ust + cub - 1], fill=VURGU)
    d.rectangle([x1 - kol, alt - cub, x1 - 1, alt - 1], fill=VURGU)
    return im.resize((s, s), Image.LANCZOS)


boyutlar = [16, 20, 24, 32, 40, 48, 64, 128, 256]
resimler = [ciz(s) for s in boyutlar]
resimler[-1].save(sys.argv[1], format="ICO", sizes=[(s, s) for s in boyutlar], append_images=resimler[:-1])
resimler[-1].save(sys.argv[1].replace(".ico", "-256.png"))
resimler[3].resize((128, 128), Image.NEAREST).save(sys.argv[1].replace(".ico", "-32x4.png"))
print("ok", sys.argv[1])
