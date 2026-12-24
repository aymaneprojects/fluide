"""Génère le logo de Fluide : quatre barres penchées, la troisième dépasse. Écrit l'icône, le SVG et le bandeau d'installation."""
import pathlib
from PIL import Image, ImageDraw

ICI = pathlib.Path(__file__).resolve().parent
ASSETS = ICI.parent / "src" / "Fluide.App" / "Assets"
NUIT, COBALT, LAGON, AMBRE = "#080B17", "#3F5BFF", "#1FF0D0", "#FFA51F"
# Sur une grille de 100 : bas à gauche, hauteur. Pente d'un quart.
BARRES = [(14, 36), (32, 36), (50, 66), (68, 36)]
LARGE, BAS, PENTE, COUPE = 12.5, 80, .2, 20
TUILE = [(COUPE, 0), (100, 0), (100, 100 - COUPE), (100 - COUPE, 100), (0, 100), (0, COUPE)]


def barre(x, h):
    d = h * PENTE
    return [(x, BAS), (x + LARGE, BAS), (x + LARGE + d, BAS - h), (x + d, BAS - h)]


def rvb(c):
    return tuple(int(c[i:i + 2], 16) for i in (1, 3, 5))


def symbole(t):
    """Dessiné huit fois plus grand puis réduit : bords nets même en 16 px."""
    g = t * 8
    ech = lambda p: [(x * g / 100, y * g / 100) for x, y in p]
    img = Image.new("RGBA", (g, g), (0, 0, 0, 0))
    ImageDraw.Draw(img).polygon(ech(TUILE), fill=NUIT)
    degrade = Image.new("RGBA", (1, g))
    haut, bas = rvb(LAGON), rvb(COBALT)
    for y in range(g):
        k = min(1, max(0, (y / g - .44) / .36)) * .75
        degrade.putpixel((0, y), tuple(round(a + (b - a) * k) for a, b in zip(haut, bas)) + (255,))
    degrade = degrade.resize((g, g))
    masque = Image.new("L", (g, g), 0)
    m = ImageDraw.Draw(masque)
    for i, (x, h) in enumerate(BARRES):
        if i != 2:
            m.polygon(ech(barre(x, h)), fill=255)
    img.paste(degrade, (0, 0), masque)
    ImageDraw.Draw(img).polygon(ech(barre(*BARRES[2])), fill=AMBRE)
    return img.resize((t, t), Image.LANCZOS)


def points(p):
    return " ".join(f"{x:g},{y:g}" for x, y in p)


tailles = [16, 20, 24, 32, 48, 64, 128, 256]
images = [symbole(t) for t in tailles]
images[-1].save(ASSETS / "fluide.ico", sizes=[(t, t) for t in tailles], append_images=images[:-1])

(ASSETS / "logo.svg").write_text(f"""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 100 100" role="img" aria-label="Fluide">
  <linearGradient id="g" gradientUnits="userSpaceOnUse" x1="0" y1="44" x2="0" y2="92"><stop stop-color="{LAGON}"/><stop offset="1" stop-color="{COBALT}"/></linearGradient>
  <polygon points="{points(TUILE)}" fill="{NUIT}"/>
""" + "".join(f'  <polygon points="{points(barre(x, h))}" fill="{AMBRE if i == 2 else "url(#g)"}"/>\n' for i, (x, h) in enumerate(BARRES)) + "</svg>\n")

# Bandeau latéral de l'installateur (NSIS MUI2 : 164 x 314, BMP)
Z = 4
b = Image.new("RGB", (164 * Z, 314 * Z), NUIT)
d = ImageDraw.Draw(b)
d.polygon([(90 * Z, 0), (164 * Z, 0), (164 * Z, 120 * Z), (60 * Z, 314 * Z), (0, 314 * Z), (0, 250 * Z)], fill="#0F1637")
for i in range(11):
    h, c = (170, AMBRE) if i == 7 else (52 + (i * 7) % 11, LAGON)
    x = -4 + i * 14
    d.polygon([(x * Z, 272 * Z), ((x + 8) * Z, 272 * Z), ((x + 8 + h * PENTE) * Z, (272 - h) * Z), ((x + h * PENTE) * Z, (272 - h) * Z)], fill=c)
b.resize((164, 314), Image.LANCZOS).save(ICI.parent / "installateur" / "bandeau.bmp")
