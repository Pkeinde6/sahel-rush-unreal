# Devantures du Plateau et de la Medina, d apres de vraies photos de rue (Panoramax 2023 : rues Mousse Diop, Ousmane Diene, Imam Assane Ndoye, Abebe Bikila) :
# murs beiges salis, rideaux metalliques, ouvertures profondes pleines de marchandises, portes en tole, enseignes imprimees delavees. Noms inventes, aucune marque.
# usage : python fabriquer-boutiques.py ancienne.jpg platre.jpg sortie.jpg
import sys, math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
N = 512; K = 2; W = N * K
F = lambda n, t: ImageFont.truetype('C:/Windows/Fonts/' + n, int(t * K))
ANC, PLATRE = Image.open(sys.argv[1]).convert('RGB'), Image.open(sys.argv[2]).convert('L').resize((W, W))
def bruit(g, t, s=1.0): # bruit doux
    r = np.random.default_rng(g); a = np.zeros((W, W), np.float32)
    for o, p in ((t, .55), (t * 2, .28), (t * 4, .17)): a += p * np.asarray(Image.fromarray((r.random((o, o)) * 255).astype(np.uint8)).resize((W, W), Image.BICUBIC), np.float32) / 255
    return a
def rects(d, x0, y0, x1, y1, R, kinds): # une etagere de marchandises
    x = x0
    while x < x1 - 4 * K:
        l, h = R.uniform(7, 20) * K, R.uniform(.55, .95) * (y1 - y0); c = R.choice(kinds); f = R.uniform(.45, 1.0); c = tuple(int(q * f) for q in c); x2 = min(x1, x + l)
        d.rectangle((x, y1 - h, x2, y1), c); d.rectangle((x + 1.5 * K, y1 - h * .62, x2 - 1.5 * K, y1 - h * .34), tuple(min(255, int(q * .5 + 90 * f)) for q in c)); d.line((x2, y1 - h, x2, y1), (18, 16, 14), K); x = x2 + R.uniform(0, 3) * K
