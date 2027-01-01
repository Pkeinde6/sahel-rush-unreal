// La vie de la rue, portee de Circulation.h : voitures qui roulent a droite, passants sur les trottoirs.
// Aucun lien avec Unity : se teste seule (essais/essayer.bat). Repere du jeu : metres, x et z au sol, y vers le haut.
using System;
using System.Collections.Generic;

namespace Sahel
{
	public struct P2
	{
		public double x, z;
		public P2(double x, double z) { this.x = x; this.z = z; }
		public static P2 operator +(P2 a, P2 b) => new P2(a.x + b.x, a.z + b.z);
		public static P2 operator -(P2 a, P2 b) => new P2(a.x - b.x, a.z - b.z);
		public static P2 operator *(P2 a, double k) => new P2(a.x * k, a.z * k);
		public double Dot(P2 o) => x * o.x + z * o.z;
		public double Len() => Math.Sqrt(x * x + z * z);
		public P2 Norm() { double l = Len(); return l > 1e-9 ? new P2(x / l, z / l) : new P2(0, 1); }
		public P2 Cote() => new P2(-z, x);
	}

	public struct Boite // rectangle : centre, avant, demi longueur, demi largeur
	{
		public P2 c, av;
		public double l, w;
		public Boite(P2 c, P2 av, double l, double w) { this.c = c; this.av = av; this.l = l; this.w = w; }

		// Sort a de b par le plus court chemin. Rend l enfoncement (0 : pas de contact) ; n va de b vers a.
		public static double Contact(in Boite a, in Boite b, out P2 n)
		{
			n = default;
			P2 d = a.c - b.c;
			double pire = 1e9;
			for (int i = 0; i < 4; ++i)
			{
				P2 e = i == 0 ? a.av : i == 1 ? a.av.Cote() : i == 2 ? b.av : b.av.Cote();
				double ra = a.l * Math.Abs(a.av.Dot(e)) + a.w * Math.Abs(a.av.Cote().Dot(e));
				double rb = b.l * Math.Abs(b.av.Dot(e)) + b.w * Math.Abs(b.av.Cote().Dot(e));
				double s = d.Dot(e), t = ra + rb - Math.Abs(s);
				if (t <= 0) return 0;
				if (t < pire) { pire = t; n = s < 0 ? e * -1 : e; }
			}
			return pire;
		}
	}

	public class Trace // une ligne brisee, avec la distance parcourue a chaque point
	{
		public readonly List<P2> p = new List<P2>();
		readonly List<double> s = new List<double>();
		public void Ajouter(P2 q)
		{
			if (p.Count > 0 && (q - p[p.Count - 1]).Len() < 0.05) return;
			s.Add(p.Count == 0 ? 0 : s[s.Count - 1] + (q - p[p.Count - 1]).Len());
			p.Add(q);
		}
		public void Copier(Trace o) { p.Clear(); s.Clear(); p.AddRange(o.p); s.AddRange(o.s); }
		public double Longueur => s.Count == 0 ? 0 : s[s.Count - 1];
		public P2 A(double d) => A(d, out _);
		public P2 A(double d, out P2 av)
		{
			if (p.Count < 2) { av = new P2(0, 1); return p.Count == 0 ? default : p[0]; }
			int i = 0, f = s.Count; // premier point plus loin que d
			while (i < f) { int m = (i + f) / 2; if (s[m] <= d) i = m + 1; else f = m; }
			i = Math.Max(1, Math.Min(i, p.Count - 1));
			P2 v = p[i] - p[i - 1];
			av = v.Norm();
			return p[i - 1] + v * Outils.Borne((d - s[i - 1]) / (s[i] - s[i - 1]), 0, 1);
		}
	}

	public class Plan
	{
		public double x0, z0, pas = 3;
		public int nx;
		public float[] relief = new float[0];
		public class File { public int a, b; public Trace t = new Trace(); }
		public readonly List<File> files = new List<File>();
		public readonly List<Trace> trottoirs = new List<Trace>();
		public List<int>[] sorties; // carrefour -> files qui en partent
		public int[] branches;      // carrefour -> nombre de files qui le touchent

