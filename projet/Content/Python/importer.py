# Sahel Rush : construit le premier quartier du Plateau dans Unreal.
# Lance par "2 - Construire Dakar.bat". Tout est ecrit dans resultat-import.txt.
import json, math, os, time, traceback
import unreal

ICI = os.path.normpath(unreal.Paths.convert_relative_path_to_full(unreal.Paths.project_dir()))
EXP = os.path.join(os.path.dirname(ICI), "export")
SORTIE = os.path.join(os.path.dirname(ICI), "resultat-import.txt")
open(SORTIE, "w").close()
T0 = time.time()

def dire(*a):
    t = "[%4d s] " % (time.time() - T0) + " ".join(str(x) for x in a)
    unreal.log(t)
    with open(SORTIE, "a", encoding="utf-8") as f:
        f.write(t + "\n")

EAL = unreal.EditorAssetLibrary
MEL = unreal.MaterialEditingLibrary
MP = unreal.MaterialProperty
outils = unreal.AssetToolsHelpers.get_asset_tools()

def importer(fichiers, dossier):
    L = []
    for f in fichiers:
        t = unreal.AssetImportTask()
        for k, v in dict(filename=os.path.join(EXP, f), destination_path=dossier, automated=True, replace_existing=True, save=True).items():
            t.set_editor_property(k, v)
        L.append(t)
    outils.import_asset_tasks(L)

def cherche(dossier, classe):
    R = {}
    for p in EAL.list_assets(dossier, recursive=True):
        a = EAL.load_asset(p)
        if isinstance(a, classe):
            R[a.get_name()] = a
    return R

# ---------- matieres
def materiau(nom):
    c = "/Game/Dakar/Matieres/" + nom
    if EAL.does_asset_exist(c):
        EAL.delete_asset(c)
    m = outils.create_asset(nom, "/Game/Dakar/Matieres", unreal.Material, unreal.MaterialFactoryNew())
    m.set_editor_property("two_sided", True)
    return m

def noeud(m, classe, x, y, **p):
    e = MEL.create_material_expression(m, classe, x, y)
    for k, v in p.items():
        e.set_editor_property(k, v)
    return e

def relier(a, sa, b, sb):
    if not MEL.connect_material_expressions(a, sa, b, sb):
        dire("ATTENTION lien refuse", a.get_class().get_name(), repr(sa), "->", b.get_class().get_name(), repr(sb))

def sortir(a, sa, prop):
    if not MEL.connect_material_property(a, sa, prop):
        dire("ATTENTION sortie refusee", a.get_class().get_name(), repr(sa), prop)

def image(m, T, nom, x, y, uv=None, genre=None):
    e = noeud(m, unreal.MaterialExpressionTextureSample, x, y, texture=T[nom])
    e.set_editor_property("sampler_type", genre or unreal.MaterialSamplerType.SAMPLERTYPE_COLOR)
    if uv:
        relier(uv, "", e, "UVs")
    return e

def finir(m, usages=()):
    for u in usages:
        MEL.set_material_usage(m, u)
    MEL.recompile_material(m)
    EAL.save_loaded_asset(m)
    return m

def constante(m, prop, v, y=600):
    sortir(noeud(m, unreal.MaterialExpressionConstant, -300, y, r=v), "", prop)

FORMULES = json.load(open(os.path.join(EXP, "formules.json"), encoding="utf-8"))
def formule(m, nom, entrees, x=-400, y=0):
    # la meme formule de couleur que dans le jeu, ecrite en HLSL
    L = []
    for n in entrees:
        i = unreal.CustomInput()
        i.set_editor_property("input_name", n)
        L.append(i)
    c = noeud(m, unreal.MaterialExpressionCustom, x, y, code=FORMULES[nom], description=nom, output_type=unreal.CustomMaterialOutputType.CMOT_FLOAT3)
    c.set_editor_property("inputs", L)
    for n, (e, s) in entrees.items():
        relier(e, s, c, n)
    return c

