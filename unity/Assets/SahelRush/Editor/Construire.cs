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
			var ph = new GameObject("Photos").AddComponent<Photos>();
			ph.voiture = v;
			ph.rue = r;
			if (!EditorSceneManager.SaveScene(scene, D + "/Plateau.unity")) throw new Exception("niveau non enregistre");
			EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(D + "/Plateau.unity", true) };
			AssetDatabase.SaveAssets();
			Dire("OK quartier");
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
				t.maxTextureSize = 2048;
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
			Simple("toit", .42f, .38f, .32f, .95f);
			Simple("cable", .02f, .02f, .02f, .6f);
			Simple("marquage", .48f, .47f, .43f, .8f);
			Simple("verre_tour", .05f, .08f, .1f, .08f);
			Neuve("sol", "Sol", ("_Image", "worn_asphalt_diff"), ("_Relief", "worn_asphalt_nor"), ("_Sable", "gravelly_sand_diff"), ("_Bruit", "bruit"), ("_Carte", "goudron_" + Secteur)).SetFloat("_Rugueux", .9f);
			Neuve("trottoir", "Trottoir", ("_Image", "interlocking_concrete_pavers_diff"), ("_Relief", "interlocking_concrete_pavers_nor"), ("_Bruit", "bruit")).SetFloat("_Rugueux", .88f);
			Neuve("boutique", "Boutique", ("_Image", "boutiques")).SetFloat("_Rugueux", .7f);
			foreach (string n in new[] { "facade_loin", "divers" }) Neuve(n, "Peint").SetFloat("_Rugueux", .9f);
			Neuve("objet", "Objet").SetFloat("_Rugueux", .6f);
			foreach (string n in T.Keys.Where(n => n.StartsWith("t_"))) Neuve(n, "Objet", ("_Image", n)).SetFloat("_Rugueux", .3f);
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
			foreach (string n in Json.Lire(File.ReadAllText(Path.Combine(Exp, "gens", "fiche.json"))).Keys)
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

		static readonly HashSet<string> Fixes = new HashSet<string> { "t_tata", "t_ddd", "carrapide2", "m_tissus", "m_fruits", "m_poisson", "kiosque", "station", "abri_terminus", "racines0", "racines1", "racines2" }; // deja peints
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
			RenderSettings.fogDensity = .0016f;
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
			Poser("Caisse", Modeles(n + "_caisse.glb", M).Values.First(), g.transform);
			v.roues = Enumerable.Range(0, 4).Select(i => Poser("Roue " + i, Modeles(n + "_roue_" + i + ".glb", M).Values.First(), g.transform).transform).ToArray();
			var c = new GameObject("Camera") { tag = "MainCamera" };
			v.vue = c.AddComponent<Camera>();
			v.vue.nearClipPlane = .15f;
			v.vue.farClipPlane = 2500;
			c.AddComponent<AudioListener>();
			UniversalAdditionalCameraData u = v.vue.GetUniversalAdditionalCameraData();
			u.renderPostProcessing = true;
			u.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
			Dire("voiture : " + n);
			return v;
		}

		// ---------- circulation et passants : demi longueur, demi largeur, m/s, part du trafic (memes parts que le jeu)
		static readonly (string, double, double, double, double)[] Circule = {
			("t_taxi", 2.14, 1.0, 11, 26), ("t_clando", 2.14, 1.0, 11, 6), ("carrapide2", 2.9, 1.45, 8.5, 13), ("t_ndiaga", 3.5, 1.5, 9, 7), ("t_tata", 4.2, 1.05, 8, 8), ("t_ddd", 5.8, 1.51, 8, 6),
			("t_cx", 2.38, 1.02, 11, 9), ("t_maz", 2.35, 1.0, 11.5, 9), ("t_cita", 2.18, .97, 11.5, 10), ("t_prado", 2.45, 1.18, 11, 8), ("t_hil", 2.5, 1.07, 11, 8), ("t_mini", 2.14, .9, 11, 4) };

		static RueVivante PoserRue(Dictionary<string, object> J, string vie, Voiture v, Dictionary<string, Material> M)
		{
			File.WriteAllText(Path.Combine(Racine, D, "trajets.json"), vie);
			AssetDatabase.ImportAsset(D + "/trajets.json");
			var r = new GameObject("Rue vivante").AddComponent<RueVivante>();
			r.trajets = AssetDatabase.LoadAssetAtPath<TextAsset>(D + "/trajets.json");
			r.joueur = v;
			r.teintes = Couleurs(((Dictionary<string, object>)J["couleurs"])["autos"]).Select(c => new Color(c.x, c.y, c.z, 1)).ToArray();
			r.autos = Circule.Select(q =>
			{
				string f = "objets/" + q.Item1 + ".glb", a = D + "/Modeles/" + f.Replace('/', '_').Replace(".glb", ".asset");
				Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(a); // deja garee dans ce quartier
				Piece p = m ? new Piece { maille = m, matieres = new[] { M.ContainsKey(q.Item1) ? M[q.Item1] : M["objet"] } } : Objet(q.Item1, M);
				return new RueVivante.FicheAuto { maille = p.maille, matieres = p.matieres, peinte = Fixes.Contains(q.Item1) || q.Item1 == "t_taxi" || q.Item1 == "t_clando" || q.Item1 == "t_ndiaga", modele = new Modele { l = q.Item2, w = q.Item3, vmax = q.Item4, part = q.Item5 } };
			}).ToArray();
			r.personnes = Json.Lire(File.ReadAllText(Path.Combine(Exp, "gens", "fiche.json"))).Select(q =>
			{
				Dictionary<string, Piece> P = Modeles("gens/" + q.Key + ".glb", M);
				return new RueVivante.Personne { poses = Enumerable.Range(0, 25).Select(k => P[q.Key + "_" + k.ToString("00")].maille).ToArray(), matiere = M[q.Key], pas = (float)(double)((Dictionary<string, object>)q.Value)["pas"] };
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
