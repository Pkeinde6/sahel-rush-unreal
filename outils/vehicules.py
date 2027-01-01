# Vehicules senegalais : car rapide scanne, Ndiaga Ndiaye et bus horaire avec leurs bagages.
# python -I -X utf8 outils/vehicules.py <car.npz allege dans Blender> <car_rapide_senegal.glb>
import io, json, os, struct, subprocess, sys
import numpy as np
from PIL import Image
O = "export/objets/"; BASE = "6a5f67e" # les modeles d avant, pour pouvoir relancer sans empiler

def lire(nom):
    b = subprocess.run(["git", "show", f"{BASE}:{O}{nom}.glb"], capture_output=True, check=True).stdout
    l = struct.unpack("<I", b[12:16])[0]; J = json.loads(b[20:20 + l]); B = b[28 + l:]
    def A(i, t, n):
        a = J["accessors"][i]; w = J["bufferViews"][a["bufferView"]]
        return np.frombuffer(B, t, a["count"] * n, w.get("byteOffset", 0) + a.get("byteOffset", 0)).reshape(-1, n).copy()
    p = J["meshes"][0]["primitives"][0]; q = p["attributes"]
    return [A(q["POSITION"], "<f4", 3), A(q["NORMAL"], "<f4", 3), A(q["TEXCOORD_0"], "<f4", 2), A(q["COLOR_0"], "<f4", 4), A(p["indices"], "<u4", 1).reshape(-1, 3)]

def ecrire(nom, M):
    v, n, u, c, i = M; B = b""; vues = []; acc = []
    for k, (a, t, ty) in enumerate(((v, "<f4", "VEC3"), (n, "<f4", "VEC3"), (u, "<f4", "VEC2"), (c, "<f4", "VEC4"), (i.reshape(-1), "<u4", "SCALAR"))):
        d = np.ascontiguousarray(a, t).tobytes(); vues.append(dict(buffer=0, byteOffset=len(B), byteLength=len(d), target=34963 if k == 4 else 34962)); B += d
        x = dict(bufferView=k, componentType=5125 if k == 4 else 5126, count=a.size if k == 4 else len(a), type=ty)
        if k == 0: x.update(min=[float(q) for q in v.min(0)], max=[float(q) for q in v.max(0)])
        acc.append(x)
    J = dict(asset=dict(version="2.0"), scene=0, scenes=[dict(nodes=[0])], nodes=[dict(name=nom, mesh=0)], materials=[dict(name=nom if os.path.exists(f"{O}{nom}.png") else "objet", doubleSided=True)], accessors=acc, bufferViews=vues, buffers=[dict(byteLength=len(B))],
        meshes=[dict(name=nom, primitives=[dict(attributes=dict(POSITION=0, NORMAL=1, TEXCOORD_0=2, COLOR_0=3), indices=4, material=0)])])
    j = json.dumps(J, separators=(",", ":")).encode(); j += b" " * (-len(j) % 4); B += b"\0" * (-len(B) % 4)
    open(f"{O}{nom}.glb", "wb").write(struct.pack("<III", 0x46546C67, 2, 28 + len(j) + len(B)) + struct.pack("<II", len(j), 0x4E4F534A) + j + struct.pack("<II", len(B), 0x004E4942) + B)
    print(nom, (v.max(0) - v.min(0)).round(2), len(i), "triangles")

def coller(P):
    d = 0; I = []
    for q in P: I.append(q[4] + d); d += len(q[0])
    return [np.concatenate([q[k] for q in P]) for k in range(4)] + [np.concatenate(I)]

def grille(X, Y, Z, c, a=0.0, blanc=(0, 0), ferme=False): # surface : trois tableaux (h, l) ; c : couleur ou (h, l, 3)
    P = np.stack([X, Y, Z], -1); h, l = X.shape
    du = np.gradient(P, axis=1); dv = np.gradient(P, axis=0); n = np.cross(dv, du); n /= np.maximum(np.linalg.norm(n, axis=-1, keepdims=True), 1e-9)
    i = np.arange(h * l).reshape(h, l); A, B, C, D = i[:-1, :-1], i[:-1, 1:], i[1:, :-1], i[1:, 1:]
    T = np.concatenate([np.stack([A, C, B], -1).reshape(-1, 3), np.stack([B, C, D], -1).reshape(-1, 3)])
    col = np.ones((h * l, 4)); col[:, :3] = np.broadcast_to(np.asarray(c, float), (h, l, 3)).reshape(-1, 3); col[:, 3] = a
    return [P.reshape(-1, 3), n.reshape(-1, 3), np.tile(np.array(blanc, float), (h * l, 1)), col, T]