		// memes triangles que le sol exporte
		public double Haut(double x, double z)
		{
			if (nx < 2 || relief.Length < nx * nx) return 0;
			double u = Outils.Borne((x - x0) / pas, 0.0, nx - 1.001), v = Outils.Borne((z - z0) / pas, 0.0, nx - 1.001);
			int i = (int)u, j = (int)v;
			double s = u - i, t = v - j, a = relief[j * nx + i], b = relief[j * nx + i + 1], c = relief[(j + 1) * nx + i], d = relief[(j + 1) * nx + i + 1];
			return s + t <= 1 ? a + (b - a) * s + (c - a) * t : d + (c - d) * (1 - s) + (b - d) * (1 - t);
		}

		// J : le contenu de vie_i_j.json, lu par Json.Lire
		public static Plan Lire(Dictionary<string, object> J)
		{
			double[] coin = Json.Nombres(J["coin"]), r = Json.Nombres(J["relief"]), f = Json.Nombres(J["files"]), ff = Json.Nombres(J["fins_files"]);
			double[] b = Json.Nombres(J["bouts"]), t = Json.Nombres(J["trottoirs"]), ft = Json.Nombres(J["fins_trottoirs"]);
			var P = new Plan { x0 = coin[0], z0 = coin[1], pas = (double)J["pas"], nx = (int)(double)J["nx"], relief = Array.ConvertAll(r, x => (float)x) };
			int k = 0, carrefours = 0;
			for (int i = 0; i < ff.Length; ++i)
			{
				var F = new File { a = (int)b[i * 2], b = (int)b[i * 2 + 1] };
				carrefours = Math.Max(carrefours, Math.Max(F.a, F.b) + 1);
				for (; k < ff[i]; ++k) F.t.Ajouter(new P2(f[k * 2], f[k * 2 + 1]));
				P.files.Add(F);
			}
			k = 0;
			foreach (double e in ft)
			{
				var T = new Trace();
				for (; k < e; ++k) T.Ajouter(new P2(t[k * 2], t[k * 2 + 1]));
				P.trottoirs.Add(T);
			}
			P.sorties = new List<int>[carrefours];
			P.branches = new int[carrefours];
			for (int i = 0; i < carrefours; ++i) P.sorties[i] = new List<int>();
			for (int i = 0; i < P.files.Count; ++i)
			{
				P.sorties[P.files[i].a].Add(i);
				++P.branches[P.files[i].a];
				++P.branches[P.files[i].b];
			}
			return P;
		}
	}

	[Serializable]
	public class Modele { public double l = 2.2, w = 1, vmax = 10, part = 1; } // demi longueur, demi largeur, m/s, part du trafic

	public class Auto
	{
		public int modele, teinte, file = -1, moi;
		public readonly Trace route = new Trace();
		public class Passage { public int noeud; public double entre, sort; public bool tenu; }
		public readonly List<Passage> passages = new List<Passage>();
		public double s, v, vmax = 10, bloque, arret;
		public P2 ecart, pousse; // apres un choc, la voiture quitte sa file puis y revient
		public P2 pos, av = new P2(0, 1);
	}

	public class Passant
	{
		public int qui, chemin = -1;
		public double s, sens = 1, v, allure = 1.2, cote, taille = 1, phase, cap, pose;
		public P2 ecart, pos;
		public string geste = "debout"; // ce qu il fait quand il ne marche pas
		public Passant ami; // ils se parlent : le premier place le second
		public bool second, assis;
		public int siege = -1;
		public bool reserve, appelle; // client : il ne suit plus la foule ; il fait signe
		public P2? vers; // il va droit a ce point
		public double haut, vite; // haut : sol sous le banc ; vite : vitesse reelle
	}

	public struct Siege { public P2 pos; public double cap, y; }

	public class Rue
	{
		public Plan plan = new Plan();
		public readonly List<Modele> modeles = new List<Modele>();
		public readonly List<double> pas = new List<double>(); // longueur d un pas complet, par personne
		public readonly List<Auto> autos = new List<Auto>();
		public readonly List<Passant> gens = new List<Passant>();
		int[] tenus = new int[0]; // carrefour -> voiture qui passe, -1 si libre
		public Boite joueur;
		public P2 vit_joueur;
		public readonly List<Boite> garees = new List<Boite>(); // voitures laissees par le joueur
		public readonly List<Siege> sieges = new List<Siege>();
		public double proche = 60, loin = 230, loin_gens = 150;
		public int renvois, coinces;
		public uint graine = 4177;

		double Hasard() { graine ^= graine << 13; graine ^= graine >> 17; graine ^= graine << 5; return (graine % 1000000) / 1e6; }
		public Boite BoiteDe(Auto a) => new Boite(a.pos, a.av, modeles[a.modele].l, modeles[a.modele].w);

