// Montre la circulation et les passants calcules par Circulation.cs.
using System;
using System.Collections.Generic;
using System.Linq;
using Sahel;
using UnityEngine;

namespace SahelRush
{
	public class RueVivante : MonoBehaviour
	{
		[Serializable] public class FicheAuto { public Mesh maille; public Material[] matieres; public Modele modele; public bool peinte; public FicheVehicule ouvrable; }
		[Serializable] public class Personne { public Mesh[] poses; public Material matiere; public float pas; public FicheCorps corps; } // 24 poses de marche, puis debout

		public TextAsset trajets; // vie_i_j.json
		public FicheAuto[] autos;
		public Personne[] personnes;
		public Color[] teintes;
		public Voiture joueur;
		public Joueur heros;
		public TextAsset gestes;
		public Vector4[] sieges; // x, y, z, angle du banc, repere du jeu
		public int nombreAnimes = 24; // les plus proches bougent avec un vrai squelette
		public int nombreAutos = 28, nombrePassants = 90;
		const double HautTrottoir = 0.152;

		public Rue Vie { get; private set; }
		Transform[] caisses, corps;
		MeshRenderer[] peaux;
		double[] allure;
		bool[] freine;
		float[] tient;
		MeshFilter[] mailles;
		int[] vues;
		class Anime { public CorpsVisible vu; public Bonhomme b; public int passant = -1; }
		Anime[] animes;
		int[] deja; // passant -> anime, -1 sinon
		Gestes G;

		void Start()
		{
			if (Application.isMobilePlatform) { nombreAutos = 16; nombrePassants = 40; nombreAnimes = 10; }
			Vie = new Rue { plan = Plan.Lire(Json.Lire(trajets.text)) };
			foreach (FicheAuto a in autos) Vie.modeles.Add(a.modele);
			foreach (Personne p in personnes) Vie.pas.Add(p.pas);
			Vie.joueur = joueur.Place();
			foreach (Vector4 s in sieges) // il regarde le trottoir
			{
				var p = new P2(s.x, s.z);
				P2 f = new P2(Math.Sin(s.w), Math.Cos(s.w)), vers = f;
				double pres = 1e9;
				foreach (Trace t in Vie.plan.trottoirs)
					for (double d = 0; d < t.Longueur; d += 2) { P2 q = t.A(d); if ((q - p).Len() < pres) { pres = (q - p).Len(); vers = q - p; } }
				if (f.Dot(vers) < 0) f *= -1;
				foreach (double k in new[] { -0.42, 0.42 }) Vie.sieges.Add(new Siege { pos = p + f.Cote() * k, cap = Math.Atan2(f.x, f.z), y = s.y });
			}
			Vie.Demarrer(nombreAutos, nombrePassants);
			caisses = new Transform[Vie.autos.Count];
			peaux = new MeshRenderer[caisses.Length];
			allure = new double[caisses.Length];
			freine = new bool[caisses.Length];
			tient = new float[caisses.Length];
			for (int i = 0; i < caisses.Length; ++i)
			{
				Auto a = Vie.autos[i];
				FicheAuto f = autos[a.modele];
				MeshRenderer r = Objet("Auto " + i, f.maille, f.matieres, out _);
				var b = new MaterialPropertyBlock();
				b.SetVector("_Teinte", f.peinte ? Color.white : teintes[a.teinte % teintes.Length]); // deja lineaire
				r.SetPropertyBlock(b);
				caisses[i] = r.transform;
				peaux[i] = r;
			}
			corps = new Transform[Vie.gens.Count];
			mailles = new MeshFilter[corps.Length];
			vues = new int[corps.Length];
			for (int i = 0; i < corps.Length; ++i)
			{
				Personne p = personnes[Vie.gens[i].qui];
				corps[i] = Objet("Passant " + i, p.poses[24], new[] { p.matiere }, out mailles[i]).transform;
				vues[i] = 24;
			}
			G = Gestes.Lire(gestes.bytes);
			deja = new int[corps.Length];
			for (int i = 0; i < deja.Length; ++i) deja[i] = -1;
			animes = new Anime[Math.Min(nombreAnimes, corps.Length)];
			for (int i = 0; i < animes.Length; ++i) { animes[i] = new Anime { vu = new CorpsVisible("Anime " + i, transform, G.parent.Length) }; animes[i].vu.Visible = false; }
			Montrer();
		}

		void Garees(bool aussiLaMienne)
		{
			Vie.garees.Clear();
			if (aussiLaMienne) Vie.garees.Add(joueur.Place());
			foreach (Vehicule v in laissees) Vie.garees.Add(v.Place());
		}

