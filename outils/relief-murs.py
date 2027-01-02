# Murs pleins avec une vraie profondeur : poteaux, dalles, soubassement, claustras, fenetres murees, tuyaux, compteurs.
# usage : python -X utf8 outils/relief-murs.py      ecrit modeles/kit/r_*.bin du jeu Godot. Formes courantes a Dakar, pas relevees maison par maison.
import numpy as np, struct
G = 'C:/dev/SahelRush-Windows/SahelRush/modeles/kit/'
L, H = 3.0, 3.1
class M:
    def __init__(s, uv): s.P, s.N, s.U, s.C, s.I, s.uv = [], [], [], [], [], uv
    def face(s, q, c, uv=None, a=1.0): # quatre points dans le sens trigonometrique vu de dehors ; c : teinte ou une par point
        q = np.array(q, float); n = np.cross(q[1] - q[0], q[2] - q[0]); l = np.linalg.norm(n)
        if l < 1e-9: n = np.cross(q[2] - q[0], q[3] - q[0]); l = np.linalg.norm(n)
        n /= l; o = len(s.P); c = np.array(c, float); c = np.tile(c, (4, 1)) if c.ndim == 1 else c
        u0, v0, u1, v1 = uv or s.uv
        for p, k in zip(q, c):
            x, y = (p[0], p[1]) if abs(n[2]) > .5 else (p[2] * 1.0 + 1.5, p[1]) if abs(n[0]) > .5 else (p[0], p[2] + 1.5)
            s.P.append(p); s.N.append(n); s.C.append((*k, a)); s.U.append((u0 + (u1 - u0) * np.clip(x / L, 0, 1), v1 + (v0 - v1) * np.clip(y / H, 0, 1)))
        s.I += [o, o + 1, o + 2, o, o + 2, o + 3]
    def boite(s, x0, x1, y0, y1, z0, z1, c=(1, 1, 1), b=.012, uv=None, a=1.0, bouts=(1, 1, 1, 1)): # bords casses ; bouts : gauche droite bas haut
        g, d, e, h = (x0 + b * bouts[0], x1 - b * bouts[1], y0 + b * bouts[2], y1 - b * bouts[3]); c = np.array(c, float); zi = z1 - b
        f = lambda q, k=1.0: s.face(q, np.minimum(c * k, 1.15), uv, a)
        f([(g, e, z1), (d, e, z1), (d, h, z1), (g, h, z1)])
        if bouts[0]: f([(x0, y0, z0), (x0, y0, zi), (x0, y1, zi), (x0, y1, z0)], .86); f([(x0, y0, zi), (g, e, z1), (g, h, z1), (x0, y1, zi)], 1.1)
        if bouts[1]: f([(x1, y0, zi), (x1, y0, z0), (x1, y1, z0), (x1, y1, zi)], .86); f([(d, e, z1), (x1, y0, zi), (x1, y1, zi), (d, h, z1)], 1.1)
        if bouts[3]: f([(x0, y1, zi), (x1, y1, zi), (x1, y1, z0), (x0, y1, z0)], 1.05); f([(g, h, z1), (d, h, z1), (x1, y1, zi), (x0, y1, zi)], 1.12)
        if bouts[2]: f([(x0, y0, z0), (x1, y0, z0), (x1, y0, zi), (x0, y0, zi)], .55); f([(x0, y0, zi), (x1, y0, zi), (d, e, z1), (g, e, z1)], .75)
    def fond(s, om, trous=(), c=(1, 1, 1), z=0.0, x0=0, x1=L, y0=0, y1=H): # mur decoupe en carreaux ; om(x, y) : ombre de coin peinte
        X = sorted({x0, x1, *[v for v in (.13, .2, .35, .7, 1.5, 2.3, 2.65, 2.8, 2.87) if x0 < v < x1], *[t[k] for t in trous for k in (0, 1)], *[t[0] - .12 for t in trous], *[t[1] + .12 for t in trous]})
        Y = sorted({y0, y1, *[v for v in (.25, .86, .9, 1.02, 1.6, 2.3, 2.6, 2.78, 2.9) if y0 < v < y1], *[t[k] for t in trous for k in (2, 3)], *[t[2] - .3 for t in trous]})
        for a, b in zip(X, X[1:]):
            for e, h in zip(Y, Y[1:]):
                if any(t[0] - 1e-6 <= a and b <= t[1] + 1e-6 and t[2] - 1e-6 <= e and h <= t[3] + 1e-6 for t in trous): continue
                s.face([(a, e, z), (b, e, z), (b, h, z), (a, h, z)], [np.array(c) * om(*p) for p in ((a, e), (b, e), (b, h), (a, h))])
    def ecrire(s, n):
        nv = len(s.P); open(G + n + '.bin', 'wb').write(struct.pack('<II', nv, len(s.I)) + b''.join(np.array(v, '<f4').tobytes() for v in (s.P, s.N, s.U, s.C)) + np.array(s.I, '<u4').tobytes()); print(n, nv, 'points', len(s.I) // 3, 'triangles')
r = lambda v, a, b: float(np.clip((v - a) / (b - a), 0, 1))
def coin(x, y, pg=1, pd=1): # ombre de coin le long des poteaux et sous la dalle
    k = 1.0 - .42 * (1 - r(H - .2 - y, 0, .34)) ** 1.5
    if pg: k *= 1.0 - .26 * (1 - r(x - .13, 0, .2)) ** 1.5
    if pd: k *= 1.0 - .26 * (1 - r(L - .13 - x, 0, .2)) ** 1.5
    return k
ENDUIT, PANNEAU = (.002, .0165, .2865, .3105), (.502, .002, .748, .2485)
TEINTE = np.array([.93, .92, .90]) # le beton de la structure, peint comme le mur mais plus passe
def structure(m, pg=1, pd=1, dalle=1, bas=0):
    if dalle: m.boite(0, L, H - .19, H, 0, .085, TEINTE, .014, bouts=(0, 0, 1, 0))
    if pg: m.boite(0, .13, 0, H - .19, 0, .055, TEINTE, .012, bouts=(0, 1, 0, 0))
    if pd: m.boite(L - .13, L, 0, H - .19, 0, .055, TEINTE, .012, bouts=(1, 0, 0, 0))
    if bas: m.boite(0, L, 0, .87, 0, .07, (.97, .97, .97), .022, bouts=(0, 0, 0, 1))
for suf, uv in (('', ENDUIT), ('_p', PANNEAU)):
    for base in (0, 1):
        b = '_rdc' if base else ''
        m = M(uv); m.fond(coin); structure(m, bas=base); m.ecrire('r_cadre' + b + suf)
        m = M(uv); m.fond(lambda x, y: coin(x, y, 1, 0)); structure(m, pd=0, bas=base); m.ecrire('r_trumeau' + b + suf)
        m = M(uv) # claustra : blocs ajoures, on voit le noir derriere
        t = (1.02, 1.98, 1.78, 2.42); m.fond(coin, [t]); structure(m, bas=base)
        m.face([(t[0], t[2], -.16), (t[1], t[2], -.16), (t[1], t[3], -.16), (t[0], t[3], -.16)], (.07, .065, .06))
        for q, k in (([(t[0], t[2], -.16), (t[0], t[3], -.16), (t[0], t[3], 0), (t[0], t[2], 0)], .5), ([(t[1], t[2], 0), (t[1], t[3], 0), (t[1], t[3], -.16), (t[1], t[2], -.16)], .5), ([(t[0], t[2], 0), (t[1], t[2], 0), (t[1], t[2], -.16), (t[0], t[2], -.16)], .62), ([(t[0], t[3], -.16), (t[1], t[3], -.16), (t[1], t[3], 0), (t[0], t[3], 0)], .3)): m.face(q, (k,) * 3)
        for k in range(7): x = t[0] + k * (t[1] - t[0]) / 6; m.boite(x - .018, x + .018, t[2], t[3], -.13, -.01, (.84, .83, .80), .005, bouts=(1, 1, 0, 0))
        for k in range(5): y = t[2] + k * (t[3] - t[2]) / 4; m.boite(t[0], t[1], y - .018, y + .018, -.13, -.012, (.84, .83, .80), .005, bouts=(0, 0, 1, 1))
        m.boite(t[0] - .09, t[1] + .09, t[2] - .09, t[2] - .02, 0, .075, TEINTE); m.ecrire('r_claustra' + b + suf)
        m = M(uv) # ancienne fenetre bouchee : creux, appui, linteau
        t = (.95, 2.05, 1.0, 2.25); m.fond(coin, [t]); structure(m, bas=base)
        cr = lambda x, y: .88 * (1 - .45 * (1 - r(t[3] - y, 0, .3)) ** 1.4) * (1 - .25 * (1 - r(x - t[0], 0, .14))) * (1 - .25 * (1 - r(t[1] - x, 0, .14)))
        m.fond(cr, x0=t[0], x1=t[1], y0=t[2], y1=t[3], z=-.11, c=(.93, .91, .87))
        for q, k in (([(t[0], t[2], -.11), (t[0], t[3], -.11), (t[0], t[3], 0), (t[0], t[2], 0)], .72), ([(t[1], t[2], 0), (t[1], t[3], 0), (t[1], t[3], -.11), (t[1], t[2], -.11)], .72), ([(t[0], t[2], 0), (t[1], t[2], 0), (t[1], t[2], -.11), (t[0], t[2], -.11)], .95), ([(t[0], t[3], -.11), (t[1], t[3], -.11), (t[1], t[3], 0), (t[0], t[3], 0)], .4)): m.face(q, (k,) * 3)
        m.boite(t[0] - .1, t[1] + .1, t[2] - .09, t[2], 0, .11, TEINTE); m.boite(t[0] - .14, t[1] + .14, t[3] + .02, t[3] + .13, 0, .2, TEINTE); m.ecrire('r_muree' + b + suf)
# pieces a part : une matiere a elles (alpha 0), image unie de la planche
UNI = (.63, .19, .80, .30)
def tube(m, x, z, rr, y0, y1, c, n=8):
    for k in range(n):
        a, b = 2 * np.pi * k / n, 2 * np.pi * (k + 1) / n; p = lambda t, y: (x + rr * np.cos(t), y, z + rr * np.sin(t)); s = .78 + .3 * max(0, np.sin((a + b) / 2))
        m.face([p(b, y0), p(a, y0), p(a, y1), p(b, y1)], np.minimum(np.array(c) * s * 1.9, 1.9), UNI, 0.0)
PVC = (.80, .80, .77); m = M(ENDUIT); tube(m, 2.72, .085, .05, 0, H, PVC)
for y in (.35, 1.9): tube(m, 2.72, .085, .061, y, y + .09, PVC); m.boite(2.63, 2.81, y + .03, y + .055, 0, .1, (.55, .55, .55), .004, UNI, 0.0)
m.ecrire('r_tuyau')
m = M(ENDUIT); m.boite(.42, .80, 1.25, 1.78, 0, .17, (1.25, 1.24, 1.18), .012, UNI, 0.0); m.boite(.47, .75, 1.42, 1.70, .17, .182, (.28, .32, .34), .004, UNI, 0.0) # compteur d electricite et sa gaine
tube(m, .61, .03, .02, 1.78, H, (.34, .34, .35), 6); tube(m, .55, .03, .02, 0, 1.25, (.34, .34, .35), 6); m.ecrire('r_compteur')

for suf, uv in (('', ENDUIT), ('_p', ENDUIT)): m = M(uv); structure(m); m.ecrire('r_ossature' + suf)
# etage en avancee sur la rue : joues, dessous, dessus (le mur avance de S metres)
S = .6
for suf, uv in (('', ENDUIT), ('_p', PANNEAU)):
    m = M(uv); k = lambda y: 1 - .3 * (1 - r(H - y, 0, .4))
    for a, b in ((0, .9), (.9, 2.3), (2.3, 2.7), (2.7, H)): m.face([(0, a, -S), (0, a, 0), (0, b, 0), (0, b, -S)], [np.ones(3) * k(v) * g for v, g in ((a, .72), (a, .97), (b, .97), (b, .72))])
    m.ecrire('r_joue' + suf)
    m = M(uv) # l autre bout, tourne vers +x : un vrai maillage, une copie en miroir serait invisible
    for a, b in ((0, .9), (.9, 2.3), (2.3, 2.7), (2.7, H)): m.face([(L, a, 0), (L, a, -S), (L, b, -S), (L, b, 0)], [np.ones(3) * k(v) * g for v, g in ((a, .97), (a, .72), (b, .72), (b, .97))])
    m.ecrire('r_bout' + suf)
m = M(ENDUIT); m.boite(0, L, -.16, 0, -S, .05, TEINTE * .95, .015); m.ecrire('r_dessous')
m = M(ENDUIT); m.boite(0, L, -.02, .07, -S, .07, TEINTE * .95, .015); m.ecrire('r_dessus')
# cotes du muret de toit quand l etage avance
m = M(ENDUIT); m.face([(0, 0, -S), (0, 0, 0), (0, 1.2, 0), (0, 1.2, -S)], (.9, .9, .9)); m.face([(.15, 0, 0), (.15, 0, -S), (.15, 1.2, -S), (.15, 1.2, 0)], (.8, .8, .8)); m.face([(0, 1.2, 0), (.15, 1.2, 0), (.15, 1.2, -S), (0, 1.2, -S)], (1, 1, 1)); m.ecrire('r_joue_a')
m = M(ENDUIT); m.face([(L, 0, 0), (L, 0, -S), (L, 1.2, -S), (L, 1.2, 0)], (.9, .9, .9)); m.face([(L - .15, 0, -S), (L - .15, 0, 0), (L - .15, 1.2, 0), (L - .15, 1.2, -S)], (.8, .8, .8)); m.face([(L - .15, 1.2, 0), (L, 1.2, 0), (L, 1.2, -S), (L - .15, 1.2, -S)], (1, 1, 1)); m.ecrire('r_bout_a')
# entree marquee : deux marches, colonnes a base et chapiteau, dalle epaisse, garde-corps plein au-dessus (fait terrasse a l etage)
for suf, uv in (('', ENDUIT), ('_p', PANNEAU)):
    m = M(uv); Z = 1.45
    m.boite(.1, 2.9, 0, .15, 0, Z + .30, (.80, .76, .70), .02); m.boite(.1, 2.9, .15, .30, 0, Z + .05, (.86, .82, .76), .02)
    for x in (.35, 2.65):
        m.boite(x - .19, x + .19, .30, .52, Z - .42, Z - .04, (.82,) * 3, .02); m.boite(x - .13, x + .13, .52, 2.62, Z - .36, Z - .10, (1, 1, 1), .03); m.boite(x - .17, x + .17, 2.62, 2.72, Z - .40, Z - .06, (.9,) * 3, .02); m.boite(x - .21, x + .21, 2.72, 2.84, Z - .44, Z - .02, (1, 1, 1), .02)
    m.boite(.05, 2.95, 2.84, 3.06, 0, Z + .05, (.95,) * 3, .02); m.boite(.0, 3.0, 3.06, 3.14, 0, Z + .12, (1.05,) * 3, .02)
    m.boite(.08, 2.92, 3.14, 3.95, Z - .08, Z + .02, (1, 1, 1), .015); m.boite(.08, .18, 3.14, 3.95, 0, Z - .08, (.95,) * 3, .015); m.boite(2.82, 2.92, 3.14, 3.95, 0, Z - .08, (.95,) * 3, .015)
    m.boite(.04, 2.96, 3.95, 4.02, Z - .12, Z + .06, (1.08,) * 3, .015); m.ecrire('r_porche' + suf)