		public void Demarrer(int nb_autos, int nb_gens)
		{
			tenus = new int[plan.sorties.Length];
			for (int i = 0; i < tenus.Length; ++i) tenus[i] = -1;
			autos.Clear();
			gens.Clear();
			if (plan.files.Count > 0 && modeles.Count > 0) for (int i = 0; i < nb_autos; ++i) autos.Add(new Auto { moi = i });
			if (plan.trottoirs.Count > 0 && pas.Count > 0) for (int i = 0; i < nb_gens; ++i) gens.Add(new Passant());
			double total = 0;
			foreach (Modele m in modeles) total += m.part;
			foreach (Auto a in autos)
			{
				double t = Hasard() * total;
				for (a.modele = 0; a.modele + 1 < modeles.Count && (t -= modeles[a.modele].part) > 0;) ++a.modele;
				a.teinte = (int)(Hasard() * 12);
				a.vmax = modeles[a.modele].vmax * (0.85 + 0.3 * Hasard());
				Naitre(a, 14);
			}
			for (int i = 0; i < gens.Count; ++i)
			{
				Passant g = gens[i];
				g.qui = i % pas.Count;
				Hasard();
				g.taille = 0.94 + 0.1 * Hasard();
				g.allure = Hasard() < 0.18 ? 0 : 1.0 + 0.45 * Hasard(); // certains attendent
				g.cote = 0.15 + 0.25 * Hasard();
				g.phase = Hasard();
			}
			for (int i = 0; i < gens.Count; ++i) // que font ceux qui attendent
			{
				Passant g = gens[i];
				if (g.allure > 0 || g.ami != null) continue;
				double h = Hasard();
				if (h < 0.55 && i + 1 < gens.Count && gens[i + 1].ami == null)
				{
					Passant b = gens[i + 1];
					b.allure = 0;
					b.second = true;
					b.ami = g;
					g.ami = b;
					g.geste = "parle";
					b.geste = "discute";
				}
				else if (h < 0.8) g.geste = "telephone";
				else if (sieges.Count > 0) { g.geste = "assis"; g.assis = true; }
			}
			foreach (Passant g in gens) if (!g.second) Naitre(g, 6);
		}

		// ---------- voitures
		void Lacher(int moi)
		{
			for (int i = 0; i < tenus.Length; ++i) if (tenus[i] == moi) tenus[i] = -1;
		}

		bool Naitre(Auto a, double loin_du_joueur)
		{
			Lacher(a.moi);
			a.file = -1;
			a.passages.Clear();
			a.ecart = a.pousse = default;
			a.v = a.bloque = a.arret = 0;
			for (int e = 0; e < 60; ++e)
			{
				int f = Math.Min((int)(Hasard() * plan.files.Count), plan.files.Count - 1);
				Trace t = plan.files[f].t;
				if (t.Longueur < 14) continue;
				double s = 6 + Hasard() * (t.Longueur - 12);
				P2 p = t.A(s);
				double d = (p - joueur.c).Len();
				if (d < loin_du_joueur || d > loin) continue;
				bool libre = true;
				foreach (Auto b in autos)
					if (b != a && b.file >= 0 && (b.pos - p).Len() < modeles[b.modele].l + modeles[a.modele].l + 5) libre = false;
				if (!libre) continue;
				a.file = f;
				a.route.Copier(t);
				a.s = s;
				a.v = a.vmax * 0.5;
				a.pos = t.A(s, out a.av);
				Prolonger(a);
				return true;
			}
			a.pos = new P2(1e6, 1e6);
			return false;
		}