def coord(m, tuile, y, canal=0):
    return noeud(m, unreal.MaterialExpressionTextureCoordinate, -1500, y, coordinate_index=canal, u_tiling=tuile, v_tiling=tuile)

def saletes(m, T):
    # coulures verticales, grandes taches, et hauteur au dessus du sol (metres du jeu)
    G = unreal.MaterialSamplerType.SAMPLERTYPE_LINEAR_COLOR
    w = noeud(m, unreal.MaterialExpressionWorldPosition, -1900, 1300)
    R = []
    for i, code in enumerate(("return float2((W.x+W.y)*0.0055,W.z*0.0004);", "return float2((W.x+W.y)*0.0011,W.z*0.0013);", "return float2((W.x+W.y)*0.0037,W.z*0.0037);")):
        FORMULES["_"] = code
        c = formule(m, "_", {"W": (w, "")}, -1600, 1300 + i * 300)
        c.set_editor_property("output_type", unreal.CustomMaterialOutputType.CMOT_FLOAT2)
        R.append((image(m, T, "bruit", -1200, 1300 + i * 300, c, G), "RGB"))
    FORMULES["_"] = "return W.z*0.01-S;"
    h = formule(m, "_", {"W": (w, ""), "S": (noeud(m, unreal.MaterialExpressionPerInstanceCustomData, -1900, 1900, data_index=6), "")}, -1200, 1900)
    h.set_editor_property("output_type", unreal.CustomMaterialOutputType.CMOT_FLOAT1)
    return {"N1": R[0], "N2": R[1], "N3": R[2], "H": (h, "")}

def hauteur_sol():
    V = json.load(open(os.path.join(EXP, "vie_1_-1.json"), encoding="utf-8"))
    n, H, (x0, z0), p = V["nx"], V["relief"], V["coin"], V["pas"]
    def haut(x, z):
        u, v = min(max((x - x0) / p, 0), n - 1.001), min(max((z - z0) / p, 0), n - 1.001)
        i, j = int(u), int(v)
        s, t = u - i, v - j
        return float((H[j * n + i] * (1 - s) + H[j * n + i + 1] * s) * (1 - t) + (H[(j + 1) * n + i] * (1 - s) + H[(j + 1) * n + i + 1] * s) * t)
    return haut

def matieres_objets(T, M):
    U = [unreal.MaterialUsage.MATUSAGE_INSTANCED_STATIC_MESHES, unreal.MaterialUsage.MATUSAGE_NANITE]
    for n in ["objet"] + sorted(t for t in T if t.startswith(("t_", "carr"))): # voitures garees et mobilier
        m = materiau("M_objet_" + n)
        v = noeud(m, unreal.MaterialExpressionVertexColor, -900, 300)
        q = noeud(m, unreal.MaterialExpressionPerInstanceCustomData3Vector, -900, 600, data_index=0)
        t = (image(m, T, n, -900, 0), "RGB") if n in T else (noeud(m, unreal.MaterialExpressionConstant3Vector, -900, 0, constant=unreal.LinearColor(1, 1, 1, 1)), "")
        sortir(formule(m, "objet", {"T": t, "V": (v, ""), "A": (v, "A"), "C": (q, "")}), "", MP.MP_BASE_COLOR)
        # alpha : 1 peinture, 0.75 vitre, 0.5 metal, 0 mat
        for nom, prop, y in (("return A>0.85?%s:(A>0.7?0.08:(A>0.4?0.4:0.85));" % (0.3 if n != "objet" else 0.6), MP.MP_ROUGHNESS, 800), ("return (A>0.4&&A<0.7)?0.75:0.0;", MP.MP_METALLIC, 1000)):
            FORMULES["_"] = nom
            c = formule(m, "_", {"A": (v, "A")}, -400, y)
            c.set_editor_property("output_type", unreal.CustomMaterialOutputType.CMOT_FLOAT1)
            sortir(c, "", prop)
        M[n] = finir(m, U)
    m = materiau("M_feuille")
    m.set_editor_property("blend_mode", unreal.BlendMode.BLEND_MASKED)
    m.set_editor_property("opacity_mask_clip_value", 0.38)
    m.set_editor_property("shading_model", unreal.MaterialShadingModel.MSM_TWO_SIDED_FOLIAGE)
    t = image(m, T, "v_feuilles", -900, 0)
    c = formule(m, "feuille", {"T": (t, "RGB"), "V": (noeud(m, unreal.MaterialExpressionVertexColor, -900, 300), "")})
    sortir(c, "", MP.MP_BASE_COLOR)
    sortir(c, "", MP.MP_SUBSURFACE_COLOR)
    sortir(t, "A", MP.MP_OPACITY_MASK)
    constante(m, MP.MP_ROUGHNESS, 0.8)
    M["feuille"] = finir(m, U)
    for n, i in (("ecorce", "v_ecorce"), ("stipe", "v_stipe")):
        m = materiau("M_" + n)
        sortir(image(m, T, i, -600, 0), "RGB", MP.MP_BASE_COLOR)
        constante(m, MP.MP_ROUGHNESS, 0.95)
        M[n] = finir(m, U)