PROD = [(168, 62, 50), (204, 164, 74), (66, 98, 138), (222, 214, 196), (82, 122, 86), (190, 118, 64), (124, 86, 58), (232, 226, 212), (176, 168, 152), (150, 146, 140)]
TISSU = [(178, 40, 60), (222, 156, 32), (24, 92, 130), (36, 120, 84), (126, 44, 120), (236, 224, 200), (30, 34, 70), (200, 84, 30)]
def interieur(x0, y0, x1, y1, R, quoi): # piece sombre au fond, eclairee par la rue a l avant
    w, h = int(x1 - x0), int(y1 - y0); m = Image.new('RGB', (w, h), (64, 58, 50)); d = ImageDraw.Draw(m)
    a, b, c_, e = w * .14, h * .12, w * .86, h * .80; d.polygon([(0, 0), (a, b), (a, e), (0, h)], (58, 52, 45)); d.polygon([(w, 0), (c_, b), (c_, e), (w, h)], (48, 43, 38)); d.polygon([(0, h), (a, e), (c_, e), (w, h)], (88, 80, 70)); d.polygon([(0, 0), (w, 0), (c_, b), (a, b)], (40, 37, 33)); d.rectangle((a, b, c_, e), (76, 69, 59))
    d.rectangle((w * .38, b + 2 * K, w * .62, b + 6 * K), (250, 248, 226)) # neon
    if quoi in ('epicerie', 'pharmacie', 'quinc'):
        col = PROD if quoi != 'pharmacie' else [(236, 240, 238), (60, 150, 90), (120, 170, 210), (230, 226, 214), (220, 90, 80)]
        for k in range(5): y = b + 10 * K + k * (e - b - 12 * K) / 5; z = y + (e - b - 12 * K) / 5 - 3 * K; rects(d, a + 3 * K, y, c_ - 3 * K, z, R, col); d.rectangle((a, z, c_, z + 2.5 * K), (110, 92, 66))
        d.rectangle((w * .08, h * .66, w * .74, h * .97), (126, 100, 70)); d.rectangle((w * .06, h * .635, w * .76, h * .67), (176, 150, 112)); rects(d, w * .09, h * .52, w * .72, h * .635, R, col)
    elif quoi in ('tissus', 'habits'):
        for k in range(4): y = b + 8 * K + k * (e - b) / 4.3; rects(d, a, y, c_, y + (e - b) / 4.3 - 4 * K, R, TISSU)
        for k in range(7 if quoi == 'habits' else 9): # etoffes ou habits pendus a l entree
            x = w * (.03 + k * (.137 if quoi == 'habits' else .107)); l = w * (.11 if quoi == 'habits' else .088); z = h * R.uniform(.50, .74); c = R.choice(TISSU); q = tuple(int(v * .8) for v in R.choice(TISSU))
            if quoi == 'habits': d.polygon([(x + l * .3, h * .07), (x + l * .7, h * .07), (x + l * 1.06, h * .2), (x + l * .84, h * .25), (x + l * .9, z), (x + l * .1, z), (x + l * .16, h * .25), (x - l * .06, h * .2)], c)
            else: d.rectangle((x, h * .04, x + l, z), c)
            for u in np.arange(h * .1, z - 6 * K, 9 * K): d.ellipse((x + l * .32, u, x + l * .68, u + 5 * K), q)
            for u in (.3, .62): d.line((x + l * u, h * .1, x + l * u, z), tuple(int(v * .6) for v in c), 2 * K)
    elif quoi == 'livres':
        for k in range(8):
            y = h * (.05 + k * .115)
            d.rectangle((0, y + h * .1, w, y + h * .112), (92, 74, 52)); x = w * .01
            while x < w * .96: # couvertures et tranches de toutes tailles, certaines de travers
                l, t = w * R.choice((.02, .025, .05, .065, .08)), h * R.uniform(.066, .098); q = R.uniform(.55, 1); c = tuple(int(v * q) for v in R.choice(PROD)); b_ = R.uniform(-.008, .008) * w; d.polygon([(x + b_, y + h * .1 - t), (x + l + b_, y + h * .1 - t), (x + l, y + h * .1), (x, y + h * .1)], c, tuple(int(v * .5) for v in c))
                if l > w * .04: d.rectangle((x + l * .15, y + h * .112 - t, x + l * .85, y + h * .124 - t), tuple(min(255, v + 50) for v in c)); d.ellipse((x + l * .25, y + h * .135 - t, x + l * .75, y + h * .092), tuple(int(v * .7) for v in c))
                x += l + R.uniform(0, .012) * w
    elif quoi == 'fruits':
        for k in range(5):
            y = h * (.40 + k * .12)
            for q in range(4): # un cageot par fruit, en tas
                c0 = ((206, 128, 40), (164, 52, 38), (98, 128, 52), (214, 178, 66), (74, 96, 46), (190, 96, 40))[(q * 2 + k * 3) % 6]; g = w * (.040, .030, .052, .026, .075, .034)[(q * 2 + k * 3) % 6]; u0 = w * (.02 + q * .245)
                for n_ in range(4):
                    for i in range(int(w * .225 / g / .8) - n_):
                        x = u0 + (i + n_ * .5) * g * .8 + R.uniform(-.1, .1) * g; z = y + h * .085 - g - n_ * g * .42 + R.uniform(-.08, .08) * g; s_ = R.uniform(.62, 1) * (.72 + .09 * n_); c = tuple(int(v * s_) for v in c0); d.ellipse((x, z, x + g, z + g), c, tuple(int(v * .6) for v in c)); d.ellipse((x + g * .25, z + g * .14, x + g * .5, z + g * .34), tuple(min(255, int(v * 1.25 + 14)) for v in c))
            d.rectangle((0, y + h * .085, w, y + h * .125), (120, 88, 54))
    elif quoi == 'salon':
        for k in range(3): x = w * (.18 + k * .22); d.rectangle((x, h * .25, x + w * .18, h * .52), (150, 168, 172), (190, 180, 160), 3 * K); d.rectangle((x + w * .03, h * .56, x + w * .15, h * .82), (70, 24, 28)); d.rectangle((x + w * .07, h * .82, x + w * .11, h * .92), (120, 120, 120))
    elif quoi == 'pneus':
        for k in range(3):
            for i in range(5): x, y, r = w * (.02 + i * .2), h * (.22 + k * .26), w * .095; d.ellipse((x, y, x + 2 * r, y + 2 * r), (22, 22, 23), (52, 52, 52), 2 * K); d.ellipse((x + r * .5, y + r * .5, x + 1.5 * r, y + 1.5 * r), (74, 68, 60))
    elif quoi == 'resto':
        d.rectangle((a, b + 4 * K, c_, e * .62), (118, 134, 120)); rects(d, w * .56, h * .36, c_ - 4 * K, h * .47, R, PROD); d.rectangle((w * .56, h * .47, c_, h * .485), (120, 96, 66))
        for k in range(3): # tables a nappe ciree, bancs, marmites
            x, y = w * (.06 + k * .31), h * (.60 + .05 * (k % 2)); c = ((150, 62, 50), (70, 106, 96), (186, 150, 82))[k]; d.polygon([(x, y), (x + w * .24, y), (x + w * .27, y + h * .05), (x - w * .03, y + h * .05)], c); d.rectangle((x - w * .03, y + h * .05, x + w * .27, y + h * .13), tuple(int(v * .7) for v in c)); d.rectangle((x, y + h * .2, x + w * .25, y + h * .225), (116, 88, 58))
            for q in (.01, .22): d.rectangle((x + w * q, y + h * .13, x + w * (q + .014), y + h * .3), (56, 46, 38))
            for q in range(3): r = w * R.uniform(.014, .024); u = x + w * (.04 + q * .075); d.ellipse((u - r, y - r, u + r, y + r * .8), R.choice([(176, 176, 172), (222, 218, 206), (150, 90, 50)]), (60, 56, 50), K)
        d.rectangle((w * .2, h * .2, w * .5, h * .4), (150, 128, 88)); rects(d, w * .22, h * .23, w * .48, h * .38, R, PROD); d.rectangle((w * .6, h * .18, w * .8, h * .30), (96, 124, 112))
    a_ = np.asarray(m.filter(ImageFilter.GaussianBlur(.7 * K)), np.float32); yy, xx = np.mgrid[0:h, 0:w]; u, v = xx / w, yy / h
    o = (.52 + .50 * v + .34 * np.exp(-((u - .5) ** 2 * 7 + (v - .2) ** 2 * 14))) * np.clip(np.minimum(u, 1 - u) * 9, .45, 1) * np.clip(v * 6, .35, 1); return Image.fromarray(np.clip(a_ * o[..., None], 0, 255).astype(np.uint8))
