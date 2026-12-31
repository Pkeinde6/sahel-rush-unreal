# Fabrique une voiture de base (boites et cylindres) pour les essais publics : export/simple_*.glb
import json, math, os, struct
EXP = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "export")
COUL = dict(laque=(.75, .05, .03), verre=(.03, .045, .05), pneu=(.02, .02, .02), metal=(.6, .6, .6), feu=(.9, .9, .8), stop=(.6, .02, .02))
def quad(L, a, b, c, d):
    u, v = [b[i] - a[i] for i in range(3)], [d[i] - a[i] for i in range(3)]
    n = (u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0]); l = math.sqrt(sum(x * x for x in n)) or 1
    for p in (a, b, c, a, c, d): L.append((p, tuple(x / l for x in n)))
def bloc(L, bas, haut): # deux rectangles (x, y, z0, z1) relies
    (x, y, a, b), (X, Y, A, B) = bas, haut
    p = [(-x, y, b), (x, y, b), (x, y, a), (-x, y, a)]; q = [(-X, Y, B), (X, Y, B), (X, Y, A), (-X, Y, A)]
    quad(L, *q); quad(L, *p[::-1])
    for i in range(4): quad(L, p[i], p[(i + 1) % 4], q[(i + 1) % 4], q[i])
def boite(L, x0, x1, y0, y1, z0, z1):
    n = len(L); bloc(L, ((x1 - x0) / 2, y0, z0, z1), ((x1 - x0) / 2, y1, z0, z1)); d = (x0 + x1) / 2
    L[n:] = [((p[0] + d, p[1], p[2]), m) for p, m in L[n:]]
def rond(L, r, e, n=24):
    P = [(math.cos(2 * math.pi * i / n) * r, math.sin(2 * math.pi * i / n) * r) for i in range(n)]
    for i in range(n):
        (y, z), (Y, Z) = P[i], P[(i + 1) % n]
        quad(L, (e, y, z), (-e, y, z), (-e, Y, Z), (e, Y, Z))
        for s in (1, -1):
            T = [(s * e, 0, 0), (s * e, y, z), (s * e, Y, Z)][::s]
            for p in T: L.append((p, (s, 0, 0)))
def ecrire(nom, G):
    b = b""; vues, acc, prim = [], [], []
    for m, L in G.items():
        at = {}
        for cle, V in (("POSITION", [p for p, _ in L]), ("NORMAL", [n for _, n in L]), ("COLOR_0", [COUL[m] + (1,)] * len(L))):
            k = len(V[0]); o = len(b); b += struct.pack("<%df" % (k * len(V)), *[x for v in V for x in v])
            vues.append(dict(buffer=0, byteOffset=o, byteLength=len(b) - o))
            a = dict(bufferView=len(vues) - 1, componentType=5126, count=len(V), type="VEC%d" % k)
            if cle == "POSITION": a.update(min=[min(v[i] for v in V) for i in range(3)], max=[max(v[i] for v in V) for i in range(3)])
            at[cle] = len(acc); acc.append(a)
        prim.append(dict(attributes=at, material=len(prim)))
    j = json.dumps(dict(asset=dict(version="2.0"), scene=0, scenes=[dict(nodes=[0])], nodes=[dict(name=nom, mesh=0)], meshes=[dict(name=nom, primitives=prim)],
        materials=[dict(name=m, pbrMetallicRoughness=dict(baseColorFactor=[1, 1, 1, 1])) for m in G], buffers=[dict(byteLength=len(b))], bufferViews=vues, accessors=acc)).encode()
    j += b" " * (-len(j) % 4)
    open(os.path.join(EXP, "simple_%s.glb" % nom), "wb").write(struct.pack("<4sII", b"glTF", 2, 28 + len(j) + len(b)) + struct.pack("<I4s", len(j), b"JSON") + j + struct.pack("<I4s", len(b), b"BIN\0") + b)
c = {k: [] for k in ("laque", "verre", "feu", "stop")}
bloc(c["laque"], (.93, .22, -2.1, 2.2), (.90, .72, -2.05, 2.0)); bloc(c["verre"], (.80, .72, -1.4, .9), (.60, 1.14, -.7, .1)); bloc(c["laque"], (.61, 1.14, -.72, .12), (.58, 1.18, -.65, .05))
for s in (-.7, .7): boite(c["feu"], s - .15, s + .15, .55, .66, 2.0, 2.16); boite(c["stop"], s - .15, s + .15, .55, .66, -2.12, -2.02)
ecrire("caisse", c)
for i in range(4):
    r = dict(pneu=[], metal=[]); rond(r["pneu"], .36, .12); rond(r["metal"], .22, .13); ecrire("roue_%d" % i, r)