def matieres(T):
    N = unreal.MaterialSamplerType.SAMPLERTYPE_NORMAL
    G = unreal.MaterialSamplerType.SAMPLERTYPE_LINEAR_COLOR
    U = [unreal.MaterialUsage.MATUSAGE_INSTANCED_STATIC_MESHES, unreal.MaterialUsage.MATUSAGE_NANITE]
    M = {}
    for k in "01":
        for g, i0 in (("mur", 0), ("fer", 3), ("matiere", None)):
            m = materiau("M_" + g + k)
            c = image(m, T, "kit" + k, -900, 0)
            v = noeud(m, unreal.MaterialExpressionVertexColor, -900, 300)
            if i0 is None:
                q = noeud(m, unreal.MaterialExpressionConstant3Vector, -900, 450, constant=unreal.LinearColor(1, 1, 1, 1))
            else: # couleur propre a chaque maison
                q = noeud(m, unreal.MaterialExpressionPerInstanceCustomData3Vector, -900, 450, data_index=i0)
            E = {"T": (c, "RGB"), "V": (v, ""), "C": (q, "")}
            if g != "fer":
                E.update(saletes(m, T))
            x = formule(m, "facade" if g == "fer" else "mur", E)
            sortir(x, "", MP.MP_BASE_COLOR)
            sortir(image(m, T, "kit" + k + "_n", -900, 500, genre=N), "RGB", MP.MP_NORMAL)
            sortir(image(m, T, "kit" + k + "_r", -900, 800, genre=G), "G", MP.MP_ROUGHNESS)
            M[g + k] = finir(m, U)
    m = materiau("M_verre")
    sortir(noeud(m, unreal.MaterialExpressionConstant3Vector, -500, 0, constant=unreal.LinearColor(0.03, 0.045, 0.05, 1)), "", MP.MP_BASE_COLOR)
    constante(m, MP.MP_ROUGHNESS, 0.07)
    M["verre"] = finir(m, U)
    # sol : goudron rapiece sur les rues, ciment ailleurs, sable sur la plage
    m = materiau("M_sol")
    G4 = {}
    G4["P"] = (coord(m, 774.0, -300), "")
    G4["N1"] = (image(m, T, "bruit", -1100, 1300, coord(m, 774 / 5.3, 1300), G), "RGB")
    G4["N2"] = (image(m, T, "bruit", -1100, 1600, coord(m, 774 / 41.0, 1600), G), "RGB")
    G4["K"] = (image(m, T, "goudron_1_-1", -1100, 900, coord(m, 1.0, 900), G), "RGB")
    uv = coord(m, 774 / 4.0, 0)
    G4["A"] = (image(m, T, "worn_asphalt_diff", -1100, 0, uv), "RGB")
    G4["B"] = (image(m, T, "gravelly_sand_diff", -1100, 300, uv), "RGB")
    sortir(formule(m, "sol", G4), "", MP.MP_BASE_COLOR)
    sortir(image(m, T, "worn_asphalt_nor", -1100, 600, uv, N), "RGB", MP.MP_NORMAL)
    constante(m, MP.MP_ROUGHNESS, 0.9)
    M["sol"] = finir(m, U[1:])
    # trottoirs : paves gris, bordures peintes en rouge ou bleu et creme
    m = materiau("M_trottoir")
    G4 = {"R": (coord(m, 1.0, -300, 0), ""), "Q": (coord(m, 1.0, -150, 1), "")}
    uv = coord(m, 1 / 1.9, 0, 2)
    G4["T"] = (image(m, T, "interlocking_concrete_pavers_diff", -1100, 0, uv), "RGB")
    G4["N1"] = (image(m, T, "bruit", -1100, 1300, coord(m, 1 / 4.1, 1300, 2), G), "RGB")
    G4["N2"] = (image(m, T, "bruit", -1100, 1600, coord(m, 1 / 29.0, 1600, 2), G), "RGB")
    sortir(formule(m, "trottoir", G4), "", MP.MP_BASE_COLOR)
    constante(m, MP.MP_ROUGHNESS, 0.88)
    M["trottoir"] = finir(m, U[1:])
    # boutiques : enseigne et devanture ; uv negatif = toile de l auvent, couleur des sommets
    m = materiau("M_boutique")
    FORMULES["boutique"] = "return P.x<-0.01?V:T;"
    sortir(formule(m, "boutique", {"P": (coord(m, 1.0, 0), ""), "T": (image(m, T, "boutiques", -900, 0), "RGB"), "V": (noeud(m, unreal.MaterialExpressionVertexColor, -900, 300), "")}), "", MP.MP_BASE_COLOR)
    constante(m, MP.MP_ROUGHNESS, 0.7)
    M["boutique"] = finir(m, U[1:])
    for n, c, r in (("toit", (.42, .38, .32), .95), ("cable", (.02, .02, .02), .6), ("marquage", (.48, .47, .43), .8), ("verre_tour", (.05, .08, .1), .08)):
        m = materiau("M_" + n)
        sortir(noeud(m, unreal.MaterialExpressionConstant3Vector, -500, 0, constant=unreal.LinearColor(*c, 1)), "", MP.MP_BASE_COLOR)
        constante(m, MP.MP_ROUGHNESS, r)
        M[n] = finir(m, U[1:])
    for n in ("facade_loin", "divers"): # couleur peinte dans les sommets
        m = materiau("M_" + n)
        sortir(formule(m, "peint", {"V": (noeud(m, unreal.MaterialExpressionVertexColor, -900, 0), "")}), "", MP.MP_BASE_COLOR)
        constante(m, MP.MP_ROUGHNESS, 0.9)
        M[n] = finir(m, U[1:])
    matieres_objets(T, M)
    dire(len(M), "matieres")
    return M

