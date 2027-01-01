// La carte du quartier, le trajet guide et le compteur, dessines point par point. Aucun lien avec Unity.
using System;
using System.Collections.Generic;

namespace Sahel
{
	public class Dessin // image RVBA, premiere ligne en haut
	{
		public readonly int w, h;
		public readonly byte[] p;
		public Dessin(int w, int h) { this.w = w; this.h = h; p = new byte[w * h * 4]; }
		public void Mettre(int x, int y, uint c, double k = 1) // c : 0xRRVVBB
		{
			if (x < 0 || y < 0 || x >= w || y >= h || k <= 0) return;
			int i = (y * w + x) * 4;
			double a = Math.Min(k, 1), fond = p[i + 3] / 255.0, t = a + fond * (1 - a);
			for (int j = 0; j < 3; ++j) p[i + j] = (byte)(((c >> (16 - 8 * j) & 255) * a + p[i + j] * fond * (1 - a)) / t + 0.5);
			p[i + 3] = (byte)(t * 255 + 0.5);
		}
		public void Rond(double x, double y, double r, uint c)
		{
			for (int j = (int)(y - r - 1); j <= y + r + 1; ++j)
				for (int i = (int)(x - r - 1); i <= x + r + 1; ++i) Mettre(i, j, c, r + 0.5 - Math.Sqrt((i - x) * (i - x) + (j - y) * (j - y)));
		}
		public void Trait(double ax, double ay, double bx, double by, double r, uint c)
		{
			double dx = bx - ax, dy = by - ay, l = dx * dx + dy * dy;
			int x0 = Math.Max(0, (int)(Math.Min(ax, bx) - r - 1)), x1 = Math.Min(w - 1, (int)(Math.Max(ax, bx) + r + 1));
			int y0 = Math.Max(0, (int)(Math.Min(ay, by) - r - 1)), y1 = Math.Min(h - 1, (int)(Math.Max(ay, by) + r + 1));
			for (int j = y0; j <= y1; ++j)
				for (int i = x0; i <= x1; ++i)
				{
					double t = l < 1e-9 ? 0 : Outils.Borne(((i - ax) * dx + (j - ay) * dy) / l, 0, 1), u = ax + dx * t - i, v = ay + dy * t - j;
					Mettre(i, j, c, r + 0.5 - Math.Sqrt(u * u + v * v));
				}
		}
		public void Fleche(double x, double y, double dx, double dy, double t, uint c) // triangle creuse a l arriere, pointe vers (dx, dy)
		{
			int R = (int)t + 2;
			for (int j = -R; j <= R; ++j)
				for (int i = -R; i <= R; ++i)
				{
					double av = (i * dx + j * dy) / t, co = Math.Abs(-i * dy + j * dx) / t; // 1 : la pointe
					double d = Math.Min((1 - av) * 0.5 - co * 0.97, av + 0.75 - co * 0.6 + 0.15);
					Mettre((int)x + i, (int)y + j, c, d * t + 0.5);
				}
		}
	}

	public class Trajet // le chemin a suivre, dans le sens des files
	{
		public readonly Trace route = new Trace();
		public P2 but;
		public double s; // ou en est le joueur

		public static Trajet Chercher(Plan P, P2 pos, P2 av, P2 but)
		{
			int dep = -1, arr = -1;
			double sd = 0, sa = 0, md = 1e18, ma = 1e18;
			for (int i = 0; i < P.files.Count; ++i)
			{
				Trace t = P.files[i].t;
				for (double d = 0; d <= t.Longueur; d += 2)
				{
					P2 q = t.A(d, out P2 v);
					double a = (q - pos).Len() + (av.Len() > 0.5 ? 7 * (1 - v.Dot(av)) : 0), b = (q - but).Len();
					if (a < md) { md = a; dep = i; sd = d; }
					if (b < ma) { ma = b; arr = i; sa = d; }
				}
			}
			if (dep < 0) return null;
			var R = new Trajet { but = but };
			// f >= 0 : file prise dans son sens ; ~f : a contresens, seulement si le quartier s arrete la
			void Suivre(int f, double a, double b) { if (f < 0) { Trace r = P.files[~f].t; for (double d = r.Longueur; d > 0; d -= 2) R.route.Ajouter(r.A(d)); R.route.Ajouter(r.A(0)); return; } Trace t = P.files[f].t; for (double d = a; d < b; d += 2) R.route.Ajouter(t.A(d)); R.route.Ajouter(t.A(b)); }
			if (dep == arr && sa >= sd) { Suivre(dep, sd, sa); return R; }
			// Dijkstra sur les carrefours
			int n = P.sorties.Length, fin = P.files[arr].a;
			var cout = new double[n];
			var par = new int[n];
			var vu = new bool[n];
			for (int i = 0; i < n; ++i) { cout[i] = 1e18; par[i] = int.MinValue; }
			cout[P.files[dep].b] = 0;
			for (; ; )
			{
				int k = -1;
				for (int i = 0; i < n; ++i) if (!vu[i] && cout[i] < 1e17 && (k < 0 || cout[i] < cout[k])) k = i;
				if (k < 0) return null; // aucun chemin
				if (k == fin) break;
				vu[k] = true;
				int avant = par[k] != int.MinValue ? par[k] : dep, dou = avant >= 0 ? P.files[avant].a : P.files[~avant].b;
				for (int f = 0; f < P.files.Count; ++f)
				{
					Plan.File q = P.files[f];
					bool bonSens = q.a == k;
					if (!bonSens && q.b != k) continue;
					int b = bonSens ? q.b : q.a;
					double c = cout[k] + q.t.Longueur * (bonSens ? 1 : 4) + (bonSens ? 6 : 150) + (b == dou ? 60 : 0); // un demi tour coute cher
					if (c < cout[b] && !vu[b]) { cout[b] = c; par[b] = bonSens ? f : ~f; }
				}
			}
			var L = new List<int>();
			for (int k = fin; par[k] != int.MinValue; k = par[k] >= 0 ? P.files[par[k]].a : P.files[~par[k]].b) L.Add(par[k]);
			L.Reverse();
			Suivre(dep, sd, P.files[dep].t.Longueur);
			foreach (int f in L) Suivre(f, 0, f < 0 ? 0 : P.files[f].t.Longueur);
			Suivre(arr, 0, sa);
			return R;
		}

