"""Génère l'icône de Fluide : cinq barres, la quatrième plus haute et ambre."""
import pathlib
from PIL import Image, ImageDraw

ICI = pathlib.Path(__file__).resolve().parent
SORTIE = ICI.parent / "src" / "Fluide.App" / "Assets" / "fluide.ico"
INSTALL = ICI.parent / "installateur"
BARRES = [(.44, "#6FD3C0"), (.44, "#6FD3C0"), (.44, "#6FD3C0"), (.72, "#FFB454"), (.44, "#6FD3C0")]


def symbole(t):
    """Dessine sur la grille de pixels finale : reste net en 16 px."""
    img = Image.new("RGBA", (t, t), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle((0, 0, t - 1, t - 1), radius=round(t * .2), fill="#10171A")
    larg = max(2, round(t * .1))
    trou = max(1, round(t * .06))
    x = (t - 5 * larg - 4 * trou) // 2
    bas = round(t * .84)
    for haut, coul in BARRES:
        d.rectangle((x, bas - round(t * haut), x + larg - 1, bas - 1), fill=coul)
        x += larg + trou
    return img


tailles = [16, 20, 24, 32, 48, 64, 128, 256]
images = [symbole(t) for t in tailles]
SORTIE.parent.mkdir(parents=True, exist_ok=True)
images[-1].save(SORTIE, sizes=[(t, t) for t in tailles], append_images=images[:-1])

# Bandeau latéral de l'installateur (NSIS MUI2 : 164 x 314, BMP)
b = Image.new("RGB", (164, 314), "#10171A")
d = ImageDraw.Draw(b)
for i in range(16):
    h, c = (150, "#FFB454") if i == 10 else (46 + (i * 7) % 9, "#6FD3C0")
    d.rectangle((14 + i * 9, 270 - h, 18 + i * 9, 270), fill=c)
b.save(INSTALL / "bandeau.bmp")