def habiller(mesh, M):
    n = 0
    for i, s in enumerate(mesh.get_editor_property("static_materials")):
        nom = str(s.get_editor_property("material_slot_name"))
        mi = s.get_editor_property("material_interface")
        cle = nom if nom in M else mi.get_name() if mi and mi.get_name() in M else None
        if cle:
            mesh.set_material(i, M[cle])
            n += 1
        else:
            dire("ATTENTION matiere inconnue", mesh.get_name(), nom, mi.get_name() if mi else None)
    return n

def nanite(mesh):
    s = unreal.get_editor_subsystem(unreal.StaticMeshEditorSubsystem)
    q = s.get_nanite_settings(mesh)
    q.set_editor_property("enabled", True)
    s.set_nanite_settings(mesh, q, True)

# ---------- repere : gltf (x, y haut, z) en metres -> unreal (x, z, y haut) en centimetres
def transfo(e):
    X = unreal.Vector(e[0], e[8], e[4])
    Y = unreal.Vector(e[2], e[10], e[6])
    Z = unreal.Vector(e[1], e[9], e[5])
    r = unreal.MathLibrary.make_rot_from_xy(X, Y)
    return unreal.Transform(unreal.Vector(e[3] * 100, e[11] * 100, e[7] * 100), r, unreal.Vector(X.length(), Y.length(), Z.length()))