		readonly List<KeyValuePair<int, double>> choix = new List<KeyValuePair<int, double>>();
		bool Prolonger(Auto a) // ajoute la file suivante, avec un virage arrondi
		{
			Plan.File F = plan.files[a.file];
			F.t.A(F.t.Longueur, out P2 d0);
			double total = 0;
			choix.Clear();
			foreach (int q in plan.sorties[F.b])
			{
				bool retour = plan.files[q].b == F.a;
				plan.files[q].t.A(0, out P2 dq);
				double c = d0.Dot(dq);
				double k = retour ? 0.0001 : c < -0.5 ? 0.0002 : 0.15 + Math.Max(0.0, c) * Math.Max(0.0, c) * 2; // demi tour seulement dans une impasse
				choix.Add(new KeyValuePair<int, double>(q, k));
				total += k;
			}
			if (choix.Count == 0) return false;
			double t = Hasard() * total;
			int pris = choix[choix.Count - 1].Key;
			foreach (var q in choix) if ((t -= q.Value) <= 0) { pris = q.Key; break; }
			Trace N = plan.files[pris].t;
			N.A(0, out P2 d1);
			P2 A = F.t.p[F.t.p.Count - 1], B = N.p[0];
			double ouvre = Math.Max(1.0, (B - A).Len() * 0.45), entre = a.route.Longueur;
			P2 A1 = A + d0 * ouvre, B1 = B - d1 * ouvre;
			for (int i = 1; i < 10; ++i)
			{
				double u = i / 10.0, w = 1 - u;
				a.route.Ajouter(A * (w * w * w) + A1 * (3 * w * w * u) + B1 * (3 * w * u * u) + B * (u * u * u));
			}
			foreach (P2 q in N.p) a.route.Ajouter(q);
			if (plan.branches[F.b] > 4) a.passages.Add(new Auto.Passage { noeud = F.b, entre = entre, sort = a.route.Longueur - N.Longueur });
			a.file = pris;
			return true;
		}

		// ce qui se trouve devant a, sur son trajet
		void Devant(Auto a, Modele M, double nez, double vue, in Boite b, double v, ref double libre, ref double vd)
		{
			if ((b.c - a.pos).Len() > vue + b.l + M.l + 2) return;
			P2 bc = b.av.Cote();
			for (double d = 0.4; d < vue; d += 0.8)
			{
				P2 r = a.route.A(nez + d, out P2 t) - b.c, tc = t.Cote();
				if (Math.Abs(r.Dot(b.av)) < b.l + 0.3 + M.w * Math.Abs(tc.Dot(b.av)) && Math.Abs(r.Dot(bc)) < b.w + 0.2 + M.w * Math.Abs(tc.Dot(bc)))
				{
					if (d < libre) { libre = d; vd = Math.Max(0.0, v * t.Dot(b.av)); }
					return;
				}
			}
		}

