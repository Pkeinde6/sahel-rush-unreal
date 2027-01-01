# Decoupe l habit en parties souples : chaque partie suit son os avec un retard (voir Tissus dans Corps.cs)
import numpy as np
PARTIES = [('L Forearm', 'manche basse g'), ('R Forearm', 'manche basse d'), ('L UpperArm', 'manche haute g'), ('R UpperArm', 'manche haute d'), ('L Calf', 'bas g'), ('R Calf', 'bas d'), ('L Thigh', 'cuisse g'), ('R Thigh', 'cuisse d'), ('Spine', 'devant g'), ('Spine', 'devant d'), ('Spine', 'dos')]
SUITE = {'Forearm': 'Hand', 'UpperArm': 'Forearm', 'Calf': 'Foot', 'Thigh': 'Calf'}
def cloche(t, a, m, b): return np.clip(np.where(t < m, (t - a) / (m - a), (b - t) / (b - m)), 0, 1)
def coudre(C, NOMS, image, ourlet=None): # ourlet : hauteur du bas du haut, si on la connait
    V, N, U, o, w = C['V'], C['N'], C['U'], C['o'].copy(), C['w'].copy(); n = len(NOMS); I = {x: i for i, x in enumerate(NOMS)}; P = C['B'][:, :3, 3]
    im = np.asarray(image.convert('RGB'), float) / 255; h, l, _ = im.shape
    c = im[np.clip((U[:, 1] * h).astype(int), 0, h - 1), np.clip((U[:, 0] * l).astype(int), 0, l - 1)]; chroma = c / (c.sum(1, keepdims=True) + 1e-3)
    def part(os): return (w * (o == I[os])).sum(1)
    main = part('L Hand') + part('R Hand') + part('Head') * (V[:, 1] > P[I['Head']][1] + .02) > .8
    peau = np.median(chroma[main], 0); pres = np.linalg.norm(chroma - peau, axis=1) < .045
    force = np.zeros((len(PARTIES), len(V))); dit = []
    for j, (os, nom) in enumerate(PARTIES):
        q = os.split()[-1]
        if q in SUITE:
            a, b = P[I[os]], P[I[os.replace(q, SUITE[q])]]; d = b - a; L = np.linalg.norm(d); t = (V - a) @ d / L ** 2; s = part(os) > .5
            zone = s & (t > .2) & (t < .9); nu = pres[zone].mean() if zone.any() else 1
            if nu > .55: dit.append(nom + ' : peau'); continue
            force[j] = dict(Forearm=cloche(t, .05, .82, 1.02) * .85, UpperArm=cloche(t, .15, .7, 1.0) * .45, Calf=cloche(t, .1, .88, 1.08) * .85, Thigh=cloche(t, .15, .65, 1.0) * .4)[q] * ~(pres & (nu > .2))
        else:
            # le bas du haut : l anneau dont les normales regardent vers le bas
            tr = (part('Spine') + part('Pelvis') + part('Spine2') + (part('Spine1') if 'Spine1' in I else 0)) > .6; y0, y1 = P[I['Pelvis']][1] - .08, P[I['Spine2']][1]
            r = tr & (V[:, 1] > y0) & (V[:, 1] < y1) & (N[:, 1] < -.75); bas = np.median(V[r, 1]) if r.sum() > 12 else P[I['Pelvis']][1] + .08
            bas = ourlet or bas
            g = cloche(V[:, 1], bas - .015, bas + .015, bas + .30) ** 1.3 * tr; x = V[:, 0]; z = V[:, 2] - P[I['Spine']][2]; av = np.clip(z / .08 * .5 + .5, 0, 1)
            force[j] = g * .9 * (av * np.clip(x / .08 * .5 + .5, 0, 1) if nom == 'devant g' else av * np.clip(-x / .08 * .5 + .5, 0, 1) if nom == 'devant d' else 1 - av)
            if nom == 'dos': dit.append(f'bas du haut a {bas:.2f} m ({r.sum()} points)')
    for j in range(len(PARTIES)):
        for v in np.nonzero(force[j] > .02)[0]:
            # le tissu prend une part du poids, l os garde le reste
            paire = {}
            for k in range(4):
                if w[v, k] > 0 and o[v, k] < n: paire[int(o[v, k])] = float(w[v, k])
            if any(o[v] >= n): continue
            C.setdefault('w0', {})[v] = dict(paire)
            T = [(n + i, force[i, v]) for i in np.nonzero(force[:, v] > .02)[0]]; par = {}
            for b_, x_ in T: par[b_] = x_
            # seule la part de l os parent devient du tissu, pour garder la meme forme au repos
            L_ = []
            for b_, x_ in T:
                pa = I[PARTIES[b_ - n][0]]; pris = x_ * paire.get(pa, 0) + (x_ * paire.get(I["Pelvis"], 0) if pa == I["Spine"] else 0); L_.append((b_, pris))
            for b_, x_ in T:
                pa = I[PARTIES[b_ - n][0]]
                for e_ in ([pa, I['Pelvis']] if pa == I['Spine'] else [pa]): paire[e_] = paire.get(e_, 0) - x_ * C['w0'][v].get(e_, 0)
            A = sorted([x_ for x_ in list(paire.items()) + L_ if x_[1] > 1e-4], key=lambda x_: -x_[1])[:4]; s_ = sum(x_[1] for x_ in A)
            o[v] = 0; w[v] = 0
            for k, (b_, x_) in enumerate(A): o[v, k] = b_; w[v, k] = x_ / s_
    C['o'], C['w'] = o, w; C.pop('w0', None)
    return f"{int(((o >= n) & (w > .05)).any(1).sum())} points souples sur {len(V)} ; " + ' ; '.join(dit)
