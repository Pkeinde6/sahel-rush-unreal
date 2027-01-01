// Montre la course de velo sur le sable (Velo.cs la calcule) : dunes, mer, filaos, public, coureurs, poussiere, traces, camera, affichage.
using System;
using System.Collections.Generic;
using Sahel;
using UnityEngine;

namespace SahelRush
{
	public class Forge // un maillage ecrit dans le repere du jeu
	{
		public readonly List<Vector3> V = new List<Vector3>(), N = new List<Vector3>();
		public readonly List<Color> C = new List<Color>();
		public readonly List<Vector2> U = new List<Vector2>();
		public readonly List<int> I = new List<int>();
		public int Point(V3 p, V3 n, Color c, double a = 0, double b = 0) { V.Add(Axes.Vers(p)); N.Add(Axes.Vers(n)); C.Add(c); U.Add(new Vector2((float)a, (float)b)); return V.Count - 1; }
		public void Tri(int a, int b, int c) // le bon cote suit la normale
		{
			if (Vector3.Dot(Vector3.Cross(V[b] - V[a], V[c] - V[a]), N[a] + N[b] + N[c]) < 0) { int t = b; b = c; c = t; }
			I.Add(a); I.Add(b); I.Add(c);
		}
		public void Quad(int a, int b, int c, int d) { Tri(a, b, c); Tri(a, c, d); }
		public void Face(V3 a, V3 b, V3 c, V3 d, Color k) { V3 n = (b - a).Cross(c - a).Norm(); Quad(Point(a, n, k), Point(b, n, k), Point(c, n, k), Point(d, n, k)); }
		static void Plan(V3 d, out V3 x, out V3 y) { x = d.Cross(Math.Abs(d.y) < 0.9 ? new V3(0, 1, 0) : new V3(1, 0, 0)).Norm(); y = x.Cross(d).Norm(); }
		public void Tube(V3 a, V3 b, double ra, double rb, int n, Color k)
		{
			V3 d = (b - a).Norm();
			Plan(d, out V3 x, out V3 y);
			int o = V.Count;
			for (int i = 0; i <= n; ++i)
			{
				double t = i * 2 * Math.PI / n;
				V3 r = x * Math.Cos(t) + y * Math.Sin(t);
				Point(a + r * ra, r, k); Point(b + r * rb, r, k);
				if (i > 0) Quad(o + i * 2 - 2, o + i * 2 - 1, o + i * 2 + 1, o + i * 2);
			}
		}
		public void Bouee(V3 c, V3 axe, double R, double r, int n, int m, Color k, double plat = 1)
		{
			Plan(axe.Norm(), out V3 x, out V3 y);
			int o = V.Count;
			for (int i = 0; i <= n; ++i)
				for (int j = 0; j <= m; ++j)
				{
					double t = i * 2 * Math.PI / n, f = j * 2 * Math.PI / m;
					V3 e = x * Math.Cos(t) + y * Math.Sin(t);
					Point(c + e * (R + r * Math.Cos(f)) + axe.Norm() * (r * plat * Math.Sin(f)), e * Math.Cos(f) + axe.Norm() * Math.Sin(f), k);
					if (i > 0 && j > 0) { int q = o + i * (m + 1) + j; Quad(q, q - 1, q - m - 2, q - m - 1); }
				}
		}
		public void Boule(V3 c, V3 r, int n, int m, double bas, Func<double, double, Color> k) // bas : -1 entiere, 0 demi
		{
			int o = V.Count;
			for (int j = 0; j <= m; ++j)
				for (int i = 0; i <= n; ++i)
				{
					double h = bas + (1 - bas) * j / m, l = Math.Sqrt(Math.Max(0, 1 - h * h)), t = i * 2 * Math.PI / n;
					var e = new V3(Math.Sin(t) * l, h, Math.Cos(t) * l);
					Point(c + new V3(e.x * r.x, e.y * r.y, e.z * r.z), new V3(e.x / r.x, e.y / r.y, e.z / r.z).Norm(), k(t, h));
					if (i > 0 && j > 0) { int q = o + j * (n + 1) + i; Quad(q, q - 1, q - n - 2, q - n - 1); }
				}
		}
		public Mesh Faire(string nom)
		{
			var m = new Mesh { name = nom, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
			m.SetVertices(V); m.SetNormals(N); m.SetColors(C); m.SetUVs(0, U);
			m.SetTriangles(I, 0);
			m.RecalculateBounds();
			return m;
		}
	}

	public static class Nuages // de petits nuages blancs au loin, faits de boules douces ; servent aussi a la ville
	{
		public static Mesh Faire(int nombre, int graine)
		{
			var A = new System.Random(graine);
			var F = new Forge();
			for (int i = 0; i < nombre; ++i)
			{
				double az = (i + A.NextDouble() * 0.8) * 6.283 / nombre, d = 2600 + 2200 * A.NextDouble(), y = 420 + 700 * A.NextDouble(), l = 260 + 420 * A.NextDouble(), h = l * (0.16 + 0.10 * A.NextDouble());
				V3 r = new V3(Math.Sin(az), 0, Math.Cos(az)), x = new V3(r.z, 0, -r.x), o = r * d + new V3(0, y, 0);
				for (int k = 0; k < 46; ++k)
				{
					double u = (A.NextDouble() + A.NextDouble() - 1), v = A.NextDouble() * (1 - u * u), t = h * (0.55 + 0.75 * A.NextDouble()) * (1 - 0.45 * Math.Abs(u));
					V3 c = o + x * (u * l) + new V3(0, v * h * 1.5, 0) - r * (k * 0.5), n = r * -1;
					double b = 0.66 + 0.34 * Outils.Doux(0, 0.55, v);
					var q = new Color((float)b, (float)(b * 1.005), (float)(b * 1.02 + 0.03 * (1 - b)), 0.34f);
					int a = F.Point(c - x * t * 1.25 - new V3(0, t * 0.8, 0), n, q, 0, 0);
					F.Point(c + x * t * 1.25 - new V3(0, t * 0.8, 0), n, q, 1, 0); F.Point(c + x * t * 1.25 + new V3(0, t * 0.8, 0), n, q, 1, 1); F.Point(c - x * t * 1.25 + new V3(0, t * 0.8, 0), n, q, 0, 1);
					F.I.Add(a); F.I.Add(a + 1); F.I.Add(a + 2); F.I.Add(a); F.I.Add(a + 2); F.I.Add(a + 3);
				}
			}
			return F.Faire("nuages");
		}
	}

	[DefaultExecutionOrder(60)]
	public class CourseVelo : MonoBehaviour
	{
		public Voiture voiture;
		public Joueur heros;
		public RueVivante rue;
		public Affichage carte;
		public Material sable, feuille, mat, mer, poudre, nuage; // poudre : poussiere et traces, transparente
		public bool EnCours => C != null;
		public CourseSable C { get; private set; }

		static readonly V3 Ici = new V3(9000, 300, 0); // loin de la ville
		PisteSable P;
		Transform racine;
		class Vue
		{
			public Coureur c; public Transform velo, guidon, avant, arriere, pedalier, casque; public CorpsVisible vu; public Cycliste pose; public Squelette S;
			public Q4 tient = Q4.Un; public double roule, retard, couche; public CorpsMou mou; public Bonhomme chute; public V3 ou; public double cap; public V3 trace; public bool pose0, cache;
		}
		readonly List<Vue> V = new List<Vue>();
		class Spectateur { public CorpsVisible vu; public Bonhomme b; public double loin; public V3 ou; public double cap; }
		readonly List<Spectateur> gens = new List<Spectateur>();
		Camera cam;
		V3 camP, camV;
		float champ = 62, secoue, fov0;
		int vue;
		Vector3 camP0; Quaternion camQ0;
		System.Random A;
		bool paye;
		float u = 1;
		GUIStyle s;
		Texture2D uni, profil;

		// ---------- poussiere et traces
		struct Grain { public V3 p, v; public double age, vie, taille; public float clair; }
		readonly List<Grain> grains = new List<Grain>();
		Mesh mPoudre, mTrace;
		const int NbTraces = 2400;
		readonly Vector3[] tV = new Vector3[NbTraces * 4];
		readonly Color[] tC = new Color[NbTraces * 4];
		int tN;
		bool tSale;

		static Color K(double r, double v, double b, double a = 1) => new Color((float)r, (float)v, (float)b, (float)a);
		static Quaternion U(Q4 q) => new Quaternion((float)-q.x, (float)-q.y, (float)q.z, (float)q.w);

		Transform Objet(string nom, Mesh m, Material M, Transform pere, V3 ou)
		{
			var g = new GameObject(nom);
			g.transform.SetParent(pere, false);
			g.transform.localPosition = Axes.Vers(ou);
			if (m != null) { g.AddComponent<MeshFilter>().sharedMesh = m; g.AddComponent<MeshRenderer>().sharedMaterials = new[] { M }; }
			return g.transform;
		}

		public void Commencer(int graine = 0)
		{
			if (EnCours) return;
			A = new System.Random(graine != 0 ? graine : Environment.TickCount);
			P = new PisteSable();
			racine = new GameObject("Course de velo").transform;
			racine.position = Axes.Vers(Ici);
			Terrain();
			Decor();
			int n = Application.isMobilePlatform ? 24 : 60;
			C = new CourseSable(P, n, A.Next());
			Velos();
			Public();
			mPoudre = new Mesh { name = "poussiere" };
			mTrace = new Mesh { name = "traces" };
			Objet("Poussiere", mPoudre, poudre, racine, default);
			Objet("Traces", mTrace, poudre, racine, default);
			Trier(0, true);
			voiture.enabled = heros.enabled = rue.enabled = carte.enabled = false;
			Affichage.Libre = false;
			cam = voiture.vue;
			camP0 = cam.transform.position; camQ0 = cam.transform.rotation; fov0 = cam.fieldOfView;
			camP = P.Point(C.moi.s - 6, C.moi.u) + new V3(0, 2, 0);
			paye = false;
		}
		public void Finir()
		{
			if (!EnCours) return;
			C = null;
			V.Clear(); gens.Clear(); petits.Clear(); grains.Clear(); tN = 0;
			Array.Clear(tV, 0, tV.Length);
			foreach (MeshFilter f in racine.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh && Miens.Contains(f.sharedMesh)) Destroy(f.sharedMesh);
			Miens.Clear();
			Destroy(mPoudre); Destroy(mTrace);
			Destroy(racine.gameObject);
			cam.transform.SetPositionAndRotation(camP0, camQ0);
			cam.fieldOfView = fov0;
			voiture.enabled = heros.enabled = rue.enabled = carte.enabled = true;
			Affichage.Libre = true;
		}
		readonly HashSet<Mesh> Miens = new HashSet<Mesh>();
		Mesh Garder(Mesh m) { Miens.Add(m); return m; }