		void Avancer(Auto a, double dt)
		{
			int moi = a.moi;
			Modele M = modeles[a.modele];
			if (a.arret > 0) a.arret -= dt;
			while (a.route.Longueur - a.s < 55 && Prolonger(a)) { }
			double nez = a.s + M.l, vue = Math.Max(14.0, a.v * a.v / 4 + a.v * 1.6 + 8);
			double libre = 1e9, vd = 0;
			foreach (Auto b in autos)
				if (b != a && b.file >= 0) Devant(a, M, nez, vue, BoiteDe(b), b.v, ref libre, ref vd);
			Devant(a, M, nez, vue, joueur, vit_joueur.Dot(joueur.av), ref libre, ref vd);
			foreach (Boite ga in garees) Devant(a, M, nez, vue, ga, 0, ref libre, ref vd);
			foreach (Passant g in gens)
				if ((g.pos - a.pos).Len() < vue + 4) Devant(a, M, nez, vue, new Boite(g.pos, new P2(0, 1), 0.3, 0.3), 0, ref libre, ref vd);
			// carrefours : une voiture a la fois, et seulement si la sortie est degagee
			foreach (Auto.Passage q in a.passages)
			{
				if (q.tenu || q.entre - nez > a.v * a.v / 5 + 6) continue;
				bool passe = tenus[q.noeud] < 0 || tenus[q.noeud] == moi;
				foreach (Auto b in autos)
				{
					if (!passe) break;
					if (b == a || b.file < 0 || b.v > 1.5) continue;
					for (double d = q.sort; d < q.sort + 2 * M.l + 1; d += 1.5)
						if ((a.route.A(d) - b.pos).Len() < modeles[b.modele].l + 0.8) passe = false;
				}
				if (passe || nez > q.entre + 0.5) { if (tenus[q.noeud] < 0) tenus[q.noeud] = moi; q.tenu = true; continue; }
				if (q.entre - nez < libre) { libre = Math.Max(0.05, q.entre - nez); vd = 0; }
				break;
			}
			while (a.passages.Count > 0 && a.s - M.l > a.passages[0].sort + 0.5)
			{
				int n = a.passages[0].noeud;
				a.passages.RemoveAt(0);
				bool encore = false;
				foreach (Auto.Passage q in a.passages) if (q.noeud == n && q.tenu) encore = true;
				if (tenus[n] == moi && !encore) tenus[n] = -1;
			}
			// virages : il ralentit avant
			double v0 = a.vmax;
			a.route.A(a.s, out P2 u0);
			for (double d = 2; d < 26; d += 2)
			{
				a.route.A(a.s + d, out P2 u);
				double an = Math.Acos(Outils.Borne(u0.Dot(u), -1.0, 1.0));
				if (an > 0.03) v0 = Math.Min(v0, Math.Sqrt(Math.Pow(Math.Max(1.8, Math.Sqrt(2.4 * 2 / an)), 2) + 2 * 1.8 * Math.Max(0.0, d - 2)));
				u0 = u;
			}
			if (a.route.Longueur - a.s < 25) v0 = Math.Min(v0, Math.Max(1.5, (a.route.Longueur - a.s) * 0.5));
			// conduite calme : distance de securite, freinage souple, freinage fort si besoin
			double garde = 2.0 + a.v * 1.1 + a.v * (a.v - vd) / (2 * Math.Sqrt(1.8 * 2.6));
			double acc = 1.8 * (1 - Math.Pow(a.v / Math.Max(0.5, v0), 4) - (libre < 1e8 ? Math.Pow(Math.Max(0.5, garde) / Math.Max(0.1, libre), 2) : 0));
			acc = Outils.Borne(acc, -8.0, 1.8);
			if (a.arret > 0) acc = -8;
			a.v = Math.Max(0.0, a.v + acc * dt);
			if (libre < 0.7) a.v = 0;
			a.s += a.v * dt;
			// apres un choc : glisse, s arrete, puis rejoint sa file
			double gl = a.pousse.Len();
			if (gl > 0) a.pousse *= Math.Max(0.0, gl - 6 * dt) / gl;
			a.ecart += a.pousse * dt;
			double e = a.ecart.Len();
			if (e > 0 && a.arret <= 0) a.ecart *= Math.Max(0.0, e - Math.Min(1.2, a.v * 0.4) * dt) / e;
			P2 avn = a.route.A(a.s + M.l * 0.6), ar = a.route.A(a.s - M.l * 0.6);
			a.av = (avn - ar).Norm(); // l avant suit les deux essieux : pas d a coup dans les virages
			a.pos = a.route.A(a.s) + a.ecart;
			a.bloque = a.v < 0.2 && a.arret <= 0 ? a.bloque + dt : 0;
			double dj = (a.pos - joueur.c).Len();
			bool fini = a.route.Longueur - a.s < 0.6;
			if (fini || dj > loin * 1.25 || (a.bloque > 14 && dj > 45))
			{
				if (a.bloque > 14) ++coinces;
				++renvois;
				Naitre(a, proche);
			}
		}

		// Le joueur touche-t-il une voiture ? n : du trafic vers le joueur.
		public int Touche(in Boite j, out P2 n, out double trop)
		{
			int r = -1;
			trop = 0;
			n = default;
			for (int i = 0; i < autos.Count; ++i)
			{
				if (autos[i].file < 0 || (autos[i].pos - j.c).Len() > 9) continue;
				double t = Boite.Contact(j, BoiteDe(autos[i]), out P2 m);
				if (t > trop) { trop = t; n = m; r = i; }
			}
			return r;
		}

		public void Prise(int i) // le joueur a pris cette voiture : une autre arrive plus loin
		{
			Lacher(i);
			autos[i].arret = 0;
			autos[i].v = 0;
			autos[i].pousse = autos[i].ecart = default;
			Naitre(autos[i], proche);
		}

		public void Percuter(int i, P2 n, double force) // force : vitesse du choc, m/s
		{
			Auto a = autos[i];
			if (force > 1) a.pousse = n * -Math.Min(7.0, force * 0.45 * 2.2 / modeles[a.modele].l);
			a.v *= 0.3;
			a.arret = Math.Max(a.arret, 1.5 + Math.Min(5.0, force * 0.4));
		}

		// ---------- passants
		bool Asseoir(Passant g, double loin_du_joueur) // sur un vrai banc, libre
		{
			g.siege = -1;
			for (int e = 0; e < 40; ++e)
			{
				int c = Math.Min((int)(Hasard() * sieges.Count), sieges.Count - 1);
				double d = (sieges[c].pos - joueur.c).Len();
				bool libre = d >= loin_du_joueur && d <= loin_gens;
				foreach (Passant b in gens) if (b != g && b.siege == c) libre = false;
				if (!libre) continue;
				g.siege = c;
				g.chemin = 0;
				g.pos = sieges[c].pos;
				g.cap = sieges[c].cap;
				g.haut = sieges[c].y;
				return true;
			}
			g.chemin = -1;
			g.pos = new P2(1e6, 1e6);
			return false;
		}

