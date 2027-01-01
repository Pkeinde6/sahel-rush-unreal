# Ecrit styles/*.json : un fichier par element (boutiques, stations, mecaniciens, maisons, routes, arbres).
# usage : python fabriquer-styles.py dossier_osm fiches/dakar.json
# verifie = true seulement si une vraie photo de rue a ete regardee ; source dit d ou vient chaque chose.
import collections, json, os, sys, unicodedata
import numpy as np
O, FICHES = sys.argv[1], sys.argv[2]
lire = lambda f: json.load(open(O + '/' + f, encoding='utf-8'))
D = json.load(open(FICHES, encoding='utf-8'))
RU = D['rues']
C = np.array([r['centre'] for r in RU], float)
def ou(x, z): return RU[int(np.hypot(C[:, 0] - x, C[:, 1] - z).argmin())]['quartier']
os.makedirs('styles', exist_ok=True)
def ecrire(nom, o):
    L = [f' {json.dumps(k)}: ' + ('[\n  ' + ',\n  '.join(json.dumps(e, ensure_ascii=False) for e in v) + '\n ]' if isinstance(v, list) and len(v) > 9 else json.dumps(v, ensure_ascii=False)) for k, v in o.items()]
    t = '{\n' + ',\n'.join(L) + '\n}\n'
    json.loads(t)
    open(f'styles/{nom}.json', 'w', encoding='utf-8', newline='\n').write(t)
    print(nom, len(t) // 1000, 'Ko')
OSM, PAN = 'OpenStreetMap, licence ODbL', 'Panoramax, CC BY-SA 4.0'

# ce qui a ete vu sur les photos, rue par rue : annee, murs, rez-de-chaussee, sol
VU = {
 'Rue Ousmane Diène': ['2023', 'bleu ciel à l\'étage, blanc sale en bas', 'rideaux métalliques bleus, bâche imprimée, matelas et tissus dehors', 'pavés gris, bord sableux'],
 'Rue Moussé Diop': ['2023', 'enduit blanc cassé très taché, climatiseurs et tuyaux apparents', 'vêtements et chaussures en vitrine, mur de livres, auvent blanc rayé, parasol rose', 'goudron gris usé'],
 'Rue Imam Assane Ndoye': ['2023', 'béton brut à un étage, coulures noires', 'ouvertures larges et sombres, kiosque vert, meubles sur le trottoir', 'goudron usé, terre et papiers au bord'],
 'Rue El Hadj Amadou Lahsane Ndoye': ['2023', 'immeubles blancs de 3 à 6 étages, pierre beige en bas', 'grande porte en tôle rouge, motos garées, accessoires de téléphone sur chariot', 'goudron sombre'],
 'Rue Abebe Bikila': ['2023', 'maison blanche à un étage, citerne noire sur le toit', 'kiosques alignés, parasols, motos', 'terre ocre à la place du trottoir'],
 'Rue Cadi Djibril Diagne': ['2023', 'murs gris bas', 'auvents rayés, bancs sous les arbres', 'pavés gris, goudron ensablé'],
 'Rue Malenfant': ['2023', 'immeuble arrondi gris-vert, balcons à mosaïque noire', 'kiosque vert, bâche bleue tendue', 'goudron clair poussiéreux'],
 'Rue Vincens': ['2023', 'murs beiges, immeuble à piliers de pierre brune', 'auvents rayés noir et blanc, kiosque vert', 'goudron troué, potelets rouge et blanc'],
 'Rue du Champ de Courses': ['2023', 'immeuble saumon, tours en chantier', 'kiosque vert foncé sous un cocotier', 'goudron ensablé au bord'],
 'Rue 9': ['2023', 'immeubles récents beiges et blancs, balcons arrondis', 'peu de boutiques', 'terre ocre et goudron troué'],
 'Boulevard Abdoulaye Wade': ['2026', 'immeubles blancs et crème, gare maritime blanche à toit arrondi', 'abri de bus vert d\'eau à bord jaune, bus rouges', 'goudron gris sombre, bords poussiéreux'],
 'Boulevard Dial Diop': ['2026', 'immeubles beiges de 2 à 5 étages', 'station de bus rapide, sol en damier gris et beige', 'voie de bus gris clair, bordures rouges et blanches'],
 'Boulevard Mamadou Dia': ['2026', 'immeubles beiges et ocres', 'bus jaune, vert et blanc, taxis jaunes et noirs', 'barrières blanches, bordures rouges et blanches, palmiers et haies'],
 'Boulevard du Centenaire de la Commune de Dakar': ['2026', 'gare de Dakar : briques rouges et jaunes, grandes arches, horloge', 'esplanade vide', 'grandes dalles de béton clair'],
 'Route de la Corniche Ouest': ['2023 et 2025', 'murs bleu clair', 'kiosque vert', 'pavés de pierre, terre ocre vers la falaise'],
}
nu = lambda t: ''.join(c for c in unicodedata.normalize('NFD', t.lower()) if c.isalnum())
def vu(nom): return next((v for k, v in VU.items() if nu(nom) == nu(k) or len(k) > 8 and nu(nom).startswith(nu(k))), None)

# 1. boutiques
MOD = ['boutique', 'alimentation', 'multiservices', 'salon', 'coiffeur', 'couture', 'tissus', 'quincaillerie', 'dibiterie', 'tangana', 'fruits', 'pieces_auto', 'telephones', 'vulcanisateur', 'porte_bois', 'porte_tole', 'pharmacie', 'boulangerie', 'cafe', 'superette', 'librairie', 'banque', 'restaurant', 'pret_a_porter']
VERS = {'kiosk': 'boutique', 'convenience': 'boutique', 'general': 'alimentation', 'dairy': 'alimentation', 'supermarket': 'superette', 'boutique': 'pret_a_porter', 'clothes': 'pret_a_porter', 'shoes': 'pret_a_porter', 'tailor': 'couture', 'fabric': 'tissus', 'hairdresser': 'coiffeur', 'beauty': 'salon', 'cosmetics': 'salon', 'hardware': 'quincaillerie', 'carpenter': 'porte_tole', 'metal_construction': 'porte_tole', 'electronics': 'telephones', 'mobile_phone': 'telephones', 'computer': 'telephones', 'money_transfer': 'multiservices', 'travel_agency': 'multiservices', 'ticket': 'multiservices', 'copyshop': 'multiservices', 'bureau_de_change': 'banque', 'bank': 'banque', 'atm': 'banque', 'pharmacy': 'pharmacie', 'optician': 'pharmacie', 'bakery': 'boulangerie', 'restaurant': 'restaurant', 'fast_food': 'tangana', 'cafe': 'cafe', 'bar': 'cafe', 'butcher': 'dibiterie', 'greengrocer': 'fruits', 'marketplace': 'marche', 'books': 'librairie', 'stationery': 'librairie', 'tyres': 'vulcanisateur', 'car_parts': 'pieces_auto', 'car_repair': 'garage', 'motorcycle_repair': 'garage', 'bookmaker': 'kiosque_vert'}
MEC = ('car_repair', 'motorcycle_repair', 'tyres', 'car_parts')
COM = lire('commerces.json')
genre = {}
for r in lire('rues_plateau.json'): genre.setdefault(r['nom'], r['genre'])
AV = ['banque', 'pharmacie', 'cafe', 'superette', 'librairie', 'pret_a_porter', 'restaurant', 'multiservices', 'telephones', 'boulangerie']
RE = ['couture', 'pret_a_porter', 'librairie', 'coiffeur', 'telephones', 'quincaillerie', 'salon', 'boutique', 'restaurant', 'tissus', 'boulangerie', 'multiservices']
regles = {}
for i, n in enumerate(sorted(genre)):
    base = AV if genre[n] == 'tertiary' else RE
    k = i * 3 % len(base)
    regles[n] = base[k:] + base[:k]
ecrire('boutiques', {
 'note': 'Chaque vrai commerce relevé garde son genre et sa place. Entre deux, la rue suit toujours la même suite : rien au hasard. Les noms peints sont inventés.',
 'sources': [OSM, PAN], 'devantures': {n: i for i, n in enumerate(MOD)}, 'genres_osm': VERS,
 'pres_du_marche': {'rayon_m': 130, 'suite': ['fruits', 'boutique', 'alimentation', 'tissus', 'couture', 'tangana', 'quincaillerie', 'pret_a_porter'], 'source': 'règle', 'verifie': False},
 'rues': {'source': 'règle selon la largeur de la rue', 'verifie': False, 'suites': regles},
 'colonnes': ['x', 'z', 'devanture', 'genre_osm', 'quartier', 'osm'],
 'lieux': [[c['x'], c['z'], VERS.get(c['type'], 'boutique'), c['type'], ou(c['x'], c['z']), c['osm']] for c in COM if c['type'] not in MEC]})

# 2. stations-service
ecrire('stations', {
 'note': 'Auvent mesuré sur la carte quand il y est dessiné, sinon estimé. Pas de logo copié.', 'sources': [OSM],
 'style': {'hauteur_sous_auvent': 4.7, 'bandeau': 0.9, 'pompe': [1.0, 1.75, 0.5], 'ilots': 2},
 'lieux': [{**{k: v for k, v in s.items() if v not in ('', None)}, 'quartier': ou(s['x'], s['z']), 'mesure': s['toit_source'] == 'mesure', 'verifie': False} for s in lire('stations.json')]})

# 3. mecaniciens
ecrire('mecaniciens', {
 'note': 'Places réelles ; aspect pas encore vérifié en photo.', 'sources': [OSM],
 'style': {'garage': 'bâche sur quatre poteaux, sol noir d\'huile, moteur, pneus, bidons', 'vulcanisateur': 'pile de pneus, compresseur', 'pieces_auto': 'rideau métallique, pièces accrochées'},
 'lieux': [{'x': c['x'], 'z': c['z'], 'genre': VERS[c['type']], 'quartier': ou(c['x'], c['z']), 'osm': c['osm'], 'verifie': False} for c in COM if c['type'] in MEC]})

# 4. maisons, 5. routes, 6. arbres
ecrire('maisons', {
 'note': 'Hauteurs : données de bâtiments. Couleurs : estimées, sauf rues vues en photo.', 'sources': [OSM, 'Open Buildings', PAN],
 'rues_vues': {k: {'annee': v[0], 'murs': v[1], 'rez_de_chaussee': v[2], 'verifie': True} for k, v in VU.items()},
 'quartiers': {q['nom']: {'hauteur_m': q['hauteur'], 'style': q.get('style'), 'couleurs': q['couleurs'], 'verifie': False} for q in D['quartiers']}})
def route(r):
    v = vu(r['nom'])
    return [r['nom'], r['quartier'], *[round(c) for c in r['centre']], r['longueur'], r['largeur'], int(r['sens_unique']), r['voitures']['garees_100m'], r['passants_100m'], v[3] if v else None]
ecrire('routes', {
 'note': 'sol_vu vide : pas encore vu en photo. Voitures et passants : estimés.', 'sources': [OSM, PAN],
 'colonnes': ['nom', 'quartier', 'x', 'z', 'longueur', 'largeur', 'sens_unique', 'garees_100m', 'passants_100m', 'sol_vu'],
 'rues': [route(r) for r in RU if r['nom']]})
casse = {'racines_cassent_le_pave': True}
ecrire('arbres', {
 'note': 'Nombre et espèces par quartier : estimés. Troncs peints : vus en photo au Plateau.', 'sources': ['Sentinel-2', PAN],
 'especes': {**{n: {'tronc_peint': True, **casse} for n in ('neem', 'neem2', 'ficus', 'cailcedrat')}, 'flamboyant': casse, 'manguier': casse, 'badamier': {}, 'nebeday': {}, 'palmier': {}, 'cocotier': {}},
 'peinture': ['blanc de 0 à 0,75 m', 'rouge de 0,75 à 1,05 m', 'blanc de 1,05 à 1,35 m'],
 'quartiers': {q['nom']: q['arbres'] for q in D['quartiers']}})
print(collections.Counter(VERS.get(c['type'], 'boutique') for c in COM).most_common(8))
