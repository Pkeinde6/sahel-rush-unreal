# Objets vus sur les vraies photos du Plateau (Panoramax, 2023 et 2026) : racines qui soulevent le pave, kiosque vert, abri du terminus Leclerc.
# usage : python fabriquer-zone.py modeles | poser
import json, math, random, struct, sys
import numpy as np
E = 'export/'
class Forme:
    def __init__(s): s.P, s.N, s.C, s.I = [], [], [], []
    def face(s, L, c): # polygone plan, sommets dans l ordre
        L = [np.array(p, float) for p in L]; n = np.cross(L[1] - L[0], L[2] - L[0]); n = n / (np.linalg.norm(n) or 1); b = len(s.P)
        for p in L: s.P.append(p); s.N.append(n); s.C.append((*c, 0))
        for k in range(1, len(L) - 1): s.I += [b, b + k, b + k + 1]
    def boite(s, a, b, c, tourne=None):
        x0, y0, z0 = a; x1, y1, z1 = b; S = [(x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0), (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)]
        if tourne is not None: S = [tourne(np.array(p, float)) for p in S]
        for f in ((0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (3, 7, 6, 2), (0, 4, 7, 3), (1, 2, 6, 5)): s.face([S[k] for k in f], c)
    def tube(s, L, c, n=7): # L : (point, rayon)
        b = len(s.P)
        for i, (p, r) in enumerate(L):
            d = np.array(L[min(i + 1, len(L) - 1)][0]) - np.array(L[max(i - 1, 0)][0]); d = d / (np.linalg.norm(d) or 1); u = np.cross(d, [0, 1, 0]) if abs(d[1]) < .95 else np.array([1., 0, 0]); u = u / np.linalg.norm(u); v = np.cross(u, d)
            for k in range(n + 1): a = k / n * 2 * math.pi; q = u * math.cos(a) + v * math.sin(a); s.P.append(np.array(p) + q * r); s.N.append(q); s.C.append((*c, 0))
        for i in range(len(L) - 1):
            for k in range(n): q = b + i * (n + 1) + k; s.I += [q, q + n + 1, q + 1, q + 1, q + n + 1, q + n + 2]
    def ecrire(s, nom):
        F = lambda a: np.array(a, np.float32); A = [F(s.P), F(s.N), np.zeros((len(s.P), 2), np.float32), F(s.C), np.array(s.I, np.uint32)]; b, V, K = b'', [], []
        for k, a in enumerate(A):
            V.append({'buffer': 0, 'byteOffset': len(b), 'byteLength': a.nbytes, 'target': 34963 if k == 4 else 34962}); K.append({'bufferView': k, 'componentType': 5125 if k == 4 else 5126, 'count': len(a), 'type': ('VEC3', 'VEC3', 'VEC2', 'VEC4', 'SCALAR')[k]}); b += a.tobytes()
        K[0]['min'], K[0]['max'] = A[0].min(0).tolist(), A[0].max(0).tolist()
        j = {'asset': {'version': '2.0', 'generator': 'Sahel Rush'}, 'scene': 0, 'scenes': [{'nodes': [0]}], 'nodes': [{'name': nom, 'mesh': 0}], 'meshes': [{'name': nom, 'primitives': [{'attributes': {'POSITION': 0, 'NORMAL': 1, 'TEXCOORD_0': 2, 'COLOR_0': 3}, 'indices': 4, 'material': 0}]}], 'materials': [{'name': 'objet', 'doubleSided': True}], 'accessors': K, 'bufferViews': V, 'buffers': [{'byteLength': len(b)}]}
        t = json.dumps(j, separators=(',', ':')).encode(); t += b' ' * (-len(t) % 4); open(E + f'objets/{nom}.glb', 'wb').write(struct.pack('<4sII', b'glTF', 2, 28 + len(t) + len(b)) + struct.pack('<I4s', len(t), b'JSON') + t + struct.pack('<I4s', len(b), b'BIN\0') + b); print(nom, len(s.I) // 3, 'triangles', A[0].min(0).round(2), A[0].max(0).round(2))
def racines(nom, g):
    R = random.Random(g); f = Forme(); bois = (.20, .155, .115); terre = (.17, .125, .085); dirs = []
    # terre mise a nu, bord irregulier
    n = 22; B = [(math.cos(k / n * 6.2832) * R.uniform(.62, .95), .012, math.sin(k / n * 6.2832) * R.uniform(.62, .95)) for k in range(n)]
    for k in range(n): f.face([(0, .05, 0), B[(k + 1) % n], B[k]], terre)
    for k in range(R.randint(6, 7)): # racines qui courent, plongent et ressortent
        a = k * 6.2832 / 6.5 + R.uniform(-.3, .3); l = R.uniform(1.1, 2.3); r0 = R.uniform(.055, .10); L = []; x = z = 0.0; x, z = math.cos(a) * .2, math.sin(a) * .2; dirs.append((a, l))
        for i in range(11):
            t = i / 10; L.append(((x, .05 * (1 - t) + .035 * math.sin(t * 9 + k) * (1 - t * .5) + .012, z), r0 * (1 - .78 * t))); a += R.uniform(-.2, .2); x += math.cos(a) * l / 10; z += math.sin(a) * l / 10
        f.tube(L, tuple(c * R.uniform(.85, 1.15) for c in bois))
    for gx in range(-4, 5): # paves de 40 cm : les plus proches manquent, ensuite souleves et fendus
        for gz in range(-4, 5):
            cx, cz = gx * .42 + R.uniform(-.02, .02), gz * .42 + R.uniform(-.02, .02); d = math.hypot(cx, cz)
            if d < .68 or d > 1.72 or R.random() < .30 * (1.9 - d): continue
            an = math.atan2(cz, cx); pres = max([0] + [1 - abs((an - q + math.pi) % 6.2832 - math.pi) / .55 for q, l in dirs if l > d - .2]); leve = max(0, pres) * (1.9 - d) * .10
            if leve < .012 and R.random() < .55: continue
            inc = min(.38, leve * 3.2) * R.uniform(.6, 1.2); ax = np.array([-math.sin(an), 0, math.cos(an)]); y0 = R.uniform(-.25, .25) * (leve > .02); c = R.uniform(.20, .30)
            def tour(p, cx=cx, cz=cz, inc=inc, ax=ax, y0=y0, leve=leve):
                q = np.array([p[0] * math.cos(y0) + p[2] * math.sin(y0), p[1], -p[0] * math.sin(y0) + p[2] * math.cos(y0)]); q = q * math.cos(inc) + np.cross(ax, q) * math.sin(inc) + ax * np.dot(ax, q) * (1 - math.cos(inc)); return q + np.array([cx, leve * .6 - .022, cz])
            if R.random() < .4: m = R.uniform(-.06, .06); M = [((-.19, 0, -.19), (m - .008, .045, .19)), ((m + .008, 0, -.19), (.19, .045, .19))] # fendu en deux
            else: M = [((-.19, 0, -.19), (.19, .045, .19))]
            for a_, b_ in M: f.boite(a_, b_, (c, c * .96, c * .89), tour)
    f.ecrire(nom)
def kiosque(): # kiosque vert et blanc des photos : 2 m sur 1,5 m, sans marque
    f = Forme(); V, V2, B, G = (.03, .30, .06), (.02, .17, .04), (.66, .66, .62), (.30, .29, .27)
    f.boite((-1.1, 0, -.85), (1.1, .12, .85), G); f.boite((-1, .12, -.75), (1, 1.02, .75), B); f.boite((-1.01, .12, .74), (.35, 1.0, .765), V)
    for x in (-1, .9): f.boite((x, 1.02, .65), (x + .1, 2.25, .75), B)
    f.boite((-1, 1.02, -.75), (1, 2.25, -.68), B); f.boite((-1, 1.02, -.75), (-.94, 2.25, .75), B); f.boite((.94, 1.02, -.75), (1, 2.25, .75), B); f.boite((-1.06, 1.02, .62), (1.06, 1.08, .98), V2)
    for k in range(9): f.boite((-.88 + k * .22, 1.08, .69), (-.865 + k * .22, 2.25, .705), (.05, .05, .05))
    f.boite((-.94, 1.08, -.68), (.94, 2.2, -.66), (.06, .06, .055)); f.boite((-.8, 1.35, -.66), (.8, 1.38, -.35), B); f.boite((-1.2, 2.25, -.95), (1.2, 2.62, 1.0), V); f.boite((-.95, 2.32, 1.0), (.95, 2.55, 1.012), B)
    f.face([(-1.0, 2.25, 1.0), (1.0, 2.25, 1.0), (1.0, 1.98, 1.75), (-1.0, 1.98, 1.75)], V2); f.ecrire('kiosque')
def abri(): # abri du terminus : 15 m, auvent vert d eau arrondi, bord jaune, poteaux gris, bancs
    f = Forme(); E_, J, G, M = (.10, .47, .36), (.66, .48, .03), (.36, .35, .33), (.16, .42, .47); L = 7.4 # 14,8 m : emprise OpenStreetMap
    for k in range(8): # courbe de l auvent, de l avant vers le haut
        a, b = k / 8, (k + 1) / 8; p = lambda t: (2.6 - 1.1 * math.sin(t * 1.5708), 2.75 + 1.05 * (1 - math.cos(t * 1.5708))); (z0, y0), (z1, y1) = (p(a)[0] + 1.1, p(a)[1]), (p(b)[0] + 1.1, p(b)[1])
        for i in range(8): x0, x1 = -L + i * L / 4, -L + i * L / 4 + L / 4 - .015; f.face([(x0, y0, z0 + (y0 - 2.75) * 1.2), (x1, y0, z0 + (y0 - 2.75) * 1.2), (x1, y1, z1 + (y1 - 2.75) * 1.2), (x0, y1, z1 + (y1 - 2.75) * 1.2)], tuple(c * (1 if i % 3 else .93) for c in E_))
    f.tube([((-L, 3.95, 3.86), .24), ((L, 3.95, 3.86), .24)], J, 12); f.boite((-L, 3.7, -2.6), (L, 3.82, 3.8), (.24, .23, .21))
    for x in (-7, -3.5, 0, 3.5, 7):
        for z in (2.3, -.4): f.boite((x - .11, 0, z - .11), (x + .11, 3.72, z + .11), G)
    f.boite((-L, 0, -2.8), (L, .16, 3.1), (.30, .285, .26)); f.boite((-L, .16, -2.8), (L, 3.7, -2.55), M); f.boite((-L, .16, -2.56), (L, 1.0, -2.53), (.05, .09, .15)); f.boite((-4, 2.7, -2.54), (3, 3.25, -2.40), (.45, .04, .03))
    for x in (-6.4, -1.4, 3.6): f.boite((x, .55, -2.1), (x + 2.6, .62, -1.65), (.30, .27, .23)); f.boite((x + .2, .16, -2.0), (x + .35, .55, -1.75), G); f.boite((x + 2.2, .16, -2.0), (x + 2.35, .55, -1.75), G); f.boite((x + .4, 1.2, -2.55), (x + 1.4, 2.3, -2.52), (.05, .055, .06))
    f.ecrire('abri_terminus')
def station(L, l): # station-service : auvent aux mesures d OpenStreetMap, 4,7 m sous plafond, sans marque
    f = Forme(); B, R_, G, N = (.70, .70, .68), (.50, .03, .025), (.34, .33, .31), (.03, .03, .035); x, z = L / 2, l / 2
    f.boite((-x, 4.7, -z), (x, 5.6, z), B)
    for a, b in (((-x - .03, 4.85, z), (x + .03, 5.15, z + .03)), ((-x - .03, 4.85, -z - .03), (x + .03, 5.15, -z)), ((x, 4.85, -z), (x + .03, 5.15, z)), ((-x - .03, 4.85, -z), (-x, 5.15, z))): f.boite(a, b, R_)
    for i in range(-2, 3):
        for k in range(-1, 2): f.boite((i * L / 5.5 - .5, 4.68, k * l / 3.4 - .2), (i * L / 5.5 + .5, 4.7, k * l / 3.4 + .2), (.9, .9, .86)) # plafonniers
    for k in (-1, 1):
        zi = k * l * .22; f.boite((-L * .36, 0, zi - .55), (L * .36, .17, zi + .55), G)
        for q in (-1, 1): f.boite((q * L * .30 - .19, .17, zi - .19), (q * L * .30 + .19, 4.7, zi + .19), B); f.boite((q * L * .30 - .2, .17, zi - .2), (q * L * .30 + .2, 1.1, zi + .2), R_)
        for px in (-L * .13, L * .13): # pompes : 1 m sur 0,5 m, 1,75 m de haut
            f.boite((px - .5, .17, zi - .25), (px + .5, 1.92, zi + .25), B); f.boite((px - .5, 1.5, zi - .255), (px + .5, 1.92, zi + .255), R_)
            for s_ in (-1, 1): f.boite((px - .32, 1.12, zi + s_ * .255 - .006), (px + .32, 1.42, zi + s_ * .255 + .006), N)
            for s_ in (-1, 1): f.boite((px + s_ * .5 - .05, .75, zi - .09), (px + s_ * .5 + .05, 1.25, zi + .09), N); f.tube([((px + s_ * .54, .8, zi), .018), ((px + s_ * .72, .4, zi + .05), .018), ((px + s_ * .60, .32, zi + .1), .018), ((px + s_ * .52, 1.7, zi + .1), .018)], N, 5)
    f.ecrire('station')
def glb(nom):
    b = open(nom, 'rb').read(); k = struct.unpack('<I', b[12:16])[0]; j = json.loads(b[20:20 + k]); d = bytearray(b[28 + k:]); return j, d
def vue(j, d, i, w):
    a = j['accessors'][i]; v = j['bufferViews'][a['bufferView']]; t = {5126: '<f4', 5125: '<u4', 5123: '<u2'}[a['componentType']]
    return np.frombuffer(d, t, a['count'] * w, v.get('byteOffset', 0) + a.get('byteOffset', 0)).reshape(-1, w)
def sauver(nom, j, d):
    t = json.dumps(j, separators=(',', ':'), ensure_ascii=False).encode(); t += b' ' * (-len(t) % 4); open(nom, 'wb').write(struct.pack('<4sII', b'glTF', 2, 28 + len(t) + len(d)) + struct.pack('<I4s', len(t), b'JSON') + t + struct.pack('<I4s', len(d), b'BIN\0') + bytes(d))
def boite_de(x, z, a, dx, dz): # point dans un rectangle tourne
    c, s = math.cos(a), math.sin(a); return lambda X, Z: (abs((X - x) * c - (Z - z) * s) < dx) & (abs((X - x) * s + (Z - z) * c) < dz)
def ajouter_angles(j, d): # arete de mur : enduit arrondi, irregulier, ecorne
    G = {m['name']: m for m in j['meshes']}; Y = vue(j, bytes(d), G['mur_plein']['primitives'][0]['attributes']['TEXCOORD_0'], 2); a, b = Y.min(0), Y.max(0); base = G['mur_plein']['primitives'][0]
    for n in range(3):
        # coin d enduit a 90 degres : murs en z <= 0 (face +z) et x <= 0 (face +x). Arete ronde et irreguliere ; la ou l enduit est tombe, alpha 0 : ciment nu
        R = np.random.default_rng(40 + n); P, N, U, C, I = [], [], [], [], []; ny = 72; D_ = (.17, .125, .09, .062, .04, .022)
        def doux(pas): # bruit lisse le long de la hauteur
            return np.interp(np.arange(ny + 1), np.arange(0, ny + pas, pas), R.uniform(0, 1, len(np.arange(0, ny + pas, pas))))
        h_ = np.linspace(0, 3.1, ny + 1); large = []
        trous = [(R.uniform(0, .5), R.uniform(.25, .5))] + [(R.uniform(.6, 3), R.uniform(.05, .28)) for _ in range(3)]
        for c_ in range(2):
            w = .012 * doux(3) + .020 * (doux(7) > .62)
            for c, l in trous: w = np.maximum(w, np.sqrt(np.maximum(0, 1 - ((h_ - c) / l) ** 2)) * R.uniform(.06, .17) * (.55 + .6 * doux(2)))
            large.append(w)
        b_ = .006 + .011 * doux(5) + .004 * doux(1); nk = 2 * len(D_) + 4
        for y in range(ny + 1):
            casse = max(large[0][y], large[1][y]) > .03; bb = b_[y] * (.45 if casse else 1); r_ = .030; L = []
            bosse = lambda d: bb * math.exp(-d / .045) + .003
            for e_ in D_: L.append((-e_ - .02, bosse(e_), 0, 1, e_, 0))
            for t in np.linspace(0, math.pi / 2, 5): L.append((bb + .003 - r_ + r_ * math.sin(t), bb + .003 - r_ + r_ * math.cos(t), math.sin(t), math.cos(t), 0, 0 if t < .8 else 1))
            for e_ in D_[::-1]: L.append((bosse(e_), -e_ - .02, 1, 0, e_, 1))
            for k, (x, z, a_, c_, e_, cote) in enumerate(L):
                nu_ = large[cote][y] > e_ + .008 * R.uniform(-1, 1) and large[cote][y] > .012; bord = nu_ and y < ny and large[cote][min(ny, y + 1)] <= e_
                g = R.uniform(.72, 1.16) * (.62 if bord else 1) if nu_ else R.uniform(.95, 1.0); i_ = .45 if nu_ else .10
                P.append((x, h_[y], z)); q = np.array((a_ + R.uniform(-i_, i_), R.uniform(-i_, i_), c_ + R.uniform(-i_, i_))); N.append(tuple(q / np.linalg.norm(q))); C.append((g, g, g, 0 if nu_ else 1))
                U.append((a[0] + (b[0] - a[0]) * (.12 + (e_ if cote else -e_) / 3), a[1] + (b[1] - a[1]) * h_[y] / 3.1))
        for y in range(ny):
            for k in range(nk): q = y * (nk + 1) + k; I += [q, q + 1, q + nk + 1, q + 1, q + nk + 2, q + nk + 1]
        at = {}
        def mettre(x, typ, cible, ct):
            d.extend(b'\0' * (-len(d) % 4)); j['bufferViews'].append({'buffer': 0, 'byteOffset': len(d), 'byteLength': x.nbytes, 'target': cible}); q = {'bufferView': len(j['bufferViews']) - 1, 'componentType': ct, 'count': len(x), 'type': typ}
            if typ == 'VEC3': q['min'], q['max'] = x.min(0).tolist(), x.max(0).tolist()
            d.extend(x.tobytes()); j['accessors'].append(q); return len(j['accessors']) - 1
        for k, x, t in (('POSITION', P, 'VEC3'), ('NORMAL', N, 'VEC3'), ('TEXCOORD_0', U, 'VEC2'), ('COLOR_0', C, 'VEC4')): at[k] = mettre(np.array(x, np.float32), t, 34962, 5126)
        for k in base['attributes']:
            if k not in at: w = {'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'SCALAR': 1}[j['accessors'][base['attributes'][k]]['type']]; at[k] = mettre(np.zeros((len(P), w), np.float32), j['accessors'][base['attributes'][k]]['type'], 34962, 5126)
        j['meshes'].append({'name': f'angle{n}', 'primitives': [{'attributes': at, 'indices': mettre(np.array(I, np.uint32), 'SCALAR', 34963, 5125), 'material': base['material']}]}); j['nodes'].append({'name': f'angle{n}', 'mesh': len(j['meshes']) - 1}); j['scenes'][0]['nodes'].append(len(j['nodes']) - 1)
    j['buffers'][0]['byteLength'] = len(d)
MURS = ('mur_plein', 'mur_plein_rdc', 'fenetre', 'fenetre_rdc', 'claustra', 'garage', 'entree', 'balcon_fer', 'balcon_claustra', 'balcon_arc', 'car_plein', 'car_plein_rdc', 'car_fenetre', 'car_fenetre_rdc', 'car_balcon', 'car_claustra', 'car_garage', 'mod_plein', 'mod_fenetre', 'mod_baie', 'mod_cadre', 'mod_gris', 'mod_vitrine')
def coins(J, BL): # deux murs qui se touchent avec un angle sortant : on pose une arete usee
    bouts = {}
    for n in MURS:
        L, i = J['facades'].get(n, []), 0
        for b_, q_ in BL.get(n, []):
            for e in L[i:i + q_]:
                l = math.hypot(e[0], e[8]); t = (e[0] / l, e[8] / l); nl = math.hypot(e[2], e[10]); no = (e[2] / nl, e[10] / nl)
                for x, z, s_ in ((e[3], e[11], -1), (e[3] + 3 * e[0], e[11] + 3 * e[8], 1)): bouts.setdefault((b_, round(e[7] * 2)), []).append((x, z, t[0] * s_, t[1] * s_, *no, e[7], e[5], e[12], e[13]))
            i += q_
    S_ = {k: {} for k in range(3)}; n = 0
    for (b_, _), L in bouts.items():
        for i, p in enumerate(L):
            for q in L[:i]:
                if math.hypot(p[0] - q[0], p[1] - q[1]) > .25 or p[4] * q[4] + p[5] * q[5] > .8 or q[4] * p[2] + q[5] * p[3] < .2: continue
                if abs(p[4] * q[4] + p[5] * q[5]) > .2: continue # angle droit seulement
                u, v = (p, q) if p[5] * q[4] - p[4] * q[5] > 0 else (q, p); c1, c2 = u[0] * u[4] + u[1] * u[5], v[0] * v[4] + v[1] * v[5]; D_ = u[4] * v[5] - u[5] * v[4]; x, z = (c1 * v[5] - c2 * u[5]) / D_, (u[4] * c2 - v[4] * c1) / D_ # croisement des deux faces
                S_[n % 3].setdefault(b_, []).append([round(v[4], 5), 0, round(u[4], 5), round(x, 3), 0, p[7], 0, p[6], round(v[5], 5), 0, round(u[5], 5), round(z, 3), p[8], p[9], 0, 1]); n += 1
    for k, B in S_.items(): J['facades'][f'angle{k}'] = [e for b_ in sorted(B) for e in B[b_]]; BL[f'angle{k}'] = [[b_, len(B[b_])] for b_ in sorted(B)]
    print(n, 'angles de murs uses')
def garage(): # mecanicien de rue : bache, sol noir d huile, moteur pose, pneus, bidons, etabli
    R = random.Random(3); f = Forme(); bois, fer = (.20, .14, .09), (.17, .16, .15)
    n = 26; B = [(math.cos(k / n * 6.2832) * R.uniform(2.3, 3.1), .012, math.sin(k / n * 6.2832) * R.uniform(1.7, 2.3)) for k in range(n)]
    for k in range(n): f.face([(0, .02, 0), B[(k + 1) % n], B[k]], (.035, .031, .027))
    for x, z, h in ((-2.5, -1.8, 2.7), (2.5, -1.8, 2.75), (-2.5, 1.8, 2.25), (2.5, 1.8, 2.3)): f.tube([((x, 0, z), .045), ((x + .05, h, z), .035)], bois)
    g = lambda u, v: (-2.7 + 5.4 * u, 2.74 - .46 * v - .30 * math.sin(u * math.pi) * math.sin(v * math.pi) + .03 * math.sin(u * 19), -2.0 + 4 * v)
    for a in range(10):
        for b in range(6): c = (.05, .13, .30) if (a // 2) % 5 else (.30, .28, .22); f.face([g(a / 10, b / 6), g(a / 10, (b + 1) / 6), g((a + 1) / 10, (b + 1) / 6), g((a + 1) / 10, b / 6)], c)
    def pneu(x, y, z, debout, c=(.018, .018, .019)):
        L = [((x + math.cos(t) * .25, y + math.sin(t) * .25, z) if debout else (x + math.cos(t) * .25, y, z + math.sin(t) * .25), .085) for t in np.linspace(0, 2 * math.pi, 15)]; f.tube(L, c, 7)
    for k in range(5): pneu(-2.0 + .03 * (k % 2), .09 + .17 * k, -1.2, False)
    for k in range(3): pneu(-1.3, .09 + .17 * k, -1.35, False)
    pneu(2.25, .34, 2.0, True, (.55, .54, .50)) # pneu peint en blanc, l enseigne du vulcanisateur
    f.boite((.2, .05, -.4), (.95, .5, .1), fer); f.boite((.3, .5, -.32), (.85, .68, .02), (.25, .24, .23)) # moteur au sol
    for k in range(4): f.tube([((.34 + k * .15, .6, .02), .03), ((.34 + k * .15, .45, .2), .03)], (.22, .12, .08), 6)
    f.boite((1.0, .78, -1.9), (2.4, .84, -1.3), bois); [f.boite((x, 0, z), (x + .07, .78, z + .07), bois) for x in (1.02, 2.3) for z in (-1.88, -1.4)]
    for k in range(6): x = 1.1 + k * .2; f.boite((x, .84, -1.7), (x + .12, .84 + R.uniform(.05, .22), -1.5), R.choice([(.3, .05, .03), fer, (.05, .12, .25), (.45, .34, .05)]))
    for x, z, c in ((-.6, -1.5, (.45, .34, .03)), (-.25, -1.6, (.03, .14, .07)), (2.1, .6, (.30, .04, .03))): f.tube([((x, 0, z), .14), ((x, .42, z), .14), ((x, .43, z), .02)], c, 10)
    f.ecrire('garage')
# lieux verifies : (modele, x, z, angle, demi-emprise a vider, demi-zone sans arbres ni buissons, source)
TERMINUS = ('abri_terminus', 1393.0, -194.3, math.pi - .098, (8.0, 3.9), 'photos Panoramax 5850cf85, 93ebe2fa (2026)')
def poser(source, sortie):
    J = json.load(open(source + '/s_avant.json', encoding='utf-8')); V = json.load(open(source + '/vie_avant.json')); O = J['objets']; oter = {k: set(map(int, v)) for k, v in V['oter'].items()}; R = random.Random(5)
    H, (X0, Z0) = V['relief'], V['coin']; sol = lambda x, z: H[round((z - Z0) / 3) * V['nx'] + round((x - X0) / 3)]
    st = next(s for s in json.load(open(source + '/osm/stations.json', encoding='utf-8')) if abs(s['x'] - 928) < 3 and abs(s['z'] + 372.9) < 3); station(*st['toit'])
    vides = []
    def lieu(n, x, z, a, dx, dz): vides.append(boite_de(x, z, a, dx, dz)); O[n] = [[x, max(sol(x + i * 3, z + k * 3) for i in (-1, 0, 1) for k in (-1, 0, 1)) + .02, z, a, 1, 0]]
    lieu(TERMINUS[0], *TERMINUS[1:4], *TERMINUS[4]); lieu('station', st['x'], st['z'], st['cap'], st['toit'][0] / 2 + .6, st['toit'][1] / 2 + .6)
    n = 0 # facades, puis volumes simples, toits, rideaux de verre
    BL = json.load(open(source + '/blocs_avant.json')) # [bloc, nombre] : a tenir a jour avec les facades
    for k, L in J['facades'].items():
        garde = [not any(f(e[3], e[11]) for f in vides) for e in L]; n += garde.count(False); i, B = 0, []
        for b_, q_ in BL[k]: r_ = sum(garde[i:i + q_]); i += q_; B += [[b_, r_]] if r_ else []
        assert i == len(L); BL[k] = B; J['facades'][k] = [e for e, g_ in zip(L, garde) if g_]
    coins(J, BL)
    json.dump(BL, open(sortie + '/blocs_1_-1.json', 'w'), separators=(',', ':'))
    j, d = glb(source + '/s_avant.glb'); d = bytearray(d); m_ = 0
    for m in j['meshes']:
        if m['name'] == 'relief' or m['name'].startswith(('trottoirs', 'marques', 'cables')): continue
        for p in m['primitives']:
            P = vue(j, d, p['attributes']['POSITION'], 3); I = vue(j, d, p['indices'], 1).reshape(-1, 3); c = P[I].mean(1); q = np.zeros(len(c), bool)
            for f in vides: q |= f(c[:, 0], c[:, 2])
            if q.any(): I[q] = I[q][:, :1]; m_ += int(q.sum()) # triangle reduit a un point : la taille du fichier ne bouge pas
    B_ = json.load(open('styles/boutiques.json', encoding='utf-8')); NUM = B_['devantures']; VOIES = json.load(open(source + '/osm/rues_plateau.json', encoding='utf-8')); segs = []
    for v_ in VOIES:
        for (x0, z0), (x1, z1) in zip(v_['pts'], v_['pts'][1:]): segs.append((x0, z0, x1 - x0, z1 - z0, v_['nom']))
    SG = np.array([q[:4] for q in segs]); SL = np.maximum(np.hypot(SG[:, 2], SG[:, 3]), 1e-6)
    def voie(x, z): # rue la plus proche : distance, nom, pied sur l axe
        t = np.clip(((x - SG[:, 0]) * SG[:, 2] + (z - SG[:, 1]) * SG[:, 3]) / SL ** 2, 0, 1); px, pz = SG[:, 0] + t * SG[:, 2], SG[:, 1] + t * SG[:, 3]; q = np.hypot(px - x, pz - z); k = int(q.argmin()); return float(q[k]), segs[k][4], float(px[k]), float(pz[k])
    LI = [q for q in B_['lieux'] if 745 < q[0] < 1559 and -791 < q[1] < 23]; marches = [q for q in LI if q[2] == 'marche']; PM = B_['pres_du_marche']; devant = []
    for m in j['meshes']:
        if not m['name'].startswith('boutiques'): continue
        p = m['primitives'][0]; P = vue(j, d, p['attributes']['POSITION'], 3); U = vue(j, d, p['attributes']['TEXCOORD_0'], 2)
        for i in range(0, len(P) - 3, 4):
            u, v = U[i:i + 4].mean(0)
            if u < 0 or int(v * 4) > 2: continue
            x, y_, z = map(float, P[i:i + 4].mean(0)); _, nom, px, pz = voie(x, z); devant.append([nom, x, z, y_, U, i, int(u * 8), int(v * 4), None])
    vrais = 0
    for q in LI: # le vrai commerce prend la devanture la plus proche, a moins de 25 m
        if q[2] not in NUM: continue
        o = [(math.hypot(e[1] - q[0], e[2] - q[1]), k) for k, e in enumerate(devant) if e[8] is None]; w_ = min(o)
        if w_[0] < 25: devant[w_[1]][8] = NUM[q[2]]; vrais += 1
    rang = {}
    for e in sorted(devant, key=lambda e: (e[0], round(e[1] * .8 + e[2] * .6), e[1], e[3])): # le long de la rue
        if e[8] is None:
            marche = any(math.hypot(e[1] - q[0], e[2] - q[1]) < PM['rayon_m'] for q in marches); cle = (e[0], marche); L = PM['suite'] if marche else B_['rues']['suites'][e[0]]; e[8] = NUM[L[rang.get(cle, 0) % len(L)]]; rang[cle] = rang.get(cle, 0) + 1
        e[4][e[5]:e[5] + 4] += np.array([(e[8] % 8 - e[6]) / 8, (e[8] // 8 - e[7]) / 4], np.float32)
    posees = devant; print(vrais, 'vrais commerces a leur place')
    for m in j['meshes']: # alpha des sommets : hauteur au dessus du sol / 12 m, pour salir le bas des murs eloignes et aveugles
        if not m['name'].startswith(('loin', 'cachees')): continue
        for p in m['primitives']: V_ = vue(j, d, p['attributes']['POSITION'], 3); vue(j, d, p['attributes']['COLOR_0'], 4)[:, 3] = [min(1, max(0, (e[1] - sol(min(1538, max(766, e[0])), min(2, max(-770, e[2])))) / 12)) for e in V_]
    print(len(posees), 'devantures'); sauver(sortie + '/s_1_-1.glb', j, d)
    rue = lambda x, z: (1369 < x < 1448) and abs(z - np.interp(x, (1370, 1412, 1448), (-206, -199, -190))) < 4.2 # Rue des Messageries : chaussee, pas un jardin
    from PIL import Image # masque du sol : rouge terre, vert sable, bleu herbe ; ici la photo montre du goudron
    im = Image.open(source + '/goudron_avant.png'); K = np.array(im); h_, w_ = K.shape[:2]; X, Z = np.meshgrid(765 + (np.arange(w_) + .5) / w_ * 774, -771 + (np.arange(h_) + .5) / h_ * 774); axe = np.interp(X, (1353, 1370, 1412, 1448), (-210, -206, -199, -190)); K[(X > 1353) & (X < 1448) & (abs(Z - axe) < 4.6), :3] = 0; Image.fromarray(K).save(sortie + '/goudron_1_-1.png', optimize=True)
    FIN = ('kiosque', 'station', 'abri_terminus', 'racines0', 'racines1', 'racines2'); o_ = 0
    for k, L in O.items():
        if k in FIN: continue
        for i, e in enumerate(L):
            if any(f(e[0], e[2]) for f in vides) or rue(e[0], e[2]) and not k.startswith(('t_', 'carr', 'poteau', 'lampadaire')): oter.setdefault(k, set()).add(i); o_ += 1
    O['kiosque'] = []
    for x, z in [(q[0], q[1]) for q in LI if q[2] == 'kiosque_vert'] + [(798.7, -250.2), (860.6, -472.5)]: # bord du trottoir, guichet vers la rue
        if not (770 < x < 1534 and -766 < z < -2) or any(math.hypot(x - q[0], z - q[2]) < 12 for q in O['kiosque']): continue
        q, nom, px, pz = voie(x, z)
        if q > 30: continue
        a = math.atan2(px - x, pz - z); goudron = lambda t: K[min(h_ - 1, max(0, int((pz - math.cos(a) * t + 771) / 774 * h_))), min(w_ - 1, max(0, int((px - math.sin(a) * t - 765) / 774 * w_))), 0] < 128; t = next((t for t in np.arange(2, 16, .25) if not goudron(t) and not goudron(t + .75)), 6) + 1.9; x, z = px - math.sin(a) * t, pz - math.cos(a) * t; O['kiosque'].append([round(x, 2), round(max(sol(x + i_, z + k_) for i_ in (-2, 0, 2) for k_ in (-2, 0, 2)) + .03, 2), round(z, 2), round(a, 3), 1, 0])
    for k in FIN[3:]: O[k] = []
    for k in ('neem', 'neem2', 'ficus', 'cailcedrat', 'flamboyant', 'manguier'): # arbres de trottoir : deux sur trois ont souleve le pave
        for i, e in enumerate(O[k]):
            if i in oter.get(k, ()) or e[1] - sol(e[0], e[2]) < .09 or R.random() > .66: continue
            O['racines%d' % R.randrange(3)].append([e[0], e[1], e[2], round(R.uniform(0, 6.28), 3), round(min(1.15, max(.75, e[4] * R.uniform(.85, 1.1))), 3), 0])
    V['oter'] = {k: sorted(v) for k, v in oter.items()}
    json.dump(J, open(sortie + '/s_1_-1.json', 'w', encoding='utf-8'), separators=(',', ':'), ensure_ascii=False); json.dump(V, open(sortie + '/vie_1_-1.json', 'w'), separators=(',', ':'))
    print(n, 'facades otees', m_, 'triangles otes', o_, 'objets otes', {k: len(O[k]) for k in FIN})
    # encadrement des fenetres modernes : il prenait un coin presque noir de l image des murs, les immeubles avaient des carres noirs
    j, d = glb(source + '/kit_avant.glb'); G = {m['name']: m for m in j['meshes']}; mur = lambda m: next(p for p in G[m]['primitives'] if j['materials'][p['material']]['name'] == 'mur1')
    U0 = vue(j, d, mur('mod_plein')['attributes']['TEXCOORD_0'], 2); a, b = U0.min(0), U0.max(0); p = mur('mod_fenetre'); P = vue(j, d, p['attributes']['POSITION'], 3); U = vue(j, d, p['attributes']['TEXCOORD_0'], 2)
    t = (P[:, :2] - P[:, :2].min(0)) / np.ptp(P[:, :2], 0); U[:] = a + t * [1, 1] * (b - a); d = bytearray(d); ajouter_angles(j, d); sauver(sortie + '/kit.glb', j, d)
if sys.argv[1] == 'modeles':
    for k in range(3): racines(f'racines{k}', 7 + k)
    kiosque(); abri(); garage()
else: poser(sys.argv[2], 'export')