def sac(R, x, y, z, r, c, cap=0., mou=.12, carre=2.6, blanc=(0, 0)): # ballot, valise ou bidon : boule plus ou moins carree
    a, b = np.meshgrid(np.linspace(0, 2 * np.pi, 15), np.linspace(-np.pi / 2, np.pi / 2, 9)); e = 2 / carre
    f = lambda t: np.sign(t) * abs(t) ** e
    X, Y, Z = f(np.cos(b)) * f(np.cos(a)), f(np.sin(b)), f(np.cos(b)) * f(np.sin(a)); p = R.random(6) * 6
    k = 1 + mou * (np.sin(3 * X + p[0]) * np.cos(2.5 * Z + p[1]) + .5 * np.sin(5 * Y + p[2] + 3 * X)) * np.cos(b)
    X, Y, Z = X * r[0] * k, Y * r[1] * k, Z * r[2] * k; s, q = np.sin(cap), np.cos(cap)
    return grille(x + X * q + Z * s, y + Y, z - X * s + Z * q, np.array(c) * (.8 + .25 * (Y[..., None] / r[1] * .5 + .5)), blanc=blanc)

def tube(P, r, c, a=0., blanc=(0, 0)):
    P = np.array(P, float); t = np.gradient(P, axis=0); t /= np.maximum(np.linalg.norm(t, axis=1, keepdims=True), 1e-9)
    w = np.where(abs(t[:, 1:2]) > .9, [[1., 0, 0]], [[0, 1., 0]]); g = np.cross(t, w); g /= np.linalg.norm(g, axis=1, keepdims=True); h = np.cross(g, t)
    k = np.linspace(0, 2 * np.pi, 6)[None, :, None]; Q = P[:, None] + r * (np.cos(k) * g[:, None] + np.sin(k) * h[:, None])
    return grille(Q[..., 0], Q[..., 1], Q[..., 2], c, a, blanc)

