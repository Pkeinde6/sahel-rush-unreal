# Les arbres de la version Unity entrent dans Godot : rameaux courbes pour les arbres proches, planche de feuilles par espece.
# usage : python -X utf8 outils/arbres-godot.py
import json, struct, shutil, numpy as np
G = 'C:/dev/SahelRush-Windows/SahelRush/'; T = {5126: '<f4', 5125: '<u4', 5123: '<u2', 5121: 'u1'}; W = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}
for n in ('neem', 'neem2', 'cailcedrat', 'ficus', 'flamboyant', 'manguier', 'badamier', 'nebeday', 'bougain', 'bougain2', 'laurier', 'haie', 'massif'):
    b = open(f'export/objets/{n}.glb', 'rb').read(); l = struct.unpack('<I', b[12:16])[0]; J = json.loads(b[20:20 + l]); D = b[28 + l:]
    def acc(a):
        x = J['accessors'][a]; v = J['bufferViews'][x['bufferView']]; w = W[x['type']]
        return np.frombuffer(D, T[x['componentType']], x['count'] * w, v.get('byteOffset', 0) + x.get('byteOffset', 0)).reshape(-1, w)
    p = next(p for p in J['meshes'][0]['primitives'] if J['materials'][p['material']]['name'] == 'feuille'); A = [acc(p['attributes'][k]).astype('<f4') for k in ('POSITION', 'NORMAL', 'TEXCOORD_0', 'COLOR_0')]; I = acc(p['indices']).astype('<u4')
    assert len(A[0]) % 9 == 0 and A[3].shape[1] == 4, n
    open(G + f'modeles/ville/{n}_rameaux.bin', 'wb').write(struct.pack('<II', len(A[0]), I.size) + b''.join(a.tobytes() for a in A) + I.tobytes()); print(n, len(A[0]), I.size // 3)
shutil.copy('export/objets/v_feuilles.png', G + 'textures/especes.png')