		// ce qui est petit ne se dessine pas de loin
		readonly List<(Renderer r, V3 p, double d)> petits = new List<(Renderer, V3, double)>();
		double tri;
		int N(int pc) => Application.isMobilePlatform ? pc / 4 : pc;
		Transform Petit(string nom, Mesh m, Material M, V3 ou, double d)
		{
			Transform t = Objet(nom, m, M, racine, ou);
			petits.Add((t.gameObject.GetComponent<MeshRenderer>(), ou, d));
			return t;
		}
		void Trier(double dt, bool force = false)
		{
			if ((tri -= dt) > 0 && !force) return;
			tri = 0.3;
			V3 o = P.Point(C.moi.s, C.moi.u);
			foreach (var x in petits) { bool b = (x.p - o).Len() < x.d; if (x.r.enabled != b) x.r.enabled = b; }
		}
		V3 Sol(double s, double e, out bool mouille) // un endroit au sol, meme loin de la piste
		{
			V3 o = P.Point(s, e);
			if (Math.Abs(e) > 100) o.y = P.Loin(o.x, o.z);
			mouille = o.y < 0.6;
			return o;
		}
		bool Libre_(double s, double e, double r) => Math.Abs(e) > PisteSable.Largeur(s) + r;

		// ---------- le decor
		static readonly double[] Ecarts = { 0, 0.7, 1.4, 2.1, 2.8, 3.6, 4.4, 5.3, 6.2, 7.2, 8.3, 9.5, 11, 12.7, 14.5, 16.5, 19, 22, 26, 31, 37, 44, 52, 62, 74, 88, 100, 108 };
		void Terrain()
		{
			double pas = Application.isMobilePlatform ? 2 : 1;
			var X = new List<double>();
			for (int i = Ecarts.Length - 1; i > 0; --i) X.Add(-Ecarts[i]);
			X.AddRange(Ecarts);
			int l = X.Count, total = (int)(PisteSable.L / pas), paquet = 120;
			for (int d = 0; d < total; d += paquet)
			{
				var F = new Forge();
				int nb = Math.Min(paquet, total - d);
				for (int i = 0; i <= nb; ++i)
				{
					double s = (d + i) * pas, w = PisteSable.Largeur(s), pl = PisteSable.Plage(s);
					for (int j = 0; j < l; ++j)
					{
						double e = X[j];
						V3 p = P.Point(s, e), a = P.Point(s + 0.8, e) - P.Point(s - 0.8, e), b = P.Point(s, e + 0.8) - P.Point(s, e - 0.8), n = a.Cross(b).Norm();
						if (n.y < 0) n *= -1;
						if (j == 0 || j == l - 1) p.y -= 14; // le bord s enfonce sous les dunes lointaines
						double tasse = 1 - Outils.Doux(-1.2, 2.2, Math.Abs(e) - w), mouille = Outils.Doux(1.25, 0.25, p.y);
						F.Point(p, n, K(tasse, mouille, (1 - tasse) * (1 - mouille) * (1 - 0.6 * pl), 1), s, e);
						if (i > 0 && j > 0) { int q = F.V.Count - 1; F.Quad(q, q - 1, q - l - 1, q - l); }
					}
				}
				Objet("Piste", Garder(F.Faire("piste")), sable, racine, default);
			}
			// dunes lointaines, puis la mer
			V3 m0 = P.Point(0, 0), m1 = m0;
			for (double s = 0; s < PisteSable.L; s += 40) { V3 q = P.Point(s, 0); m0 = new V3(Math.Min(m0.x, q.x), 0, Math.Min(m0.z, q.z)); m1 = new V3(Math.Max(m1.x, q.x), 0, Math.Max(m1.z, q.z)); }
			const double maille = 18, marge = 900;
			int nx = (int)((m1.x - m0.x + 2 * marge) / maille), nz = (int)((m1.z - m0.z + 2 * marge) / maille);
			var H = new double[nx + 1, nz + 1];
			for (int i = 0; i <= nx; ++i) for (int j = 0; j <= nz; ++j) H[i, j] = P.Loin(m0.x - marge + i * maille, m0.z - marge + j * maille);
			var L = new Forge();
			for (int i = 0; i <= nx; ++i)
				for (int j = 0; j <= nz; ++j)
				{
					int a = Math.Max(0, i - 1), b = Math.Min(nx, i + 1), c = Math.Max(0, j - 1), d = Math.Min(nz, j + 1);
					var n = new V3(-(H[b, j] - H[a, j]) / ((b - a) * maille), 1, -(H[i, d] - H[i, c]) / ((d - c) * maille)).Norm();
					L.Point(new V3(m0.x - marge + i * maille, H[i, j], m0.z - marge + j * maille), n, K(0, Outils.Doux(1.25, 0.25, H[i, j]), 1, 1), 0, 200);
					if (i > 0 && j > 0) { int q = L.V.Count - 1; L.Quad(q, q - 1, q - nz - 2, q - nz - 1); }
				}
			Objet("Dunes", Garder(L.Faire("dunes")), sable, racine, default);
			var E = new Forge();
			var bleu = K(1, 1, 1);
			E.Face(new V3(-6000, 0, -6000), new V3(-6000, 0, 6000), new V3(6000, 0, 6000), new V3(6000, 0, -6000), bleu);
			Objet("Mer", Garder(E.Faire("mer")), mer, racine, default);
		}