		public double Reste => route.Longueur - s;
		public double Suivi(P2 pos) // avance le long du trajet ; rend l ecart au trajet
		{
			double m = 1e18, ou = s;
			for (double d = Math.Max(0, s - 15); d <= Math.Min(route.Longueur, s + 60); d += 1.5) { double l = (route.A(d) - pos).Len(); if (l < m) { m = l; ou = d; } }
			s = ou;
			return m;
		}
		// prochain virage : distance et angle (positif : a droite) ; faux si tout droit jusqu au bout
		public bool Virage(out double dist, out double angle)
		{
			dist = Reste; angle = 0;
			for (double d = Math.Max(s + 2, 14); d < route.Longueur - 12; d += 3)
			{
				P2 a = (route.A(d - 5) - route.A(d - 20)).Norm(), b = (route.A(Math.Min(route.Longueur, d + 20)) - route.A(d + 5)).Norm(); // vu de loin : un changement de file n est pas un virage
				double v = Math.Atan2(b.Dot(a.Cote()), b.Dot(a));
				if (Math.Abs(v) < 0.6) { if (angle != 0) return true; continue; }
				if (Math.Abs(v) > Math.Abs(angle)) { angle = v; dist = d - s; }
				else if (angle != 0 && d - s > dist + 12) return true;
			}
			return angle != 0;
		}
		public string Conseil(out double dist)
		{
			if (!Virage(out dist, out double a)) return Reste < 60 ? "Arrivée" : "Tout droit";
			return Math.Abs(a) > 2.5 ? "Fais demi-tour" : (Math.Abs(a) < 0.95 ? "Serre à " : "Tourne à ") + (a > 0 ? "droite" : "gauche");
		}
	}

	public class Carte
	{
		public class Rue { public string nom; public double[] p; public double Longueur; }
		public class Lieu { public string genre; public P2 p; }
		public readonly List<Rue> rues = new List<Rue>();
		public readonly List<Lieu> lieux = new List<Lieu>();
		public double x0, z0, K;
		public int n;
		byte[] sol;
		// terre, batiment, rue, mer
		static readonly uint[] Jour = { 0xD9C8A4, 0xB59F84, 0xFAF7EE, 0x3F9DB5 };
		const uint Chemin = 0xE8641B, Moi = 0x1B1B22, Blanc = 0xFFFFFF;
		public static uint Couleur(string g) => g == "pharmacie" ? 0x1E9E54u : g == "banque" ? 0x2B5FA8u : g == "restaurant" || g == "cafe" ? 0xC2410Cu : g == "marche" ? 0x9333B8u : 0x7A5A2Bu;

		public static Carte Lire(byte[] sol, Dictionary<string, object> J)
		{
			double[] c = Json.Nombres(J["coin"]);
			var C = new Carte { sol = sol, n = (int)(double)J["taille"], K = (double)J["cases"], x0 = c[0], z0 = c[1] };
			foreach (Dictionary<string, object> q in (List<object>)J["rues"])
			{
				var r = new Rue { nom = (string)q["nom"], p = Json.Nombres(q["pts"]) };
				for (int i = 2; i + 1 < r.p.Length; i += 2) r.Longueur += new P2(r.p[i] - r.p[i - 2], r.p[i + 1] - r.p[i - 1]).Len();
				C.rues.Add(r);
			}
			foreach (Dictionary<string, object> q in (List<object>)J["lieux"])
			{
				double[] p = Json.Nombres(q["pts"]);
				for (int i = 0; i + 1 < p.Length; i += 2) C.lieux.Add(new Lieu { genre = (string)q["genre"], p = new P2(p[i], p[i + 1]) });
			}
			return C;
		}

