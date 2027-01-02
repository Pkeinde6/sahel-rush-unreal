# neem : tronc de Tripo, petites feuilles du jeu accrochees au bout de ses vrais rameaux. python neem.py tronc.npz JEU
import sys, struct, numpy as np
Z = np.load(sys.argv[1]); G = sys.argv[2] + '/modeles/ville/'; al = np.random.default_rng(7); P = Z['P'].astype(float); N = Z['N'].astype(float); H = P[:, 1].max(); K = 7.3 / H
def ss(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
e = 1 + 0.55 * ss(.30, .60, P[:, 1] / H); P[:, 0] *= e; N[:, 0] /= e; N /= np.linalg.norm(N, axis=1)[:, None]; P *= K; P[:, 1] -= 0.16 # la couronne etait trop plate de profil
TI = Z['I'].reshape(-1, 3); cen = P[TI].mean(1); dc = np.linalg.norm((cen - [0, 4.3, 0]) / [1, .8, 1], axis=1); coupe = (cen[:, 1] > 6.0) | ((cen[:, 1] > 3.6) & (dc > np.percentile(dc[cen[:, 1] > 3.6], 84))); print('bouts coupes', coupe.sum(), '/', len(TI)); BI = TI[~coupe].ravel()
c = np.array([0, 4.9, 0]); r = np.hypot(P[:, 0], P[:, 2]); h = P[:, 1]; souple = .75 * ss(1.8, 5.0, h) * (0.35 + 0.65 * ss(.3, 2.2, r))
def ecrire(n, P, N, U, C, I):
    open(G + n + '.bin', 'wb').write(struct.pack('<II', len(P), len(I)) + b''.join(np.asarray(a, '<f4').tobytes() for a in (P, N, U, C)) + np.asarray(I, '<u4').tobytes()); print(n, len(P), len(I) // 3)
ecrire('tneem_bois', P, N, Z['U'], np.stack([souple, 0 * r, .45 + .55 * ss(.2, 3.4, np.linalg.norm(P - c, axis=1)) * (h > 3) + .5 * (h <= 3), al.random(len(r)) * 0 + .5], 1), BI)
T = P[(h > 2.9) & ((r > 1.0) | (h > 5.2))] # bouts des rameaux, un par case de 30 cm
_, k = np.unique(np.floor(T / .30).astype(int), axis=0, return_index=True); T = T[k]; print('bouts', len(T), T.min(0), T.max(0))
def lire(n):
    b = open(G + n + '.bin', 'rb').read(); v, i = struct.unpack('<II', b[:8]); o = 8; R = []
    for w in (3, 3, 2, 4): R.append(np.frombuffer(b, '<f4', v * w, o).reshape(-1, w)); o += v * w * 4
    return R + [np.frombuffer(b, '<u4', i, o)]
def semer(src, n, pts, pas, taille, jeu):
    Q, _, U, C, I = lire(src); m = len(Q) // pas; nt = len(I) // m; O = [[], [], [], [], []]
    for j, t in enumerate(pts):
        s = al.integers(m); q = Q[s * pas:s * pas + pas].astype(float); q = q - q.mean(0); a = al.random() * 6.283; R = np.array([[np.cos(a), 0, np.sin(a)], [0, 1, 0], [-np.sin(a), 0, np.cos(a)]]); d = t - c; d = d / np.linalg.norm(d)
        q = q @ R * taille * al.uniform(.8, 1.15) + t + d * .10 + al.normal(0, jeu, 3); nn = (q - c) / np.linalg.norm(q - c, axis=1)[:, None] + [0, .25, 0]; nn /= np.linalg.norm(nn, axis=1)[:, None]; l = np.linalg.norm((q - c) / [4.1, 2.9, 3.6], axis=1)
        b = np.clip(.42 + .62 * l + .14 * (q[:, 1] - c[1]) / 2.5, .38, 1.12); O[0].append(q); O[1].append(nn); O[2].append(U[s * pas:s * pas + pas]); O[3].append(np.stack([np.full(pas, .75), np.ones(pas), b, np.full(pas, al.random())], 1)); O[4].append(I[s * nt:s * nt + nt] - s * pas + j * pas)
    ecrire(n, *[np.concatenate(x) for x in O])
n = 1750; semer('neem_rameaux', 'tneem_rameaux', T[al.permutation(np.resize(np.arange(len(T)), n))], 9, .80, .17)
F = [T[0]] # cartes du lointain : bien reparties
D = np.linalg.norm(T - F[0], axis=1)
for _ in range(129): k = D.argmax(); F.append(T[k]); D = np.minimum(D, np.linalg.norm(T - T[k], axis=1))
semer('neem_feuilles', 'tneem_feuilles', F, 4, .78, .05)