		void Filao(Forge F, V3 b, double h, System.Random A, bool leger = false) // grand, droit, feuillage en fils fins gris vert
		{
			Color bois = K(0.10, 0.075, 0.055);
			double px = A.NextDouble() * 0.5 - 0.25, pz = A.NextDouble() * 0.5 - 0.25;
			V3 Tronc(double t) => b + new V3(px * t * t * h * 0.16, h * t, pz * t * t * h * 0.16);
			for (int i = 0; i < 3; ++i) F.Tube(Tronc(i / 3.0) - new V3(0, i == 0 ? 0.5 : 0, 0), Tronc((i + 1) / 3.0), 0.13 * (1 - i * 0.3), 0.13 * (0.7 - i * 0.3) + 0.01, 5, bois);
			int nb = leger ? 46 : Application.isMobilePlatform ? 60 : 190;
			for (int i = 0; i < nb; ++i)
			{
				double t = 0.30 + 0.70 * (i + A.NextDouble()) / nb, az = A.NextDouble() * 6.283, l = h * 0.17 * Math.Pow(Math.Sin(Math.PI * Math.Min(1, (t - 0.22) / 0.84)), 0.8) * (0.45 + 0.9 * A.NextDouble()) + 0.30;
				V3 o = Tronc(Math.Min(t, 1)), r = new V3(Math.Sin(az), 0, Math.Cos(az)), cote = new V3(r.z, 0, -r.x);
				V3 bout = o + r * l + new V3(0, l * (0.55 - 0.5 * A.NextDouble()), 0), n = (r * 0.8 + new V3(0, 1, 0)).Norm();
				double c = (0.75 + 0.5 * A.NextDouble()) * (0.55 + 0.45 * t);
				Color v = K(0.070 * c, 0.088 * c, 0.036 * c), v2 = K(0.135 * c, 0.155 * c, 0.066 * c);
				int brins = leger ? 6 : 9;
				for (int k = 0; k < brins; ++k) // chaque branche porte des touffes qui pendent
				{
					double f = 0.35 + 0.65 * k / (brins - 1.0), e = (A.NextDouble() - 0.5) * 0.9 * l, g = (0.020 + 0.022 * A.NextDouble()) * (leger ? 3.4 : 1);
					V3 q = o * (1 - f) + bout * f, z = q + r * (0.10 * l) + cote * e * 0.6 + new V3(0, -(0.25 + 0.45 * A.NextDouble()) * l - 0.25, 0);
					int a0 = F.Point(q - cote * g, n, v), b0 = F.Point(q + cote * g, n, v), c0 = F.Point(z, n, v2);
					F.Tri(a0, b0, c0);
					int a1 = F.Point(q - new V3(0, g, 0), n, v), b1 = F.Point(q + new V3(0, g, 0), n, v);
					F.Tri(a1, b1, c0);
				}
			}
		}
		void Pirogue(Forge F, V3 o, double cap, int k)
		{
			Color[] T = { K(0.62, 0.05, 0.04), K(0.03, 0.17, 0.44), K(0.04, 0.30, 0.13), K(0.75, 0.50, 0.03) };
			Color coque = T[k % 4], bande = T[(k + 1 + k / 4) % 4], blanc = K(0.72, 0.70, 0.64), bois = K(0.20, 0.13, 0.08);
			Q4 R = Q4.Axe(new V3(0, 1, 0), cap) * Q4.Axe(new V3(0, 0, 1), 0.13 * ((k % 3) - 1));
			const int n = 16;
			double L = 5.5;
			V3 B(int i, double c, double h) // c : -1 a 1 bord, h : 0 quille, 1 bordage
			{
				double t = i * 2.0 / n - 1, w = 0.75 * Math.Pow(Math.Max(0, 1 - Math.Pow(Math.Abs(t), 2.6)), 0.8), leve = 1.15 * Math.Pow(Math.Abs(t), 3);
				return o + R * new V3(c * w * (0.35 + 0.65 * h), 0.05 + leve * (0.6 + 0.4 * h) + 0.95 * h, t * L * (1 + 0.10 * h));
			}
			for (int i = 0; i < n; ++i)
				foreach (int c in new[] { -1, 1 })
				{
					double[] h = { 0, 0.55, 0.72, 0.80, 1 };
					for (int j = 0; j < 4; ++j) F.Face(B(i, c, h[j]), B(i + 1, c, h[j]), B(i + 1, c, h[j + 1]), B(i, c, h[j + 1]), j == 0 ? coque : j == 1 ? bande : j == 2 ? blanc : T[(k + 2) % 4]);
					F.Face(B(i, c * 0.93, 1), B(i + 1, c * 0.93, 1), B(i + 1, c * 0.85, 0.15), B(i, c * 0.85, 0.15), bois);
					F.Face(B(i, c, 1), B(i + 1, c, 1), B(i + 1, c * 0.90, 1), B(i, c * 0.90, 1), blanc);
				}
			for (int i = 3; i < n - 2; i += 3) F.Tube(B(i, -0.95, 0.85), B(i, 0.95, 0.85), 0.07, 0.07, 4, bois);
		}
		void Paillote(Forge F, V3 o, double r)
		{
			Color paille = K(0.34, 0.26, 0.14), pieu = K(0.16, 0.11, 0.07);
			for (int i = 0; i < 6; ++i) { double a = i * Math.PI / 3; V3 q = o + new V3(Math.Sin(a) * r * 0.85, 0, Math.Cos(a) * r * 0.85); F.Tube(q - new V3(0, 0.6, 0), q + new V3(0, 2.2, 0), 0.06, 0.05, 5, pieu); }
			for (int i = 0; i < 90; ++i)
			{
				double a = i * 2 * Math.PI / 90, b = a + 0.085, l = r * (1.12 + 0.10 * A.NextDouble()), c = 0.75 + 0.5 * A.NextDouble();
				V3 h = o + new V3(0, 3.5, 0), x = o + new V3(Math.Sin(a) * l, 1.95 - 0.12 * A.NextDouble(), Math.Cos(a) * l), y = o + new V3(Math.Sin(b) * l, 1.95, Math.Cos(b) * l), n = ((x - h).Cross(y - h)).Norm();
				if (n.y < 0) n *= -1;
				Color k = K(paille.r * c, paille.g * c, paille.b * c);
				F.Tri(F.Point(h, n, k), F.Point(x, n, k), F.Point(y, n, k));
			}
		}
		static readonly Color[] Vifs = { K(0.62, 0.05, 0.04), K(0.03, 0.15, 0.45), K(0.72, 0.42, 0.02), K(0.04, 0.28, 0.12), K(0.50, 0.06, 0.25), K(0.03, 0.32, 0.36) };
		static readonly Color Toile = K(0.62, 0.58, 0.50), Pieu = K(0.16, 0.11, 0.07), Fer = K(0.34, 0.34, 0.35);
		void Herbe(Forge F, V3 o, double t)
		{
			for (int k = 0; k < 15; ++k)
			{
				double a = A.NextDouble() * 6.283, c = 0.7 + 0.6 * A.NextDouble();
				V3 r = new V3(Math.Sin(a), 0, Math.Cos(a)), q = o + r * (0.16 * A.NextDouble()) - new V3(0, 0.04, 0), co = new V3(r.z, 0, -r.x) * 0.014, n = (r + new V3(0, 1, 0)).Norm();
				Color v = K(0.095 * c, 0.110 * c, 0.040 * c);
				F.Tri(F.Point(q - co, n, v), F.Point(q + co, n, v), F.Point(q + r * (0.45 * t) + new V3(0, t * (0.7 + 0.5 * A.NextDouble()), 0), n, K(0.25 * c, 0.235 * c, 0.095 * c)));
			}
		}
		void Buisson(Forge F, V3 o, double t) // salane et petits epineux : une boule de feuilles
		{
			for (int k = 0; k < 230; ++k)
			{
				double a = A.NextDouble() * 6.283, h = A.NextDouble(), l = Math.Sqrt(1 - h * h * 0.9) * (0.75 + 0.3 * A.NextDouble()), c = (0.45 + 0.75 * h) * (0.8 + 0.4 * A.NextDouble());
				V3 r = new V3(Math.Sin(a) * l, 0.10 + h * 0.85, Math.Cos(a) * l), q = o + r * t, n = (r + new V3(0, 0.5, 0)).Norm(), x = n.Cross(new V3(Math.Cos(a * 3), 0.4, Math.Sin(a * 3))).Norm(), y = x.Cross(n).Norm();
				double g = t * (0.040 + 0.035 * A.NextDouble());
				Color v = K(0.075 * c, 0.115 * c, 0.042 * c);
				F.Quad(F.Point(q - x * g * 0.5, n, v), F.Point(q + y * g * 1.5, n, v), F.Point(q + x * g * 0.5, n, v), F.Point(q - y * g * 1.5, n, v));
			}
		}
		void Cocotier(Forge F, double h)
		{
			double px = A.NextDouble() * 2.4 - 1.2, pz = A.NextDouble() * 2.4 - 1.2;
			V3 T(double t) => new V3(px * t * t, h * t, pz * t * t);
			for (int i = 0; i < 9; ++i) F.Tube(T(i / 9.0), T((i + 1) / 9.0), 0.17 - 0.008 * i + (i == 0 ? 0.07 : 0.012), 0.165 - 0.008 * i, 8, K(0.20 - 0.01 * (i % 2), 0.165, 0.125));
			V3 o = T(1);
			for (int i = 0; i < 24; ++i)
			{
				double az = i * 2.39996, leve = 1.0 - 1.45 * i / 24 + 0.15 * A.NextDouble(), l = 2.7 + 0.7 * A.NextDouble(), c = (0.75 + 0.4 * A.NextDouble()) * (i > 20 ? 0.9 : 1);
				V3 r = new V3(Math.Sin(az), 0, Math.Cos(az)), co = new V3(r.z, 0, -r.x);
				V3 B(double t) => o + r * (l * t * (1 - 0.18 * t)) + new V3(0, l * (leve * t * 0.75 - 0.85 * t * t), 0);
				Color v = i > 21 ? K(0.24 * c, 0.17 * c, 0.07 * c) : K(0.062 * c, 0.120 * c, 0.030 * c), v2 = i > 21 ? v : K(0.125 * c, 0.185 * c, 0.055 * c);
				for (int k = 0; k < 8; ++k) F.Tube(B(k / 8.0), B((k + 1) / 8.0), 0.022 - 0.002 * k, 0.020 - 0.002 * k, 3, v2);
				for (int k = 2; k < 30; ++k)
				{
					double t = k / 30.0, lg = 0.62 * Math.Pow(Math.Sin(Math.PI * Math.Min(1, t * 0.86 + 0.12)), 0.6);
					V3 q = B(t), av = (B(Math.Min(1, t + 0.03)) - B(t - 0.03)).Norm();
					foreach (int g in new[] { -1, 1 })
					{
						V3 z = q + (co * g * 0.80 + av * 0.42 + new V3(0, -0.34 - 0.25 * A.NextDouble(), 0)) * lg, n = (co * g * -0.3 + new V3(0, 1, 0)).Norm();
						F.Tri(F.Point(q - av * 0.030, n, v), F.Point(q + av * 0.030, n, v), F.Point(z, n, v2));
					}
				}
			}
			for (int i = 0; i < 6; ++i) { double a = i * 1.05; F.Boule(o + new V3(Math.Sin(a) * 0.20, -0.20 - 0.05 * (i % 2), Math.Cos(a) * 0.20), new V3(0.12, 0.15, 0.12), 8, 6, -1, (x, y) => K(0.12, 0.13, 0.04)); }
		}
		void Tente(Forge F, V3 o, double r, double cap, int k) // grande toile a deux pointes, comme les campements du desert
		{
			Q4 R = Q4.Axe(new V3(0, 1, 0), cap);
			V3 W(double x, double y, double z) => o + R * new V3(x, y, z);
			Color c = k < 3 ? Toile : k < 5 ? K(0.30, 0.20, 0.12) : Vifs[2], d = Vifs[k];
			const int n = 10;
			V3 S(int i, int j)
			{
				double x = i * 2.0 / n - 1, z = j * 2.0 / n - 1, m = Math.Max(Math.Abs(x), Math.Abs(z)), p = Math.Min(Math.Sqrt((x - 0.38) * (x - 0.38) + z * z), Math.Sqrt((x + 0.38) * (x + 0.38) + z * z));
				return W(x * r * 1.5, 1.05 + 1.75 * Math.Pow(Math.Max(0, 1 - p), 1.7) - 0.25 * m * m * m, z * r);
			}
			for (int i = 0; i < n; ++i) for (int j = 0; j < n; ++j) F.Face(S(i, j), S(i + 1, j), S(i + 1, j + 1), S(i, j + 1), i == 0 || j == 0 || i == n - 1 || j == n - 1 ? d : c);
			foreach (int x in new[] { -1, 0, 1 }) foreach (int z in new[] { -1, 1 }) { V3 q = W(x * r * 1.45, 0, z * r * 0.97); F.Tube(q - new V3(0, 0.5, 0), q + new V3(0, 0.95, 0), 0.03, 0.025, 5, Pieu); F.Tube(q + new V3(0, 0.9, 0), W(x * r * 1.9, -0.1, z * r * 1.6), 0.008, 0.008, 3, Toile); }
			foreach (int x in new[] { -1, 1 }) F.Tube(W(x * r * 0.57, -0.4, 0), W(x * r * 0.57, 2.75, 0), 0.045, 0.035, 6, Pieu);
			for (int i = 0; i < 3; ++i) F.Face(W(-r + i * r * 0.7, 0.07, -r * 0.5), W(-r + i * r * 0.7 + 0.9, 0.07, -r * 0.5), W(-r + i * r * 0.7 + 0.9, 0.07, r * 0.5), W(-r + i * r * 0.7, 0.07, r * 0.5), Vifs[(k + i) % 6]); // nattes
		}
		void Parasol(Forge F, V3 o, int k)
		{
			F.Tube(o - new V3(0, 0.4, 0), o + new V3(0, 2.35, 0), 0.022, 0.018, 6, Pieu);
			for (int i = 0; i < 16; ++i)
			{
				double a = i * Math.PI / 8, b = a + Math.PI / 8;
				V3 h = o + new V3(0, 2.45, 0), x = o + new V3(Math.Sin(a) * 1.35, 1.95, Math.Cos(a) * 1.35), y = o + new V3(Math.Sin(b) * 1.35, 1.95, Math.Cos(b) * 1.35), n = (x - h).Cross(y - h).Norm();
				if (n.y < 0) n *= -1;
				Color c = i / 2 % 2 == 0 ? Vifs[k] : Toile;
				F.Tri(F.Point(h, n, c), F.Point(x, n, c), F.Point(y, n, c));
				F.Face(x, y, y - new V3(0, 0.16, 0), x - new V3(0, 0.16, 0), c);
			}
		}
		void Guirlande(Forge F, double s, int k) // des petits tissus sur une corde, au-dessus de la piste
		{
			double w = PisteSable.Largeur(s) + 1.5;
			V3 a = P.Point(s, w), b = P.Point(s, -w);
			double y = Math.Max(a.y, b.y) + 4.3;
			foreach (V3 q in new[] { a, b }) F.Tube(q - new V3(0, 0.8, 0), new V3(q.x, y + 0.1, q.z), 0.05, 0.035, 6, Pieu);
			V3 C_(double t) { V3 q = a + (b - a) * t; return new V3(q.x, y - 3.2 * t * (1 - t), q.z); }
			int n = (int)(w * 2 / 0.42);
			V3 d = new V3(b.x - a.x, 0, b.z - a.z).Norm(), av = d.Cross(new V3(0, 1, 0));
			for (int i = 0; i < n; ++i)
			{
				V3 p = C_(i / (double)n), q = C_((i + 1.0) / n);
				F.Tube(p, q, 0.008, 0.008, 3, Toile);
				V3 m = (p + q) * 0.5 + new V3(0, -0.36, 0) + av * (0.10 + 0.06 * Math.Sin(i * 1.7)), nn = av;
				Color c = Vifs[(i + k) % 6];
				F.Tri(F.Point(p + d * 0.03, nn, c), F.Point(q - d * 0.03, nn, c), F.Point(m, nn, c));
			}
		}
		void Barriere(Forge F, double s, int c)
		{
			V3 a = P.Point(s, c * (PisteSable.Largeur(s) + 1.1)), b = P.Point(s + 2.05, c * (PisteSable.Largeur(s + 2.05) + 1.1)), u = new V3(0, 1, 0);
			F.Tube(a, a + u * 1.05, 0.02, 0.02, 5, Fer); F.Tube(b, b + u * 1.05, 0.02, 0.02, 5, Fer);
			F.Tube(a + u * 1.05, b + u * 1.05, 0.02, 0.02, 5, Fer); F.Tube(a + u * 0.18, b + u * 0.18, 0.015, 0.015, 4, Fer);
			for (int i = 1; i < 12; ++i) { V3 q = a + (b - a) * (i / 12.0); F.Tube(q + u * 0.18, q + u * 1.05, 0.006, 0.006, 3, Fer); }
			if ((int)(s / 2.15) % 3 == 0) F.Face(a + u * 0.30, b + u * 0.30, b + u * 0.95, a + u * 0.95, Vifs[(int)(s / 6.45) % 6]);
		}
		void Case(Forge F, V3 o, double r, double cap) // case ronde, mur de terre et toit de paille
		{
			const int n = 20;
			V3 W(int i, double l, double h) { double a = cap + i * 2 * Math.PI / n; return o + new V3(Math.Sin(a) * l, h, Math.Cos(a) * l); }
			for (int i = 0; i < n; ++i)
			{
				double c = 0.94 + 0.10 * A.NextDouble();
				bool porte = i < 2;
				F.Face(W(i, r, porte ? 1.75 : -0.8), W(i + 1, r, porte ? 1.75 : -0.8), W(i + 1, r, 2.1), W(i, r, 2.1), K(0.33 * c, 0.215 * c, 0.125 * c));
				if (porte) F.Face(W(i, r * 0.93, -0.3), W(i + 1, r * 0.93, -0.3), W(i + 1, r * 0.93, 1.75), W(i, r * 0.93, 1.75), K(0.025, 0.018, 0.012));
			}
			for (int e = 0; e < 4; ++e) // quatre rangs de paille
				for (int i = 0; i < 48; ++i)
				{
					double a = i * 2 * Math.PI / 48, b = a + 0.16, l0 = r * (0.05 + 0.33 * e), l1 = r * (0.48 + 0.31 * e) + 0.08 * A.NextDouble(), h0 = 2.0 + r * 0.95 * (1 - (0.05 + 0.33 * e) / 1.4) + 0.05 * (3 - e), h1 = 1.95 + r * 0.95 * (1 - (0.48 + 0.31 * e) / 1.4), c = 0.65 + 0.55 * A.NextDouble();
					V3 R(double t, double l, double h) => o + new V3(Math.Sin(t) * l, h, Math.Cos(t) * l);
					V3 x = R(a, l0, h0), y = R(b, l0, h0), z = R(b, l1, h1 - 0.05 * A.NextDouble()), w = R(a, l1, h1);
					V3 m = (new V3(Math.Sin(a), 1.1, Math.Cos(a))).Norm();
					Color k = K(0.27 * c, 0.205 * c, 0.115 * c);
					F.Quad(F.Point(x, m, k), F.Point(y, m, k), F.Point(z, m, k), F.Point(w, m, k));
				}
		}
		void Arche(Forge F, double s, Color fond, bool damier)
		{
			double w = PisteSable.Largeur(s) + 1.2;
			V3 a = P.Point(s, w), b = P.Point(s, -w);
			double y = Math.Max(a.y, b.y) + 5.2;
			V3 ah = new V3(a.x, y, a.z), bh = new V3(b.x, y, b.z), d = (bh - ah).Norm(), av = d.Cross(new V3(0, 1, 0)).Norm();
			Color gris = K(0.30, 0.30, 0.31);
			foreach (V3 q in new[] { a, b })
				foreach (double k in new[] { -0.3, 0.3 }) { V3 e = av * k; F.Tube(q + e - new V3(0, 1, 0), new V3(q.x, y + 1.3, q.z) + e, 0.045, 0.045, 6, gris); for (double h = 0; h < 5.5; h += 1.1) F.Tube(q + av * -0.3 + new V3(0, h, 0), q + av * 0.3 + new V3(0, h + 1.1, 0), 0.02, 0.02, 4, gris); }
			double l = (bh - ah).Len();
			int n = (int)(l / 0.5), m = damier ? 3 : 1;
			double pas = l / n, hh = 1.25 / m;
			foreach (double c in new[] { -0.31, 0.31 })
				for (int i = 0; i < n; ++i)
					for (int j = 0; j < m; ++j)
					{
						V3 p = ah + d * (i * pas) + av * c + new V3(0, j * hh, 0);
						Color k = damier ? (i + j) % 2 == 0 ? K(0.75, 0.74, 0.70) : K(0.02, 0.02, 0.02) : i % 8 < 4 ? fond : K(0.78, 0.76, 0.70);
						F.Face(p, p + d * pas, p + d * pas + new V3(0, hh, 0), p + new V3(0, hh, 0), k);
					}
		}
		void Decor()
		{
			var F = new Forge();
			var arbres = new List<Mesh>();
			for (int i = 0; i < 5; ++i) { F = new Forge(); Filao(F, default, 10, A); arbres.Add(Garder(F.Faire("filao" + i))); }
			foreach (var f in P.filaos)
			{
				Transform t = Objet("Filao", arbres[A.Next(5)], feuille, racine, P.Point(f.s, f.u) - new V3(0, 0.1, 0));
				float e = (float)(f.h / 10);
				t.localScale = new Vector3(e, e, e);
				t.localRotation = U(Q4.Axe(new V3(0, 1, 0), A.NextDouble() * 6.283));
			}
			// des filaos partout sur les dunes, plus simples quand ils sont loin
			var legers = new List<Mesh>();
			for (int i = 0; i < 4; ++i) { F = new Forge(); Filao(F, default, 10, A, true); legers.Add(Garder(F.Faire("filao leger" + i))); }
			for (int bois = 0; bois < N(96); ++bois) // par bosquets
			{
				double s0 = A.NextDouble() * 2330, e0 = (A.Next(2) * 2 - 1) * (34 + 300 * Math.Pow(A.NextDouble(), 1.6));
				for (int i = 0; i < 9; ++i)
				{
					double s = Math.Max(5, Math.Min(2380, s0 + (A.NextDouble() - 0.5) * 46)), e = e0 + (A.NextDouble() - 0.5) * 40;
					if (!Libre_(s, e, 9)) continue;
					V3 o = Sol(s, e, out bool eau);
					if (eau) continue;
					bool pres = Math.Abs(e) < 42;
					Transform t = Petit("Filao", pres ? arbres[A.Next(5)] : legers[A.Next(4)], feuille, o - new V3(0, 0.15, 0), pres ? 260 : 700);
					float h = (float)(0.55 + 0.75 * A.NextDouble());
					t.localScale = new Vector3(h, h, h);
					t.localRotation = U(Q4.Axe(new V3(0, 1, 0), A.NextDouble() * 6.283));
				}
			}
			// cocotiers : pres du depart et le long de la plage
			var palmes = new List<Mesh>();
			for (int i = 0; i < 4; ++i) { F = new Forge(); Cocotier(F, 8.5); palmes.Add(Garder(F.Faire("cocotier" + i))); }
			for (int i = 0; i < N(130); ++i)
			{
				double s = i % 4 == 0 ? 5 + A.NextDouble() * 230 : 1900 + A.NextDouble() * 470, e = i % 4 == 0 && A.Next(2) == 0 ? -1 : 1;
				e *= PisteSable.Largeur(s) + 8 + 60 * A.NextDouble() * A.NextDouble();
				V3 o = Sol(s, e, out bool eau);
				if (eau) continue;
				Transform t = Petit("Cocotier", palmes[A.Next(4)], feuille, o - new V3(0, 0.2, 0), 420);
				float h = (float)(0.75 + 0.5 * A.NextDouble());
				t.localScale = new Vector3(h, h, h);
				t.localRotation = U(Q4.Axe(new V3(0, 1, 0), A.NextDouble() * 6.283));
			}
			// herbes et buissons, par troncons de 100 m
			for (int d = 0; d < 2400; d += 100)
			{
				F = new Forge();
				for (int i = 0; i < N(230); ++i)
				{
					double s = Math.Max(2, d + 100 * A.NextDouble()), e = (A.Next(2) * 2 - 1) * (PisteSable.Largeur(s) + 1.6 + 62 * Math.Pow(A.NextDouble(), 2.2));
					V3 o = Sol(s, e, out bool eau);
					if (!eau) Herbe(F, o, 0.35 + 0.55 * A.NextDouble());
				}
				for (int i = 0; i < N(34); ++i)
				{
					double s = Math.Max(2, d + 100 * A.NextDouble()), e = (A.Next(2) * 2 - 1) * (PisteSable.Largeur(s) + 5 + 70 * A.NextDouble() * A.NextDouble());
					V3 o = Sol(s, e, out bool eau);
					if (!eau) Buisson(F, o, 0.5 + 0.8 * A.NextDouble());
				}
				if (F.V.Count > 0) Petit("Herbes", Garder(F.Faire("herbes")), feuille, default, 1e9).gameObject.name = "Herbes";
				petits[petits.Count - 1] = (petits[petits.Count - 1].r, P.Point(Math.Min(2390, d + 50), 0), 330);
			}
			// la fete : tentes, parasols, guirlandes, barrieres, cases
			F = new Forge();
			foreach (double s0 in new double[] { 30, 75, 130, 330, 520, 690, 1120, 1290, 1420, 1985, 2230, 2300 })
			{
				for (int i = 0; i < 7; ++i)
				{
					double s = Math.Max(4, s0 - 26 + 52 * A.NextDouble()), e = (i % 2 * 2 - 1) * (PisteSable.Largeur(s) + 8.5 + 9 * A.NextDouble());
					V3 o = Sol(s, e, out bool eau);
					if (eau || Math.Abs(P.Point(s, e + 2).y - P.Point(s, e - 2).y) > 1.6) continue;
					if (i < 4) Tente(F, o, 1.7 + 0.9 * A.NextDouble(), A.NextDouble() * 1.5, A.Next(6)); else Parasol(F, o, A.Next(6));
				}
				Guirlande(F, s0 + 6, A.Next(6)); Guirlande(F, s0 + 17, A.Next(6));
				foreach (int c in new[] { -1, 1 }) for (double s = Math.Max(3, s0 - 24); s < s0 + 24; s += 2.15) Barriere(F, s, c);
			}
			Objet("Fete", Garder(F.Faire("fete")), mat, racine, default);
			F = new Forge();
			foreach (var (s0, c) in new[] { (180.0, 1), (1230.0, -1), (1380.0, 1), (1940.0, 1), (2120.0, 1), (2260.0, 1) }) // petits villages
				for (int i = 0; i < 9; ++i)
				{
					double s = s0 + (i % 3 - 1) * 12 + 5 * A.NextDouble(), e = c * (PisteSable.Largeur(s) + 22 + (i / 3) * 12 + 4 * A.NextDouble());
					V3 o = Sol(s, e, out bool eau);
					if (!eau) Case(F, o, 1.9 + 0.7 * A.NextDouble(), A.NextDouble() * 6.283);
				}
			Objet("Villages", Garder(F.Faire("villages")), mat, racine, default);
			// fanions : ils montrent le bord de la piste
			F = new Forge();
			Color[] T = { K(0.70, 0.06, 0.04), K(0.03, 0.14, 0.50), K(0.80, 0.52, 0.03) };
			for (double s = 20; s < PisteSable.Arrivee + 10; s += Math.Abs(P.Courbe(s)) > 0.0035 ? 9 : 17)
				foreach (int c in new[] { -1, 1 })
				{
					V3 o = P.Point(s, c * (PisteSable.Largeur(s) + 0.9)), h = o + new V3(0, 2.15, 0);
					F.Tube(o - new V3(0, 0.4, 0), h, 0.018, 0.014, 5, K(0.55, 0.52, 0.45));
					V3 d = new V3(0.78, 0, -0.62); // le vent vient du nord
					Color k = T[(int)(s / 60) % 3];
					double e = 0.05 * Math.Sin(s);
					V3 b = h - new V3(0, 0.55, 0), m = d * 0.42 + new V3(d.z, 0, -d.x) * (0.06 + e), q = d * 0.84 + new V3(d.z, 0, -d.x) * -e;
					F.Face(b, b + m, h + m, h, k);
					F.Face(b + m, b + q + new V3(0, 0.03, 0), h + q - new V3(0, 0.05, 0), h + m, k);
				}
			ciel = Objet("Nuages", Garder(Nuages.Faire(Application.isMobilePlatform ? 14 : 26, A.Next())), nuage, racine, default);
			Arche(F, 42, K(0.70, 0.06, 0.04), false);
			Arche(F, PisteSable.Arrivee, K(0.8, 0.5, 0.03), true);
			Objet("Fanions", Garder(F.Faire("fanions")), mat, racine, default);
			// la plage : pirogues tirees au sec, paillotes
			F = new Forge();
			for (int i = 0; i < 44; ++i)
			{
				double s = 2050 + i * 7.6 + 4 * A.NextDouble(), e = i % 4 == 3 ? PisteSable.Largeur(s) + 9 + 10 * A.NextDouble() : -(PisteSable.Largeur(s) + 5.5 + 3 * A.NextDouble());
				if (Math.Abs(s - PisteSable.Arrivee) < 9) continue;
				V3 o = P.Point(s, e);
				if (o.y < 0.5) o.y = 0.3;
				Pirogue(F, o, P.Cap(s) + (e < 0 ? 1.35 : 1.0) + 0.3 * A.NextDouble(), A.Next(64));
			}
			for (int i = 0; i < 26; ++i) // pirogues au large
			{
				V3 o = P.Point(1900 + i * 19, 0), d = P.Point(1900 + i * 19, -1) - o;
				o += new V3(d.x, 0, d.z).Norm() * (110 + 420 * A.NextDouble() * A.NextDouble() + 20);
				if (P.Loin(o.x, o.z) > -0.8) continue;
				Pirogue(F, new V3(o.x, -0.35, o.z), A.NextDouble() * 6.283, A.Next(64));
			}
			for (int i = 0; i < 9; ++i) { double s = 2060 + i * 37 + 8 * A.NextDouble(); Paillote(F, P.Point(s, PisteSable.Largeur(s) + 20 + 12 * A.NextDouble()), 1.9 + A.NextDouble()); }
			Objet("Plage", Garder(F.Faire("plage")), mat, racine, default);
		}

