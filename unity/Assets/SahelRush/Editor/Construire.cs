// Sahel Rush : construit le quartier du Plateau dans Unity, puis le jeu Windows.
// Menu "Sahel Rush", ou "1 - Construire Dakar.bat". Tout est ecrit dans unity/resultat-unity.txt.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Sahel;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SahelRush
{
	public static class Construire
	{
		const string D = "Assets/Dakar", Secteur = "1_-1";
		static readonly string Racine = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
		static readonly string Exp = Path.GetFullPath(Path.Combine(Racine, "..", "export"));
		static readonly string Sortie = Path.Combine(Racine, "resultat-unity.txt");
		static DateTime debut;
		static int alertes;

		static void Dire(string t)
		{
			t = "[" + (int)(DateTime.Now - debut).TotalSeconds + " s] " + t;
			Debug.Log(t);
			File.AppendAllText(Sortie, t + "\n");
		}
		static void Alerte(string t) { ++alertes; Dire("ATTENTION " + t); }

		[MenuItem("Sahel Rush/1 - Construire le quartier")]
		public static void Quartier() => Proteger(ConstruireQuartier);
		[MenuItem("Sahel Rush/2 - Fabriquer le jeu Windows")]
		public static void Jeu() => Proteger(FabriquerJeu);
		public static void Tout() => Proteger(() => { ConstruireQuartier(); FabriquerJeu(); });

		static void Proteger(Action f)
		{
			debut = DateTime.Now;
			alertes = 0;
			File.WriteAllText(Sortie, "");
			try
			{
				Dire("Unity " + Application.unityVersion);
				f();
				Dire("TERMINE, " + alertes + " alertes");
			}
			catch (Exception e)
			{
				Dire("ARRET " + e);
				if (Application.isBatchMode) EditorApplication.Exit(1);
			}
		}

		static void ConstruireQuartier()
		{
			foreach (string d in new[] { "", "/Images", "/Matieres", "/Modeles" }) Directory.CreateDirectory(Path.Combine(Racine, D + d));
			AssetDatabase.Refresh();
			Reglages();
			var J = Json.Lire(File.ReadAllText(Path.Combine(Exp, "s_" + Secteur + ".json")));
			string vie = File.ReadAllText(Path.Combine(Exp, "vie_" + Secteur + ".json"));
			var V = Json.Lire(vie);
			Dictionary<string, Texture2D> T = Images();
			Dire(T.Count + " images");
			Dictionary<string, Material> M = Matieres(T);
			Dire(M.Count + " matieres");

			var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
			Renderer[] simples = PoserSecteur(M);
			var Q = ScriptableObject.CreateInstance<Quartier>();
			PoserFacades(J, M, Plan.Lire(V), Q);
			PoserObjets(J, V, M, Q);
			AssetDatabase.CreateAsset(Q, D + "/Quartier.asset");
			var s = new GameObject("Series").AddComponent<Series>();
			s.quartier = Q;
			s.simples = simples;
			Lumiere();
			Voiture v = PoserVoiture(M);
			RueVivante r = PoserRue(J, vie, v, M);
			Joueur h = PoserHeros(v, r, M);
			var ph = new GameObject("Photos").AddComponent<Photos>();
			ph.voiture = v;
			ph.rue = r;
			ph.heros = h;
			var e = new GameObject("Affichage").AddComponent<Affichage>();
			e.voiture = v;
			e.heros = h;
			e.rue = r;
			e.sol = Copie("carte_" + Secteur + ".bytes");
			e.noms = Copie("noms_" + Secteur + ".json");
			var c = new GameObject("Course").AddComponent<CourseVelo>();
			c.voiture = v;
			c.rue = r;
			c.heros = h;
			c.carte = e;
			e.velo = c;
			c.sable = M["sable"];
			c.mat = M["velo"];
			c.feuille = M["feuillage"];
			c.mer = M["mer"];
			c.poudre = M["poudre"];
			c.nuage = M["nuage"];
			// quelques nuages blancs autour de la ville
			Mesh n = Nuages.Faire(26, 11);
			AssetDatabase.DeleteAsset(D + "/Modeles/nuages.asset");
			AssetDatabase.CreateAsset(n, D + "/Modeles/nuages.asset");
			var ciel = new GameObject("Nuages");
			ciel.transform.position = new Vector3(1152, 0, 384);
			ciel.AddComponent<MeshFilter>().sharedMesh = n;
			var rn = ciel.AddComponent<MeshRenderer>();
			rn.sharedMaterial = M["nuage"];
			rn.shadowCastingMode = ShadowCastingMode.Off;
			if (!EditorSceneManager.SaveScene(scene, D + "/Plateau.unity")) throw new Exception("niveau non enregistre");
			EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(D + "/Plateau.unity", true) };
			AssetDatabase.SaveAssets();
			Dire("OK quartier");
		}

		static TextAsset Copie(string f)
		{
			File.Copy(Path.Combine(Exp, f), Path.Combine(Racine, D, f), true);
			AssetDatabase.ImportAsset(D + "/" + f);
			return AssetDatabase.LoadAssetAtPath<TextAsset>(D + "/" + f);
		}

		// ---------- reglages du rendu
		static void Reglages()
		{
			PlayerSettings.colorSpace = ColorSpace.Linear;
			PlayerSettings.companyName = PlayerSettings.productName = "Sahel Rush";
			PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
			PlayerSettings.defaultScreenWidth = 1920;
			PlayerSettings.defaultScreenHeight = 1080;
			string a = D + "/Rendu.asset", b = D + "/Rendu_Image.asset";
			AssetDatabase.DeleteAsset(a);
			AssetDatabase.DeleteAsset(b);
			var R = ScriptableObject.CreateInstance<UniversalRendererData>();
			AssetDatabase.CreateAsset(R, b);
			R.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
			if (!R.postProcessData) Alerte("effets d image absents");
			// ombres de contact (SSAO) : la classe n est pas publique dans URP
			Type ao = typeof(UniversalRendererData).Assembly.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion");
			if (ao == null) Alerte("ombres de contact absentes");
			else
			{
				var f = (ScriptableRendererFeature)ScriptableObject.CreateInstance(ao);
				f.name = "Ombres de contact";
				AssetDatabase.AddObjectToAsset(f, R);
				R.rendererFeatures.Add(f);
			}
			EditorUtility.SetDirty(R);
			UniversalRenderPipelineAsset P = UniversalRenderPipelineAsset.Create(R);
			AssetDatabase.CreateAsset(P, a);
			P.shadowDistance = 160;
			var S = new SerializedObject(P);
			void Mettre(string n, int v)
			{
				SerializedProperty p = S.FindProperty(n);
				if (p == null) Alerte("reglage inconnu " + n);
				else if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = v != 0;
				else p.intValue = v;
			}
			Mettre("m_MSAA", 4);
			Mettre("m_SupportsHDR", 1);
			Mettre("m_MainLightShadowmapResolution", 4096);
			Mettre("m_ShadowCascadeCount", 4);
			Mettre("m_SoftShadowsSupported", 1);
			S.ApplyModifiedPropertiesWithoutUndo();
			AssetDatabase.SaveAssets();
			GraphicsSettings.defaultRenderPipeline = P;
			int niveau = QualitySettings.GetQualityLevel();
			for (int i = 0; i < QualitySettings.names.Length; ++i)
			{
				QualitySettings.SetQualityLevel(i, false);
				QualitySettings.renderPipeline = P;
				QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
			}
			QualitySettings.SetQualityLevel(niveau, false);
			Dire("OK reglages");
		}

		// ---------- images
		static Dictionary<string, Texture2D> Images()
		{
			var F = Directory.GetFiles(Path.Combine(Exp, "textures")).Concat(Directory.GetFiles(Path.Combine(Exp, "objets"), "*.png")).Concat(Directory.GetFiles(Path.Combine(Exp, "gens"), "*.png")).Append(Path.Combine(Exp, "goudron_" + Secteur + ".png")).ToList();
			foreach (string f in F) File.Copy(f, Path.Combine(Racine, D, "Images", Path.GetFileName(f)), true);
			AssetDatabase.Refresh();
			var T = new Dictionary<string, Texture2D>();
			foreach (string f in F)
			{
				string n = Path.GetFileNameWithoutExtension(f), c = D + "/Images/" + Path.GetFileName(f);
				if (!(AssetImporter.GetAtPath(c) is TextureImporter t)) { Alerte("image refusee " + c); continue; }
				bool relief = n.EndsWith("_n") || n.EndsWith("_nor"), carte = n.StartsWith("goudron"), coupe = n == "v_feuilles" || f.Contains(Path.DirectorySeparatorChar + "gens" + Path.DirectorySeparatorChar);
				t.textureType = TextureImporterType.Default; // les reliefs sont lus tels quels par Commun.hlsl
				t.sRGBTexture = !(relief || carte || n.EndsWith("_r") || n == "bruit");
				t.wrapMode = carte ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
				t.anisoLevel = 8;
				t.maxTextureSize = n == "heros" ? 4096 : 2048; // le visage du joueur se voit de pres
				t.mipmapEnabled = true;
				t.textureCompression = carte ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
				if (coupe)
				{
					t.alphaIsTransparency = true;
					t.mipMapsPreserveCoverage = true;
					t.alphaTestReferenceValue = n == "v_feuilles" ? 0.38f : 0.45f;
				}
				t.SaveAndReimport();
				T[n] = AssetDatabase.LoadAssetAtPath<Texture2D>(c);
			}
			return T;
		}

		// ---------- matieres
		static Dictionary<string, Material> Matieres(Dictionary<string, Texture2D> T)
		{
			var M = new Dictionary<string, Material>();
			Material Neuve(string nom, string genre, params (string, string)[] images)
			{
				Shader s = Shader.Find("SahelRush/" + genre);
				if (!s) throw new Exception("shader absent ou en erreur : " + genre);
				var m = new Material(s) { name = nom, enableInstancing = true };
				foreach (var (k, i) in images) if (T.ContainsKey(i)) m.SetTexture(k, T[i]); else Alerte("image absente " + i + " pour " + nom);
				M[nom] = m;
				return m;
			}
			void Simple(string nom, float r, float v, float b, float rugueux, float metal = 0, float sommets = 0, float lueur = 0)
			{
				Material m = Neuve(nom, "Simple");
				m.SetVector("_Couleur", new Vector4(r, v, b, 1)); // couleurs lineaires
				m.SetFloat("_Rugueux", rugueux);
				m.SetFloat("_Metal", metal);
				m.SetFloat("_Sommets", sommets);
				m.SetFloat("_Lueur", lueur);
			}
			foreach (string k in new[] { "0", "1" })
			{
				var I = new[] { ("_Image", "kit" + k), ("_Relief", "kit" + k + "_n"), ("_Brillant", "kit" + k + "_r"), ("_Bruit", "bruit") };
				Neuve("mur" + k, "Mur", I);
				Neuve("matiere" + k, "Mur", I).SetFloat("_Blanc", 1);
				Neuve("fer" + k, "Fer", I);
			}
			Simple("verre", .03f, .045f, .05f, .07f);
			Material dalle = Neuve("toit", "Toit", ("_Bruit", "bruit")); // terrasse : ciment sale, taches de pluie
			dalle.SetVector("_Couleur", new Vector4(.42f, .38f, .32f, 1));
			dalle.SetFloat("_Rugueux", .95f);
			Simple("cable", .02f, .02f, .02f, .6f);
			Simple("marquage", .48f, .47f, .43f, .8f);
			Simple("verre_tour", .05f, .08f, .1f, .08f);
			Neuve("sol", "Sol", ("_Image", "worn_asphalt_diff"), ("_Relief", "worn_asphalt_nor"), ("_Sable", "gravelly_sand_diff"), ("_Bruit", "bruit"), ("_Carte", "goudron_" + Secteur)).SetFloat("_Rugueux", .9f);
			Neuve("trottoir", "Trottoir", ("_Image", "interlocking_concrete_pavers_diff"), ("_Relief", "interlocking_concrete_pavers_nor"), ("_Bruit", "bruit")).SetFloat("_Rugueux", .88f);
			Neuve("boutique", "Boutique", ("_Image", "boutiques")).SetFloat("_Rugueux", .7f);
			Neuve("divers", "Peint").SetFloat("_Rugueux", .9f);
			Neuve("facade_loin", "Immeuble", ("_Image", "facades"), ("_Relief", "facades_n"), ("_Bruit", "bruit")).SetFloat("_Rugueux", .88f);
			Neuve("lointain", "Lointain", ("_Bruit", "bruit")).SetFloat("_Rugueux", .95f);
			Material mer = Neuve("mer", "Mer", ("_Bruit", "bruit"));
			mer.SetFloat("_Rugueux", .16f);
			mer.SetVector("_Couleur", new Vector4(.018f, .062f, .075f, 1));
			Neuve("sable", "Sable", ("_Sable", "gravelly_sand_diff"), ("_Relief", "gravelly_sand_nor"), ("_Bruit", "bruit")).SetFloat("_Rugueux", .93f);
			Neuve("poudre", "Poussiere");
			Neuve("nuage", "Nuage");
			Simple("velo", 1, 1, 1, .48f, 0, 1);
			Simple("feuillage", 1, 1, 1, .95f, 0, 1);
			Neuve("objet", "Objet").SetFloat("_Rugueux", .6f);
			foreach (string n in T.Keys.Where(n => n.StartsWith("t_") || n.StartsWith("carr"))) Neuve(n, "Objet", ("_Image", n)).SetFloat("_Rugueux", n.StartsWith("carr") ? .55f : .3f);
			Material f = Neuve("feuille", "Feuille", ("_Image", "v_feuilles"));
			f.SetFloat("_Coupe", .38f);
			f.SetFloat("_Rugueux", .8f);
			foreach (string n in new[] { "ecorce", "stipe" }) Neuve(n, "Simple", ("_Image", "v_" + n)).SetFloat("_Rugueux", .95f);
			// la voiture du joueur : la couleur est peinte dans les sommets
			Simple("mat", 1, 1, 1, .75f, 0, 1);
			Simple("laque", 1, 1, 1, .22f, .15f, 1);
			Simple("pneu", 1, 1, 1, .9f, 0, 1);
			Simple("metal", 1, 1, 1, .32f, .9f, 1);
			Simple("feu", 1, 1, 1, .4f, 0, 1, 1.5f);
			Simple("stop", 1, 1, 1, .4f, 0, 1, 1.5f);
			foreach (string n in Json.Lire(File.ReadAllText(Path.Combine(Exp, "gens", "fiche.json"))).Keys.Append("heros").Where(n => T.ContainsKey(n)))
			{
				Material m = Neuve(n, "Simple", ("_Image", n));
				m.SetFloat("_Coupe", .45f); // cheveux et cils
				m.SetFloat("_Rugueux", .75f);
			}
			foreach (var q in M) AssetDatabase.CreateAsset(q.Value, D + "/Matieres/" + q.Key + ".mat");
			return M;
		}

		// ---------- modeles : jeu (x, y, z) -> Unity (x, y, -z), donc triangles retournes
		class Piece { public Mesh maille; public Material[] matieres; }

		static Dictionary<string, Piece> Modeles(string fichier, Dictionary<string, Material> M)
		{
			var R = new Dictionary<string, Piece>();
			string sortie = D + "/Modeles/" + fichier.Replace('/', '_').Replace(".glb", ".asset");
			AssetDatabase.DeleteAsset(sortie);
			bool premier = true;
			foreach (Modele3D m in Glb.Lire(Path.Combine(Exp, fichier)))
			{
				int n = m.morceaux.Sum(p => p.V.Length / 3), e = 0;
				var V = new Vector3[n];
				var N = new Vector3[n];
				var C = m.morceaux.Any(p => p.C != null) ? new Color[n] : null;
				Vector2[] Plan2(Func<Morceau, float[]> u) => m.morceaux.Any(p => u(p) != null) ? new Vector2[n] : null;
				Vector2[] U = Plan2(p => p.U), U1 = Plan2(p => p.U1), U2 = Plan2(p => p.U2);
				foreach (Morceau p in m.morceaux)
				{
					int k = p.V.Length / 3;
					void Copier(float[] s, Vector2[] d) { if (s != null) for (int i = 0; i < k; ++i) d[e + i] = new Vector2(s[i * 2], s[i * 2 + 1]); }
					for (int i = 0; i < k; ++i)
					{
						V[e + i] = new Vector3(p.V[i * 3], p.V[i * 3 + 1], -p.V[i * 3 + 2]);
						N[e + i] = new Vector3(p.N[i * 3], p.N[i * 3 + 1], -p.N[i * 3 + 2]);
						if (C != null) C[e + i] = p.C != null ? new Color(p.C[i * 4], p.C[i * 4 + 1], p.C[i * 4 + 2], p.C[i * 4 + 3]) : Color.white;
					}
					Copier(p.U, U);
					Copier(p.U1, U1);
					Copier(p.U2, U2);
					e += k;
				}
				var a = new Mesh { name = m.nom, indexFormat = n > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
				a.SetVertices(V);
				a.SetNormals(N);
				if (C != null) a.SetColors(C);
				if (U != null) a.SetUVs(0, U);
				if (U1 != null) a.SetUVs(1, U1);
				if (U2 != null) a.SetUVs(2, U2);
				a.subMeshCount = m.morceaux.Count;
				e = 0;
				for (int s = 0; s < m.morceaux.Count; ++s)
				{
					Morceau p = m.morceaux[s];
					var I = new int[p.I.Length];
					for (int i = 0; i < I.Length; i += 3) { I[i] = p.I[i]; I[i + 1] = p.I[i + 2]; I[i + 2] = p.I[i + 1]; }
					a.SetTriangles(I, s, false, e);
					e += p.V.Length / 3;
				}
				a.RecalculateBounds();
				if (premier) AssetDatabase.CreateAsset(a, sortie); else AssetDatabase.AddObjectToAsset(a, sortie);
				premier = false;
				R[m.nom] = new Piece { maille = a, matieres = m.morceaux.Select(p => { if (M.ContainsKey(p.matiere)) return M[p.matiere]; Alerte("matiere inconnue " + p.matiere); return M["toit"]; }).ToArray() };
			}
			return R;
		}

		static GameObject Poser(string nom, Piece p, Transform pere, int couche = 0, bool choc = false)
		{
			var g = new GameObject(nom) { layer = couche };
			g.transform.SetParent(pere, false);
			g.AddComponent<MeshFilter>().sharedMesh = p.maille;
			g.AddComponent<MeshRenderer>().sharedMaterials = p.matieres;
			if (choc) g.AddComponent<MeshCollider>().sharedMesh = p.maille;
			return g;
		}

		static Renderer[] PoserSecteur(Dictionary<string, Material> M)
		{
			Dictionary<string, Piece> S = Modeles("s_" + Secteur + ".glb", M);
			Transform pere = new GameObject("Plateau").transform;
			var simples = new Renderer[S.Keys.Count(n => n.StartsWith("loin_"))];
			foreach (var q in S)
			{
				bool sol = q.Key == "relief" || q.Key.StartsWith("trottoirs"), mur = q.Key.StartsWith("loin") || q.Key.StartsWith("cachees") || q.Key.StartsWith("divers");
				GameObject g = Poser(q.Key, q.Value, pere, sol ? 8 : mur ? 9 : 0, sol || mur);
				if (q.Key == "relief" || q.Key == "cables" || q.Key.StartsWith("marques")) g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
				if (q.Key.StartsWith("loin_")) simples[int.Parse(q.Key.Substring(5))] = g.GetComponent<Renderer>();
			}
			// la vraie ville autour, en volumes simples, et l ocean
			foreach (var q in Modeles("autour_" + Secteur + ".glb", M)) Poser(q.Key, q.Value, pere).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
			GameObject mer = GameObject.CreatePrimitive(PrimitiveType.Plane);
			mer.name = "Ocean";
			UnityEngine.Object.DestroyImmediate(mer.GetComponent<Collider>());
			mer.transform.SetParent(pere, false);
			mer.transform.position = new Vector3(1152, 0, 384);
			mer.transform.localScale = new Vector3(1200, 1, 1200); // 12 km
			mer.GetComponent<Renderer>().sharedMaterial = M["mer"];
			mer.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
			Bounds b = S["relief"].maille.bounds;
			Dire(S.Count + " morceaux de quartier ; relief x " + b.min.x + " a " + b.max.x + ", z " + b.min.z + " a " + b.max.z + " ; attendu 765 a 1539, -3 a 771");
			if (Mathf.Abs(b.min.x - 765) > 1 || Mathf.Abs(b.max.z - 771) > 1) throw new Exception("le repere n est pas celui prevu");
			return simples;
		}

		static Matrix4x4 Pose(double[] e) // 3 lignes de 4 nombres, repere du jeu
		{
			var m = Matrix4x4.identity;
			for (int l = 0; l < 3; ++l) for (int c = 0; c < 4; ++c) m[l, c] = (float)e[l * 4 + c] * ((l == 2) != (c == 2) ? -1 : 1);
			return m;
		}

		static Lot NouveauLot(Piece p, List<Matrix4x4> poses, List<Vector4> teintes, List<Vector4> fers, float loin, int bloc)
		{
			var b = new Bounds();
			for (int i = 0; i < poses.Count; ++i)
				for (int k = 0; k < 8; ++k)
				{
					Vector3 x = poses[i].MultiplyPoint3x4(p.maille.bounds.center + Vector3.Scale(p.maille.bounds.extents, new Vector3((k & 1) * 2 - 1, (k & 2) - 1, (k >> 1 & 2) - 1)));
					if (i + k == 0) b = new Bounds(x, Vector3.zero); else b.Encapsulate(x);
				}
			return new Lot { maille = p.maille, matieres = p.matieres, poses = poses.ToArray(), teintes = teintes.ToArray(), fers = fers?.ToArray(), bornes = b, loin = loin, bloc = bloc };
		}

		const int ParLot = 250; // assez petit pour tous les appareils

		static Vector4[] Couleurs(object o) => ((List<object>)o).Select(c => { double[] q = Json.Nombres(c); return new Vector4((float)q[0], (float)q[1], (float)q[2], 1); }).ToArray();

		static void PoserFacades(Dictionary<string, object> J, Dictionary<string, Material> M, Plan plan, Quartier Q)
		{
			Dictionary<string, Piece> K = Modeles("kit.glb", M);
			Vector4[] murs = Couleurs(J["murs"]), fers = Couleurs(J["fers"]);
			var blocs = Json.Lire(File.ReadAllText(Path.Combine(Exp, "blocs_" + Secteur + ".json")));
			int total = 0;
			foreach (var q in (Dictionary<string, object>)J["facades"])
			{
				if (!K.ContainsKey(q.Key)) { Alerte("piece absente " + q.Key); continue; }
				var L = (List<object>)q.Value;
				double[] B = Json.Nombres(blocs[q.Key]); // bloc, nombre, bloc, nombre...
				int i = 0;
				for (int b = 0; b < B.Length; b += 2)
				{
					int fin = i + (int)B[b + 1];
					while (i < fin)
					{
						var P = new List<Matrix4x4>();
						var T = new List<Vector4>();
						var F = new List<Vector4>();
						for (; i < fin && P.Count < ParLot; ++i)
						{
							double[] e = Json.Nombres(L[i]);
							P.Add(Pose(e));
							Vector4 c = murs[(int)e[12]];
							c.w = (float)plan.Haut(e[3], e[11]);
							T.Add(c);
							F.Add(fers[(int)e[13]]);
						}
						total += P.Count;
						Q.lots.Add(NouveauLot(K[q.Key], P, T, F, 0, (int)B[b]));
					}
				}
				if (i != L.Count) Alerte(q.Key + " : " + i + " poses sur " + L.Count);
			}
			Dire(total + " morceaux de facade en " + Q.lots.Count + " lots");
		}

		static readonly HashSet<string> Fixes = new HashSet<string> { "t_tata", "t_horaire", "t_ddd", "carrapide2", "m_tissus", "m_fruits", "m_poisson", "kiosque", "station", "abri_terminus", "racines0", "racines1", "racines2" }; // deja peints
		static readonly HashSet<string> SansChoc = new HashSet<string> { "m_bache", "massif", "bougain", "bougain2", "laurier", "haie", "racines0", "racines1", "racines2" };
		static readonly HashSet<string> Creux = new HashSet<string> { "station", "abri_terminus" }; // on passe dessous

		static double[] PoseObjet(double[] e) // x, y, z, angle, taille, variante
		{
			double a = Math.Cos(e[3]) * e[4], b = Math.Sin(e[3]) * e[4];
			if (e[5] >= 1200) // deux roues sur le trottoir : la voiture penche
			{
				double r = e[5] < 2400 ? 0.098 : -0.098, c = Math.Cos(r), d = Math.Sin(r);
				return new[] { a * c, -a * d, b, e[0], e[4] * d, e[4] * c, 0, e[1], -b * c, b * d, a, e[2] };
			}
			return new[] { a, 0, b, e[0], 0, e[4], 0, e[1], -b, 0, a, e[2] };
		}

		static Piece Objet(string n, Dictionary<string, Material> M) => Modeles("objets/" + n + ".glb", M).Values.First();

		static void PoserObjets(Dictionary<string, object> J, Dictionary<string, object> V, Dictionary<string, Material> M, Quartier Q)
		{
			var oter = (Dictionary<string, object>)V["oter"]; // bouchent une voie
			var couleurs = ((Dictionary<string, object>)J["couleurs"]).ToDictionary(q => q.Key, q => Couleurs(q.Value));
			Transform pere = new GameObject("Chocs").transform;
			var deja = new Dictionary<string, Piece>();
			int total = 0, avant = Q.lots.Count;
			foreach (var q in (Dictionary<string, object>)J["objets"])
			{
				string n = q.Key, g = n.StartsWith("barriere") ? "barriere" : n;
				bool auto = n.StartsWith("t_") || n.StartsWith("carr");
				if (!deja.ContainsKey(g)) deja[g] = Objet(g, M);
				Piece p = deja[g];
				Mesh legere = File.Exists(Path.Combine(Exp, "objets", "loin_" + g + ".glb")) ? Objet("loin_" + g, M).maille : null;
				var sans = new HashSet<int>(oter.ContainsKey(n) ? Json.Nombres(oter[n]).Select(x => (int)x) : new int[0]);
				Vector4[] C = couleurs[auto ? "autos" : couleurs.ContainsKey(g) ? g : "stands"];
				Bounds b = p.maille.bounds;
				bool arbre = p.matieres.Contains(M["ecorce"]) || p.matieres.Contains(M["stipe"]), grand = b.size.y > 5;
				float loin = auto ? 380 : arbre && grand ? 700 : grand ? 350 : 140;
				var groupes = ((List<object>)q.Value).Select((o, i) => (i, e: Json.Nombres(o))).Where(x => !sans.Contains(x.i)).GroupBy(x => (Math.Floor(x.e[0] / 64), Math.Floor(x.e[2] / 64)));
				foreach (var gr in groupes)
				{
					var L = gr.ToList();
					for (int i = 0; i < L.Count; i += ParLot)
					{
						var morceau = L.Skip(i).Take(ParLot).ToList();
						Q.lots.Add(NouveauLot(p, morceau.Select(x => Pose(PoseObjet(x.e))).ToList(), morceau.Select(x => Fixes.Contains(n) ? Vector4.one : C[(int)x.e[5] % 1200 % C.Length]).ToList(), null, loin, -1));
						Q.lots[Q.lots.Count - 1].legere = legere;
						total += morceau.Count;
					}
					if (SansChoc.Contains(g)) continue;
					foreach (var x in L)
					{
						Matrix4x4 m = Pose(PoseObjet(x.e));
						var c = new GameObject(n) { layer = 9 };
						c.transform.SetParent(pere, false);
						c.transform.SetPositionAndRotation(m.GetColumn(3), Quaternion.LookRotation(m.GetColumn(2), m.GetColumn(1)));
						c.transform.localScale = Vector3.one * (float)x.e[4];
						if (grand && !auto && !Creux.Contains(n)) // tronc ou poteau
						{
							var t = c.AddComponent<CapsuleCollider>();
							t.radius = arbre ? 0.22f : 0.12f;
							t.height = 4;
							t.center = new Vector3(0, 2, 0);
						}
						else if (Creux.Contains(n)) c.AddComponent<MeshCollider>().sharedMesh = p.maille;
						else
						{
							var t = c.AddComponent<BoxCollider>();
							t.center = b.center;
							t.size = b.size;
						}
					}
				}
			}
			Dire(total + " objets en " + (Q.lots.Count - avant) + " lots");
		}

		// ---------- lumiere
		static void Lumiere()
		{
			var s = new GameObject("Soleil").AddComponent<Light>();
			s.type = LightType.Directional;
			s.transform.rotation = Quaternion.LookRotation(new Vector3(.478f, -.669f, .569f));
			s.color = new Color(1, .94f, .84f);
			s.intensity = 2.4f;
			s.shadows = LightShadows.Soft;
			var ciel = new Material(Shader.Find("Skybox/Procedural"));
			ciel.SetFloat("_SunSize", .03f);
			ciel.SetFloat("_AtmosphereThickness", .95f);
			ciel.SetFloat("_Exposure", 1.15f);
			ciel.SetColor("_SkyTint", new Color(.48f, .5f, .52f));
			ciel.SetColor("_GroundColor", new Color(.55f, .5f, .43f));
			AssetDatabase.CreateAsset(ciel, D + "/Matieres/ciel.mat");
			RenderSettings.skybox = ciel;
			RenderSettings.sun = s;
			RenderSettings.ambientMode = AmbientMode.Trilight; // pas de calcul long a faire sur la machine
			RenderSettings.ambientSkyColor = new Color(.62f, .70f, .80f);
			RenderSettings.ambientEquatorColor = new Color(.56f, .54f, .50f);
			RenderSettings.ambientGroundColor = new Color(.36f, .31f, .25f);
			RenderSettings.fog = true; // brume de Dakar
			RenderSettings.fogMode = FogMode.Exponential;
			RenderSettings.fogDensity = .0009f; // on voit la ville a 2 km, voilee de poussiere
			RenderSettings.fogColor = new Color(.74f, .77f, .79f);
			var r = new GameObject("Reflets").AddComponent<ReflectionProbe>();
			r.mode = ReflectionProbeMode.Realtime;
			r.refreshMode = ReflectionProbeRefreshMode.OnAwake;
			r.size = new Vector3(3000, 1000, 3000);
			r.transform.position = new Vector3(1065, 25, 315);
			r.cullingMask = 0; // seulement le ciel

			var P = ScriptableObject.CreateInstance<VolumeProfile>();
			AssetDatabase.CreateAsset(P, D + "/Image.asset");
			P.Add<Tonemapping>(true).mode.value = TonemappingMode.ACES;
			var b = P.Add<Bloom>(true);
			b.intensity.value = .25f;
			b.threshold.value = 1.1f;
			var c = P.Add<ColorAdjustments>(true);
			c.postExposure.value = .25f;
			c.contrast.value = 6;
			c.saturation.value = 4;
			P.Add<Vignette>(true).intensity.value = .18f;
			foreach (VolumeComponent x in P.components) AssetDatabase.AddObjectToAsset(x, P);
			EditorUtility.SetDirty(P);
			var v = new GameObject("Image").AddComponent<Volume>();
			v.isGlobal = true;
			v.sharedProfile = P;
		}

		// ---------- la voiture du joueur. Depart : une rue droite et libre de 162 m (x, z du jeu)
		static Voiture PoserVoiture(Dictionary<string, Material> M)
		{
			// la Ferrari reste hors du depot public : sans elle, la voiture simple
			string n = File.Exists(Path.Combine(Exp, "ferrari_caisse.glb")) ? "ferrari" : "simple";
			var g = new GameObject("Ma voiture");
			var avant = new Vector3(Mathf.Cos(10 * Mathf.Deg2Rad), 0, -Mathf.Sin(10 * Mathf.Deg2Rad));
			g.transform.SetPositionAndRotation(new Vector3(1065, 10, 315), Quaternion.LookRotation(-avant));
			var v = g.AddComponent<Voiture>();
			Piece entiere = Modeles(n + "_caisse.glb", M).Values.First();
			FicheVehicule f = Ouvrir(entiere, n, n == "ferrari" ? new Vector3(.36f, .40f, .10f) : new Vector3(.36f, .45f, -.15f), n == "ferrari" ? 1.05f : .93f, n == "ferrari" ? 1.23f : 1.18f, 2.25f, M, n != "ferrari");
			Vehicule q = new GameObject(n).AddComponent<Vehicule>();
			q.transform.SetParent(g.transform, false);
			q.siege = f.siege;
			q.demi = f.demi;
			q.toit = f.toit;
			q.longueur = f.longueur;
			Poser("Caisse", new Piece { maille = f.caisse, matieres = f.matieresCaisse }, q.transform);
			q.portiere = new GameObject("Portiere").transform;
			q.portiere.SetParent(q.transform, false);
			q.portiere.localPosition = Vehicule.Charniere(f.siege, f.demi);
			Poser("Porte", new Piece { maille = f.porte, matieres = f.matieresPorte }, q.portiere).transform.localPosition = -q.portiere.localPosition;
			if (f.interieur) { q.interieur = Poser("Interieur", new Piece { maille = f.interieur, matieres = new[] { f.garniture } }, q.transform); q.interieur.SetActive(false); }
			q.Solide();
			v.actuel = q;
			q.roues = Enumerable.Range(0, 4).Select(i => Poser("Roue " + i, Modeles(n + "_roue_" + i + ".glb", M).Values.First(), q.transform).transform).ToArray();
			var c = new GameObject("Camera") { tag = "MainCamera" };
			v.vue = c.AddComponent<Camera>();
			v.vue.nearClipPlane = .15f;
			v.vue.farClipPlane = 4000;
			c.AddComponent<AudioListener>();
			UniversalAdditionalCameraData u = v.vue.GetUniversalAdditionalCameraData();
			u.renderPostProcessing = true;
			u.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
			Dire("voiture : " + n);
			return v;
		}

		// ---------- portieres et interieurs : siege du conducteur (repere du jeu) et hauteur du toit, memes places que le jeu
		static readonly Dictionary<string, (Vector3, float)> Sieges = new Dictionary<string, (Vector3, float)> {
			["t_taxi"] = (new Vector3(.36f, .56f, .02f), 1.5f), ["t_clando"] = (new Vector3(.36f, .56f, .02f), 1.5f), ["t_cx"] = (new Vector3(.36f, .56f, -.18f), 1.42f), ["t_maz"] = (new Vector3(.36f, .57f, .02f), 1.45f),
			["t_cita"] = (new Vector3(.36f, .63f, .25f), 1.5f), ["t_prado"] = (new Vector3(.38f, .74f, .15f), 1.9f), ["t_hil"] = (new Vector3(.36f, .78f, .35f), 1.7f), ["t_mini"] = (new Vector3(.36f, .53f, -.05f), 1.42f) };

		struct Coin { public Vector3 v, n; public Color c; public Vector2 a, b, d; }
		static Coin Entre(in Coin p, in Coin q, float k)
		{
			float r = 1 - k;
			Vector2 M(Vector2 x, Vector2 y) => new Vector2(x.x * r + y.x * k, x.y * r + y.y * k);
			return new Coin { v = p.v * r + q.v * k, n = (p.n * r + q.n * k).normalized, c = new Color(p.c.r * r + q.c.r * k, p.c.g * r + q.c.g * k, p.c.b * r + q.c.b * k, p.c.a * r + q.c.a * k), a = M(p.a, q.a), b = M(p.b, q.b), d = M(p.d, q.d) };
		}

		// Coupe le modele le long de la portiere du conducteur : deux pieces aux bords nets.
		static FicheVehicule Ouvrir(Piece p, string nom, Vector3 s, float demi, float toit, float longueur, Dictionary<string, Material> M, bool garnir)
		{
			float ceinture = toit * 0.60f, bas = s.y - 0.27f;
			if (garnir) // vraie largeur de la carrosserie a la portiere, sans les retroviseurs ni les marchepieds
			{
				float large = 0;
				foreach (Vector3 q in p.maille.vertices) if (q.y > s.y - 0.05f && q.y < ceinture && -q.z < s.z + 0.30f && -q.z > s.z - 0.40f) large = Math.Max(large, q.x);
				if (large > 0.5f) demi = Math.Min(demi, large);
			}
			// dedans : tous positifs. Repere d Unity, l avant est -z
			Func<Vector3, float>[] plans = {
				q => q.x - (demi - 0.17f), // sous la ceinture ; au dessus, la vitre penche vers le toit
				q => s.z + 0.66f + q.z, q => -q.z - (s.z - 0.40f), q => q.y - bas, q => toit - 0.09f - q.y };
			Func<Vector3, float> penche = q => q.x - (demi - 0.17f - (q.y - ceinture) * 0.60f);
			Mesh m = p.maille;
			Vector3[] V = m.vertices, N = m.normals;
			Color[] C = m.colors;
			Vector2[] A = m.uv, B = m.uv2, E = m.uv3;
			int ns = m.subMeshCount;
			var R = new[] { new List<Coin>(), new List<Coin>() };
			var T = new[] { new List<int>[ns], new List<int>[ns] };
			void Ajouter(int ou, int sous, List<Coin> f)
			{
				int d = R[ou].Count;
				R[ou].AddRange(f);
				for (int i = 2; i < f.Count; ++i) { T[ou][sous].Add(d); T[ou][sous].Add(d + i - 1); T[ou][sous].Add(d + i); }
			}
			(List<Coin>, List<Coin>) Couper(List<Coin> f, Func<Vector3, float> g)
			{
				var dans = new List<Coin>();
				var hors = new List<Coin>();
				for (int i = 0; i < f.Count; ++i)
				{
					Coin x = f[i], y = f[(i + 1) % f.Count];
					float u = g(x.v), w = g(y.v);
					(u >= 0 ? dans : hors).Add(x);
					if (u >= 0 != w >= 0) { Coin z = Entre(x, y, u / (u - w)); dans.Add(z); hors.Add(z); }
				}
				return (dans, hors);
			}
			for (int k = 0; k < ns; ++k)
			{
				T[0][k] = new List<int>();
				T[1][k] = new List<int>();
				int[] I = m.GetTriangles(k);
				for (int i = 0; i < I.Length; i += 3)
				{
					var t = new List<Coin>();
					for (int j = 0; j < 3; ++j) { int v = I[i + j]; t.Add(new Coin { v = V[v], n = N[v], c = C.Length > 0 ? C[v] : Color.white, a = A.Length > 0 ? A[v] : default, b = B.Length > 0 ? B[v] : default, d = E.Length > 0 ? E[v] : default }); }
					var moities = Couper(t, q => q.y - ceinture);
					foreach (var (f0, haut) in new[] { (moities.Item1, true), (moities.Item2, false) })
					{
						List<Coin> reste = f0;
						for (int j = 0; j < plans.Length && reste.Count > 2; ++j)
						{
							var (dans, hors) = Couper(reste, j == 0 && haut ? penche : plans[j]);
							if (hors.Count > 2) Ajouter(0, k, hors);
							reste = dans;
						}
						if (reste.Count > 2) Ajouter(1, k, reste);
					}
				}
			}
			Mesh Faire(int ou, string quoi)
			{
				List<Coin> L = R[ou];
				var a = new Mesh { name = nom + "_" + quoi, indexFormat = L.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
				a.SetVertices(L.Select(q => q.v).ToArray());
				a.SetNormals(L.Select(q => q.n).ToArray());
				if (C.Length > 0) a.SetColors(L.Select(q => q.c).ToArray());
				if (A.Length > 0) a.SetUVs(0, L.Select(q => q.a).ToArray());
				if (B.Length > 0) a.SetUVs(1, L.Select(q => q.b).ToArray());
				if (E.Length > 0) a.SetUVs(2, L.Select(q => q.d).ToArray());
				a.subMeshCount = ns;
				for (int k = 0; k < ns; ++k) a.SetTriangles(T[ou][k].ToArray(), k, false, 0);
				return Garder(a);
			}
			Mesh Garder(Mesh a)
			{
				a.RecalculateBounds();
				string c = D + "/Modeles/ouvrable_" + a.name + ".asset";
				AssetDatabase.DeleteAsset(c);
				AssetDatabase.CreateAsset(a, c);
				return a;
			}
			var F = new FicheVehicule { siege = s, demi = demi, toit = toit, longueur = longueur, matieresCaisse = p.matieres, matieresPorte = p.matieres, garniture = M["pneu"] };
			if (garnir)
			{
				// la face interieure de la portiere : panneau, accoudoir, poignee, attaches a la piece
				var G = new Garniture();
				float mz = s.z + 0.13f, x = demi - 0.20f;
				G.Boite(new V3(x, (bas + ceinture) / 2 + 0.01, mz), new V3(0.03, (ceinture - bas) / 2 - 0.03, 0.47), 0.02, Garniture.Gris);
				G.Boite(new V3(x - 0.04, s.y + 0.10, mz - 0.05), new V3(0.04, 0.03, 0.26), 0.02, Garniture.Noir);
				G.Boite(new V3(x - 0.03, s.y + 0.22, mz + 0.25), new V3(0.015, 0.015, 0.06), 0.008, Garniture.Metal);
				Mesh g = G.Maille("garniture");
				int d0 = R[1].Count;
				for (int i = 0; i < g.vertices.Length; ++i) R[1].Add(new Coin { v = g.vertices[i], n = g.normals[i], c = g.colors[i] });
				Array.Resize(ref T[1], ns + 1);
				Array.Resize(ref T[0], ns + 1);
				T[0][ns] = new List<int>();
				T[1][ns] = g.GetTriangles(0).Select(i => i + d0).ToList();
				int garde = ns;
				F.caisse = Faire(0, "caisse");
				if (C.Length == 0) C = new Color[1]; // la garniture est peinte dans les sommets
				ns = garde + 1;
				F.porte = Faire(1, "porte");
				F.matieresPorte = p.matieres.Append(M["pneu"]).ToArray();
				F.interieur = Garder(Garniture.Habitacle(nom + "_interieur", s, demi, toit));
			}
			else { F.caisse = Faire(0, "caisse"); F.porte = Faire(1, "porte"); }
			if (T[1].Take(p.maille.subMeshCount).Sum(q => q.Count) < 60) Alerte("portiere vide : " + nom);
			return F;
		}

		class Garniture // sieges, tableau de bord, volant : formes arrondies, couleur dans les sommets
		{
			public static readonly Color Noir = new Color(.012f, .012f, .013f), Gris = new Color(.045f, .043f, .04f), Tissu = new Color(.075f, .07f, .065f), Plafond = new Color(.22f, .21f, .19f), Metal = new Color(.35f, .35f, .36f), Tapis = new Color(.02f, .019f, .018f);
			readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>();
			readonly List<Color> C = new List<Color>();
			readonly List<int> I = new List<int>();

			// toutes les coordonnees : repere du jeu. Chaque face est une grille gonflee sur les bords.
			public void Boite(V3 c, V3 d, double rayon, Color k, double angleX = 0)
			{
				rayon = Math.Min(rayon, Math.Min(d.x, Math.Min(d.y, d.z)) * 0.98);
				double[] P(double l) => new[] { -l, -l + rayon * 0.3, -l + rayon, l - rayon, l - rayon * 0.3, l };
				Q4 q = Q4.Axe(new V3(1, 0, 0), angleX);
				for (int f = 0; f < 6; ++f)
				{
					int a = f / 2;
					double sens = f % 2 == 0 ? 1 : -1;
					double[] L = { d.x, d.y, d.z }, U = P(L[(a + 1) % 3]), W = P(L[(a + 2) % 3]);
					int debut = V.Count;
					foreach (double u in U) foreach (double w in W)
					{
						var e = new double[3];
						e[a] = sens * L[a];
						e[(a + 1) % 3] = u;
						e[(a + 2) % 3] = w;
						var o = new V3(e[0], e[1], e[2]);
						var coeur = new V3(Outils.Borne(o.x, -d.x + rayon, d.x - rayon), Outils.Borne(o.y, -d.y + rayon, d.y - rayon), Outils.Borne(o.z, -d.z + rayon, d.z - rayon));
						V3 n = (o - coeur).Norm(), p = coeur + n * rayon;
						Sommet(c + q * p, q * n, k);
					}
					for (int i = 0; i < 5; ++i) for (int j = 0; j < 5; ++j)
					{
						int x = debut + i * 6 + j;
						Quatre(x, x + 1, x + 7, x + 6);
					}
				}
			}
			void Sommet(V3 p, V3 n, Color k) { V.Add(new Vector3((float)p.x, (float)p.y, (float)-p.z)); N.Add(new Vector3((float)n.x, (float)n.y, (float)-n.z)); C.Add(k); }
			void Quatre(int a, int b, int c, int d) // dans le sens de la normale
			{
				bool bon = Vector3.Dot(Vector3.Cross(V[b] - V[a], V[c] - V[a]), N[a]) + Vector3.Dot(Vector3.Cross(V[c] - V[a], V[d] - V[a]), N[a]) >= 0;
				foreach (int i in bon ? new[] { a, b, c, a, c, d } : new[] { a, c, b, a, d, c }) I.Add(i);
			}
			public void Anneau(V3 c, double R, double r, double angleX, Color k)
			{
				Q4 q = Q4.Axe(new V3(1, 0, 0), angleX);
				int d = V.Count;
				for (int i = 0; i <= 32; ++i) for (int j = 0; j <= 8; ++j)
				{
					double a = i * Math.PI / 16, b = j * Math.PI / 4;
					var u = new V3(Math.Cos(a), Math.Sin(a), 0);
					V3 n = u * Math.Cos(b) + new V3(0, 0, Math.Sin(b));
					Sommet(c + q * (u * R + n * r), q * n, k);
				}
				for (int i = 0; i < 32; ++i) for (int j = 0; j < 8; ++j) { int x = d + i * 9 + j; Quatre(x, x + 1, x + 10, x + 9); }
			}
			public void Plaque(V3 a, V3 b, V3 c, V3 d, V3 vers, Color k) // face plane tournee vers un point
			{
				V3 n = (b - a).Cross(c - a).Norm();
				if (n.Dot(vers - a) < 0) n *= -1;
				int e = V.Count;
				foreach (V3 p in new[] { a, b, c, d }) Sommet(p, n, k);
				Quatre(e, e + 1, e + 2, e + 3);
			}
			public Mesh Maille(string nom)
			{
				var a = new Mesh { name = nom, indexFormat = IndexFormat.UInt16 };
				a.SetVertices(V.ToArray());
				a.SetNormals(N.ToArray());
				a.SetColors(C.ToArray());
				a.subMeshCount = 1;
				a.SetTriangles(I.ToArray(), 0, false, 0);
				return a;
			}

			public static Mesh Habitacle(string nom, Vector3 s, double demi, double toit)
			{
				var G = new Garniture();
				double y = s.y, z = s.z, sol = y - 0.28, ceinture = toit * 0.60, haut = toit - 0.09, m = demi - 0.17, p = m - (haut - ceinture) * 0.62, av = z + 0.78, avh = z + 0.28, ar = z - 1.05, arh = z - 0.85;
				var c = new V3(0, y + 0.3, z);
				// plancher, paroi droite, fond, tablier, plafond
				G.Plaque(new V3(-m, sol, ar), new V3(m, sol, ar), new V3(m, sol, av), new V3(-m, sol, av), c, Tapis);
				G.Plaque(new V3(-m, sol, ar), new V3(-m, sol, av), new V3(-m, ceinture, av - 0.05), new V3(-m, ceinture, ar), c, Gris);
				G.Plaque(new V3(-m, ceinture, ar), new V3(-m, ceinture, av - 0.05), new V3(-p, haut, avh), new V3(-p, haut, arh), c, Noir);
				G.Plaque(new V3(-m, sol, ar), new V3(m, sol, ar), new V3(m, ceinture, ar), new V3(-m, ceinture, ar), c, Gris);
				G.Plaque(new V3(-m, ceinture, ar), new V3(m, ceinture, ar), new V3(p, haut, arh), new V3(-p, haut, arh), c, Noir);
				G.Plaque(new V3(-m, sol, av), new V3(m, sol, av), new V3(m, ceinture - 0.05, av), new V3(-m, ceinture - 0.05, av), c, Noir);
				G.Plaque(new V3(-m, ceinture - 0.05, av), new V3(m, ceinture - 0.05, av), new V3(p, haut, avh), new V3(-p, haut, avh), c, Noir);
				G.Plaque(new V3(-p, haut, arh), new V3(p, haut, arh), new V3(p, haut, avh), new V3(-p, haut, avh), c, Plafond);
				// montant arriere, du cote de la portiere : on ne voit pas dans la carrosserie
				G.Plaque(new V3(m, sol, ar), new V3(m, sol, z - 0.40), new V3(m, ceinture, z - 0.40), new V3(m, ceinture, ar), c, Gris);
				G.Plaque(new V3(m, ceinture, ar), new V3(m, ceinture, z - 0.40), new V3(p, haut, z - 0.40), new V3(p, haut, arh), c, Noir);
				foreach (double x in new[] { (double)s.x, -s.x }) // sieges avant
				{
					G.Boite(new V3(x, y - 0.17, z + 0.10), new V3(0.23, 0.075, 0.26), 0.055, Tissu, -0.10);
					foreach (double b in new[] { -0.205, 0.205 }) G.Boite(new V3(x + b, y - 0.13, z + 0.10), new V3(0.035, 0.075, 0.24), 0.03, Gris, -0.10);
					G.Boite(new V3(x, y + 0.17, z - 0.27), new V3(0.215, 0.31, 0.065), 0.055, Tissu, -0.22);
					foreach (double b in new[] { -0.20, 0.20 }) G.Boite(new V3(x + b, y + 0.13, z - 0.22), new V3(0.03, 0.22, 0.07), 0.028, Gris, -0.22);
					G.Boite(new V3(x, y + 0.57, z - 0.37), new V3(0.12, 0.085, 0.045), 0.04, Gris, -0.12);
				}
				G.Boite(new V3(0, y - 0.14, z - 0.80), new V3(m - 0.06, 0.08, 0.20), 0.05, Tissu);
				G.Boite(new V3(0, y + 0.14, z - 0.97), new V3(m - 0.06, 0.24, 0.05), 0.045, Tissu, -0.12);
				// tableau de bord, compteurs, console, levier, volant
				double ty = Math.Min(y + 0.20, ceinture - 0.10);
				G.Boite(new V3(0, ty, z + 0.66), new V3(m - 0.01, 0.10, 0.11), 0.06, Noir);
				G.Boite(new V3(0, ty - 0.17, z + 0.68), new V3(m - 0.03, 0.09, 0.08), 0.04, Gris);
				G.Boite(new V3(s.x, ty + 0.10, z + 0.60), new V3(0.17, 0.045, 0.06), 0.04, Noir, 0.2);
				G.Boite(new V3(0, ty - 0.08, z + 0.58), new V3(0.11, 0.07, 0.02), 0.012, Gris);
				G.Boite(new V3(0, ty - 0.06, z + 0.565), new V3(0.085, 0.022, 0.01), 0.005, Metal);
				G.Boite(new V3(0, y - 0.18, z + 0.22), new V3(0.09, 0.09, 0.38), 0.03, Gris);
				G.Boite(new V3(0, y - 0.02, z + 0.34), new V3(0.012, 0.09, 0.012), 0.01, Metal, -0.15);
				G.Boite(new V3(0, y + 0.08, z + 0.325), new V3(0.026, 0.03, 0.026), 0.025, Noir);
				var w = new V3(s.x, y + 0.36, z + 0.43);
				G.Anneau(w, 0.170, 0.014, 0.42, Noir);
				G.Boite(w, new V3(0.055, 0.045, 0.022), 0.02, Noir, 0.42);
				G.Boite(w, new V3(0.16, 0.012, 0.008), 0.007, Gris, 0.42);
				G.Boite(w + new V3(0, -0.05, 0.10), new V3(0.03, 0.03, 0.12), 0.025, Noir, 0.42);
				return G.Maille(nom);
			}
		}

		static TextAsset FichierGestes()
		{
			string a = D + "/gestes.bytes";
			File.Copy(Path.Combine(Exp, "gens", "gestes.bytes"), Path.Combine(Racine, a), true);
			AssetDatabase.ImportAsset(a);
			return AssetDatabase.LoadAssetAtPath<TextAsset>(a);
		}

		static FicheCorps Corps(string q, Gestes G, Dictionary<string, Material> M) // maillage avec ses os ; voir outils/corps.py
		{
			byte[] b = File.ReadAllBytes(Path.Combine(Exp, "gens", q + ".corps"));
			int l = BitConverter.ToInt32(b, 0), d = 4 + l, no = G.parent.Length;
			var J = Json.Lire(System.Text.Encoding.UTF8.GetString(b, 4, l));
			int nv = (int)(double)J["nv"], ni = (int)(double)J["ni"];
			float F() { float v = BitConverter.ToSingle(b, d); d += 4; return v; }
			int E() { int v = BitConverter.ToInt32(b, d); d += 4; return v; }
			var V = new Vector3[nv]; var N = new Vector3[nv]; var U = new Vector2[nv]; var W = new BoneWeight[nv];
			for (int i = 0; i < nv; ++i) { float x = F(), y = F(); V[i] = new Vector3(x, y, -F()); }
			for (int i = 0; i < nv; ++i) { float x = F(), y = F(); N[i] = new Vector3(x, y, -F()); }
			for (int i = 0; i < nv; ++i) { float x = F(); U[i] = new Vector2(x, F()); }
			for (int i = 0; i < nv; ++i) { W[i].weight0 = F(); W[i].weight1 = F(); W[i].weight2 = F(); W[i].weight3 = F(); }
			for (int i = 0; i < nv; ++i) { W[i].boneIndex0 = E(); W[i].boneIndex1 = E(); W[i].boneIndex2 = E(); W[i].boneIndex3 = E(); }
			var B = new float[no, 16];
			for (int i = 0; i < no; ++i) for (int k = 0; k < 16; ++k) B[i, k] = F();
			var I = new int[ni];
			for (int i = 0; i < ni; i += 3) { I[i] = E(); I[i + 2] = E(); I[i + 1] = E(); }
			var place = new Vector3[no];
			var attache = new Matrix4x4[no];
			for (int i = 0; i < no; ++i)
			{
				int p = G.parent[i];
				if (p >= 0)
				{
					float x = B[i, 3] - B[p, 3], y = B[i, 7] - B[p, 7], z = B[i, 11] - B[p, 11];
					place[i] = new Vector3(B[p, 0] * x + B[p, 4] * y + B[p, 8] * z, B[p, 1] * x + B[p, 5] * y + B[p, 9] * z, B[p, 2] * x + B[p, 6] * y + B[p, 10] * z);
				}
				// inverse de la pose de repos, axe z retourne
				Matrix4x4 m = Matrix4x4.identity;
				for (int r = 0; r < 3; ++r)
				{
					float t = 0;
					for (int c = 0; c < 3; ++c)
					{
						float s = (r == 2) != (c == 2) ? -1 : 1;
						m[r, c] = s * B[i, c * 4 + r];
						t += B[i, c * 4 + r] * B[i, c * 4 + 3];
					}
					m[r, 3] = r == 2 ? t : -t;
				}
				attache[i] = m;
			}
			var a = new Mesh { name = q + "_corps", indexFormat = IndexFormat.UInt16 };
			a.SetVertices(V);
			a.SetNormals(N);
			a.SetUVs(0, U);
			a.boneWeights = W;
			int nos = attache.Length; // l habit : memes attaches que les os qui le portent
			Array.Resize(ref attache, nos + Tissus.NB);
			for (int i = 0; i < Tissus.NB; ++i) attache[nos + i] = attache[G.os[Tissus.Os[i]]];
			a.bindposes = attache;
			a.subMeshCount = 1;
			a.SetTriangles(I, 0, false, 0);
			a.RecalculateBounds();
			string f = D + "/Modeles/corps_" + q + ".asset";
			AssetDatabase.DeleteAsset(f);
			AssetDatabase.CreateAsset(a, f);
			return new FicheCorps { maille = a, matiere = M[q], jambe = (float)(double)J["jambe"], homme = (bool)J["homme"], place = place };
		}

		static Joueur PoserHeros(Voiture v, RueVivante r, Dictionary<string, Material> M)
		{
			var h = new GameObject("Mon personnage").AddComponent<Joueur>();
			h.voiture = v;
			h.rue = r;
			h.gestes = r.gestes;
			h.corps = File.Exists(Path.Combine(Exp, "gens", "heros.corps")) ? Corps("heros", Gestes.Lire(r.gestes.bytes), M) : r.personnes[0].corps; // homme scanne, voir outils/heros
			r.heros = h;
			return h;
		}

		// ---------- circulation et passants : demi longueur, demi largeur, m/s, part du trafic (memes parts que le jeu)
		static readonly (string, double, double, double, double)[] Circule = {
			("t_taxi", 2.14, 1.0, 11, 26), ("t_clando", 2.14, 1.0, 11, 6), ("carrapide2", 2.55, 1.22, 8.5, 13), ("t_ndiaga", 3.5, 1.37, 9, 7), ("t_tata", 4.2, 1.26, 8, 6), ("t_horaire", 4.95, 1.26, 8, 2), ("t_ddd", 5.8, 1.51, 8, 6),
			("t_cx", 2.38, 1.02, 11, 9), ("t_maz", 2.35, 1.0, 11.5, 9), ("t_cita", 2.18, .97, 11.5, 10), ("t_prado", 2.45, 1.18, 11, 8), ("t_hil", 2.5, 1.07, 11, 8), ("t_mini", 2.14, .9, 11, 4) };

		static RueVivante PoserRue(Dictionary<string, object> J, string vie, Voiture v, Dictionary<string, Material> M)
		{
			File.WriteAllText(Path.Combine(Racine, D, "trajets.json"), vie);
			AssetDatabase.ImportAsset(D + "/trajets.json");
			var r = new GameObject("Rue vivante").AddComponent<RueVivante>();
			r.trajets = AssetDatabase.LoadAssetAtPath<TextAsset>(D + "/trajets.json");
			r.joueur = v;
			r.gestes = FichierGestes();
			Gestes G = Gestes.Lire(r.gestes.bytes);
			r.sieges = ((List<object>)((Dictionary<string, object>)J["objets"])["banc"]).Select(Json.Nombres).Select(e => new Vector4((float)e[0], (float)e[1], (float)e[2], (float)e[3])).ToArray();
			r.teintes = Couleurs(((Dictionary<string, object>)J["couleurs"])["autos"]).Select(c => new Color(c.x, c.y, c.z, 1)).ToArray();
			r.autos = Circule.Select(q =>
			{
				string f = "objets/" + q.Item1 + ".glb", a = D + "/Modeles/" + f.Replace('/', '_').Replace(".glb", ".asset");
				Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(a); // deja garee dans ce quartier
				Piece p = m ? new Piece { maille = m, matieres = new[] { M.ContainsKey(q.Item1) ? M[q.Item1] : M["objet"] } } : Objet(q.Item1, M);
				return new RueVivante.FicheAuto { ouvrable = Sieges.ContainsKey(q.Item1) ? Ouvrir(p, q.Item1, Sieges[q.Item1].Item1, (float)q.Item3 - .02f, Sieges[q.Item1].Item2, (float)q.Item2, M, true) : new FicheVehicule(), maille = p.maille, matieres = p.matieres, peinte = Fixes.Contains(q.Item1) || q.Item1 == "t_taxi" || q.Item1 == "t_clando" || q.Item1 == "t_ndiaga", modele = new Modele { l = q.Item2, w = q.Item3, vmax = q.Item4, part = q.Item5 } };
			}).ToArray();
			r.personnes = Json.Lire(File.ReadAllText(Path.Combine(Exp, "gens", "fiche.json"))).Select(q =>
			{
				Dictionary<string, Piece> P = Modeles("gens/" + q.Key + ".glb", M);
				return new RueVivante.Personne { poses = Enumerable.Range(0, 25).Select(k => P[q.Key + "_" + k.ToString("00")].maille).ToArray(), matiere = M[q.Key], pas = (float)(double)((Dictionary<string, object>)q.Value)["pas"], corps = Corps(q.Key, G, M) };
			}).ToArray();
			Dire(r.autos.Length + " vehicules, " + r.personnes.Length + " personnes");
			return r;
		}

		// ---------- le jeu Windows
		static void FabriquerJeu()
		{
			BuildReport r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
			{
				scenes = new[] { D + "/Plateau.unity" },
				locationPathName = Path.Combine(Racine, "jeu", "SahelRush.exe"),
				target = BuildTarget.StandaloneWindows64,
				options = BuildOptions.None,
			});
			Dire("jeu : " + r.summary.result + ", " + r.summary.totalSize / 1000000 + " Mo, " + r.summary.totalErrors + " erreurs");
			if (r.summary.result != BuildResult.Succeeded) throw new Exception("le jeu n a pas ete fabrique : voir unity/journal.txt");
		}
	}
}