def composant(acteur, classe):
    S = unreal.get_engine_subsystem(unreal.SubobjectDataSubsystem)
    B = unreal.SubobjectDataBlueprintFunctionLibrary
    pere = S.k2_gather_subobject_data_for_instance(acteur)[0]
    h, faute = S.add_new_subobject(unreal.AddNewSubobjectParams(parent_handle=pere, new_class=classe))
    d = B.get_data(h)
    c = B.get_associated_object(d) if hasattr(B, "get_associated_object") else B.get_object(d)
    if c is None:
        raise RuntimeError("composant refuse : %s" % faute)
    return c

def serie(nom, mesh, transformations, couleurs=None):
    a = unreal.get_editor_subsystem(unreal.EditorActorSubsystem).spawn_actor_from_class(unreal.Actor, unreal.Vector(0, 0, 0))
    a.set_actor_label(nom)
    c = composant(a, unreal.InstancedStaticMeshComponent)
    c.set_static_mesh(mesh)
    if couleurs:
        c.set_editor_property("num_custom_data_floats", len(couleurs[0]))
    c.add_instances(transformations, False, True)
    if couleurs:
        for i, q in enumerate(couleurs):
            for k in range(len(q)):
                c.set_custom_data_value(i, k, q[k], False)
    n = c.get_instance_count()
    if n != len(transformations):
        dire("ATTENTION", nom, n, "poses sur", len(transformations))
    return n

def lumiere():
    E = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    def pose(classe, nom, rot=None, z=0):
        a = E.spawn_actor_from_class(classe, unreal.Vector(115200, -15000, z), rot or unreal.Rotator(0, 0, 0))
        a.set_actor_label(nom)
        return a
    s = pose(unreal.DirectionalLight, "Soleil", unreal.Rotator(roll=0, pitch=-42, yaw=-50), 5000)
    c = s.get_component_by_class(unreal.DirectionalLightComponent)
    c.set_mobility(unreal.ComponentMobility.MOVABLE)
    c.set_editor_property("atmosphere_sun_light", True)
    c.set_intensity(75000)
    pose(unreal.SkyAtmosphere, "Ciel").set_actor_location(unreal.Vector(0, 0, 0), False, False)
    c = pose(unreal.SkyLight, "Lumiere du ciel", z=5000).get_component_by_class(unreal.SkyLightComponent)
    c.set_mobility(unreal.ComponentMobility.MOVABLE)
    c.set_editor_property("real_time_capture", True)
    pose(unreal.VolumetricCloud, "Nuages")
    pose(unreal.ExponentialHeightFog, "Brume").get_component_by_class(unreal.ExponentialHeightFogComponent).set_fog_density(0.008)
    pose(unreal.PostProcessVolume, "Image").set_editor_property("unbound", True)

def matieres_auto(M):
    # la couleur est peinte dans les sommets ; ici, seulement le brillant
    for n, metal, rug, lueur in (("mat", 0, .75, 0), ("laque", .15, .22, 0), ("pneu", 0, .9, 0), ("metal", .9, .32, 0), ("feu", 0, .4, 1.5), ("stop", 0, .4, 1.5)):
        m = materiau("M_auto_" + n)
        v = noeud(m, unreal.MaterialExpressionVertexColor, -600, 0)
        sortir(v, "", MP.MP_BASE_COLOR)
        constante(m, MP.MP_METALLIC, metal, 300)
        constante(m, MP.MP_ROUGHNESS, rug)
        if lueur:
            x = noeud(m, unreal.MaterialExpressionMultiply, -300, 800, const_b=lueur)
            relier(v, "", x, "A")
            sortir(x, "", MP.MP_EMISSIVE_COLOR)
        M[n] = finir(m, [unreal.MaterialUsage.MATUSAGE_NANITE])

