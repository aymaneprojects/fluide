"""Prépare la photo d'accueil : logos de marque effacés, PC décalé à droite, bords fondus dans l'Encre.
Usage : python3 photo.py photo-d-origine sortie.jpg"""
import sys
from PIL import Image, ImageDraw, ImageFilter

ENCRE = (8, 11, 23)
i = Image.open(sys.argv[1]).convert("RGB")
# (gauche, haut, droite, bas) des logos et du petit écran, dans la photo de 1332 x 749
flous = [(832, 148, 866, 200), (835, 322, 869, 374), (839, 501, 875, 557), (440, 158, 485, 183), (545, 125, 592, 149),
         (660, 86, 704, 110), (344, 250, 380, 292), (962, 506, 994, 546), (284, 566, 406, 660)]
masque = Image.new("L", i.size, 0)
for b in flous:
    ImageDraw.Draw(masque).ellipse(b, fill=255) if b[2] - b[0] < 100 and b[0] != 962 else ImageDraw.Draw(masque).rectangle(b, fill=255)
i.paste(i.filter(ImageFilter.GaussianBlur(14)), (0, 0), masque.filter(ImageFilter.GaussianBlur(2)))
h = 900
i = i.resize((round(i.width * h / i.height), h), Image.LANCZOS)
toile = Image.new("RGB", (1600, h), ENCRE)
x = 390
# Le fond gris de la photo se fond dans l'Encre, à gauche du boîtier et tout en bas.
f = Image.new("L", i.size, 255)
p = f.load()
for a in range(i.width):
    g = min(1, max(0, (a - 60) / 260))
    for b in range(h):
        p[a, b] = int(255 * g * min(1, max(0, (h - b) / 160)))
toile.paste(i, (x, 0), f)
toile.save(sys.argv[2], quality=82, optimize=True)