		MeshRenderer Objet(string nom, Mesh m, Material[] M, out MeshFilter f)
		{
			var g = new GameObject(nom);
			g.transform.SetParent(transform, false);
			f = g.AddComponent<MeshFilter>();
			f.sharedMesh = m;
			var r = g.AddComponent<MeshRenderer>();
			r.sharedMaterials = M;
			return r;
		}

		void Update()
		{
			double dt = Math.Min(Time.deltaTime, 0.05);
			if (heros && heros.APied)
			{
				Garees(true);
				Freins((float)dt);
				Vie.Avancer(dt, heros.Place(), heros.VitesseSol());
				Montrer();
				return;
			}
			Garees(false);
			Freins((float)dt);
			Vie.Avancer(dt, joueur.Place(), joueur.VitesseSol());
			int i = Vie.Touche(joueur.Place(), out P2 n, out double trop);
			if (i >= 0)
			{
				Auto a = Vie.autos[i];
				double force = (a.av * a.v - joueur.VitesseSol()).Dot(n);
				joueur.Choc(n, trop);
				Vie.Percuter(i, n, Math.Max(0.0, force));
			}
			Montrer();
		}

		void Freins(float dt) // les feux stop des voitures de la rue
		{
			for (int i = 0; i < caisses.Length; ++i)
			{
				Auto a = Vie.autos[i];
				bool f = a.file >= 0 && (a.v < 0.3 || a.v < allure[i] - 1.2 * dt);
				allure[i] = a.v;
				tient[i] = f ? 0.25f : tient[i] - dt; // pas de clignotement
				f = tient[i] > 0;
				if (f == freine[i]) continue;
				freine[i] = f;
				FicheAuto q = autos[a.modele];
				var b = new MaterialPropertyBlock();
				b.SetVector("_Teinte", q.peinte ? Color.white : teintes[a.teinte % teintes.Length]);
				b.SetVector("_Feux", new Vector4(f ? 1 : 0, 0, (float)q.modele.l, (float)q.modele.w));
				peaux[i].SetPropertyBlock(b);
			}
		}

		// ---------- le joueur prend une voiture de la rue
		public readonly List<Vehicule> laissees = new List<Vehicule>();
		public int Proche(P2 p, double portee) // voiture qu on peut ouvrir, presque arretee
		{
			int R = -1;
			for (int i = 0; i < Vie.autos.Count; ++i)
			{
				Auto a = Vie.autos[i];
				if (a.file < 0 || a.v > 4 || !autos[a.modele].ouvrable.Ouvrable) continue;
				P2 d = p - a.pos;
				Modele M = Vie.modeles[a.modele];
				double x = Math.Abs(d.Dot(a.av.Cote())) - M.w, z = Math.Abs(d.Dot(a.av)) - M.l, l = Math.Max(x, z);
				if (l < portee) { portee = l; R = i; }
			}
			return R;
		}
		// un passant anime tout pres quitte la foule : il se bat ou il fuit
		public bool Bagarre(V3 p, double portee, out Bonhomme b, out FicheCorps f, out V3 pos, out double cap)
		{
			b = null; f = null; pos = default; cap = 0;
			int R = -1;
			for (int i = 0; i < corps.Length; ++i)
			{
				Passant g = Vie.gens[i];
				if (deja[i] < 0 || g.assis || g.reserve || g.chemin < 0) continue;
				double l = (g.pos - new P2(p.x, p.z)).Len();
				if (l < portee) { portee = l; R = i; }
			}
			if (R < 0) return false;
			Passant q = Vie.gens[R];
			Anime a = animes[deja[R]];
			b = a.b;
			f = personnes[q.qui].corps;
			pos = new V3(q.pos.x, Vie.plan.Haut(q.pos.x, q.pos.z) + HautTrottoir, q.pos.z);
			cap = q.cap;
			a.vu.Visible = false;
			a.passant = -1;
			deja[R] = -1;
			q.chemin = -1;
			if (q.ami != null) { q.ami.ami = null; q.second = q.ami.second = false; q.ami.geste = "debout"; q.ami = null; }
			return true;
		}
		public void Repere(int i, out V3 pos, out V3 avant)
		{
			Transform t = caisses[i];
			pos = Axes.Depuis(t.position);
			avant = Axes.Depuis(t.rotation * Vector3.back);
		}
		public Vehicule Sortir(int i) // la voiture de la rue devient celle du joueur
		{
			Auto a = Vie.autos[i];
			FicheAuto f = autos[a.modele];
			Vehicule v = Vehicule.Creer(f.ouvrable, teintes[a.teinte % teintes.Length], f.peinte);
			Vie.Prise(i);
			return v;
		}

