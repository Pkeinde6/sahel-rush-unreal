# Lecteur FBX binaire, juste ce qu il faut pour Rocketbox : os, maillage, poids, courbes.
import struct, zlib
import numpy as np
TYPES = {b'f': '<f4', b'd': '<f8', b'l': '<i8', b'i': '<i4', b'b': 'u1'}
class Noeud:
    __slots__ = ('nom', 'p', 'e')
    def __getitem__(s, n): return next(x for x in s.e if x.nom == n)
    def tous(s, n): return [x for x in s.e if x.nom == n]
    def a(s, n): return any(x.nom == n for x in s.e)
def lire(f):
    b = open(f, 'rb').read(); v = struct.unpack_from('<I', b, 23)[0]; large = v >= 7500
    def prop(o):
        t = b[o:o + 1]; o += 1
        if t in TYPES:
            n, enc, l = struct.unpack_from('<III', b, o); o += 12; d = b[o:o + l]; d = zlib.decompress(d) if enc else d
            return np.frombuffer(d, TYPES[t], n), o + l
        if t in b'SR': n = struct.unpack_from('<I', b, o)[0]; return (b[o + 4:o + 4 + n] if t == b'R' else b[o + 4:o + 4 + n].decode('utf-8', 'replace')), o + 4 + n
        k, n = {b'Y': ('<h', 2), b'C': ('<?', 1), b'I': ('<i', 4), b'F': ('<f', 4), b'D': ('<d', 8), b'L': ('<q', 8)}[t]; return struct.unpack_from(k, b, o)[0], o + n
    def noeud(o):
        fin, np_, lp = struct.unpack_from('<QQQ' if large else '<III', b, o); o += 24 if large else 12; ln = b[o]; n = b[o + 1:o + 1 + ln].decode(); o += 1 + ln
        if not fin: return None, o
        x = Noeud(); x.nom = n; x.p = []; x.e = []
        for _ in range(np_): q, o = prop(o); x.p.append(q)
        while o < fin:
            c, o = noeud(o)
            if c is None: break
            x.e.append(c)
        return x, fin
    R = Noeud(); R.nom = ''; R.p = []; R.e = []; o = 27
    while o < len(b) - 32:
        x, o = noeud(o)
        if x is None: break
        R.e.append(x)
    return R
def props(n): return {p.p[0]: (p.p[4:] if len(p.p) > 5 else p.p[4] if len(p.p) > 4 else None) for p in n['Properties70'].e} if n.a('Properties70') else {}