def rideau(w, h, c, R): # lames de tole : creux, arete brillante, poussiere en bas, bosses
    y = np.arange(h)[:, None] / (9 * K) % 1; o = .78 + .30 * np.exp(-((y - .25) / .16) ** 2) - .34 * np.exp(-((y - .93) / .09) ** 2); a = np.array(c, np.float32)[None, None] * o[..., None] * np.ones((1, w, 1)); q = bruit(R.randrange(9999), 7)[:h, :w, None]; a *= .80 + .36 * q
    s = np.clip(np.linspace(-1.2, 1, h), 0, 1)[:, None, None] * (.4 + .6 * bruit(R.randrange(9999), 13)[:h, :w, None]); a = a * (1 - s * .5) + np.array((134, 104, 74)) * s * .5; r = np.clip((bruit(R.randrange(9999), 40)[:h, :w, None] - .68) * 7, 0, .6); a = a * (1 - r) + np.array((96, 54, 32)) * r
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8))
def texte(d, t, x0, y0, x1, y1, police, c): # le plus gros possible dans le cadre
    for s in range(60, 5, -1):
        f = F(police, s); b = d.textbbox((0, 0), t, f)
        if b[2] - b[0] < x1 - x0 and b[3] - b[1] < y1 - y0: break
    d.text(((x0 + x1 - b[2] - b[0]) / 2, (y0 + y1 - b[3] - b[1]) / 2), t, c, f)