# depart : une rue droite et libre de 162 m (x, z du jeu, cap Unreal)
RUE = (1065, -315, 10.0)
def voiture(M):
    classe = unreal.load_class(None, "/Script/SahelRush.Voiture")
    if classe is None:
        dire("ATTENTION module C++ absent : quartier sans voiture (ouvrir SahelRushConduite.uproject)")
        return
    matieres_auto(M)
    # la Ferrari reste hors du depot public : sans elle, la voiture simple
    base = "ferrari" if os.path.exists(os.path.join(EXP, "ferrari_caisse.glb")) else "simple"
    A = []
    for n in ("caisse", "roue_0", "roue_1", "roue_2", "roue_3"):
        d = "/Game/Dakar/Auto/" + n
        importer(["%s_%s.glb" % (base, n)], d)
        L = list(cherche(d, unreal.StaticMesh).values())
        if len(L) != 1:
            raise RuntimeError("%s : %d maillages au lieu d un" % (n, len(L)))
        habiller(L[0], M)
        nanite(L[0])
        EAL.save_loaded_asset(L[0])
        A.append(L[0])
    v = unreal.get_editor_subsystem(unreal.EditorActorSubsystem).spawn_actor_from_class(classe, unreal.Vector(RUE[0] * 100, RUE[1] * 100, 3000), unreal.Rotator(roll=0, pitch=0, yaw=RUE[2]))
    v.set_actor_label("Ma voiture")
    dire("voiture :", base)
    v.set_editor_property("maillage_caisse", A[0])
    v.set_editor_property("maillages_roues", A[1:])

FIXES = ("t_tata", "t_horaire", "t_ddd", "carrapide2", "m_tissus", "m_fruits", "m_poisson") # deja peints
def pose_objet(e):
    a, b = math.cos(e[3]) * e[4], math.sin(e[3]) * e[4]
    if e[5] >= 1200: # deux roues sur le trottoir : la voiture penche
        r = 0.098 if e[5] < 2400 else -0.098
        c, d = math.cos(r), math.sin(r)
        return [a * c, -a * d, b, e[0], e[4] * d, e[4] * c, 0, e[1], -b * c, b * d, a, e[2]]
    return [a, 0, b, e[0], 0, e[4], 0, e[1], -b, 0, a, e[2]]

def objets(J, M):
    total = 0
    oter = json.load(open(os.path.join(EXP, "vie_1_-1.json"), encoding="utf-8"))["oter"] # bouchent une voie
    for n, L in J["objets"].items():
        L = [e for i, e in enumerate(L) if i not in oter.get(n, ())]
        if not L:
            continue
        g = "barriere" if n.startswith("barriere") else n
        d = "/Game/Dakar/Objets/%s_m" % g
        importer(["objets/%s.glb" % g], d)
        A = list(cherche(d, unreal.StaticMesh).values())
        if len(A) != 1:
            dire("ATTENTION", g, len(A), "maillages au lieu d un")
            continue
        habiller(A[0], M)
        if n.startswith(("t_", "carr")):
            nanite(A[0])
        A[0].get_editor_property("body_setup").set_editor_property("collision_trace_flag", unreal.CollisionTraceFlag.CTF_USE_COMPLEX_AS_SIMPLE)
        EAL.save_loaded_asset(A[0])
        P = J["couleurs"]["autos" if n.startswith(("t_", "carr")) else g if g in J["couleurs"] else "stands"]
        total += serie("objet_" + n, A[0], [transfo(pose_objet(e)) for e in L], [[1.0, 1.0, 1.0] if n in FIXES else P[int(e[5]) % 1200 % len(P)] for e in L])
    dire(total, "objets poses sur", sum(len(L) for L in J["objets"].values()))

# demi longueur, demi largeur, vitesse m/s, part du trafic (memes parts que le jeu)
CIRCULE = dict(t_taxi=(2.14, 1.0, 11, 26), t_clando=(2.14, 1.0, 11, 6), carrapide2=(2.55, 1.22, 8.5, 13), t_ndiaga=(3.5, 1.37, 9, 7), t_tata=(4.2, 1.26, 8, 6), t_horaire=(4.95, 1.26, 8, 2), t_ddd=(5.8, 1.51, 8, 6),
    t_cx=(2.38, 1.02, 11, 9), t_maz=(2.35, 1.0, 11.5, 9), t_cita=(2.18, .97, 11.5, 10), t_prado=(2.45, 1.18, 11, 8), t_hil=(2.5, 1.07, 11, 8), t_mini=(2.14, .9, 11, 4))
