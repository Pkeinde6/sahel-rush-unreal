# Refait les feuilles des arbres (v_feuilles.png) : rameaux irreguliers, une espece par case, au lieu de rosaces en etoile.
# usage : python fabriquer-feuilles.py source.png sortie.png   (les cases non listees sont gardees telles quelles)
import sys, math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
C = 512; K = 3; N = C * K
def mel(a, b, t): return tuple(a[i] + (b[i] - a[i]) * t for i in range(3))
def rvb(c, k=1.0): return tuple(int(max(0, min(255, v * k))) for v in c) + (255,)
def feuille(d, x, y, cap, L, W, teinte, R, courbe=0.0, dents=0, pointe=1.0, nerv=5):
    # axe courbe, deux moities de clarte differente, nervure centrale et nervures fines
    n = 14; axe = []; a = cap; px, py = x, y
    for i in range(n + 1):
        axe.append((px, py, a)); a += courbe / n; px += math.cos(a) * L / n; py += math.sin(a) * L / n
    def large(t): return W * (math.sin(math.pi * min(1, t ** 0.75)) ** (0.8 if pointe < 1 else 1.0)) * (1 - 0.25 * t * pointe)
    g, r = [], []
    for i, (u, v, b) in enumerate(axe):
        w = large(i / n) * 0.5
        if dents and i % 2: w *= 1 - 0.22 * dents
        g.append((u - math.sin(b) * w, v + math.cos(b) * w)); r.append((u + math.sin(b) * w, v - math.cos(b) * w))
    m = [(u, v) for u, v, _ in axe]
    lum = 1.0 + 0.13 * math.sin(cap + 0.8) # une moitie prend le soleil, l autre non
    d.polygon(g + m[::-1], fill=rvb(teinte, lum * 1.07)); d.polygon(r + m[::-1], fill=rvb(teinte, lum * 0.84))
    if W > 9 * K:
        for i in range(2, n - 1, max(1, n // nerv)):
            for c, q in ((g, 1.16), (r, 0.94)):
                j = min(n, i + 2); d.line([m[i], ((m[j][0] + 3 * c[j][0]) / 4, (m[j][1] + 3 * c[j][1]) / 4)], fill=rvb(teinte, lum * q), width=max(1, K // 2))
    d.line(m, fill=rvb(mel(teinte, (190, 200, 120), 0.42), lum), width=max(1, int(W * 0.07)))
def verts(R, base, p_vieux=0.03):
    c = mel(base[0], base[1], R.random())
    if R.random() < p_vieux: c = mel(c, (150, 128, 52), R.uniform(0.4, 0.9))
    return c
def tige(d, pts, w, c=(92, 76, 50)):
    for i in range(len(pts) - 1): d.line([pts[i], pts[i + 1]], fill=rvb(c), width=max(1, int(w * (1 - 0.7 * i / len(pts)))))
def chemin(R, x, y, cap, L, tour=0.5, n=10):
    P = []; k = R.uniform(-tour, tour)
    for i in range(n + 1): P.append((x, y, cap)); cap += k / n + R.uniform(-0.06, 0.06); x += math.cos(cap) * L / n; y += math.sin(cap) * L / n
    return P
def dedans(x, y, L=0): r = math.hypot(x - N / 2, y - N / 2) + L; return r < N * 0.487
def rameaux(R, n, r0=0.0): # departs disperses : ni centre, ni etoile
    L = []
    for i in range(n):
        a = R.uniform(0, 2 * math.pi); q = N * 0.40 * math.sqrt(R.random())
        L.append((N / 2 + math.cos(a) * q, N / 2 + math.sin(a) * q, a + R.uniform(-1.2, 1.2) + (math.pi if q > N * 0.17 and R.random() < 0.55 else 0)))
    return L
def penne(R, n, longueur, fol, W, base, dents=0, paires=8, courbe=0.25, vieux=0.03): # feuilles composees : neem, cailcedrat, flamboyant, nebeday
    def f(d, clair):
        for x, y, cap in rameaux(R, n):
            P = chemin(R, x, y, cap, longueur * N * R.uniform(0.7, 1.1), 0.9, paires); tige(d, [p[:2] for p in P], 2.2 * K, (104, 112, 58))
            b = [mel(c, (0, 0, 0), 1 - clair) for c in base]; ton = R.uniform(0.85, 1.12)
            for i, (u, v, a) in enumerate(P[1:]):
                if R.random() < 0.06: continue
                l = fol * N * (0.72 + 0.4 * math.sin(math.pi * (i + 1) / len(P))) * R.uniform(0.85, 1.12)
                for s in (1, -1):
                    if dedans(u, v, l): feuille(d, u, v, a + s * R.uniform(0.75, 1.1), l, W * N * R.uniform(0.85, 1.1), tuple(c * ton for c in verts(R, b, vieux)), R, -s * courbe, dents)
            u, v, a = P[-1]
            if dedans(u, v, fol * N): feuille(d, u, v, a, fol * N, W * N, verts(R, b, vieux), R, 0, dents)
    return f
def simple(R, n, longueur, fol, W, base, par=9, courbe=0.3, pointe=1.0, vieux=0.04, bout=0.0): # feuilles alternes sur le rameau : ficus, manguier, badamier, haie
    def f(d, clair):
        for x, y, cap in rameaux(R, n):
            P = chemin(R, x, y, cap, longueur * N * R.uniform(0.7, 1.15), 0.9, par); tige(d, [p[:2] for p in P], 3.4 * K)
            b = [mel(c, (0, 0, 0), 1 - clair) for c in base]; ton = R.uniform(0.85, 1.12)
            for i, (u, v, a) in enumerate(P):
                if i / par < bout: continue # manguier et badamier : les feuilles se groupent au bout
                for s in ((1, -1) if R.random() < 0.55 else (R.choice((1, -1)),)):
                    l = fol * N * R.uniform(0.6, 1.1)
                    if dedans(u, v, l): feuille(d, u, v, a + s * R.uniform(0.25, 1.25), l, W * N * (l / (fol * N)) * R.uniform(0.85, 1.1), tuple(c * ton for c in verts(R, b, vieux)), R, s * R.uniform(-courbe, courbe), 0, pointe)
    return f
def fleurs(R, n, t, tons): # flamboyant en fleur : cinq petales, groupees par bouquets
    def f(d, clair):
        for _ in range(n):
            a = R.uniform(0, 6.28); q = N * 0.37 * math.sqrt(R.random()); bx, by = N / 2 + math.cos(a) * q, N / 2 + math.sin(a) * q; ton = R.choice(tons)
            for _ in range(R.randint(4, 8)):
                x, y = bx + R.gauss(0, 0.032 * N), by + R.gauss(0, 0.032 * N); a0 = R.uniform(0, 6.28); l = t * N * R.uniform(0.7, 1.1); c = mel(ton, (0, 0, 0), (1 - clair) * 0.8 + R.uniform(0, 0.16))
                if not dedans(x, y, l): continue
                for k in range(5): feuille(d, x, y, a0 + k * 1.2566 + R.uniform(-0.2, 0.2), l, l * 0.72, c, R, 0, 0, 0.5)
                d.ellipse([x - 2 * K, y - 2 * K, x + 2 * K, y + 2 * K], fill=rvb((235, 190, 90)))
    return f
def flou(z, r): # moyenne glissante, trois passes : proche d un flou gaussien
    for _ in range(3):
        for ax in (0, 1):
            q = np.cumsum(np.pad(z, [(r + 1, r) if k == ax else (0, 0) for k in (0, 1)], mode='edge').astype(np.float64), ax)
            z = (np.take(q, range(2 * r + 1, q.shape[ax]), ax) - np.take(q, range(0, q.shape[ax] - 2 * r - 1), ax)) / (2 * r + 1)
    return z
def case(couches, graine, R):
    im = Image.new('RGBA', (N, N), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    for f, clair in couches:
        f(d, clair)
        o = np.asarray(im).astype(np.float32); al = Image.fromarray(o[..., 3].astype(np.uint8)).filter(ImageFilter.GaussianBlur(5 * K)) # ombre portee d une couche sur l autre
        o[..., :3] *= (1 - 0.16 * np.asarray(al, dtype=np.float32) / 255)[..., None]; im = Image.fromarray(o.astype(np.uint8), 'RGBA'); d = ImageDraw.Draw(im)
    # premultiplier avant de reduire, puis etaler la couleur sous la transparence : pas de bord noir au loin
    o = np.asarray(im).astype(np.float32); a = o[..., 3:] / 255; p = np.concatenate([o[..., :3] * a, a * 255], 2)
    p = p.reshape(C, K, C, K, 4).mean((1, 3)); A = p[..., 3:] / 255; c = p[..., :3] / np.maximum(A, 1e-3)
    moy = p[..., :3].sum((0, 1)) / max(A.sum(), 1); fond, poids = p[..., :3].copy(), A.copy()
    for r in (2, 6, 18):
        fl = lambda z: np.stack([flou(z[..., k], r) for k in range(z.shape[2])], 2)
        b, w = fl(p[..., :3]), fl(A); vide = poids < 0.02; fond = np.where(vide, b, fond); poids = np.where(vide, w, poids)
    fond = np.where(poids < 0.01, moy, fond / np.maximum(poids, 0.01)); c = np.where(A > 0.5, c, fond)
    return np.concatenate([np.clip(c, 0, 255), A * 255], 2).astype(np.uint8)
def especes():
    def deux(g, fab, **k): # une couche sombre au fond, deux plus claires devant
        R = random.Random(g); return [(fab(R, **{**k, 'n': int(k['n'] * q)}), c) for q, c in ((1.1, 0.74), (0.8, 0.90), (0.5, 1.05))]
    neem = ((62, 104, 34), (112, 148, 56)); cail = ((48, 88, 34), (88, 126, 50)); flam = ((74, 116, 40), (122, 156, 62))
    bada = ((58, 104, 36), (112, 142, 52)); mang = ((40, 76, 30), (84, 116, 44)); fic = ((36, 76, 30), (78, 116, 44))
    neb = ((92, 128, 52), (142, 168, 78)); hai = ((48, 88, 32), (104, 138, 50))
    neem, cail, flam, bada, mang, fic, neb, hai = [tuple(tuple(v * 1.22 for v in c) for c in b) for b in (neem, cail, flam, bada, mang, fic, neb, hai)]
    return {
        (0, 0): deux(11, penne, n=34, longueur=0.19, fol=0.052, W=0.0135, base=neem, dents=1, paires=8, courbe=0.55),
        (1, 0): deux(12, penne, n=30, longueur=0.17, fol=0.060, W=0.021, base=cail, paires=5, courbe=0.25),
        (2, 0): deux(13, penne, n=40, longueur=0.21, fol=0.032, W=0.010, base=flam, paires=14, courbe=0.1),
        (3, 0): deux(14, penne, n=9, longueur=0.28, fol=0.048, W=0.016, base=flam, paires=14, courbe=0.1)[:2] + [(fleurs(random.Random(5), 30, 0.034, [(232, 44, 16), (244, 70, 20), (214, 28, 14)]), 0.8), (fleurs(random.Random(6), 24, 0.036, [(255, 84, 24), (246, 52, 16)]), 1.0)],
        (0, 1): deux(15, simple, n=22, longueur=0.14, fol=0.100, W=0.052, base=bada, par=6, pointe=0.2, vieux=0.08, bout=0.3),
        (3, 2): deux(16, simple, n=34, longueur=0.18, fol=0.040, W=0.022, base=hai, par=9, pointe=0.5),
        (3, 3): deux(17, simple, n=28, longueur=0.14, fol=0.105, W=0.027, base=mang, par=7, courbe=0.45, vieux=0.04, bout=0.3),
        (1, 4): deux(18, simple, n=36, longueur=0.17, fol=0.054, W=0.027, base=fic, par=8, courbe=0.25),
        (2, 4): deux(19, penne, n=32, longueur=0.20, fol=0.030, W=0.018, base=neb, paires=10, courbe=0.0),
    }
if __name__ == '__main__':
    src, out = sys.argv[1:3]; o = np.asarray(Image.open(src).convert('RGBA')).copy()
    for (i, j), couches in especes().items():
        q = case(couches, 0, None); o[j * C:j * C + C, i * C:i * C + C] = q; print((i, j), 'plein', round(float((q[..., 3] > 115).mean()), 2), 'avant', flush=True)
    Image.fromarray(o, 'RGBA').save(out, optimize=True)