		bool Naitre(Passant g, double loin_du_joueur)
		{
			if (g.assis) return Asseoir(g, loin_du_joueur);
			if (g.second) return false; // son ami le place
			for (int e = 0; e < 60; ++e)
			{
				int c = Math.Min((int)(Hasard() * plan.trottoirs.Count), plan.trottoirs.Count - 1);
				Trace t = plan.trottoirs[c];
				if (Hasard() * 60 > t.Longueur) continue;
				double s = Hasard() * t.Longueur;
				P2 p = t.A(s, out P2 av);
				double d = (p - joueur.c).Len();
				if (d < loin_du_joueur || d > loin_gens) continue;
				bool libre = true;
				foreach (Passant b in gens)
					if (b != g && b.chemin >= 0 && (b.pos - p).Len() < 1.2) libre = false;
				if (!libre) continue;
				g.chemin = c;
				g.s = s;
				g.sens = Hasard() < 0.5 ? -1 : 1;
				g.ecart = default;
				g.pos = p;
				g.cap = Math.Atan2(av.x * g.sens, av.z * g.sens);
				if (g.allure == 0) g.cap = Hasard() * 6.283;
				if (g.ami != null) // face a face, a 0,9 m
				{
					if (s > t.Longueur - 1.6) { g.chemin = -1; continue; }
					Passant b = g.ami;
					b.chemin = c;
					b.s = s + 0.9;
					b.sens = 1;
					b.ecart = default;
					b.pos = t.A(b.s);
					P2 f = b.pos - p;
					g.cap = Math.Atan2(f.x, f.z);
					b.cap = Math.Atan2(-f.x, -f.z);
				}
				return true;
			}
			g.chemin = -1;
			g.pos = new P2(1e6, 1e6);
			if (g.ami != null) { g.ami.chemin = -1; g.ami.pos = g.pos; }
			return false;
		}

		void Client(Passant g, double dt) // il attend, regarde la voiture, puis marche jusqu a elle ou jusqu a sa porte
		{
			if (g.chemin < 0) { g.vite = 0; return; } // dans la voiture
			P2 d = (g.vers ?? joueur.c) - g.pos;
			double l = d.Len(), v = g.vers != null && l > 0.15 ? 1.5 : 0;
			double tourne = l > 0.3 ? Math.IEEERemainder(Math.Atan2(d.x, d.z) - g.cap, 6.283185307179586) : 0;
			g.cap += Outils.Borne(tourne, -4 * dt, 4 * dt);
			v *= Math.Max(0.0, Math.Cos(tourne));
			g.v += Outils.Borne(v - g.v, -5 * dt, 2.5 * dt);
			double fait = Math.Min(g.v * dt, l);
			if (fait > 0) g.pos += d * (fait / l);
			double trop = Boite.Contact(new Boite(g.pos, new P2(0, 1), 0.25, 0.25), joueur, out P2 n);
			if (trop > 0) g.pos += n * trop;
			g.vite += (fait / Math.Max(dt, 1e-4) - g.vite) * Math.Min(1, dt * 10);
			g.phase += fait / (pas[g.qui] * g.taille);
			g.phase -= Math.Floor(g.phase);
			g.pose = fait < 0.15 * dt ? -1 : g.phase;
		}
		public void Liberer(Passant g, bool disparait) // il redevient un passant comme les autres
		{
			g.reserve = g.appelle = false;
			g.vers = null;
			if (disparait) { g.chemin = -1; g.pos = new P2(1e6, 1e6); return; }
			double m = 1e9;
			for (int c = 0; c < plan.trottoirs.Count; ++c)
			{
				Trace t = plan.trottoirs[c];
				for (double s = 0.5; s < t.Longueur; s += 1) { double e = (t.A(s) - g.pos).Len(); if (e < m) { m = e; g.chemin = c; g.s = s; } }
			}
			g.ecart = g.pos - plan.trottoirs[g.chemin].A(g.s);
		}

