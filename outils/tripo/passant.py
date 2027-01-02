# Un personnage de Tripo prend tous les mouvements d un passant du jeu (336 poses). python passant.py perso.npz CORPS.corps MODELE_p.bin sortie.bin taille_m
# 1. chaque os du modele : sa rotation a chaque pose, retrouvee par ses points ; 2. les memes rotations sur les os de Tripo ; 3. la peau suit
import sys, json, struct, numpy as np
from scipy.spatial import cKDTree
OS = ['Pelvis', 'Spine', 'Spine1', 'Spine2', 'Neck', 'Head']
for c in 'LR': OS += [c + ' Clavicle', c + ' UpperArm', c + ' Forearm', c + ' Hand'] + [f'{c} Finger{d}{e}' for d in range(5) for e in ('', '1')] + [c + ' Thigh', c + ' Calf', c + ' Foot', c + ' Toe0']
def tete(f): b = open(f, 'rb').read(); l = struct.unpack('<I', b[:4])[0]; return json.loads(b[4:4 + l]), b, 4 + l
C, b, o = tete(sys.argv[2]); n = C['nv']; R = []
for w, t in ((3, '<f4'), (3, '<f4'), (2, '<f4'), (4, '<f4'), (4, '<u4')): R.append(np.frombuffer(b, t, n * w, o).reshape(n, w)); o += n * w * 4
V, _, U, pw, po = R; nb = (len(b) - o - C['ni'] * 4) // 64; B = np.frombuffer(b, '<f4', nb * 16, o).reshape(-1, 4, 4); W = np.zeros((n, max(nb, int(po.max()) + 1))); np.add.at(W, (np.arange(n)[:, None], po), pw) # apres les 42 os du corps : ceux du tissu libre, laisses de cote
for c in 'LR': # la main d un bloc avec ses doigts
    h = OS.index(c + ' Hand')
    for k, s in enumerate(OS):
        if s.startswith(c + ' Finger'): W[:, h] += W[:, k]; W[:, k] = 0
J, b, o = tete(sys.argv[3]); nv, ni, np_ = J['nv'], J['ni'], J['n']; o += ni * 2 + ni % 2 * 2; u = np.frombuffer(b, '<f4', nv * 2, o).reshape(nv, 2); o += nv * 8; X = np.frombuffer(b, '<f2', nv * np_ * 4, o).reshape(np_, nv, 4)[:, :, :3].astype(float)
d, k = cKDTree(U).query(u); print('points retrouves', (d < .004).mean().round(3)); Y = V[k].astype(float); w = W[k] * (d < .01)[:, None]
G = {}
for i, s in enumerate(OS):
    m = w[:, i] > .55
    if m.sum() < 8: m = w[:, i] > .3
    if m.sum() < 8: continue
    a = Y[m]; ca = a.mean(0); q = X[:, m]; cq = q.mean(1); K = np.einsum('ni,pnj->pij', a - ca, q - cq[:, None]); S1, S, S2 = np.linalg.svd(K); D = np.tile(np.eye(3), (np_, 1, 1)); D[:, 2, 2] = np.sign(np.linalg.det(np.einsum('pji,pkj->pik', S2, S1)))
    r = np.einsum('pji,pjk,plk->pil', S2, D, S1); G[s] = (r, cq - r @ ca); print(s, int(m.sum()), 'ecart cm', round(100 * np.abs(np.einsum('pij,nj->pni', r, a) + G[s][1][:, None] - q).mean(), 2), end=' | ')
print()
Z = np.load(sys.argv[1]); P = Z['P']; H = float(sys.argv[5]); bas = P[:, 1].min(); ech = H / (P[:, 1].max() - bas); P = (P - [0, bas, 0]) * ech; T = (Z['tete'] - [0, bas, 0]) * ech; nom = list(Z['os']); par = Z['par']
COR = {'Hips': 'Pelvis', 'Spine': 'Spine', 'Spine1': 'Spine1', 'Spine2': 'Spine2', 'Neck': 'Neck', 'Head': 'Head'}
for c, e in (('L', 'Left'), ('R', 'Right')): COR.update({e + 'Shoulder': c + ' Clavicle', e + 'Arm': c + ' UpperArm', e + 'ForeArm': c + ' Forearm', e + 'Hand': c + ' Hand', e + 'UpLeg': c + ' Thigh', e + 'Leg': c + ' Calf', e + 'Foot': c + ' Foot', e + 'ToeBase': c + ' Toe0'})
SUITE = {}
for e in ('Left', 'Right'): SUITE.update({e + 'Shoulder': e + 'Arm', e + 'Arm': e + 'ForeArm', e + 'ForeArm': e + 'Hand', e + 'UpLeg': e + 'Leg', e + 'Leg': e + 'Foot', e + 'Foot': e + 'ToeBase'})
def vers(a, b): # plus petite rotation de a vers b
    a = a / np.linalg.norm(a); b = b / np.linalg.norm(b); v = np.cross(a, b); c = a @ b; K = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]]); return np.eye(3) + K + K @ K / (1 + c)