		public double Taille => n / K; // metres
		public string NomRue(P2 q, double portee = 16) // la vraie rue sous le joueur ; vide hors des rues nommees
		{
			string R = "";
			foreach (Rue r in rues)
				for (int i = 2; i + 1 < r.p.Length; i += 2)
				{
					var a = new P2(r.p[i - 2], r.p[i - 1]);
					P2 d = new P2(r.p[i], r.p[i + 1]) - a;
					double l = d.Dot(d), t = l < 1e-9 ? 0 : Outils.Borne((q - a).Dot(d) / l, 0, 1), e = (a + d * t - q).Len();
					if (e < portee) { portee = e; R = r.nom; }
				}
			return R;
		}

		int Case(double x, double z)
		{
			int i = (int)((x - x0) * K), j = (int)((z - z0) * K);
			return x < x0 || z < z0 || i >= n || j >= n ? 0 : sol[j * n + i];
		}

		// c : point au milieu ; av : vers le haut de l image ; m : metres par point ; bas : place du centre dans la hauteur
		public void Peindre(Dessin D, P2 c, P2 av, double m, double bas, Trajet T, P2 moi, P2 monAvant, double gros)
		{
			P2 dr = av.Cote();
			double cx = D.w * 0.5, cy = D.h * bas, q = m / 4;
			for (int j = 0; j < D.h; ++j)
				for (int i = 0; i < D.w; ++i)
				{
					P2 p = c + dr * ((i - cx) * m) + av * ((cy - j) * m);
					int r = 0, v = 0, b = 0;
					for (int e = 0; e < 4; ++e) // quatre prises : des bords doux
					{
						uint u = Jour[Case(p.x + ((e & 1) * 2 - 1) * q, p.z + ((e & 2) - 1) * q)];
						r += (int)(u >> 16); v += (int)(u >> 8 & 255); b += (int)(u & 255);
					}
					int o = (j * D.w + i) * 4;
					D.p[o] = (byte)(r >> 2); D.p[o + 1] = (byte)(v >> 2); D.p[o + 2] = (byte)(b >> 2); D.p[o + 3] = 255;
				}
			void A(P2 p, out double x, out double y) { P2 d = p - c; x = cx + d.Dot(dr) / m; y = cy - d.Dot(av) / m; }
			if (T != null)
			{
				double fin = T.route.Longueur, x0 = 0, y0 = 0;
				for (double d = T.s; ; d = Math.Min(fin, d + 5))
				{
					A(T.route.A(d), out double x, out double y);
					if (d > T.s && Math.Max(x, x0) > -9 && Math.Min(x, x0) < D.w + 9 && Math.Max(y, y0) > -9 && Math.Min(y, y0) < D.h + 9) D.Trait(x0, y0, x, y, 2.6 * gros, Chemin);
					x0 = x; y0 = y;
					if (d >= fin) break;
				}
			}
			foreach (Lieu l in lieux)
			{
				A(l.p, out double x, out double y);
				if (x < -5 || y < -5 || x > D.w + 5 || y > D.h + 5) continue;
				D.Rond(x, y, 4.2 * gros, Blanc);
				D.Rond(x, y, 3 * gros, Couleur(l.genre));
			}
			if (T != null) // l arrivee reste au bord si elle est loin
			{
				A(T.but, out double x, out double y);
				x = Outils.Borne(x, 11, D.w - 12); y = Outils.Borne(y, 11, D.h - 12);
				D.Rond(x, y, 8 * gros, Blanc);
				D.Rond(x, y, 6 * gros, Chemin);
				D.Rond(x, y, 2.3 * gros, Blanc);
			}
			A(moi, out double mx, out double my);
			double fx = monAvant.Dot(dr), fy = -monAvant.Dot(av);
			D.Fleche(mx - fx, my - fy, fx, fy, 13 * gros, Blanc);
			D.Fleche(mx, my, fx, fy, 9.5 * gros, Moi);
		}

		// compteur rond : vitesse, zone rouge, nitro dessous
		public static void Compteur(Dessin D, double part, double nitro)
		{
			double c = (D.w - 1) * 0.5, R = D.w * 0.45;
			for (int j = 0; j < D.h; ++j)
				for (int i = 0; i < D.w; ++i)
				{
					double x = i - c, y = j - c, r = Math.Sqrt(x * x + y * y), a = Math.Atan2(x, -y) / 2.3; // 0 en haut, -1 a 1 du debut a la fin
					int o = (j * D.w + i) * 4;
					D.p[o] = D.p[o + 1] = D.p[o + 2] = D.p[o + 3] = 0;
					D.Mettre(i, j, 0x14110E, Outils.Borne((R + 6 - r) * 0.5, 0, 0.42)); // fond sombre : lisible au soleil
					if (Math.Abs(a) > 1) continue;
					double k = (a + 1) * 0.5;
					D.Mettre(i, j, k <= part ? k > 0.82 ? 0xE23B2Eu : 0xFFC93Cu : k > 0.82 ? 0x8A2A22u : 0x8F8A82u, D.w * 0.028 - Math.Abs(r - R + 2));
					D.Mettre(i, j, k <= nitro ? 0x35C2D1u : 0x4A4843u, D.w * 0.012 - Math.Abs(r - R * 0.86));
				}
		}
	}
}
