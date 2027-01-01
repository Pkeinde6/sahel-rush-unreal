# Assouplit les cheveux des corps deja fabriques : ils prennent une part du poids d un os en plus (Tissus, Corps.cs).
# usage : python outils/cheveux.py export/gens     (apres corps.py ; relancer ne change rien)
import glob, json, struct, sys
import numpy as np
from PIL import Image
NB = 11 # parties de l habit avant les cheveux
G = open(sys.argv[1] + '/gestes.bytes', 'rb').read(); OS = json.loads(G[4:4 + struct.unpack('<I', G[:4])[0]])['os']; I = {x: i for i, x in enumerate(OS)}; CH = len(OS) + NB
for f in sorted(glob.glob(sys.argv[1] + '/*.corps')):
    b = bytearray(open(f, 'rb').read()); l = struct.unpack('<I', b[:4])[0]; J = json.loads(b[4:4 + l]); n = J['nv']; p = 4 + l
    def part(k, t, c):
        global p
        x = np.frombuffer(bytes(b[p:p + k * c * 4]), t).reshape(k, c).copy(); d = p; p += k * c * 4; return x, d
    V, _ = part(n, '<f4', 3); N, _ = part(n, '<f4', 3); U, _ = part(n, '<f4', 2); w, dw = part(n, '<f4', 4); o, do = part(n, '<u4', 4); B, _ = part(len(OS), '<f4', 16)
    T, _ = part(J['ni'], '<u4', 1); nom = f.replace('\\', '/').split('/')[-1]
    if (o == CH).any(): print(nom, 'deja fait'); continue
    tete = B.reshape(-1, 4, 4)[I['Head'], :3, 3]; im = np.asarray(Image.open(f[:-6] + '.png').convert('RGB'), float) / 255; h, L, _ = im.shape
    c = im[np.clip((U[:, 1] % 1 * h).astype(int), 0, h - 1), np.clip((U[:, 0] % 1 * L).astype(int), 0, L - 1)].mean(1)
    vis = ((w * (o == I['Head'])).sum(1) > .8) & (V[:, 2] > tete[2] + .06) & (V[:, 1] < tete[1] + .09); clair = np.median(c[vis]) if vis.any() else .3
    q = V - tete; pres = (q[:, 1] > -.38) & (q[:, 1] < .32) & (np.hypot(q[:, 0], q[:, 2]) < .24); sombre = pres & (c < clair * .62)
    # seulement les morceaux qui montent jusqu au sommet du crane : pas un col sombre
    _, s = np.unique(np.round(V / 1e-4).astype(int), axis=0, return_inverse=True); s = s.ravel(); m = s.max() + 1; e = np.arange(m); R = s[T.reshape(-1, 3)]; ok = np.zeros(m, bool); ok[s[sombre]] = True; R = R[ok[R].all(1)]
    while True:
        a = e.copy(); k = e[R].min(1)
        for i in range(3): np.minimum.at(e, R[:, i], k)
        if (a == e).all(): break
    hauts = np.unique(e[s[sombre & (q[:, 1] > .10)]]); ch = sombre & np.isin(e[s], hauts)
    d = np.linalg.norm(q - [0, .10, .01], axis=1); F = np.where(ch, np.clip(np.maximum((d - .115) / .08, np.where(q[:, 2] < .05, (.03 - q[:, 1]) / .16, 0)), 0, .92), 0)
    for v in np.nonzero(F > .02)[0]:
        x = w[v] * (1 - F[v]); k = int(np.argmin(x)); x[k] = F[v]; o[v, k] = CH; w[v] = x / x.sum()
    b[dw:dw + w.nbytes] = w.astype('<f4').tobytes(); b[do:do + o.nbytes] = o.astype('<u4').tobytes(); open(f, 'wb').write(b)
    print(nom, 'cheveux', int(ch.sum()), 'points, souples', int((F > .02).sum()), 'longueur sous la tete %.2f' % (-q[ch, 1].min() if ch.any() else 0))