PEINTS = FIXES + ("t_taxi", "t_clando", "t_ndiaga")
def maillage_auto(n, M):
    d = "/Game/Dakar/Objets/%s_m" % n
    A = list(cherche(d, unreal.StaticMesh).values())
    if not A: # pas gare dans ce quartier : pas encore importe
        importer(["objets/%s.glb" % n], d)
        A = list(cherche(d, unreal.StaticMesh).values())
        habiller(A[0], M)
        nanite(A[0])
        EAL.save_loaded_asset(A[0])
    return A[0]

def rue_vivante(J, M):
    classe = unreal.load_class(None, "/Script/SahelRush.RueVivante")
    if classe is None:
        dire("ATTENTION module C++ absent : quartier sans circulation ni passants")
        return
    V = json.load(open(os.path.join(EXP, "vie_1_-1.json"), encoding="utf-8"))
    F = json.load(open(os.path.join(EXP, "gens", "fiche.json"), encoding="utf-8"))
    importer(["gens/%s.png" % q for q in F], "/Game/Dakar/Gens/Images")
    T = cherche("/Game/Dakar/Gens/Images", unreal.Texture2D)
    poses = []
    for q in F:
        m = materiau("M_" + q)
        m.set_editor_property("blend_mode", unreal.BlendMode.BLEND_MASKED) # cheveux et cils
        m.set_editor_property("opacity_mask_clip_value", 0.45)
        t = image(m, T, q, -600, 0)
        sortir(t, "RGB", MP.MP_BASE_COLOR)
        sortir(t, "A", MP.MP_OPACITY_MASK)
        constante(m, MP.MP_ROUGHNESS, 0.75)
        d = "/Game/Dakar/Gens/" + q
        importer(["gens/%s.glb" % q], d)
        A = cherche(d, unreal.StaticMesh)
        N = {q: finir(m)}
        for k in range(25):
            x = A["%s_%02d" % (q, k)]
            habiller(x, N)
            EAL.save_loaded_asset(x)
            poses.append(x)
    a = unreal.get_editor_subsystem(unreal.EditorActorSubsystem).spawn_actor_from_class(classe, unreal.Vector(RUE[0] * 100, RUE[1] * 100, 0))
    a.set_actor_label("Rue vivante")
    plat = lambda L: [float(v) for p in L for v in p]
    for k, v in dict(coin=[float(V["coin"][0]), float(V["coin"][1]), float(V["pas"])], relief=[float(h) for h in V["relief"]], files=plat(V["files"]), fins_files=V["fins_files"], bouts=V["bouts"],
            trottoirs=plat(V["trottoirs"]), fins_trottoirs=V["fins_trottoirs"], maillages_autos=[maillage_auto(n, M) for n in CIRCULE],
            fiches_autos=[float(v) for n, q in CIRCULE.items() for v in q + (n in PEINTS,)], teintes=[unreal.LinearColor(*c, 1) for c in J["couleurs"]["autos"]],
            poses=poses, longueurs_pas=[float(F[q]["pas"]) for q in F]).items():
        a.set_editor_property(k, v)
    dire(len(V["fins_files"]), "files,", len(V["fins_trottoirs"]), "trottoirs,", len(F), "personnes,", len(poses), "poses")

def etape(nom, f, *a):
    try:
        r = f(*a)
        dire("OK", nom)
        return r
    except Exception:
        dire("ERREUR", nom, "\n" + traceback.format_exc())
        raise