		// ---------- les velos et les coureurs
		static readonly Color[] Cadres = { K(0.65, 0.05, 0.03), K(0.02, 0.16, 0.42), K(0.03, 0.27, 0.12), K(0.80, 0.42, 0.02), K(0.60, 0.60, 0.58), K(0.015, 0.015, 0.018), K(0.02, 0.33, 0.38), K(0.42, 0.06, 0.26) };
		Mesh MCadre(Color c, Color d)
		{
			var F = new Forge();
			Color noir = K(0.018, 0.018, 0.02), fer = K(0.34, 0.34, 0.36);
			V3 X(double x, V3 p) => new V3(p.x + x, p.y, p.z);
			V3 pb = Cadre.Pedalier, ss = new V3(0, 0.74, -0.21), h1 = new V3(0, 0.80, 0.375), h2 = new V3(0, 0.68, 0.415), ar = Cadre.Arriere, pivot = new V3(0, 0.50, -0.13);
			F.Tube(pb, h2, 0.030, 0.028, 10, c); F.Tube(pivot, ss, 0.021, 0.020, 10, c); F.Tube(pb, pivot, 0.026, 0.022, 10, c);
			F.Tube(ss - new V3(0, 0.05, -0.01), h1, 0.021, 0.024, 10, c); F.Tube(h1 + new V3(0, 0.02, -0.006), h2 - new V3(0, 0.02, -0.006), 0.027, 0.027, 10, d);
			F.Tube(new V3(-0.045, pb.y, pb.z), new V3(0.045, pb.y, pb.z), 0.030, 0.030, 10, noir);
			foreach (int k in new[] { -1, 1 }) { F.Tube(X(k * 0.032, pb), X(k * 0.066, ar), 0.013, 0.010, 7, d); F.Tube(X(k * 0.022, pivot + new V3(0, 0.12, -0.02)), X(k * 0.066, ar), 0.010, 0.008, 7, d); }
			F.Tube(new V3(0, 0.60, -0.15), new V3(0, 0.62, 0.05), 0.022, 0.022, 9, noir); // amortisseur
			F.Tube(ss, Cadre.Selle - new V3(0, 0.02, 0), 0.0155, 0.0155, 8, noir);
			F.Boule(Cadre.Selle + new V3(0, 0, -0.07), new V3(0.072, 0.034, 0.10), 12, 5, -0.5, (a, b) => noir);
			F.Boule(Cadre.Selle + new V3(0, 0, 0.05), new V3(0.030, 0.028, 0.12), 10, 5, -0.5, (a, b) => noir);
			F.Tube(new V3(-0.05, pb.y - 0.0, pb.z), new V3(-0.05, ar.y + 0.045, ar.z), 0.005, 0.005, 4, fer); F.Tube(new V3(-0.05, pb.y - 0.07, pb.z), new V3(-0.05, ar.y - 0.045, ar.z), 0.005, 0.005, 4, fer); // chaine
			F.Tube(new V3(0, 0.50, 0.20), new V3(0, 0.62, 0.30), 0.036, 0.036, 9, d); // gourde
			return Garder(F.Faire("cadre"));
		}
		Mesh MGuidon(Color d) // repere : la potence
		{
			var F = new Forge();
			Color noir = K(0.018, 0.018, 0.02), or = K(0.30, 0.22, 0.10), fer = K(0.34, 0.34, 0.36);
			V3 O = Cadre.Potence, av = Cadre.Avant - O, te = new V3(0, 0.68, 0.425) - O;
			F.Tube(te + new V3(-0.075, 0, 0), te + new V3(0.075, 0, 0), 0.022, 0.022, 8, noir);
			F.Tube(te, new V3(0, 0.02, -0.01), 0.018, 0.018, 8, noir);
			foreach (int k in new[] { -1, 1 })
			{
				V3 h = te + new V3(k * 0.066, 0.01, 0.01), b = av + new V3(k * 0.066, 0, 0), m = h * 0.45 + b * 0.55;
				F.Tube(h, m, 0.0165, 0.0165, 8, or); F.Tube(m, b, 0.024, 0.021, 8, noir);
				V3 g = new V3(k * Cadre.Poignee.x, Cadre.Poignee.y, Cadre.Poignee.z) - O, c = new V3(k * 0.10, 0.045, 0.02);
				F.Tube(new V3(0, 0.045, 0.025), c, 0.015, 0.014, 8, noir); F.Tube(c, g + new V3(-k * 0.05, 0, 0), 0.0125, 0.0115, 8, noir);
				F.Tube(g + new V3(-k * 0.05, 0, 0), g + new V3(k * 0.06, 0.002, -0.01), 0.0165, 0.0165, 9, d);
				F.Tube(g + new V3(-k * 0.08, 0, 0.01), g + new V3(k * 0.02, -0.012, 0.05), 0.005, 0.005, 5, fer);
			}
			F.Face(new V3(-0.085, 0.00, 0.075), new V3(0.085, 0.00, 0.075), new V3(0.075, 0.155, 0.055), new V3(-0.075, 0.155, 0.055), K(0.75, 0.74, 0.70)); // plaque
			return Garder(F.Faire("guidon"));
		}
		Mesh MRoue()
		{
			var F = new Forge();
			Color gomme = K(0.016, 0.015, 0.014), jante = K(0.05, 0.05, 0.055), fer = K(0.42, 0.42, 0.44);
			var x = new V3(1, 0, 0);
			F.Bouee(default, x, Cadre.Roue - 0.030, 0.030, 40, 8, gomme);
			for (int i = 0; i < 64; ++i) // crampons
			{
				double a = i * 2 * Math.PI / 64;
				V3 r = new V3(0, Math.Cos(a), Math.Sin(a)), t = new V3(0, -Math.Sin(a), Math.Cos(a));
				foreach (double k in i % 2 == 0 ? new[] { -0.011, 0.011 } : new[] { -0.023, 0.023 })
				{
					double R = Cadre.Roue - (Math.Abs(k) > 0.02 ? 0.008 : 0.001);
					V3 o = r * R + x * k, p = x * 0.006, q = t * 0.007, e = r * 0.007;
					F.Face(o - p - q + e, o + p - q + e, o + p + q + e, o - p + q + e, gomme);
					F.Face(o - p - q, o + p - q, o + p - q + e, o - p - q + e, gomme); F.Face(o - p - q, o - p + q, o - p + q + e, o - p - q + e, gomme); F.Face(o + p - q, o + p + q, o + p + q + e, o + p - q + e, gomme);
				}
			}
			F.Bouee(default, x, Cadre.Roue - 0.062, 0.012, 32, 6, jante, 1.1);
			F.Tube(x * -0.055, x * 0.055, 0.016, 0.016, 8, jante); F.Tube(x * 0.032, x * 0.040, 0.030, 0.030, 10, jante);
			for (int i = 0; i < 28; ++i)
			{
				double a = i * 2 * Math.PI / 28, b = a + (i % 4 < 2 ? 0.42 : -0.42), k = i % 2 == 0 ? 0.034 : -0.034;
				F.Tube(new V3(k, Math.Cos(b) * 0.022, Math.Sin(b) * 0.022), new V3(0, Math.Cos(a) * (Cadre.Roue - 0.07), Math.Sin(a) * (Cadre.Roue - 0.07)), 0.0013, 0.0013, 3, fer);
			}
			for (int i = 0; i < 24; ++i) // disque de frein
			{
				double a = i * 2 * Math.PI / 24, b = a + 0.20;
				V3 p = new V3(0.040, Math.Cos(a), Math.Sin(a)), q = new V3(0.040, Math.Cos(b), Math.Sin(b));
				V3 R(V3 v, double r) => new V3(v.x, v.y * r, v.z * r);
				F.Face(R(p, 0.068), R(q, 0.068), R(q, 0.085), R(p, 0.085), fer);
			}
			return Garder(F.Faire("roue"));
		}
		Mesh MPedalier()
		{
			var F = new Forge();
			Color noir = K(0.02, 0.02, 0.022), fer = K(0.30, 0.30, 0.32);
			F.Bouee(new V3(-0.05, 0, 0), new V3(1, 0, 0), 0.066, 0.008, 24, 5, fer, 0.5);
			for (int i = 0; i < 4; ++i) { double a = i * Math.PI / 2 + 0.4; F.Tube(new V3(-0.05, 0, 0), new V3(-0.05, Math.Cos(a) * 0.062, Math.Sin(a) * 0.062), 0.008, 0.006, 5, noir); }
			foreach (int k in new[] { -1, 1 }) // gauche (+x) vers l avant quand l angle est nul
			{
				V3 m = new V3(k * 0.075, 0, k * Cadre.Manivelle);
				F.Tube(new V3(k * 0.045, 0, 0), m, 0.015, 0.012, 7, noir);
			}
			return Garder(F.Faire("pedalier"));
		}
		Mesh MCasque(Color c, Color d)
		{
			var F = new Forge();
			F.Boule(new V3(0, 0.055, 0.012), new V3(0.098, 0.115, 0.132), 24, 9, -0.10, (a, h) =>
			{
				double x = Math.Abs(Math.Sin(a)) * Math.Sqrt(Math.Max(0, 1 - h * h));
				return h > 0.25 && h < 0.97 && Math.Abs(x % 0.34 - 0.17) < 0.045 ? K(0.015, 0.015, 0.015) : x > 0.62 ? d : c;
			});
			F.Face(new V3(-0.075, 0.075, 0.125), new V3(0.075, 0.075, 0.125), new V3(0.055, 0.092, 0.205), new V3(-0.055, 0.092, 0.205), d); // visiere
			foreach (int k in new[] { -1, 1 }) F.Tube(new V3(k * 0.088, 0.045, 0.02), new V3(k * 0.030, -0.110, 0.055), 0.004, 0.004, 4, K(0.02, 0.02, 0.02));
			return Garder(F.Faire("casque"));
		}
		void Velos()
		{
			Gestes G = Gestes.Lire(rue.gestes.bytes);
			Mesh roue = MRoue(), ped = MPedalier();
			var cadres = new List<(Mesh c, Mesh g, Mesh k)>();
			for (int i = 0; i < Cadres.Length; ++i) { Color c = Cadres[i], d = Cadres[(i * 3 + 5) % Cadres.Length]; cadres.Add((MCadre(c, d), MGuidon(d), MCasque(i % 2 == 0 ? c : d, i % 2 == 0 ? d : c))); }
			foreach (Coureur c in C.tous)
			{
				var v = new Vue { c = c };
				var m = cadres[c.moi ? 1 : c.couleur % cadres.Count];
				v.velo = Objet(c.moi ? "Mon velo" : "Velo", m.c, mat, racine, default);
				v.guidon = Objet("Guidon", m.g, mat, v.velo, Cadre.Potence);
				v.avant = Objet("Roue avant", roue, mat, v.guidon, Cadre.Avant - Cadre.Potence);
				v.arriere = Objet("Roue arriere", roue, mat, v.velo, Cadre.Arriere);
				v.pedalier = Objet("Pedalier", ped, mat, v.velo, Cadre.Pedalier);
				FicheCorps f = c.moi ? heros.corps : rue.personnes[c.corps % rue.personnes.Length].corps;
				v.S = f.Squelette(G);
				v.pose = new Cycliste(v.S, A.NextDouble());
				v.vu = new CorpsVisible("Cycliste", racine, G.parent.Length);
				v.vu.Habiller(f);
				v.casque = Objet("Casque", m.k, mat, v.vu.racine, default);
				v.retard = A.NextDouble() * 0.1;
				V.Add(v);
			}
		}
		void Public()
		{
			Gestes G = Gestes.Lire(rue.gestes.bytes);
			double[] fetes = { 30, 75, 130, 330, 520, 690, 1120, 1290, 1420, 1985, 2230, 2300 };
			// quelques poses figees, repetees : la foule coute peu
			var poses = new List<(Mesh m, Material M)>();
			for (int i = 0; i < rue.personnes.Length * 3; ++i)
			{
				FicheCorps f = rue.personnes[i % rue.personnes.Length].corps;
				var vu = new CorpsVisible("modele", racine, G.parent.Length);
				vu.Habiller(f);
				var b = new Bonhomme(f.Squelette(G)) { Appelle = i / rue.personnes.Length != 1, temps = i * 1.37 };
				for (int j = 0; j < 20 + i % 7 * 4; ++j) b.Bouger(0, 0.05);
				vu.Montrer(b.S);
				poses.Add((Garder(vu.Cuire(f.maille.name)), vu.Matiere));
				Destroy(vu.racine.gameObject);
				vu.Visible = false;
			}
			int animes = Application.isMobilePlatform ? 20 : 90, total = N(900);
			for (int i = 0; i < total; ++i)
			{
				bool fete = i < animes || A.NextDouble() < 0.68;
				double s = fete ? fetes[A.Next(fetes.Length)] - 25 + 50 * A.NextDouble() : 10 + 2330 * A.NextDouble();
				s = Math.Max(4, s);
				double c = A.Next(2) * 2 - 1, e = c * (PisteSable.Largeur(s) + 1.7 + (fete ? 4.5 : 3) * Math.Pow(A.NextDouble(), 1.5));
				V3 o = P.Point(s, e);
				if (o.y < 0.1 || Math.Abs(P.Point(s, e + 0.5).y - P.Point(s, e - 0.5).y) > 0.75) continue; // trop raide pour se tenir debout
				double cap = Math.Atan2(-c * Math.Cos(P.Cap(s)) - 0.4 * Math.Sin(P.Cap(s)), c * Math.Sin(P.Cap(s)) - 0.4 * Math.Cos(P.Cap(s))) + (A.NextDouble() - 0.5) * 0.6; // tourne vers la piste, un peu vers ceux qui arrivent
				Quaternion q = U(Q4.Axe(new V3(0, 1, 0), cap));
				if (i >= animes)
				{
					var (m, M) = poses[A.Next(poses.Count)];
					Transform t = Petit("Foule", m, M, o, 190);
					float h = (float)(0.95 + 0.09 * A.NextDouble());
					t.localScale = new Vector3(h, h, h);
					t.localRotation = q;
					continue;
				}
				FicheCorps f = rue.personnes[A.Next(rue.personnes.Length)].corps;
				var g = new Spectateur { vu = new CorpsVisible("Public", racine, G.parent.Length), b = new Bonhomme(f.Squelette(G)), ou = o, cap = cap };
				g.vu.Habiller(f);
				g.b.Appelle = A.NextDouble() < 0.7;
				g.b.temps = A.NextDouble() * 20;
				g.vu.racine.localPosition = Axes.Vers(o);
				g.vu.racine.localRotation = q;
				for (int j = 0; j < 20; ++j) g.b.Bouger(0, 0.05);
				g.vu.Montrer(g.b.S);
				gens.Add(g);
			}
		}

