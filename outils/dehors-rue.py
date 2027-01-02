# Ce qui traine ou s expose dehors : portant de tailleur, sacs d ordures, cartons, bouteilles.
# usage : python -X utf8 outils/dehors-rue.py     ecrit modeles/ville/d_*.bin du jeu Godot. Formes courantes a Dakar, pas relevees une par une.
import numpy as np, struct
G = 'C:/dev/SahelRush-Windows/SahelRush/modeles/ville/'
al = np.random.default_rng(7)
class M:
    def __init__(s): s.P, s.N, s.C, s.I = [], [], [], []
    def tri(s, P, I, c, a=0.0, lisse=True):
        P = np.array(P, float); I = np.array(I).reshape(-1, 3)
        if not lisse: P = P[I.ravel()]; I = np.arange(len(P)).reshape(-1, 3)
        N = np.zeros_like(P); f = np.cross(P[I[:, 1]] - P[I[:, 0]], P[I[:, 2]] - P[I[:, 0]])
        for k in range(3): np.add.at(N, I[:, k], f)
        N /= np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-9); o = sum(map(len, s.P)); c = np.array(c, float); c = np.tile(c, (len(P), 1)) if c.ndim == 1 else c
        s.P.append(P); s.N.append(N); s.C.append(np.c_[c, np.full(len(P), a)]); s.I.append(I.ravel() + o)
    def boite(s, c, t, col, a=0.0, rot=0.0, ouvert=False):
        x, y, z = np.array(t) / 2; V = np.array([(i, j, k) for i in (-x, x) for j in (-y, y) for k in (-z, z)]); q, r = np.cos(rot), np.sin(rot)
        V = np.c_[V[:, 0] * q + V[:, 2] * r, V[:, 1], -V[:, 0] * r + V[:, 2] * q] + np.array(c)
        F = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (0, 2, 6, 4), (1, 5, 7, 3)] + ([] if ouvert else [(2, 3, 7, 6)])
        s.tri(V, [t for f in F for t in (f[0], f[1], f[2], f[0], f[2], f[3])], col, a, False)
    def tube(s, a, b, r, col, al_=.5, n=6):
        a, b = np.array(a, float), np.array(b, float); d = (b - a) / np.linalg.norm(b - a); u = np.cross(d, (0, 0, 1) if abs(d[2]) < .9 else (1, 0, 0)); u /= np.linalg.norm(u); v = np.cross(d, u)
        t = np.arange(n) * 2 * np.pi / n; R = np.cos(t)[:, None] * u + np.sin(t)[:, None] * v; I = []
        for i in range(n): j = (i + 1) % n; I += [i, j, n + j, i, n + j, n + i]
        s.tri(np.r_[a + R * r, b + R * r], I, col, al_)
    def sac(s, c, r, h, col, a=.25, n=14, m=9): # plastique gonfle, plisse vers le noeud, ecrase au sol
        P, K, ph = [], [], al.random(6) * 6.28
        for j in range(m + 1):
            v = j / m; y = h * v; l = r * (np.sin(np.pi * min(v * .62 + .3, 1)) ** .7 if v < .82 else .30 - .9 * (v - .82) + (.5 * (v - .93) / .07 * .35 if v > .93 else 0))
            for i in range(n):
                t = 2 * np.pi * i / n; b = 1 + .10 * np.sin(2 * t + ph[0]) + .07 * np.sin(3 * t + ph[1] + 4 * v) + .05 * (-1) ** i * (.4 + v) + al.normal(0, .025)
                P.append((l * b * np.cos(t), y + (.015 * np.sin(5 * t + ph[2]) if v > .1 else 0), l * b * np.sin(t))); K.append(np.array(col) * (.72 + .4 * v + al.normal(0, .05)))
        I = []
        for j in range(m):
            for i in range(n): k = (i + 1) % n; A, B, C, D = j * n + i, j * n + k, (j + 1) * n + k, (j + 1) * n + i; I += [A, C, B, A, D, C]
        s.tri(np.array(P) + np.array(c), I, np.clip(K, 0, 1), a)
    def ecrire(s, n):
        P, N, C, I = map(np.concatenate, (s.P, s.N, s.C, s.I)); U = np.zeros((len(P), 2))
        open(G + n + '.bin', 'wb').write(struct.pack('<II', len(P), len(I)) + b''.join(v.astype('<f4').tobytes() for v in (P, N, U, C)) + I.astype('<u4').tobytes()); print(n, len(I) // 3, 'triangles', np.ptp(P, 0).round(2))
m = M(); g = (.30, .31, .32) # portant : deux pieds en T, une barre a 1,62 m
for x in (-.75, .75): m.tube((x, .03, -.25), (x, .03, .25), .014, g); m.tube((x, .03, 0), (x, 1.62, 0), .014, g)
m.tube((-.85, 1.62, 0), (.85, 1.62, 0), .013, g)
for x in np.linspace(-.66, .66, 7): m.tube((x, 1.62, 0), (x, 1.55, 0), .004, g, n=4); m.tube((x, 1.55, 0), (x, 1.50, -.19), .007, (.25, .17, .09), 0, 4); m.tube((x, 1.55, 0), (x, 1.50, .19), .007, (.25, .17, .09), 0, 4)
m.ecrire('d_portant')
NOIR, BLEU, BLANC, VERT, CART = (.030, .031, .035), (.05, .16, .42), (.62, .62, .60), (.08, .30, .16), (.36, .24, .13)
def bouteille(m, x, z, r): c, d = np.cos(r), np.sin(r); m.tube((x, .035, z), (x + .2 * c, .035, z + .2 * d), .034, (.42, .55, .58), .25); m.tube((x + .2 * c, .035, z + .2 * d), (x + .26 * c, .035, z + .26 * d), .014, al.choice([BLEU, VERT]), .25)
for k in range(4): # quatre tas differents, jamais ronds
    m = M(); L = [(NOIR, .27, .50), (BLEU, .20, .36), (BLANC, .16, .30), (NOIR, .22, .42), (VERT, .15, .26)]
    for i in range((4, 2, 1, 0)[k]): c, r, h = L[(i + k) % 5]; m.sac((-.45 + .36 * i + al.normal(0, .05), 0, .08 + .16 * (i % 2)), r, h, c)
    for i in range((1, 2, 1, 1)[k]): t = al.uniform(.22, .42, 3); m.boite((.55 - 1.0 * i, t[1] * .42, .1 + .12 * i), t * (1, .8, 1), np.array(CART) * al.uniform(.8, 1.15), 0, al.random() * 3, True)
    for i in range((3, 2, 3, 2)[k]): bouteille(m, al.uniform(-.9, .9), al.uniform(.25, .7), al.random() * 6.28)
    for i in range((9, 6, 8, 7)[k]): # papiers et sachets a plat, froisses
        x, z, e = al.uniform(-1.1, 1.1), al.uniform(.05, .85), al.uniform(.05, .13); V = [(x + e * np.cos(t) * al.uniform(.6, 1.1), al.uniform(.008, .035), z + e * np.sin(t) * al.uniform(.6, 1.1)) for t in np.arange(6) * 1.047]
        m.tri([(x, .04, z)] + V, [q for j in range(6) for q in (0, 1 + (j + 1) % 6, 1 + j)], [BLANC, BLEU, CART, (.55, .46, .12), NOIR][al.integers(5)], .0)
    m.ecrire('d_ordures%d' % k)
m = M(); B = (.66, .65, .61) # chaise en plastique blanc, assise a 43 cm
for x, z in ((-.2, -.2), (.2, -.2), (-.2, .2), (.2, .2)): m.tube((x * 1.12, 0, z * 1.15), (x, .42, z), .018, B, .25, 5)
m.boite((0, .43, 0), (.44, .03, .44), B, .25)
for x in (-.18, -.09, 0, .09, .18): m.boite((x, .65, -.235), (.055, .42, .018), B, .25)
m.boite((0, .86, -.24), (.44, .06, .025), B, .25)
for x in (-.23, .23): m.boite((x, .63, 0), (.04, .025, .44), B, .25); m.tube((x, .43, .19), (x, .63, .19), .015, B, .25, 5)
m.ecrire('d_chaise')
def pot(m, x, y, z, r, h, c, couv=True, n=16, fond=(.42, .16, .04)):
    t = np.arange(n) * 2 * np.pi / n; pr = [(0, .0), (.82, .0), (1, .18), (1, .92), (1.06, .95), (1.06, 1.0)] + ([(.9, 1.06), (.3, 1.16), (0, 1.17)] if couv else [(.95, 1.0), (.92, .7), (0, .68)]); P = []
    for a, b in pr: P += [(x + r * a * np.cos(k), y + h * b, z + r * a * np.sin(k)) for k in t]
    I = []
    for j in range(len(pr) - 1):
        for i in range(n): k = (i + 1) % n; A, Bq, C, D = j * n + i, j * n + k, (j + 1) * n + k, (j + 1) * n + i; I += [A, C, Bq, A, D, C]
    K = np.full((len(P), 3), c, float)
    if not couv: K[-n * 2:] = fond # le riz, la sauce
    m.tri(P, I, K, .5)
m = M(); BO = (.27, .17, .09); AL = (.50, .50, .49) # cuisine de rue : table nappee, marmites, bols, seau, fourneau
m.boite((0, .73, 0), (1.5, .04, .75), BO); [m.tube((x, 0, z), (x, .72, z), .025, BO, 0, 5) for x in (-.68, .68) for z in (-.3, .3)]
m.boite((0, .757, 0), (1.54, .012, .79), (.45, .06, .05)); m.boite((0, .62, .395), (1.54, .28, .012), (.45, .06, .05))
pot(m, -.45, .765, -.05, .21, .26, AL); pot(m, .05, .765, -.08, .17, .20, AL, False); pot(m, .5, .765, .1, .10, .07, (.05, .20, .42), False); pot(m, .5, .765, -.17, .10, .07, (.55, .50, .08), False); pot(m, .29, .765, .2, .09, .06, (.60, .60, .58), False)
pot(m, 1.05, .22, -.35, .27, .34, (.10, .10, .10)); pot(m, 1.05, 0, -.35, .20, .22, (.16, .07, .04)); pot(m, -1.0, 0, -.2, .15, .32, (.05, .16, .45), False)
m.ecrire('d_cuisine')
# etalages devant les commerces, poses a meme le trottoir
VIF = [(.55, .06, .05), (.05, .17, .50), (.60, .45, .05), (.06, .33, .16), (.58, .57, .54), (.42, .08, .28), (.62, .25, .04), (.06, .06, .08), (.10, .40, .48)]
m = M(); m.boite((0, .60, 0), (1.9, .04, .85), BO); [m.tube((x, 0, z), (x, .59, z), .024, BO, 0, 5) for x in (-.85, .85) for z in (-.35, .35)] # friperie : piles pliees, chaussures en rang
m.boite((0, .626, 0), (1.94, .012, .89), (.10, .20, .42)); m.boite((0, .47, .445), (1.94, .30, .012), (.10, .20, .42))
for i in range(6):
    y = .632
    for k in range(al.integers(3, 8)): h = al.uniform(.022, .035); m.boite((-.78 + .31 * i + al.normal(0, .008), y + h / 2, -.20 + al.normal(0, .01)), (.27, h * .96, .33), np.array(VIF[al.integers(9)]) * al.uniform(.7, 1.15), 0, al.normal(0, .07)); y += h
for i in range(9):
    for e in (-.045, .045): x = -.80 + .20 * i + e; c = np.array(VIF[(i * 4 + 7) % 9]) * .8; m.boite((x, .655, .24), (.075, .05, .23), c, .25, al.normal(0, .08)); m.boite((x, .69, .18), (.07, .045, .10), c, .25)
m.ecrire('d_friperie')
m = M() # bassines, seaux et bouilloires empiles
for i, (x, z, r) in enumerate([(-.70, -.10, .27), (-.05, -.15, .32), (.62, -.10, .25), (-.38, .36, .17), (.28, .38, .19), (.85, .34, .14)]):
    for k in range(al.integers(3, 7)): pot(m, x + al.normal(0, .006), .055 * k, z, r * (1 - .012 * k), .15, VIF[(i * 2 + k) % 6], False, 10, VIF[(i * 2 + k) % 6])
for i in range(4): pot(m, -1.05 + al.normal(0, .02), .24 * i, .15, .135, .25, VIF[i], False, 10, VIF[i])
m.ecrire('d_bassines')
m = M() # cageots et sacs ouverts : oranges, mangues, oignons, bananes
FR = [((.62, .27, .03), .042), ((.50, .36, .05), .052), ((.33, .10, .09), .036), ((.10, .25, .05), .055), ((.60, .08, .04), .034)]
for i in range(6):
    x, z, c, r = -.95 + .66 * (i % 3) + .0, -.20 + .52 * (i // 3), *FR[i % 5]; y = .34 if i < 3 else .0
    if y: m.boite((x, .17, z), (.58, .33, .40), np.array(CART) * .8, 0, 0)
    m.boite((x, y + .11, z), (.58, .22, .42), (.36, .25, .13), 0, 0, True)
    for a in range(6):
        for b in range(4):
            p = (x - .23 + .092 * a + al.normal(0, .006), y + .21 + al.uniform(0, .035) + .03 * np.sin(a) ** 2, z - .14 + .094 * b); q = np.array(c) * al.uniform(.75, 1.2); R = r * al.uniform(.88, 1.1)
            V = [(p[0], p[1] + R, p[2])] + [(p[0] + R * np.cos(t), p[1] + R * .25, p[2] + R * np.sin(t)) for t in np.arange(7) * .8976]; m.tri(V, [q2 for j in range(7) for q2 in (0, 1 + (j + 1) % 7, 1 + j)], np.clip(q, 0, 1), .25)
m.ecrire('d_cageots')
m = M() # valises et rouleaux de tissu debout
for i in range(4): c = np.array(VIF[(i * 3 + 1) % 9]) * .7; h = .46 + .11 * (i % 3); x = -.95 + .40 * i; m.boite((x, .05 + h / 2, 0), (.34, h, .22), c, .25, al.normal(0, .12)); m.tube((x - .09, .05 + h, -.07), (x - .09, .24 + h, -.07), .008, g, .5, 4); m.tube((x + .09, .05 + h, -.07), (x + .09, .24 + h, -.07), .008, g, .5, 4); m.boite((x, .25 + h, -.07), (.22, .025, .03), NOIR, .25)
for i in range(7): x = .58 + .10 * i; m.tube((x, 0, .10 + al.normal(0, .02)), (x + al.normal(0, .03), 1.15 + al.normal(0, .05), -.18), .047, VIF[(i * 2 + 2) % 9], 0, 9)
m.ecrire('d_valises')