pos = lambda s: B[OS.index(s), :3, 3].astype(float)
RR = np.zeros((len(nom), np_, 3, 3)); TT = np.zeros((len(nom), np_, 3)); A = {}
jb = lambda p: np.linalg.norm(p[0] - p[1]) + np.linalg.norm(p[1] - p[2]); rap = jb([T[nom.index('Left' + x)] for x in ('UpLeg', 'Leg', 'Foot')]) / jb([pos('L ' + x) for x in ('Thigh', 'Calf', 'Foot')]); print('jambes', round(rap, 3))
for i, s in enumerate(nom):
    p = par[i]; k = COR.get(s)
    if k in G:
        if s.endswith('Foot'): pl = np.array([1, 0, 1]); A[s] = vers((T[nom.index(SUITE[s])] - T[i]) * pl, (pos(COR[SUITE[s]]) - pos(k)) * pl); f = (T[nom.index(SUITE[s])] - T[i]) * pl; f /= np.linalg.norm(f); M0 = G[k][0][0] @ A[s]; A[s] = A[s] @ vers(f, M0.T @ ((M0 @ f) * pl)) # semelle a plat au repos des deux cotes : on tourne sans pencher
        elif s in SUITE: A[s] = vers(T[nom.index(SUITE[s])] - T[i], pos(COR[SUITE[s]]) - pos(k))
        elif s.endswith('Hand'): A[s] = A[s[:-4] + 'ForeArm']
        elif s.endswith('ToeBase'): A[s] = A[s[:-7] + 'Foot']
        else: A[s] = np.eye(3)
        RR[i] = G[k][0] @ A[s]
    else: RR[i] = RR[p]
    TT[i] = (G['Pelvis'][0] @ pos('Pelvis') + G['Pelvis'][1]) * [1, rap, 1] if p < 0 else TT[p] + RR[p] @ (T[i] - T[p])
WW = Z['W']; Q = np.zeros((np_, len(P), 3)); NN = np.zeros_like(Q)
for i in range(len(nom)):
    m = WW[:, i] > 1e-4
    if m.any(): Q[:, m] += WW[m, i][None, :, None] * (np.einsum('pij,nj->pni', RR[i], P[m] - T[i]) + TT[i][:, None]); NN[:, m] += WW[m, i][None, :, None] * np.einsum('pij,nj->pni', RR[i], Z['N'][m])
Q[:, :, 1] += (X[:, :, 1].min(1) - Q[:, :, 1].min(1))[:, None]; NN /= np.linalg.norm(NN, axis=2, keepdims=True) + 1e-9 # les pieds touchent le sol comme ceux du modele
li = np.clip((1.02 - P[:, 1]) / .35, 0, 1) * (P[:, 1] > .60) * (np.abs(P[:, 0]) < .33); O = np.zeros((np_, len(P), 4), '<f2'); O[:, :, :3] = Q; O[:, :, 3] = li * (float(sys.argv[6]) if len(sys.argv) > 6 else 0)
J.update(nv=len(P), ni=len(Z['I']), haut=round(H, 3)); t = json.dumps(J).encode(); t += b' ' * (-len(t) % 4); I = Z['I'].astype('<u2').tobytes(); I += b'\0\0' * (len(Z['I']) % 2); n4 = np.full((np_, len(P), 4), 255, 'u1'); n4[:, :, :3] = np.clip((NN + 1) * 127.5, 0, 255)
open(sys.argv[4], 'wb').write(struct.pack('<I', len(t)) + t + I + Z['U'].astype('<f4').tobytes() + O.tobytes() + n4.tobytes()); np.savez(sys.argv[4].replace('.bin', '_vue.npz') if 0 else sys.argv[1].replace('.npz', '_poses.npz'), Q=Q[[0, 34, 40, 58, 64, 90, 120, 176, 290, 310]], I=Z['I']); print('ecrit', len(P), len(Z['I']) // 3)