def cellule(i, nom, sous, mur, bas, fond, encre, police, sorte, quoi):
    R = random.Random(100 + i); p = np.asarray(PLATRE, np.float32)[..., None]; p = .62 + .38 * p / p.mean(); a = np.array(mur, np.float32) * p * (.86 + .26 * bruit(i, 5)[..., None]); y = np.linspace(0, 1, W)[:, None]
    lim = .70 + .012 * (bruit(i + 50, 9) - .5); z = (y > lim)[..., None] * (bruit(i + 60, 30) < .70)[..., None]; a = np.where(z, np.array(bas, np.float32) * p * (.82 + .3 * bruit(i + 3, 8)[..., None]), a) # soubassement peint, ecaille
    trous = np.clip((bruit(i + 20, 24) - .69) * 16, 0, .7)[..., None]; a = a * (1 - trous) + np.array((150, 141, 128)) * p * trous
    col = np.asarray(Image.fromarray((np.random.default_rng(i).random((3, 90)) * 255).astype(np.uint8)).resize((W, W), Image.BICUBIC), np.float32) / 255; a *= (1 - .38 * np.clip(col - .52, 0, 1) * np.clip(1.25 - abs(y - .35) * 1.8, 0, 1))[..., None] # coulures
    s = (np.clip((y - .80) * 5, 0, 1) * (.35 + .65 * bruit(i + 9, 12)))[..., None] * .72; a = a * (1 - s) + np.array((138, 104, 72)) * s
    m = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)); d = ImageDraw.Draw(m); k = K; X = lambda v: int(v * k)
    y0, y1 = 138, 498
    def ouvre(x0, x1, y0=y0, y1=y1, q=quoi, coffre=True):
        m.paste(interieur(0, 0, X(x1 - x0), X(y1 - y0), R, q), (X(x0), X(y0))); d.rectangle((X(x0) - 5 * k, X(y0) - 4 * k, X(x0), X(y1)), (88, 84, 78)); d.rectangle((X(x1), X(y0) - 4 * k, X(x1) + 5 * k, X(y1)), (70, 67, 62))
        if coffre: m.paste(rideau(X(x1 - x0), X(26), (132, 134, 132), R), (X(x0), X(y0) - 4 * k)); d.rectangle((X(x0), X(y0 + 22), X(x1), X(y0 + 27)), (40, 38, 35))
    def ferme(x0, x1, c, y0=y0, y1=y1): m.paste(rideau(X(x1 - x0), X(y1 - y0), c, R), (X(x0), X(y0))); d.rectangle((X(x0), X(y1) - 7 * k, X(x1), X(y1)), (70, 66, 60)); d.rectangle((X(x0) - 5 * k, X(y0) - 4 * k, X(x0), X(y1)), (84, 80, 74)); d.rectangle((X(x1), X(y0) - 4 * k, X(x1) + 5 * k, X(y1)), (70, 67, 62))
    def tole(x0, x1, c, y0=170, y1=500): # porte en tole soudee a deux battants
        q = bruit(R.randrange(999), 9)[X(y0):X(y1), X(x0):X(x1), None]; m.paste(Image.fromarray(np.clip(np.array(c) * (.72 + .5 * q), 0, 255).astype(np.uint8)), (X(x0), X(y0))); o, l = tuple(int(v * .5) for v in c), tuple(min(255, int(v * 1.25)) for v in c); c_ = (x0 + x1) / 2
        for u0, u1 in ((x0, c_), (c_, x1)):
            d.rectangle((X(u0), X(y0), X(u1), X(y1)), None, o, 3 * k)
            for v in np.linspace(y0 + 12, y1 - 12, 4)[:-1]: h_ = (y1 - y0 - 24) / 3 - 8; d.rectangle((X(u0 + 10), X(v), X(u1 - 10), X(v + h_)), None, o, 2 * k); d.line((X(u0 + 12), X(v + 3), X(u1 - 12), X(v + 3)), l, k); d.line((X(u0 + 12), X(v + 4), X(u1 - 12), X(v + h_ - 3)), o, 2 * k)
        d.rectangle((X(c_ - 7), X(y0 + 170), X(c_ + 7), X(y0 + 186)), (170, 150, 90), (50, 44, 30), k)
    def vitre(x0, x1, cadre=(168, 168, 164)): # vraie vitrine : on voit la marchandise, reflet leger de la rue
        ouvre(x0, x1, coffre=False); b = m.crop((X(x0), X(y0), X(x1), X(y1))); v = np.asarray(b, np.float32); h_, w_ = v.shape[:2]; yy, xx = np.mgrid[0:h_, 0:w_]; r = np.clip(.16 + .20 * (1 - yy / h_) + .10 * np.sin(xx / w_ * 9 + yy / h_ * 5), 0, .4)[..., None]; v = v * 1.25 * (1 - r) + np.array((176, 190, 198)) * r; m.paste(Image.fromarray(np.clip(v, 0, 255).astype(np.uint8)), (X(x0), X(y0)))
        for u in np.linspace(x0, x1, 4): d.rectangle((X(u) - 3 * k, X(y0), X(u) + 3 * k, X(y1)), cadre, (70, 70, 68), 1)
        for v_ in (y0, 232, y1 - 8): d.rectangle((X(x0), X(v_), X(x1), X(v_ + 7)), cadre, (70, 70, 68), 1)
    if sorte == 'ouvert': ouvre(44, 372); tole(398, 480, R.choice([(120, 44, 34), (44, 86, 110), (70, 92, 74)]))
    elif sorte == 'large': ouvre(34, 478)
    elif sorte == 'demi': ouvre(30, 246); ferme(266, 482, R.choice([(126, 130, 130), (60, 96, 130), (150, 146, 134)]))
    elif sorte == 'ferme': ferme(40, 472, R.choice([(132, 134, 132), (58, 98, 136), (150, 148, 138)])); texte(d, sous, X(90), X(280), X(420), X(320), 'impact.ttf', (214, 206, 184))
    elif sorte == 'tole': tole(150, 362, (132, 42, 30) if i % 2 else (52, 96, 92))
    elif sorte == 'vitre': vitre(36, 476)
    elif sorte == 'guichet': vitre(36, 330); d.rectangle((X(366), X(200), X(460), X(470)), (64, 92, 76), (40, 44, 42), 3 * k); d.rectangle((X(384), X(236), X(442), X(284)), (40, 70, 92)); [d.rectangle((X(388 + 18 * (q % 3)), X(306 + 16 * (q // 3)), X(400 + 18 * (q % 3)), X(317 + 16 * (q // 3))), (196, 196, 190)) for q in range(12)]; d.rectangle((X(386), X(386), X(440), X(394)), (14, 14, 14))
    if nom:
        if fond: # bache imprimee tendue, delavee, tachee
            d.rectangle((X(20), X(20), X(496), X(112)), (52, 48, 44)); w, h = X(472), X(86); b = Image.new('RGB', (w, h), fond); e = ImageDraw.Draw(b)
            e.rectangle((0, h - 7 * k, w, h), tuple(int(v * .6) for v in fond))
        else: w, h = X(472), X(86); b = m.crop((X(18), X(18), X(18) + w, X(18) + h)); e = ImageDraw.Draw(b) # peint a meme le mur
        texte(e, nom, 16 * k, 5 * k, w - 16 * k, (54 if sous else 72) * k, police, encre)
        if sous: texte(e, sous, 30 * k, 58 * k, w - 30 * k, 74 * k, 'arialbd.ttf', encre)
        v = np.asarray(b, np.float32); q = bruit(i + 70, 10)[:h, :w, None]; v = v * (.74 + .34 * q); v = v * .86 + 26; s = np.clip(np.linspace(-.5, 1, h), 0, 1)[:, None, None] * q * .45; v = v * (1 - s) + np.array((140, 112, 84)) * s; b = Image.fromarray(np.clip(v, 0, 255).astype(np.uint8)); m.paste(b, (X(18), X(18)))
    d = ImageDraw.Draw(m) # cables et boitier, comme sur toutes les facades photographiees
    yc = R.uniform(116, 126); d.line([(X(t * 32), X(yc + 5 * math.sin(t * .6 + i))) for t in range(17)], (34, 32, 30), 2 * k); xb = R.choice((12, 490)); d.rectangle((X(xb - 7), X(262), X(xb + 9), X(292)), (150, 146, 136), (60, 58, 54), k); d.line((X(xb), X(yc), X(xb), X(262)), (40, 38, 35), 2 * k)
    if quoi != 'rien': # ombre de la dalle au dessus
        v = np.asarray(m, np.float32); m = Image.fromarray((v * (1 - .34 * np.clip(1 - np.arange(W) / (16 * k), 0, 1))[:, None, None]).astype(np.uint8))
    return m.resize((N, N), Image.LANCZOS)
B1, B2, B3, GR, BL, OC = (206, 194, 170), (196, 190, 178), (178, 172, 162), (170, 168, 162), (126, 158, 186), (200, 166, 120); IM, GE, SB, AR = 'impact.ttf', 'georgiab.ttf', 'segoescb.ttf', 'ariblk.ttf'
L = [('Boutique Jamm', 'Riz - Huile - Sucre - Lait - Gaz', B1, (136, 50, 38), None, (150, 36, 28), SB, 'ouvert', 'epicerie'), ('Alimentation Mame Coumba', 'Détail et demi-gros', B2, (60, 104, 78), (30, 104, 62), (240, 236, 220), IM, 'large', 'epicerie'), ('Yoon Wi Multiservices', 'Transfert - Crédit - Photocopie', B1, (70, 100, 86), (216, 168, 40), (34, 30, 26), IM, 'demi', 'quinc'), ('Salon Yaye Fatou', 'Tresses - Mèches - Mariage', (206, 176, 170), (150, 70, 100), None, (150, 34, 88), SB, 'ouvert', 'salon'),
 ('Boy Médina Coiffure', 'Coupe - Barbe - Enfants', BL, (52, 84, 124), None, (236, 232, 220), IM, 'demi', 'salon'), ('Couture Ndar', 'Boubous - Retouches', B1, (104, 84, 110), (232, 226, 210), (88, 36, 110), GE, 'ouvert', 'habits'), ('Kër Tissus Wax', 'Bazin - Wax - Dentelle', B2, B3, (24, 96, 108), (240, 226, 180), IM, 'large', 'tissus'), ('Quincaillerie Baol', 'Peinture - Fer - Ciment - Plomberie', GR, (110, 112, 112), (226, 222, 210), (28, 44, 92), AR, 'ouvert', 'quinc'),
 ('Dibiterie du Fouta', 'Mouton grillé, midi et soir', B1, (130, 52, 38), None, (138, 34, 24), SB, 'ouvert', 'resto'), ('Tangana chez Astou', 'Café - Pain - Omelette', (176, 190, 174), (52, 100, 74), None, (30, 88, 54), SB, 'demi', 'resto'), ('Fruits de Casamance', 'Mangues - Oranges - Pastèques', B1, (110, 130, 80), (238, 220, 150), (44, 106, 40), IM, 'large', 'fruits'), ('Pièces Auto Colobane', 'NEUF ET OCCASION', GR, (74, 74, 74), (30, 30, 32), (232, 184, 40), IM, 'ferme', 'rien'),
 ('Kër Gi Téléphones', 'Vente - Réparation - Accessoires', B2, (70, 90, 120), (24, 62, 120), (240, 240, 236), IM, 'demi', 'quinc'), ('Vulcanisateur', 'Gonflage - Pneus - Equilibrage', B3, (90, 88, 84), None, (160, 32, 26), AR, 'large', 'pneus'), ('Chez Modou', '', OC, (128, 92, 62), None, (110, 40, 26), SB, 'tole', 'rien'), ('', '', B1, (150, 128, 104), None, None, IM, 'tole', 'rien'),
 ('Pharmacie Nguinth', 'Ordonnances - Parapharmacie', (214, 210, 200), B3, (22, 120, 66), (244, 244, 238), AR, 'vitre', 'pharmacie'), ('Boulangerie Soumbé', 'Pains - Pâtisseries - Café', B1, (132, 100, 70), (92, 54, 30), (238, 214, 160), GE, 'demi', 'epicerie'), ('Café Teranga', 'Touba - Ataya - Petit déjeuner', B2, (84, 92, 84), (44, 54, 46), (236, 222, 184), GE, 'large', 'resto'), ('Supérette Jokko', 'Ouvert de 8 h à minuit', (210, 204, 192), (120, 70, 56), (204, 66, 32), (246, 242, 230), IM, 'vitre', 'epicerie'),
 ('Librairie Sopé', 'Livres - Journaux - Fournitures', B1, B3, (226, 220, 206), (40, 40, 44), GE, 'large', 'livres'), ('Banque du Baobab', 'Agence - Change - Epargne', (204, 200, 190), (110, 124, 112), (20, 84, 52), (240, 238, 228), AR, 'guichet', 'rien'), ('Le Thiof', 'Restaurant - Thiéboudiène du jour', BL, (48, 104, 116), (22, 88, 100), (242, 228, 178), SB, 'ouvert', 'resto'), ('Ndiaye Prêt-à-Porter', 'Hommes - Femmes - Chaussures', B2, GR, (210, 206, 196), (120, 30, 30), IM, 'large', 'habits')]
if __name__ == '__main__':
    o = ANC.copy()
    for i, c in enumerate(L): o.paste(cellule(i, *c), (i % 8 * N, i // 8 * N))
    o.save(sys.argv[3], quality=90); print(o.size, len(L), 'devantures')