		void Avancer(Passant g, double dt)
		{
			if (g.reserve) { Client(g, dt); return; }
			if (g.chemin < 0) { Naitre(g, proche); return; }
			if (g.assis)
			{
				g.pose = -1;
				g.vite = 0;
				if ((g.pos - joueur.c).Len() > loin_gens * 1.2) Naitre(g, proche);
				return;
			}
			Trace t = plan.trottoirs[g.chemin];
			P2 avant = g.pos;
			// la voiture du joueur arrive sur lui : il se jette de cote
			bool fuit = false;
			double vj = vit_joueur.Len();
			if (vj > 3)
			{
				P2 d = vit_joueur * (1 / vj), r = g.pos - joueur.c;
				double x = r.Dot(d), y = r.Dot(d.Cote());
				if (x > 0 && x < vj * 1.3 + 3 && Math.Abs(y) < 1.9 && g.ecart.Len() < 2.4)
				{
					g.ecart += d.Cote() * ((y < 0 ? -1 : 1) * 3.6 * dt);
					fuit = true;
				}
			}
			if (!fuit)
			{
				double e = g.ecart.Len();
				if (e > 0) g.ecart *= Math.Max(0.0, e - 0.9 * dt) / e;
			}
			double but = fuit ? 0 : g.allure;
			t.A(g.s, out P2 av);
			av *= g.sens;
			foreach (Passant b in gens) // il ne marche pas dans le dos de quelqu un
			{
				if (b == g || b.chemin < 0) continue;
				P2 r = b.pos - g.pos;
				double x = r.Dot(av), y = r.Dot(av.Cote());
				if (x > 0 && x < 1.3 && Math.Abs(y) < 0.5)
				{
					var w = new P2(Math.Sin(b.cap), Math.Cos(b.cap));
					if (b.allure > 0 && w.Dot(av) > 0) but = Math.Min(but, b.v * 0.9);
					else g.ecart += av.Cote() * ((y > 0 ? -1 : 1) * 0.7 * dt); // il le contourne
				}
			}
			double tourne = 0;
			if (g.allure > 0)
			{
				tourne = Math.IEEERemainder(Math.Atan2(av.x, av.z) - g.cap, 6.283185307179586);
				g.cap += Outils.Borne(tourne, -4 * dt, 4 * dt);
			}
			but *= Math.Max(0.0, Math.Cos(tourne));
			g.v += Outils.Borne(but - g.v, -4 * dt, 2 * dt);
			g.s += g.v * g.sens * dt;
			if (g.s < 0.3 || g.s > t.Longueur - 0.3) { g.s = Outils.Borne(g.s, 0.3, t.Longueur - 0.3); g.sens = -g.sens; }
			// chacun tient sa droite ; le coin des trottoirs est arrondi
			P2 p1 = t.A(g.s + 0.8), p0 = t.A(g.s - 0.8);
			P2 b1 = (p1 - p0).Norm().Cote() * (g.allure > 0 ? g.cote * Math.Cos(g.cap - Math.Atan2(p1.x - p0.x, p1.z - p0.z)) : 0);
			g.pos = (p1 + p0) * 0.5 + b1 + g.ecart;
			double trop = Boite.Contact(new Boite(g.pos, new P2(0, 1), 0.25, 0.25), joueur, out P2 n); // jamais dans la voiture
			if (trop > 0) { g.pos += n * trop; g.ecart += n * trop; }
			foreach (Boite ga in garees)
				if ((trop = Boite.Contact(new Boite(g.pos, new P2(0, 1), 0.25, 0.25), ga, out n)) > 0) { g.pos += n * trop; g.ecart += n * trop; }
			// les pieds ne glissent pas : la pose suit la distance parcourue
			double fait = Math.Min((g.pos - avant).Len(), 0.3);
			g.vite += (fait / Math.Max(dt, 1e-4) - g.vite) * Math.Min(1, dt * 10);
			g.phase += fait / (pas[g.qui] * g.taille);
			g.phase -= Math.Floor(g.phase);
			g.pose = fait < 0.15 * dt ? -1 : g.phase;
			if ((g.pos - joueur.c).Len() > loin_gens * 1.2) Naitre(g, proche);
		}

		public void Avancer(double dt, in Boite j, P2 vj)
		{
			joueur = j;
			vit_joueur = vj;
			foreach (Auto a in autos)
			{
				if (a.file < 0) Naitre(a, proche);
				else Avancer(a, dt);
			}
			foreach (Passant g in gens) Avancer(g, dt);
		}
	}
}
