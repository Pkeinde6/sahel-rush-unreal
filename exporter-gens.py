# Passants (24 poses de marche + 1 debout, un maillage par pose) et vehicules de la circulation, en glb.
# usage : python -X utf8 exporter-gens.py DOSSIER_DES_TENUES   (planches sorties du jeu)
import json, struct, sys, os
import numpy as np
from PIL import Image
J, S = 'C:/dev/SahelRush-Windows/SahelRush/modeles/', 'C:/dev/SahelRush-Unreal/export/'
QUI = dict(male_adult_12=(.5, 2, 0), male_adult_18=(.22, 2, 1), male_adult_15=(.70, 2, 3), male_adult_17=(.45, 2, 0), female_adult_06=(.17, 2, 4), female_party_02=(.2, 1, 6), business_female_01=(.5, 1, 0), wood_male_01=(.48, 2, 2))
BAZIN = [None, (.10, .22, .50), (.62, .34, .07), (.05, .30, .17), (.40, .06, .13), (.30, .16, .38), (.36, .58, .72)]
class Glb:
    def __init__(s): s.b = b''; s.j = dict(asset=dict(version='2.0'), scene=0, scenes=[dict(nodes=[])], nodes=[], meshes=[], materials=[], accessors=[], bufferViews=[], buffers=[{}])
    def acc(s, T, t):
        d = T.tobytes(); s.j['bufferViews'].append(dict(buffer=0, byteOffset=len(s.b), byteLength=len(d))); s.b += d
        a = dict(bufferView=len(s.j['bufferViews']) - 1, componentType=5125 if T.dtype == np.uint32 else 5126, count=T.size // dict(SCALAR=1, VEC2=2, VEC3=3, VEC4=4)[t], type=t)
        if t == 'VEC3': a.update(min=T.reshape(-1, 3).min(0).tolist(), max=T.reshape(-1, 3).max(0).tolist())
        s.j['accessors'].append(a); return len(s.j['accessors']) - 1
    def mat(s, n): s.j['materials'].append(dict(name=n, doubleSided=True)); return len(s.j['materials']) - 1
    def maille(s, n, at, i, m):
        s.j['meshes'].append(dict(name=n, primitives=[dict(attributes=at, indices=i, material=m)])); s.j['nodes'].append(dict(name=n, mesh=len(s.j['meshes']) - 1)); s.j['scenes'][0]['nodes'].append(len(s.j['nodes']) - 1)
    def ecrire(s, f):
        s.b += b'\0' * (-len(s.b) % 4); s.j['buffers'][0]['byteLength'] = len(s.b); t = json.dumps(s.j).encode(); t += b' ' * (-len(t) % 4)
        open(f, 'wb').write(struct.pack('<4sII', b'glTF', 2, 28 + len(t) + len(s.b)) + struct.pack('<I4s', len(t), b'JSON') + t + struct.pack('<I4s', len(s.b), b'BIN\0') + s.b); return (len(s.b) + len(t)) / 1e6
def endroit(V, N, I): # chaque triangle tourne du cote de sa normale
    T = I.reshape(-1, 3).copy(); n = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]]); f = (n * N[T].sum(1)).sum(1) < 0; T[f] = T[f][:, [0, 2, 1]]; return T.reshape(-1).astype(np.uint32), int(f.sum())