def tout():
    dire("Unreal", unreal.SystemLibrary.get_engine_version())
    J = json.load(open(os.path.join(EXP, "s_1_-1.json"), encoding="utf-8"))
    tx = ["textures/" + f for f in sorted(os.listdir(os.path.join(EXP, "textures")))] + ["goudron_1_-1.png"] + ["objets/" + f for f in sorted(os.listdir(os.path.join(EXP, "objets"))) if f.endswith(".png")]
    etape("import des images", importer, tx, "/Game/Dakar/Images")
    T = cherche("/Game/Dakar/Images", unreal.Texture2D)
    for n in list(T): # Unreal peut changer un nom : tiret -> soulignement
        T.setdefault(n.replace("goudron_1__1", "goudron_1_-1"), T[n])
    for n, t in T.items():
        nor, lin = n.endswith(("_n", "_nor")), n.endswith("_r") or n.startswith(("goudron", "bruit"))
        if nor or lin:
            t.set_editor_property("srgb", False)
            t.set_editor_property("compression_settings", unreal.TextureCompressionSettings.TC_NORMALMAP if nor else unreal.TextureCompressionSettings.TC_VECTOR_DISPLACEMENTMAP)
        if nor:
            t.set_editor_property("flip_green_channel", True) # images faites pour OpenGL
        EAL.save_loaded_asset(t)
    M = etape("matieres", matieres, T)
    etape("import du kit", importer, ["kit.glb"], "/Game/Dakar/Kit")
    etape("import du quartier", importer, ["s_1_-1.glb"], "/Game/Dakar/Secteur")
    K, S = cherche("/Game/Dakar/Kit", unreal.StaticMesh), cherche("/Game/Dakar/Secteur", unreal.StaticMesh)
    dire(len(K), "pieces de facade sur", len(J["facades"]), ";", len(S), "morceaux de quartier")
    for m in list(K.values()) + list(S.values()):
        habiller(m, M)
        nanite(m)
        if m in S.values():
            m.get_editor_property("body_setup").set_editor_property("collision_trace_flag", unreal.CollisionTraceFlag.CTF_USE_COMPLEX_AS_SIMPLE)
        EAL.save_loaded_asset(m)
    b = S["relief"].get_bounding_box()
    dire("relief : x", round(b.min.x), round(b.max.x), "y", round(b.min.y), round(b.max.y), "; attendu 76500 153900 -77100 300")
    if abs(b.min.x - 76500) > 50 or abs(b.min.y + 77100) > 50:
        raise RuntimeError("le repere n est pas celui prevu : ne pas poser les facades")
    niveau = unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
    if EAL.does_asset_exist("/Game/Dakar/Plateau"):
        niveau.load_level("/Game/Dakar/Plateau")
        A = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
        A.destroy_actors([a for a in A.get_all_level_actors() if not isinstance(a, unreal.WorldSettings)])
    else:
        niveau.new_level("/Game/Dakar/Plateau")
    E = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    for n, m in S.items():
        if not n.startswith("loin"): # version simple des facades : les vraies pieces la remplacent
            E.spawn_actor_from_object(m, unreal.Vector(0, 0, 0)).set_actor_label(n)
    dire("OK quartier pose")
    total, haut = 0, hauteur_sol()
    for n, L in J["facades"].items():
        if n not in K:
            dire("ATTENTION piece absente", n)
            continue
        total += serie("facade_" + n, K[n], [transfo(e) for e in L], [J["murs"][int(e[12])] + J["fers"][int(e[13])] + [haut(e[3], e[11])] for e in L])
    dire(total, "morceaux de facade poses sur", sum(len(L) for L in J["facades"].values()))
    etape("arbres, voitures garees et mobilier", objets, J, M)
    etape("lumiere", lumiere)
    etape("voiture", voiture, M)
    etape("circulation et passants", rue_vivante, J, M)
    p = E.spawn_actor_from_class(unreal.PlayerStart, unreal.Vector(115200, -19000, 1500), unreal.Rotator(roll=0, pitch=0, yaw=90))
    p.set_actor_label("Depart")
    niveau.save_current_level()
    EAL.save_directory("/Game/Dakar")
    unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).set_level_viewport_camera_info(unreal.Vector(125000, -20500, 1100), unreal.Rotator(roll=0, pitch=2, yaw=31))
    dire("TERMINE")

try:
    tout()
except Exception:
    dire("ARRET", "\n" + traceback.format_exc())