		// ---------- chaque image
		static double T(params KeyCode[] L) { foreach (KeyCode k in L) if (Input.GetKey(k)) return 1; return 0; }
		[NonSerialized] public Func<CourseSable, double> robot; // un robot conduit, pour les essais et les photos
		void Update()
		{
			if (!EnCours) return;
			double dt = Math.Min(Time.deltaTime, 0.05);
			if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.M) || C.moi.fini && paye && Input.GetKeyDown(KeyCode.E)) { Finir(); return; }
			if (Input.GetKeyDown(KeyCode.V)) vue = (vue + 1) % 3;
			float manche = Input.GetAxisRaw("Horizontal");
			C.volant = T(KeyCode.LeftArrow, KeyCode.Q, KeyCode.A) - T(KeyCode.RightArrow, KeyCode.D);
			if (C.volant == 0 && Mathf.Abs(manche) > 0.15f) C.volant = -manche;
			C.pedale = T(KeyCode.UpArrow, KeyCode.Z, KeyCode.W, KeyCode.JoystickButton0) > 0;
			C.frein = T(KeyCode.DownArrow, KeyCode.S, KeyCode.JoystickButton2) > 0;
			C.aero = T(KeyCode.LeftShift, KeyCode.RightShift, KeyCode.JoystickButton5) > 0;
			C.saut = T(KeyCode.Space, KeyCode.JoystickButton1) > 0;
			for (int i = 0; i < Input.touchCount; ++i) // telephone : a gauche le guidon ; a droite pedaler, et en bas preparer le saut
			{
				Vector2 p = Input.GetTouch(i).position;
				if (p.x < Screen.width * 0.5f) C.volant = Outils.Borne((0.25 - p.x / Screen.width) * 6, -1, 1);
				else if (p.y > Screen.height * 0.35f) C.pedale = true;
				else C.saut = true;
			}
			if (robot != null) { C.volant = robot(C); C.pedale = true; }
			C.Avancer(dt);
			if (C.moi.fini && !paye && C.temps > C.moi.temps + 1.2) { paye = true; carte.Gagner(C.Prix + (int)(C.points / 500) * 100); }
			foreach (Vue v in V) Montrer(v, dt);
			foreach (Spectateur g in gens)
			{
				double loin = (g.ou - P.Point(C.moi.s, C.moi.u)).Len();
				g.vu.Visible = loin < 190;
				if (loin > 45) continue;
				g.b.Bouger(0, dt);
				g.vu.Montrer(g.b.S);
			}
			Trier(dt);
			Poudre(dt);
			Camera(dt);
		}