os.makedirs(S + 'gens', exist_ok=True); fiche = {}; mo = 0
for q, (clarte, mains, teinte) in QUI.items():
    b = open(J + f'gens/{q}_p.bin', 'rb').read(); o = 4 + struct.unpack_from('<I', b)[0]; j = json.loads(b[4:o]); nv, ni, n = int(j['nv']), int(j['ni']), int(j['n'])
    I = np.frombuffer(b, '<u2', ni, o).astype(np.int64); o += ni * 2 + ni % 2 * 2; U = np.frombuffer(b, '<f4', nv * 2, o).copy(); o += nv * 8
    P = np.frombuffer(b, '<f2', nv * n * 4, o).reshape(n, nv, 4)[:, :, :3].astype(np.float32); o += nv * n * 8
    N = np.frombuffer(b, 'u1', nv * n * 4, o).reshape(n, nv, 4)[:, :, :3].astype(np.float32) / 127.5 - 1; N /= np.linalg.norm(N, axis=2, keepdims=True) + 1e-9
    g = Glb(); T, f = endroit(P[0], N[0], I); ii = g.acc(T, 'SCALAR'); uu = g.acc(U, 'VEC2'); m = g.mat(q)
    for k, r in enumerate(list(range(32, 56)) + [0]): g.maille(f'{q}_{k:02d}', dict(POSITION=g.acc(P[r].copy(), 'VEC3'), NORMAL=g.acc(N[r].copy(), 'VEC3'), TEXCOORD_0=uu), ii, m)
    mo += g.ecrire(S + f'gens/{q}.glb'); fiche[q] = dict(pas=round(float(j['pas'][0]), 3), haut=j['haut'])
    print(q, nv, 'points, pas', fiche[q]['pas'], 'm, bas', round(float(P[32:56, :, 1].min()), 3), 'faces retournees', f, '/', ni // 3)
    im = Image.open(f'{sys.argv[1]}/{q}.png').convert('RGBA'); A = np.asarray(im).astype(np.float32) / 255; a = A[:, :, 3]; c = np.where(A[:, :, :3] <= .04045, A[:, :, :3] / 12.92, ((A[:, :, :3] + .055) / 1.055) ** 2.4)
    if teinte: # la meme teinture que tissu.gdshaderinc
        h, w = a.shape; Y, X = np.mgrid[0:h, 0:w]; mx, my = (X + .5) / w * 2, (Y + .5) / h * 2; st = lambda x, u, v: (lambda t: t * t * (3 - 2 * t))(np.clip((v - x) / (u - x), 0, 1))
        r, v, bl = c[..., 0], c[..., 1], c[..., 2]; M, mi = c.max(2), c.min(2); peau = st(.3, .5, (M - mi) / np.maximum(M, .001)) * (v <= r) * (bl <= v)
        corps = (mx <= 1) & (my <= 1); bout = (np.abs(mx - .5) >= .165) & ((my <= .30) if mains == 1 else (my >= .835))
        t = corps * (1 - bout) * (st(.12, .28, v) if clarte > .6 else 1 - peau if clarte > .4 else 1 - st(0, .1, r - v - .045)); l = np.clip((c @ [.3, .59, .11]) / clarte, 0, 1.5)
        c = c * (1 - t[..., None]) + np.array(BAZIN[teinte]) * (l * .74 * t)[..., None]
    c = np.clip(c * 1.08, 0, 1); c = np.where(c <= .0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - .055); a = a.copy(); a[:a.shape[0] // 2] = 1
    Image.fromarray((np.dstack([c, a]) * 255 + .5).astype(np.uint8)).save(S + f'gens/{q}.png', optimize=True)
json.dump(fiche, open(S + 'gens/fiche.json', 'w'), indent=1); print('passants', round(mo, 1), 'Mo')
for q in ('t_taxi', 't_clando', 't_ndiaga'):
    b = open(J + f'ville/{q}.bin', 'rb').read(); nv, ni = struct.unpack_from('<II', b); F = np.frombuffer(b, '<f4', nv * 12, 8); V, N = F[:nv * 3].copy(), F[nv * 3:nv * 6].copy(); U, C = F[nv * 6:nv * 8].copy(), np.clip(F[nv * 8:], 0, 1).copy()
    T, f = endroit(V.reshape(-1, 3), N.reshape(-1, 3), np.frombuffer(b, '<u4', ni, 8 + nv * 48).astype(np.int64)); g = Glb()
    g.maille(q, dict(POSITION=g.acc(V, 'VEC3'), NORMAL=g.acc(N, 'VEC3'), TEXCOORD_0=g.acc(U, 'VEC2'), COLOR_0=g.acc(C, 'VEC4')), g.acc(T, 'SCALAR'), g.mat(q if os.path.exists(J + f'ville/{q}.png.import') else 'objet'))
    print(q, round(g.ecrire(S + f'objets/{q}.glb'), 1), 'Mo', ni // 3, 'faces')
