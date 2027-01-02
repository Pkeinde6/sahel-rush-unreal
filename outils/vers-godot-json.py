# Les memes fichiers JSON que la version Unity, pour Godot, plus trottoirs.json : ou les trottoirs sont pleins et ou ils sont calmes.
# usage : python -X utf8 outils/vers-godot-json.py
import json, os, shutil, math, collections
S, D = 'C:/dev/SahelRush-Unreal/styles/', 'C:/dev/SahelRush-Windows/SahelRush/donnees_styles/'
os.makedirs(D, exist_ok=True)
for n in ('boutiques', 'maisons', 'arbres', 'stations', 'mecaniciens', 'routes', 'passerelles', 'peages'): shutil.copyfile(S + n + '.json', D + n + '.json')
POIDS = {'marche': 9, 'tissus': 2, 'pret_a_porter': 1.6, 'couture': 1.4, 'fruits': 2, 'quincaillerie': 1.3, 'telephones': 1.3, 'boutique': 1, 'alimentation': 1, 'banque': .3, 'pharmacie': .5, 'kiosque_vert': .8}
PAS = 48; C = collections.Counter()
for l in json.load(open(S + 'boutiques.json', encoding='utf-8'))['lieux']:
    x, z, w = l[0], l[1], POIDS.get(l[2], .7); R = 130 if l[2] == 'marche' else 75
    for i in range(int((x - R) // PAS), int((x + R) // PAS) + 1):
        for k in range(int((z - R) // PAS), int((z + R) // PAS) + 1):
            d = math.hypot((i + .5) * PAS - x, (k + .5) * PAS - z)
            if d < R: C[i, k] += w * (1 - d / R)
cases = {f'{i},{k}': round(min(1, v / 7), 2) for (i, k), v in C.items() if v > .5}
json.dump({'note': "0 : rue d'habitation calme. 1 : trottoir plein. Calculé avec les vrais commerces et marchés relevés autour ; les étalages eux-mêmes ne sont pas vérifiés en photo.",
 'sources': ['OpenStreetMap, licence ODbL'], 'verifie': False, 'case_m': PAS, 'plein_a_partir_de': .45,
 'etalages': {'d_friperie': ['pret_a_porter', 'couture', 'telephones', 'salon', 'coiffeur'], 'd_bassines': ['quincaillerie', 'boutique', 'multiservices', 'librairie'], 'd_cageots': ['alimentation', 'fruits', 'superette', 'boutique'], 'd_valises': ['tissus', 'pret_a_porter', 'couture']},
 'cases': cases}, open(D + 'trottoirs.json', 'w', encoding='utf-8'), ensure_ascii=False, separators=(',', ':'))
v = sorted(cases.values()); print(len(v), 'cases,', sum(x >= .45 for x in v), 'pleines')