		void Montrer()
		{
			Plan P = Vie.plan;
			double H(P2 q) => P.Haut(q.x, q.z);
			for (int i = 0; i < caisses.Length; ++i)
			{
				Auto a = Vie.autos[i];
				if (a.file < 0) { caisses[i].position = new Vector3(0, -1000, 0); continue; } // sans trajet : sous la carte
				// les quatre roues suivent la pente
				Modele M = Vie.modeles[a.modele];
				P2 l = a.av * (M.l * 0.6), w = a.av.Cote() * (M.w * 0.8);
				double av = H(a.pos + l), ar = H(a.pos - l), co = H(a.pos + w), op = H(a.pos - w);
				V3 avant = new V3(l.x * 2, av - ar, l.z * 2), haut = avant.Cross(new V3(w.x * 2, co - op, w.z * 2));
				if (haut.y < 0) haut *= -1;
				caisses[i].SetPositionAndRotation(Axes.Vers(new V3(a.pos.x, (av + ar) * 0.5, a.pos.z)), Axes.Rotation(avant, haut));
			}
			for (int i = 0; i < corps.Length; ++i)
			{
				Passant g = Vie.gens[i];
				double loin = g.chemin < 0 ? 1e9 : (g.pos - Vie.joueur.c).Len();
				if (g.reserve && loin < 48 && deja[i] < 0 && !animes.Any(a => a.passant < 0)) Ceder(); // le client passe toujours devant
				if (deja[i] >= 0 && loin > 48) { animes[deja[i]].vu.Visible = false; animes[deja[i]].passant = -1; deja[i] = -1; }
				if (deja[i] < 0 && loin < (g.assis ? 48 : 42)) Animer(i, g);
				if (deja[i] >= 0) { corps[i].position = new Vector3(0, -1000, 0); Bouger(animes[deja[i]], g); continue; }
				if (g.chemin < 0 || g.assis) { corps[i].position = new Vector3(0, -1000, 0); continue; } // assis : visible des qu il est anime
				int pose = g.pose < 0 ? 24 : Math.Min((int)(g.pose * 24), 23);
				if (pose != vues[i]) { vues[i] = pose; mailles[i].sharedMesh = personnes[g.qui].poses[pose]; }
				corps[i].SetPositionAndRotation(Axes.Vers(new V3(g.pos.x, H(g.pos) + HautTrottoir, g.pos.z)), Axes.Rotation(new V3(Math.Sin(g.cap), 0, Math.Cos(g.cap)), new V3(0, 1, 0)));
				corps[i].localScale = Vector3.one * (float)g.taille;
			}
		}

		void Ceder() // le passant anime le plus loin rend son squelette
		{
			Anime a = animes.Where(x => !Vie.gens[x.passant].reserve).OrderByDescending(x => (Vie.gens[x.passant].pos - Vie.joueur.c).Len()).FirstOrDefault();
			if (a == null) return;
			a.vu.Visible = false;
			deja[a.passant] = -1;
			a.passant = -1;
		}

		void Animer(int i, Passant g)
		{
			int k = Array.FindIndex(animes, a => a.passant < 0);
			if (k < 0) return;
			FicheCorps f = personnes[g.qui].corps;
			deja[i] = k;
			animes[k].passant = i;
			animes[k].b = new Bonhomme(f.Squelette(G)) { phase = g.phase, temps = i * 1.7 };
			animes[k].vu.Habiller(f);
			animes[k].vu.Visible = true;
			animes[k].vu.racine.localScale = Vector3.one * (float)g.taille;
		}

		void Bouger(Anime a, Passant g)
		{
			double dt = Math.Min(Time.deltaTime, 0.05);
			a.b.Appelle = g.appelle && g.vite < 0.4;
			if (g.assis) a.b.Jouer("assis", dt);
			else if ((g.allure == 0 || g.reserve) && g.vite < 0.15) a.b.Jouer(g.geste, dt);
			else a.b.Bouger(dt, g.vite / g.taille);
			double y = g.assis ? g.haut : Vie.plan.Haut(g.pos.x, g.pos.z) + HautTrottoir;
			if (!g.assis) a.b.PoserPieds((x, z) => Axes.SolSous(x, y, z), new V3(g.pos.x, y, g.pos.z), g.cap, dt);
			a.vu.Montrer(a.b.S);
			a.vu.racine.SetPositionAndRotation(Axes.Vers(new V3(g.pos.x, y, g.pos.z)), Axes.Rotation(new V3(Math.Sin(g.cap), 0, Math.Cos(g.cap)), new V3(0, 1, 0)));
		}
	}
}