TISSUS = [(.45, .10, .07), (.07, .16, .33), (.52, .36, .10), (.10, .26, .14), (.35, .30, .24), (.06, .06, .07), (.40, .16, .28), (.55, .50, .42)]
def ballots(R, x, z0, z1, y, n, blanc=(0, 0)):
    P = []
    for k in range(n):
        r = R.uniform([.18, .13, .2], [.34, .24, .38]); z = z0 + (z1 - z0) * (k + .5) / n + R.uniform(-.08, .08)
        P.append(sac(R, R.uniform(-1, 1) * max(x - r[0], .02), y + r[1] * .92, z, r, TISSUS[R.integers(len(TISSUS))], R.uniform(0, 3), .12, R.choice([2.2, 3., 5.]), blanc))
    for _ in range(max(1, n // 5)): # bidons jaunes
        P.append(sac(R, R.uniform(-.7, .7) * x, y + .17, R.uniform(z0, z1), (.13, .18, .09), (.62, .42, .03), R.uniform(0, 3), .02, 7., blanc))
    return P

def bache(R, x, z0, z1, y, h, c, blanc=(0, 0)): # grande bache nouee par des cordes, bombee par les ballots
    nx, nz = 23, int((z1 - z0) * 9); b = R.uniform([-.6, .1, .25, .35], [.6, .9, .5, .6], (11, 4))
    def haut(u, w):
        H = .55 + sum(.16 * k[2] * 2 * np.exp(-((u - k[0]) / k[3]) ** 2 - ((w - k[1]) * (z1 - z0) / .7) ** 2) for k in b)
        bord = np.clip((1 - abs(u)) * 3.2, 0, 1) ** .55 * np.clip(np.minimum(w, 1 - w) * (z1 - z0) * 1.9, 0, 1) ** .6
        serre = 1 - .13 * np.exp(-((((w * (z1 - z0)) % .85) - .42) / .07) ** 2)
        return h * H * bord * serre + .018 * np.sin(u * 17 + w * 29) * bord + .012 * np.sin(w * (z1 - z0) * 19 + 3 * u) * bord
    u, w = np.meshgrid(np.linspace(-1, 1, nx), np.linspace(0, 1, nz)); H = haut(u, w); t = .82 + .5 * H[..., None] / h + .07 * np.sin(u * 31 + w * 47)[..., None]
    P = [grille(x * u, y + H, z0 + (z1 - z0) * w, np.array(c) * t, blanc=blanc)]
    k = np.linspace(-1, 1, 21)
    for z in np.arange(.42, z1 - z0, .85):
        q = np.full(21, z / (z1 - z0)); P.append(tube(np.stack([x * 1.01 * k, y + haut(k, q) + .012, z0 + q * (z1 - z0)], 1), .011, (.55, .50, .40), blanc=blanc))
    for s in (-1, 1): # filet en biais
        q = np.linspace(.04, .96, 41); g = s * .75 * np.sin(q * (z1 - z0) * 1.8); P.append(tube(np.stack([x * g, y + haut(g, q) + .014, z0 + q * (z1 - z0)], 1), .009, (.5, .47, .4), blanc=blanc))
    return P

def galerie(x, z0, z1, y, h, c, blanc=(0, 0)):
    P = []; L = lambda a, b: np.linspace(a, b, 3)
    for k in (0, .5, 1):
        q = [(-x, z0), (x, z0), (x, z1), (-x, z1), (-x, z0)]
        for (a, b), (d, e) in zip(q, q[1:]): P.append(tube(np.stack([L(a, d), np.full(3, y + h * k), L(b, e)], 1), .018, c, .5, blanc))
    for z in np.linspace(z0, z1, int((z1 - z0) / .7) + 1):
        for s in (-x, x): P.append(tube(np.stack([np.full(3, s), L(y - .1, y + h), np.full(3, z)], 1), .016, c, .5, blanc))
        P.append(tube(np.stack([L(-x, x), np.full(3, y), np.full(3, z)], 1), .016, c, .5, blanc))
    return P

R = np.random.default_rng(221)
# ---- car rapide scanne : avant vers +z, 5,10 m de long
z = np.load(sys.argv[1]); k = 5.10 / 1.9053; v = z["v"][:, [1, 2, 0]] * [-k * .94, k, -k]; n = z["n"][:, [1, 2, 0]] * [-1, 1, -1]; u = z["u"].copy(); u[:, 1] = 1 - u[:, 1]
v -= [(v[:, 0].min() + v[:, 0].max()) / 2, v[:, 1].min(), (v[:, 2].min() + v[:, 2].max()) / 2]
T = np.round(np.hstack([v * 2000, n * 40, u * 4096])).astype(int); _, a, i = np.unique(T, axis=0, return_index=True, return_inverse=True)
b = open(sys.argv[2], "rb").read(); l = struct.unpack("<I", b[12:16])[0]; J = json.loads(b[20:20 + l]); w = J["bufferViews"][J["images"][J["textures"][J["materials"][0]["pbrMetallicRoughness"]["baseColorTexture"]["index"]]["source"]]["bufferView"]]
im = Image.open(io.BytesIO(b[28 + l + w.get("byteOffset", 0):][:w["byteLength"]])).convert("RGB")
x = np.asarray(im).copy(); x[-6:, -6:] = 255; blanc = (1 - 2 / x.shape[1], 1 - 2 / x.shape[0]) # petit coin blanc : les bagages gardent leur couleur
Image.fromarray(x).save(O + "carrapide2.png", optimize=True)
car = [v[a], n[a], u[a], np.ones((len(a), 4)) * [1, 1, 1, 1], i.reshape(-1, 3)]
g = v[v[:, 1] > v[:, 1].max() - .1]; y = v[:, 1].max() - .28; print("galerie du car", g.min(0).round(2), g.max(0).round(2))
ecrire("carrapide2", coller([car] + ballots(R, abs(g[:, 0]).max() - .08, g[:, 2].min() + .3, g[:, 2].max() - .7, y, 5, blanc)))
# ---- Ndiaga Ndiaye : un peu trop large avant, et le toit vide
N = lire("t_ndiaga"); N[0][:, 0] *= .91
ecrire("t_ndiaga", coller([N] + bache(R, .80, -2.3, .75, 2.66, .62, (.045, .13, .36)) + ballots(R, .74, .95, 1.75, 2.66, 3)))
# ---- bus Tata a sa vraie taille, puis bus horaire : blanc et bleu, galerie, bache et echelle
B = lire("t_tata"); B[0] *= [1.20, 1.17, 1.0]; ecrire("t_tata", B)
Image.new("RGBA", (8, 8), (255, 255, 255, 255)).save(O + "t_horaire.png")
H = [q.copy() for q in B]; H[0][:, 2] *= 1.17; c = H[3]; p = H[0]; peint = (c[:, 3] > .95) & (c[:, :3].min(1) > .25)
c[peint, :3] = [.80, .80, .76]; c[peint & (p[:, 1] < 1.02), :3] = [.04, .12, .33]; c[peint & (abs(p[:, 1] - 1.16) < .09), :3] = [.70, .42, .04]
y = np.percentile(p[p[:, 1] > 2.5][:, 1], 75) + .06; q = (.30, .30, .32)
E = [tube([(s, yy, -4.93) for yy in (.7, 1.8, y + .4)], .02, q, .5) for s in (.35, .75)] + [tube([(xx, yy, -4.93) for xx in (.35, .55, .75)], .014, q, .5) for yy in np.arange(.8, y + .3, .3)]
ecrire("t_horaire", coller([H] + galerie(.98, -4.6, 3.1, y, .34, q) + bache(R, .96, -4.3, 1.4, y + .03, .95, (.045, .13, .36)) + ballots(R, .88, 1.6, 2.9, y + .03, 6) + E))
