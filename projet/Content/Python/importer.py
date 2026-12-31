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
            x = noeud(m, unreal.MaterialExpressionMultiply, -600, 0)
            relier(c, "RGB", x, "A")
            relier(v, "", x, "B")
            if i0 is not None: # couleur propre a chaque maison
                q = noeud(m, unreal.MaterialExpressionPerInstanceCustomData3Vector, -600, 300, data_index=i0)
                y = noeud(m, unreal.MaterialExpressionMultiply, -350, 0)
                relier(x, "", y, "A")
                relier(q, "", y, "B")
                x = y
            sortir(x, "", MP.MP_BASE_COLOR)
            sortir(image(m, T, "kit" + k + "_n", -900, 500, genre=N), "RGB", MP.MP_NORMAL)
            sortir(image(m, T, "kit" + k + "_r", -900, 800, genre=G), "G", MP.MP_ROUGHNESS)
            M[g + k] = finir(m, U)
    m = materiau("M_verre")
    sortir(noeud(m, unreal.MaterialExpressionConstant3Vector, -500, 0, constant=unreal.LinearColor(0.03, 0.045, 0.05, 1)), "", MP.MP_BASE_COLOR)
    constante(m, MP.MP_ROUGHNESS, 0.07)
    M["verre"] = finir(m, U)
    # sol : goudron sur les rues, sable ailleurs
    m = materiau("M_sol")
    uv = noeud(m, unreal.MaterialExpressionTextureCoordinate, -1500, 0, u_tiling=774 / 4.0, v_tiling=774 / 4.0)
    un = noeud(m, unreal.MaterialExpressionTextureCoordinate, -1500, 900)
    g = image(m, T, "goudron_1_-1", -1300, 900, un, G)
    s = noeud(m, unreal.MaterialExpressionSmoothStep, -1000, 900, const_min=0.49, const_max=0.51)
    relier(g, "R", s, "Value")
    for a, b, y, genre, p in (("worn_asphalt_diff", "gravelly_sand_diff", 0, None, MP.MP_BASE_COLOR), ("worn_asphalt_nor", "gravelly_sand_nor", 450, N, MP.MP_NORMAL)):
        l = noeud(m, unreal.MaterialExpressionLinearInterpolate, -600, y)
        relier(image(m, T, a, -1200, y, uv, genre), "RGB", l, "A")
        relier(image(m, T, b, -900, y, uv, genre), "RGB", l, "B")
        relier(s, "", l, "Alpha")
        sortir(l, "", p)
    constante(m, MP.MP_ROUGHNESS, 0.9)
    M["sol"] = finir(m, U[1:])
    for n, c, r in (("toit", (.42, .38, .32), .95), ("trottoir", (.32, .30, .27), .9), ("marquage", (.62, .62, .57), .8), ("boutique", (.45, .42, .37), .8), ("verre_tour", (.05, .08, .1), .08)):
        m = materiau("M_" + n)
        sortir(noeud(m, unreal.MaterialExpressionConstant3Vector, -500, 0, constant=unreal.LinearColor(*c, 1)), "", MP.MP_BASE_COLOR)
        constante(m, MP.MP_ROUGHNESS, r)
        M[n] = finir(m, U[1:])
    m = materiau("M_facade_loin")
    sortir(noeud(m, unreal.MaterialExpressionVertexColor, -500, 0), "", MP.MP_BASE_COLOR)
    constante(m, MP.MP_ROUGHNESS, 0.9)
    M["facade_loin"] = finir(m, U[1:])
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
        c.set_editor_property("num_custom_data_floats", 6)
    c.add_instances(transformations, False, True)
    if couleurs:
        for i, q in enumerate(couleurs):
            for k in range(6):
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
    tx = ["textures/" + f for f in sorted(os.listdir(os.path.join(EXP, "textures")))] + ["goudron_1_-1.png"]
    etape("import des images", importer, tx, "/Game/Dakar/Images")
    T = cherche("/Game/Dakar/Images", unreal.Texture2D)
    for n in list(T): # Unreal peut changer un nom : tiret -> soulignement
        T.setdefault(n.replace("goudron_1__1", "goudron_1_-1"), T[n])
    for n, t in T.items():
        nor, lin = n.endswith(("_n", "_nor")), n.endswith("_r") or n.startswith("goudron")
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
    total = 0
    for n, L in J["facades"].items():
        if n not in K:
            dire("ATTENTION piece absente", n)
            continue
        total += serie("facade_" + n, K[n], [transfo(e) for e in L], [J["murs"][int(e[12])] + J["fers"][int(e[13])] for e in L])
    dire(total, "morceaux de facade poses sur", sum(len(L) for L in J["facades"].values()))
    # reperes simples, a remplacer par de vrais modeles : arbres, voitures, mobilier
    cube = EAL.load_asset("/Engine/BasicShapes/Cube")
    arbres = "ficus neem neem2 nebeday flamboyant manguier badamier cailcedrat palmier cocotier".split()
    for n, L in J["objets"].items():
        t = (0.4, 0.4, 5) if n in arbres else (4.2, 1.7, 1.4) if n.startswith("t_") else (0.4, 0.4, 1)
        serie("repere_" + n, cube, [unreal.Transform(unreal.Vector(e[0] * 100, e[2] * 100, e[1] * 100 + t[2] * 50), unreal.Rotator(roll=0, pitch=0, yaw=90 - math.degrees(e[3])), unreal.Vector(*t)) for e in L])
    dire("OK reperes")
    etape("lumiere", lumiere)
    etape("voiture", voiture, M)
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