		void Montrer(Vue v, double dt)
		{
			Coureur c = v.c;
			V3 o = P.Point(c.s, c.u);
			o.y = c.y;
			double cap = P.Cap(c.s) + c.a, loin = (o + Ici - Axes.Depuis(cam.transform.position)).Len();
			v.roule += c.v * dt / Cadre.Roue;
			// assiette : les deux roues au sol, ou l elan en l air
			V3 av = new V3(Math.Sin(cap), 0, Math.Cos(cap));
			double l = 0.58, tang;
			if (c.air) tang = Outils.Borne(Math.Atan2(c.vy, Math.Max(5, c.v)) * 0.55, -0.35, 0.45);
			else tang = Math.Atan2(P.Haut(c.s + l, c.u) - P.Haut(c.s - l, c.u), 2 * l);
			Q4 q = Q4.Axe(new V3(0, 1, 0), cap) * Q4.Axe(new V3(1, 0, 0), -tang) * Q4.Axe(new V3(0, 0, 1), -(c.penche + c.tangue));
			v.tient = v.pose0 ? Q4.Entre(v.tient, q, 1 - Math.Exp(-dt * (c.air ? 5 : 16))) : q;
			if (c.chute > 0)
			{
				if (v.mou == null)
				{
					v.ou = o; v.cap = cap;
					V3 vit = new V3(c.vit.x, 1.6, c.vit.z) * 0.9;
					v.mou = new CorpsMou(v.S, o + new V3(0, 0.05, 0), cap, vit, av.Cross(new V3(0, 1, 0)) * -3.5, A.NextDouble()) { attente = 9 };
					v.chute = new Bonhomme(v.S);
					v.couche = 0;
					v.velo.localPosition = Axes.Vers(o);
				}
				v.couche += dt;
				V3 b = Axes.Depuis(v.velo.localPosition) + c.vit * (dt * 0.9);
				b.y = o.y + 0.10 * Outils.Doux(0, 0.4, v.couche) + 0.5 * Math.Max(0, Math.Sin(v.couche * 5)) * Math.Exp(-v.couche * 3);
				v.velo.localPosition = Axes.Vers(b);
				v.velo.localRotation = U(Q4.Axe(new V3(0, 1, 0), cap + 1.4 * v.couche * Math.Exp(-v.couche * 0.8)) * Q4.Axe(new V3(1, 0, 0), -tang) * Q4.Axe(new V3(0, 0, 1), -1.45 * Outils.Doux(0, 0.35, v.couche)));
				v.mou.sol = P.Haut(c.s, c.u);
				v.mou.Avancer(dt);
				v.mou.Ecrire(v.chute.pose, v.cap, out V3 pos);
				v.S.Monde(v.chute.pose);
				v.vu.racine.localPosition = Axes.Vers(pos);
				v.vu.racine.localRotation = U(Q4.Axe(new V3(0, 1, 0), v.cap));
				v.vu.Montrer(v.S);
				Casque(v);
				return;
			}
			V3 vers_ = P.Point(C.moi.s, C.moi.u) + new V3(0, 0.9, 0) - camP, lui = o + new V3(0, 0.9, 0) - camP; // entre la camera et moi
			double lg = vers_.Len(), long_ = lui.Dot(vers_.Norm()), dec = (lui - vers_.Norm() * long_).Len();
			bool cache = !c.moi && (lui.Len() < (v.cache ? 2.0 : 1.7) || long_ > 0 && long_ < lg - 0.2 && dec < (v.cache ? 1.25 : 1.0)) || c.moi && vue == 2;
			if (cache != v.cache) { v.cache = cache; v.vu.Visible = !cache; foreach (MeshRenderer m in v.velo.GetComponentsInChildren<MeshRenderer>(true)) m.enabled = !cache || c.moi; v.casque.gameObject.GetComponent<MeshRenderer>().enabled = !cache; }
			v.mou = null;
			v.velo.localPosition = v.vu.racine.localPosition = Axes.Vers(o);
			v.velo.localRotation = v.vu.racine.localRotation = U(v.tient);
			double br = c.braque * 0.35 * Outils.Borne(8 / Math.Max(4, c.v), 0.2, 1) - c.danse * Math.Sin(c.phase) * 0.03;
			v.guidon.localRotation = U(Q4.Axe(new V3(0, 1, 0), br));
			v.avant.localRotation = v.arriere.localRotation = U(Q4.Axe(new V3(1, 0, 0), v.roule % (2 * Math.PI)));
			v.pedalier.localRotation = U(Q4.Axe(new V3(1, 0, 0), c.phase));
			v.retard -= dt;
			if (c.moi || loin < 22 || v.retard < 0) // les coureurs loin bougent moins souvent
			{
				v.pose.Poser(c, c.moi || loin < 22 ? dt : dt + 0.08, P.Courbe(c.s + 14) * 20);
				v.retard = loin < 50 ? 0.033 : 0.12;
				v.vu.Montrer(v.S);
				Casque(v);
			}
			v.pose0 = true;
			Emettre(v, o, av, dt, loin);
		}
		void Casque(Vue v) { v.casque.localPosition = Axes.Vers(v.S.P[v.S.G.os["Head"]] + TeteQ(v) * new V3(0, 0.075, 0.018)); v.casque.localRotation = U(TeteQ(v)); }
		readonly Dictionary<Squelette, Q4> droits = new Dictionary<Squelette, Q4>();
		Q4 TeteQ(Vue v) // l os de la tete n est pas droit au repos : on retire son angle debout
		{
			if (!droits.TryGetValue(v.S, out Q4 d))
			{
				var p = new Pose(v.S.place.Length);
				var R = (Q4[])v.S.R.Clone(); var Q = (V3[])v.S.P.Clone();
				v.S.G[v.S.sexe + "debout"].Prendre(0, p);
				v.S.Monde(p);
				int t = v.S.G.os["Head"];
				d = v.S.R[t].Inv();
				Array.Copy(R, v.S.R, R.Length); Array.Copy(Q, v.S.P, Q.Length);
				droits[v.S] = d;
			}
			return v.S.R[v.S.G.os["Head"]] * d;
		}

		void Emettre(Vue v, V3 o, V3 av, double dt, double loin)
		{
			Coureur c = v.c;
			if (c.air || loin > 55) { v.trace = default; return; }
			V3 ar = o - av * 0.5;
			double hors = Outils.Doux(-1, 3, Math.Abs(c.u) - PisteSable.Largeur(c.s)), force = Outils.Borne((c.v - 4) / 14, 0, 1) * (0.5 + 0.9 * hors + 0.8 * Math.Abs(c.penche)) + (c.derape ? 0.8 : 0) + c.comprime * 3;
			if (A.NextDouble() < dt * 34 * force && grains.Count < (Application.isMobilePlatform ? 160 : 700))
			{
				V3 g = av.Cross(new V3(0, 1, 0));
				grains.Add(new Grain { p = ar + new V3(0, 0.06, 0), v = av * (c.v * 0.22) + g * ((A.NextDouble() - 0.5) * 1.6) + new V3(0, 0.5 + 1.5 * A.NextDouble() * force, 0), vie = 0.7 + 0.9 * A.NextDouble(), taille = 0.14 + 0.20 * A.NextDouble(), clair = (float)(0.85 + 0.3 * A.NextDouble()) });
			}
			// la trace du pneu
			if (v.trace.Len() < 1e-9) { v.trace = ar; return; }
			V3 d = ar - v.trace;
			if (d.Len() < 0.45) return;
			if (d.Len() < 2.5)
			{
				V3 w = d.Cross(new V3(0, 1, 0)).Norm() * (0.030 + 0.02 * hors + (c.derape ? 0.02 : 0)), h = new V3(0, 0.035, 0);
				int i = tN++ % NbTraces * 4;
				tV[i] = Axes.Vers(v.trace - w + h); tV[i + 1] = Axes.Vers(v.trace + w + h); tV[i + 2] = Axes.Vers(ar + w + h); tV[i + 3] = Axes.Vers(ar - w + h);
				for (int k = 0; k < 4; ++k) tC[i + k] = new Color(0.33f, 0.225f, 0.125f, 0.42f);
				tSale = true;
			}
			v.trace = ar;
		}
		readonly List<Vector3> gV = new List<Vector3>(), gN = new List<Vector3>();
		readonly List<Color> gC = new List<Color>();
		readonly List<Vector2> gU = new List<Vector2>();
		readonly List<int> gI = new List<int>();
		Vector3[] tN3; Vector2[] tU; int[] tI;
		void Poudre(double dt)
		{
			Vector3 dr = cam.transform.rotation * new Vector3(1, 0, 0), ha = cam.transform.rotation * Vector3.up;
			gV.Clear(); gN.Clear(); gC.Clear(); gU.Clear(); gI.Clear();
			for (int i = grains.Count - 1; i >= 0; --i)
			{
				Grain g = grains[i];
				g.age += dt;
				if (g.age > g.vie) { grains[i] = grains[grains.Count - 1]; grains.RemoveAt(grains.Count - 1); continue; }
				g.v = g.v * Math.Exp(-dt * 2.2) + new V3(0.9, 0.15, -0.5) * dt; // le vent l emporte
				g.p += g.v * dt;
				grains[i] = g;
				double k = g.age / g.vie, t = g.taille * (1 + 3.2 * k);
				Vector3 p = Axes.Vers(g.p), x = dr * (float)t, y = ha * (float)t;
				var c = new Color(0.68f * g.clair, 0.52f * g.clair, 0.335f * g.clair, (float)(0.34 * Outils.Doux(0, 0.10, k) * (1 - k) * (1 - k)));
				int o = gV.Count;
				gV.Add(p - x - y); gV.Add(p + x - y); gV.Add(p + x + y); gV.Add(p - x + y);
				for (int j = 0; j < 4; ++j) { gN.Add(Vector3.up); gC.Add(c); }
				gU.Add(new Vector2(0, 0)); gU.Add(new Vector2(1, 0)); gU.Add(new Vector2(1, 1)); gU.Add(new Vector2(0, 1));
				gI.Add(o); gI.Add(o + 1); gI.Add(o + 2); gI.Add(o); gI.Add(o + 2); gI.Add(o + 3);
			}
			mPoudre.Clear();
			mPoudre.SetVertices(gV); mPoudre.SetNormals(gN); mPoudre.SetColors(gC); mPoudre.SetUVs(0, gU); mPoudre.SetTriangles(gI, 0);
			mPoudre.bounds = new Bounds(Vector3.zero, Vector3.one * 9000);
			if (!tSale) return;
			tSale = false;
			if (tI == null)
			{
				tI = new int[NbTraces * 6]; tU = new Vector2[NbTraces * 4]; tN3 = new Vector3[NbTraces * 4];
				for (int i = 0; i < NbTraces; ++i)
				{
					int a = i * 4, b = i * 6;
					tI[b] = a; tI[b + 1] = a + 1; tI[b + 2] = a + 2; tI[b + 3] = a; tI[b + 4] = a + 2; tI[b + 5] = a + 3;
					for (int k = 0; k < 4; ++k) { tU[a + k] = new Vector2(k == 0 || k == 3 ? 0 : 1, 0.5f); tN3[a + k] = Vector3.up; }
				}
			}
			mTrace.Clear();
			mTrace.SetVertices(tV); mTrace.SetNormals(tN3); mTrace.SetColors(tC); mTrace.SetUVs(0, tU); mTrace.SetTriangles(tI, 0);
			mTrace.bounds = new Bounds(Vector3.zero, Vector3.one * 9000);
		}

		void Camera(double dt)
		{
			Coureur c = C.moi;
			V3 o = P.Point(c.s, c.u);
			o.y = c.y;
			double cap = P.Cap(c.s) + c.a * 0.7, loin = vue == 0 ? 3.15 : vue == 1 ? 4.9 : 0;
			V3 av = new V3(Math.Sin(cap), 0, Math.Cos(cap));
			double k = 1 - Math.Exp(-dt * 9);
			secoue = Mathf.Max(secoue * Mathf.Exp(-(float)dt * 6), (float)(c.comprime * 0.25));
			V3 but, vers;
			if (vue == 2)
			{
				but = o + new V3(0, 1.62, 0) + av * 0.25;
				vers = P.Point(c.s + 12, c.u * 0.7) + new V3(0, 1.1, 0);
				camP = but;
			}
			else
			{
				double t = temps0 += dt;
				if (C.temps < 0) { double a = cap + 2.4 * Math.Max(0, -C.temps - 0.6) / 2.6; av = new V3(Math.Sin(a), 0, Math.Cos(a)); } // elle tourne autour de lui avant le depart
				but = o - av * loin + new V3(0, 1.35 + loin * 0.16, 0) + av.Cross(new V3(0, 1, 0)) * (0.35 * c.penche);
				double sol = P.Haut(c.s - loin, c.u) + 0.55;
				but.y = Math.Max(but.y, sol);
				V3 e = but - camP;
				camP += new V3(e.x, 0, e.z) * (1 - Math.Exp(-dt * 16)) + new V3(0, e.y * k, 0);
				vers = o + new V3(Math.Sin(cap), 0, Math.Cos(cap)) * 5 + new V3(0, 0.75 + (P.Haut(Math.Min(c.s + 9, 2390), c.u * 0.8) - o.y) * 0.35, 0);
				if (C.temps < 0) vers = o + new V3(0, 0.95, 0) + av * 1.5;
				camP += new V3(Math.Sin(t * 31), Math.Sin(t * 43), 0) * (secoue * 0.12 + 0.0016 * Math.Max(0, c.v - 15));
			}
			cam.transform.position = Axes.Vers(Ici + camP);
			cam.transform.rotation = Quaternion.LookRotation(Axes.Vers(vers - camP), Axes.Vers(Outils.Tourner(new V3(0, 1, 0), av, -c.penche * 0.28)));
			ciel.localPosition = Axes.Vers(new V3(camP.x, camP.y * 0.8, camP.z)); // le ciel suit
			champ = Mathf.Lerp(champ, 60 + 20 * Mathf.Clamp01((float)(c.v / 27)), (float)k * 0.4f);
			cam.fieldOfView = champ;
		}
		double temps0;
		Transform ciel;

		// ---------- ce qu on lit
		void Ecrire(Rect r, string t, int taille, TextAnchor a, Color c)
		{
			s.fontSize = Mathf.RoundToInt(taille * u);
			s.alignment = a;
			s.normal.textColor = new Color(0, 0, 0, 0.6f * c.a);
			GUI.Label(new Rect(r.x + 2 * u, r.y + 2 * u, r.width, r.height), t, s);
			s.normal.textColor = c;
			GUI.Label(r, t, s);
		}
		void Plat(Rect r, Color c) { Color o = GUI.color; GUI.color = c; GUI.DrawTexture(r, uni); GUI.color = o; }
		static string Chrono(double t) { t = Math.Max(0, t); return (int)(t / 60) + ":" + ((int)(t % 60)).ToString("00") + "," + ((int)(t * 10 % 10)); }
		void OnGUI()
		{
			if (!EnCours) return;
			float L = Screen.width, H = Screen.height;
			bool tel = Application.isMobilePlatform;
			u = tel ? Mathf.Clamp(H / 760f, 0.8f, 2.4f) : Mathf.Clamp(H / 1080f, 0.6f, 2.4f);
			if (s == null) { s = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Overflow }; uni = new Texture2D(1, 1, TextureFormat.RGBA32, false); uni.SetPixels32(new[] { new Color32(255, 255, 255, 255) }); uni.Apply(false); }
			float b = 42 * u;
			Color encre = new Color(0.05f, 0.045f, 0.04f, 0.86f), ocre = new Color(0.93f, 0.66f, 0.16f, 1), blanc = new Color(1, 0.98f, 0.94f, 1), brun = new Color(0.08f, 0.06f, 0.04f, 1);
			Coureur m = C.moi;
			// rang, temps, vitesse
			var r = new Rect(b, H - b - 62 * u, 470 * u, 62 * u);
			Plat(r, encre);
			Plat(new Rect(r.x, r.y, 168 * u, r.height), ocre);
			s.fontSize = Mathf.RoundToInt(40 * u); s.alignment = TextAnchor.MiddleLeft; s.normal.textColor = brun;
			GUI.Label(new Rect(r.x + 16 * u, r.y, 90 * u, r.height), C.rang + (C.rang == 1 ? "er" : "e"), s);
			s.fontSize = Mathf.RoundToInt(21 * u);
			GUI.Label(new Rect(r.x + 106 * u, r.y + 6 * u, 60 * u, r.height), "/ " + C.tous.Count, s);
			Ecrire(new Rect(r.x + 184 * u, r.y, 140 * u, r.height), Chrono(m.fini ? m.temps : C.temps), 34, TextAnchor.MiddleLeft, blanc);
			Ecrire(new Rect(r.x + 318 * u, r.y, 138 * u, r.height), Math.Round(m.v * 3.6) + " km/h", 30, TextAnchor.MiddleRight, blanc);
			// le profil de la descente et ma place dessus
			var q = new Rect(L - b - 330 * u, H - b - 84 * u, 330 * u, 84 * u);
			Plat(q, encre);
			const int n = 66;
			float cw = (q.width - 16 * u) / n;
			for (int i = 0; i < n; ++i)
			{
				double x = (i + 0.5) / n * PisteSable.Arrivee;
				float h = (float)(P.Haut(x, 0) / 142) * (q.height - 22 * u) + 4 * u;
				Plat(new Rect(q.x + 8 * u + i * cw, q.y + q.height - 6 * u - h, cw + 0.6f, h), x < m.s ? ocre : new Color(0.62f, 0.55f, 0.45f, 0.85f));
			}
			float px = q.x + 8 * u + (float)Math.Min(1, m.s / PisteSable.Arrivee) * (q.width - 16 * u);
			Plat(new Rect(px - 2 * u, q.y + 5 * u, 4 * u, q.height - 10 * u), blanc);
			Ecrire(new Rect(q.x, q.y - 40 * u, q.width, 36 * u), PisteSable.Zone(m.s), 25, TextAnchor.MiddleRight, blanc);
			// points
			Ecrire(new Rect(L - b - 400 * u, b, 400 * u, 46 * u), Travail.Francs(C.points).Replace(" F", "") + (C.Mult > 1 ? "  x" + C.Mult : ""), 36, TextAnchor.MiddleRight, blanc);
			if (C.messageReste > 0) Ecrire(new Rect(0, H * 0.20f, L, 60 * u), C.message, 44, TextAnchor.MiddleCenter, ocre);
			if (C.temps < 0) Ecrire(new Rect(0, H * 0.28f, L, 130 * u), Math.Ceiling(-C.temps).ToString("0"), 110, TextAnchor.MiddleCenter, blanc);
			if (C.temps < 9 && !tel) Ecrire(new Rect(0, H - b - 130 * u, L, 40 * u), "Pédaler : Z ou haut     Tourner : Q D     Se coucher : Maj     Sauter : tenir puis lâcher Espace     Freiner : S     Vue : V     Quitter : M", 22, TextAnchor.MiddleCenter, blanc);
			if (m.fini && paye)
			{
				var f = new Rect(L / 2 - 300 * u, H * 0.34f, 600 * u, 270 * u);
				Plat(f, encre);
				Ecrire(new Rect(f.x, f.y + 20 * u, f.width, 60 * u), C.rang == 1 ? "Tu as gagné !" : "Tu finis " + C.rang + "e sur " + C.tous.Count, 46, TextAnchor.MiddleCenter, ocre);
				Ecrire(new Rect(f.x, f.y + 90 * u, f.width, 40 * u), "Temps " + Chrono(m.temps) + "     Plus long saut " + Math.Round(C.record) + " m", 27, TextAnchor.MiddleCenter, blanc);
				Ecrire(new Rect(f.x, f.y + 132 * u, f.width, 40 * u), "Gain : " + Travail.Francs(C.Prix + (int)(C.points / 500) * 100), 27, TextAnchor.MiddleCenter, blanc);
				if (GUI.Button(new Rect(f.x + 170 * u, f.y + 192 * u, 260 * u, 54 * u), tel ? "Retour en ville" : "Retour en ville (E)")) Finir();
			}
			else if (tel && GUI.Button(new Rect(b, b, 120 * u, 48 * u), "Quitter")) Finir();
		}
	}
}
