// Course de velo sur le sable : la piste dans les dunes, les coureurs, les points, la posture du cycliste. Aucun appel a Unity.
// La descente est inventee ; les lieux qui l inspirent existent (dunes, bande de filaos et plage de la Grande Cote, vers le lac Rose).
using System;
using System.Collections.Generic;

namespace Sahel
{
	public class PisteSable
	{
		public const double L = 2400, Arrivee = 2330, Pas = 2;
		public static readonly (double s, string nom)[] Zones = { (0, "Le départ"), (300, "La crête"), (760, "Le couloir"), (1150, "Les bosses"), (1500, "Les filaos"), (2020, "La plage") };
		public static readonly double[] Tremplins = { 690, 1120, 1290, 1420, 1985 };
		public readonly List<(double s, double u, double h)> filaos = new List<(double, double, double)>();
		readonly double[] cx, cz, cap, bas;
		readonly P2 cote0, large; // un point de la plage et le sens de la mer

		public PisteSable(int graine = 7)
		{
			int n = (int)(L / Pas) + 60;
			cx = new double[n]; cz = new double[n]; cap = new double[n]; bas = new double[n];
			for (int i = 0; i < n; ++i)
			{
				double s = i * Pas, k = Outils.Doux(40, 300, s) * (1 - Outils.Doux(1850, 2150, s));
				cap[i] = k * (0.50 * Math.Sin(s / 165) + 0.26 * Math.Sin(s / 92 + 1.3)) + 1.1 * Outils.Doux(1760, 2160, s);
				if (i == 0) continue;
				double m = (cap[i] + cap[i - 1]) / 2;
				cx[i] = cx[i - 1] + Math.Sin(m) * Pas;
				cz[i] = cz[i - 1] + Math.Cos(m) * Pas;
			}
			bas[n - 1] = 2.2;
			for (int i = n - 2; i >= 0; --i) bas[i] = bas[i + 1] + Pente(i * Pas) * Pas;
			int f = (int)(2260 / Pas);
			cote0 = new P2(cx[f], cz[f]);
			large = new P2(-Math.Cos(cap[f]), Math.Sin(cap[f]));
			var A = new Random(graine);
			for (double s = 1510; s < 2010; s += 2.6)
				foreach (int c in new[] { -1, 1 })
				{
					double u = c * (Largeur(s) + 1.6 + Math.Pow(A.NextDouble(), 1.6) * 60);
					filaos.Add((s + A.NextDouble() * 2, u, 7 + 7 * A.NextDouble()));
				}
		}
		static double Pente(double s)
		{
			double p = 0.088;
			p += (0.050 - 0.088) * Outils.Doux(260, 380, s);
			p += (0.098 - 0.050) * Outils.Doux(740, 820, s);
			p += (0.052 - 0.098) * Outils.Doux(1080, 1180, s);
			p += (0.060 - 0.052) * Outils.Doux(1500, 1600, s);
			p += (0.0 - 0.060) * Outils.Doux(1900, 2110, s);
			return p;
		}
		static double Cloche(double a, double b, double c, double d, double s) => Outils.Doux(a, b, s) * (1 - Outils.Doux(c, d, s));
		public static double Crete(double s) => Cloche(320, 430, 660, 770, s);
		public static double Couloir(double s) => Cloche(760, 850, 1060, 1150, s);
		public static double Bosses(double s) => Cloche(1150, 1190, 1440, 1500, s);
		public static double Plage(double s) => Outils.Doux(1980, 2120, s);
		public static double Largeur(double s) => 15 - 10 * Outils.Doux(250, 430, s) + 2.5 * Outils.Doux(740, 840, s) + 2 * Outils.Doux(1130, 1200, s) - 3 * Outils.Doux(1480, 1560, s) + 7.5 * Outils.Doux(1980, 2100, s);
		public static string Zone(double s) { string r = ""; foreach (var z in Zones) if (s >= z.s) r = z.nom; return r; }

		void Ou(double[] T, double s, out int i, out double k) { s = Outils.Borne(s / Pas, 0, T.Length - 1.001); i = (int)s; k = s - i; }
		double Lu(double[] T, double s) { Ou(T, s, out int i, out double k); return T[i] * (1 - k) + T[i + 1] * k; }
		public double Cap(double s) => Lu(cap, s);
		public double Courbe(double s) => (Lu(cap, s + 2) - Lu(cap, s - 2)) / 4;
		public V3 Point(double s, double u) { double c = Cap(s); return new V3(Lu(cx, s) + u * Math.Cos(c), Haut(s, u), Lu(cz, s) - u * Math.Sin(c)); }

		static double H1(int x, int z) { unchecked { uint h = (uint)(x * 374761393 + z * 668265263); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xffff) / 65535.0; } }
		public static double Bruit(double x, double z)
		{
			int i = (int)Math.Floor(x), j = (int)Math.Floor(z);
			double a = x - i, b = z - j;
			a = a * a * (3 - 2 * a); b = b * b * (3 - 2 * b);
			return (H1(i, j) * (1 - a) + H1(i + 1, j) * a) * (1 - b) + (H1(i, j + 1) * (1 - a) + H1(i + 1, j + 1) * a) * b;
		}
		// dune : pente douce cote vent, arete nette, pente raide de l autre cote
		static double Dune(double x, double z)
		{
			double t = x / 46 + 1.6 * Bruit(x / 90, z / 120) + 0.4 * Bruit(z / 31, x / 45), f = t - Math.Floor(t);
			double d = f < 0.72 ? Math.Pow(f / 0.72, 1.5) : 1 - Outils.Doux(0.72, 1, f);
			return d * (0.35 + 0.9 * Bruit(x / 130 + 7, z / 150));
		}
		public double Large(double x, double z) => (new P2(x, z) - cote0).Dot(large); // > 0 : vers la mer
		double Rivage(double y, double x, double z)
		{
			double q = Large(x, z) - 17;
			return q <= 0 ? y : Math.Max(-7, y - 0.075 * q - 0.10 * Math.Max(0, y - 2.2) * Math.Min(q, 10));
		}
		public double Haut(double s, double u)
		{
			double w = Largeur(s), t = Math.Max(0, Math.Abs(u) - w), y = Lu(bas, s);
			double c = Cap(s), x = Lu(cx, s) + u * Math.Cos(c), z = Lu(cz, s) - u * Math.Sin(c);
			double cr = Crete(s), co = Couloir(s), pl = Plage(s), libre = (1 - cr) * (1 - co) * (1 - pl);
			double bord = Outils.Doux(0, 26, t);
			y += 12 * Dune(x, z) * bord * (libre + 0.35 * cr + 0.5 * co + 0.10 * pl);
			y += 0.9 * (Bruit(x / 9, z / 9) - 0.4) * Outils.Doux(0, 5, t) * (1 - 0.8 * pl);
			y -= cr * 30 * (1 - Math.Exp(-t * t / 520)) * (u > 0 ? 1 : 0.8); // le vide des deux cotes
			y += co * (15 * (1 - Math.Exp(-t * t / 190)) + 0.55 * Math.Pow(Math.Min(1, Math.Abs(u) / w), 3)); // les murs de sable
			y += 0.16 * (Bruit(s / 3.1, u / 1.7) - 0.5) * (1 - 0.5 * pl) + 0.45 * (Bruit(s / 21, u / 12) - 0.5);
			y += Bosses(s) * 0.42 * (1 - Math.Cos((s - 1190) * 2 * Math.PI / 17)) * (1 - Outils.Doux(w * 0.8, w * 1.3, Math.Abs(u)));
			foreach (double k in Tremplins)
			{
				double e = s - k;
				if (e < 0 || e > 11.5) continue;
				y += (e < 9.5 ? 1.35 * Math.Pow(e / 9.5, 1.8) : 1.35 * (1 - Outils.Doux(9.5, 11.5, e))) * (1 - Outils.Doux(w * 0.45, w * 0.62, Math.Abs(u)));
			}
			return Rivage(y, x, z);
		}
		// dunes lointaines : x, z -> hauteur ; s et u du point de piste le plus proche
		public double Loin(double x, double z)
		{
			double d = 1e18;
			int m = 0;
			for (int i = 0; i < cx.Length; i += 8) { double a = cx[i] - x, b = cz[i] - z, q = a * a + b * b; if (q < d) { d = q; m = i; } }
			double s = m * Pas, u = (x - cx[m]) * Math.Cos(cap[m]) - (z - cz[m]) * Math.Sin(cap[m]);
			d = Math.Sqrt(d);
			double y = Lu(bas, s), pl = Plage(s);
			if (d < 104) return Rivage(y, x, z) - 40; // sous la piste detaillee
			double bord = Haut(s, Math.Sign(u) * 100);
			y = y * (1 - 0.25 * Outils.Doux(150, 700, d)) + 15 * Dune(x, z) * (1 - 0.6 * pl) - Crete(s) * 24;
			return Math.Max(-7, Rivage(bord * (1 - Outils.Doux(104, 190, d)) + y * Outils.Doux(104, 190, d), x, z));
		}
	}

	public class Coureur
	{
		public int numero, corps, couleur;
		public double s, u, y, v, a; // a : angle avec la piste, positif vers la gauche
		public double vy, penche, tangue, braque, phase, effort, chute, garde, enAir, comprime, danse;
		public bool air, moi, fini, aero, derape;
		public double temps, talent, voie, envie;
		public V3 vit; // dans le monde, pour la chute et la poussiere
		internal double dernier;
	}

	public class CourseSable
	{
		public readonly PisteSable P;
		public readonly List<Coureur> tous = new List<Coureur>();
		public readonly Coureur moi;
		public double temps = -3.2, volant, points, serie, serieReste, record, sautMetres;
		public bool pedale, frein, aero, saut;
		public int rang = 1, arrives;
		public string message = "";
		public double messageReste;
		readonly Random A;
		readonly bool[] devant;
		double appui;

		public CourseSable(PisteSable piste, int nombre, int graine)
		{
			P = piste;
			A = new Random(graine);
			int ici = nombre / 2;
			for (int i = 0; i < nombre; ++i)
			{
				int r = i / 8, c = i % 8;
				var q = new Coureur { numero = i + 1, s = 34 - r * 3.1 + A.NextDouble() * 0.6, u = (c - 3.5) * 2.5 + (r % 2) * 1.1 - 0.55, moi = i == ici, couleur = A.Next(1000), corps = A.Next(1000), phase = A.NextDouble() * 6.28 };
				q.talent = 0.80 + 0.24 * Math.Pow(A.NextDouble(), 0.8);
				q.voie = A.NextDouble() * 1.7 - 0.85;
				q.envie = A.NextDouble() * 100;
				q.y = P.Haut(q.s, q.u);
				if (q.moi) moi = q;
				tous.Add(q);
			}
			devant = new bool[nombre];
			for (int i = 0; i < nombre; ++i) devant[i] = tous[i].s > moi.s;
		}
		void Dire(string t, double d = 1.8) { message = t; messageReste = d; }

		public void Avancer(double dt)
		{
			bool parti = temps >= 0;
			temps += dt;
			messageReste -= dt;
			serieReste -= dt;
			if (serieReste < 0) serie = 0;
			if (!parti && temps >= 0) Dire("Partez !");
			foreach (Coureur c in tous)
			{
				if (temps < 0) { Poser(c, dt); continue; }
				if (c.moi) Commander(c, dt); else Conduire(c, dt);
				Rouler(c, dt);
			}
			if (temps < 0) return;
			Toucher();
			rang = 1;
			for (int i = 0; i < tous.Count; ++i)
			{
				Coureur c = tous[i];
				if (c == moi) continue;
				bool d = c.fini ? !moi.fini || c.temps < moi.temps : !moi.fini && c.s > moi.s;
				if (d) ++rang;
				if (moi.fini || c.fini || d == devant[i]) continue;
				devant[i] = d;
				if (d || moi.chute > 0) { continue; }
				++serie;
				serieReste = 3.5;
				double mult = Mult, g = 100;
				bool pres = Math.Abs(c.u - moi.u) < 1.25 && c.chute <= 0;
				if (pres) g += 150;
				if (serie % 5 == 0) { g += 500; Dire((int)serie + " dépassements d'affilée !"); } else if (pres) Dire("Frôlé !", 0.9);
				points += g * mult;
			}
		}
		public double Mult => 1 + Math.Min(4, Math.Floor(serie / 3));

		void Commander(Coureur c, double dt)
		{
			double cible = c.fini ? 0 : volant * (0.34 + 0.34 * Outils.Borne(c.v / 14, 0, 1));
			c.penche += (cible - c.penche) * (1 - Math.Exp(-dt * 5.5));
			c.braque = c.penche;
			if (!c.air)
			{
				double tourne = Math.Min(1.7, 9.81 / Math.Max(3.5, c.v)) * Math.Tan(c.penche);
				c.a += tourne * dt;
				if (Math.Abs(volant) < 0.1) c.a *= Math.Exp(-dt * 1.7); // sans toucher, il suit la piste
			}
			c.a = Outils.Borne(c.a, -0.75, 0.75);
			c.effort = c.fini ? 0 : pedale && !aero ? 1 : 0;
			c.aero = aero;
			c.derape = frein && c.v > 4 || c.fini;
			appui = saut ? Math.Min(appui + dt, 0.5) : appui;
			if (!saut && appui > 0) { if (!c.air && c.v > 4) { c.vy += 1.9 + 3.4 * appui; c.y += 0.05; c.air = true; c.enAir = 0; c.dernier = c.s; } appui = 0; }
			c.comprime = Outils.Entre(c.comprime, appui * 0.34, Math.Min(1, dt * 9));
		}
		void Conduire(Coureur c, double dt)
		{
			double w = PisteSable.Largeur(c.s);
			double veut = (c.voie + 0.25 * Math.Sin(temps * 0.35 + c.envie)) * w * 0.82;
			foreach (Coureur d in tous) // il contourne celui de devant
			{
				double e = d.s - c.s;
				if (d == c || e < 0.3 || e > 9 || d.v > c.v + 0.5 && d.chute <= 0) continue;
				double l = c.u - d.u;
				if (Math.Abs(l) < 1.5) veut = Outils.Borne(d.u + (l >= 0 ? 1.9 : -1.9), -w * 0.95, w * 0.95);
			}
			double but = Outils.Borne((veut - c.u) * 1.1 / Math.Max(5, c.v), -0.30, 0.30), avant = c.a;
			c.a += (but - c.a) * (1 - Math.Exp(-dt * 2.6));
			double tourne = (c.a - avant) / Math.Max(dt, 1e-4) + P.Courbe(c.s) * c.v;
			c.penche += (Outils.Borne(Math.Atan(tourne * c.v / 9.81), -0.75, 0.75) - c.penche) * (1 - Math.Exp(-dt * 6));
			c.braque = c.penche;
			c.aero = c.v > 19 && Math.Sin(c.envie + temps * 0.2) > 0.2;
			c.effort = c.aero ? 0 : c.talent;
			c.derape = c.fini || c.v > 13 + 9 * c.talent && Math.Abs(P.Courbe(c.s + 20)) > 0.005;
			c.comprime *= Math.Exp(-dt * 6);
			if (!c.air && c.chute <= 0 && c.garde <= 0 && !c.fini && A.NextDouble() < dt * 0.0045 * (1 + 4 * PisteSable.Crete(c.s) + 3 * PisteSable.Bosses(c.s))) Tomber(c);
		}
		public void Tomber(Coureur c)
		{
			if (c.chute > 0 || c.garde > 0 || c.fini) return;
			c.chute = 2.3;
			c.air = false;
			if (c.moi) { serie = 0; Dire("Tu es tombé", 2); }
		}
		void Poser(Coureur c, double dt) { c.y = P.Haut(c.s, c.u); c.vit = default; c.effort = 0; }

		void Rouler(Coureur c, double dt)
		{
			c.garde -= dt;
			double w = PisteSable.Largeur(c.s), hors = Outils.Doux(-0.5, 4, Math.Abs(c.u) - w);
			if (c.chute > 0)
			{
				c.chute -= dt;
				c.v *= Math.Exp(-dt * 1.9);
				if (c.chute <= 0) { c.v = 5; c.a = c.penche = 0; c.garde = 1.6; c.u = Outils.Borne(c.u, -w * 0.7, w * 0.7); c.y = P.Haut(c.s, c.u); c.vy = 0; }
			}
			double k = P.Courbe(c.s), ds = c.v * Math.Cos(c.a) / Math.Max(0.3, 1 - c.u * k) * dt, du = c.v * Math.Sin(c.a) * dt;
			double y0 = P.Haut(c.s, c.u);
			c.s = Math.Min(c.s + ds, PisteSable.L - 12);
			c.u += du;
			if (c.moi && c.chute <= 0) c.a -= k * ds * 0.35; // la piste tourne sous lui : il faut aider
			double lim = 60;
			if (Math.Abs(c.u) > lim) { c.u = lim * Math.Sign(c.u); c.a = 0; }
			double sol = P.Haut(c.s, c.u), monte = (sol - y0) / dt, pente = ds > 1e-6 ? (sol - y0) / ds : 0;
			V3 avant = P.Point(c.s, c.u);
			double cap = P.Cap(c.s) + c.a;
			if (!c.air && c.chute <= 0)
			{
				double tombe = c.vy - 9.81 * dt;
				if (c.y + tombe * dt > sol + 0.006 && c.v > 5) { c.air = true; c.enAir = 0; c.dernier = c.s; c.vy = tombe; c.y += tombe * dt; }
				else { c.y = sol; c.vy = Outils.Borne(monte, -12, 7); }
			}
			else if (c.air)
			{
				c.enAir += dt;
				c.vy -= 9.81 * dt;
				c.y += c.vy * dt;
				if (c.y <= sol)
				{
					double choc = monte - c.vy;
					c.air = false;
					c.y = sol;
					c.vy = Outils.Borne(monte, -12, 7);
					c.comprime = Math.Max(c.comprime, Outils.Borne(choc * 0.035, 0, 0.30));
					if (c.moi && c.enAir > 0.55)
					{
						sautMetres = c.s - c.dernier;
						record = Math.Max(record, sautMetres);
						points += Math.Round(sautMetres) * 10 * Mult;
						Dire("Saut de " + (int)Math.Round(sautMetres) + " m");
					}
					if (choc > 10.5 || Math.Abs(c.a) > 0.62 && c.enAir > 0.4) Tomber(c);
				}
			}
			else c.y = sol;
			// vitesse : pente, sable, air, jambes
			if (c.chute <= 0)
			{
				double acc = -0.0036 * (c.aero ? 0.72 : 1) * c.v * c.v;
				if (!c.air)
				{
					acc += -17 * Outils.Borne(pente, -0.35, 0.35) - (0.34 + 2.3 * hors) * Outils.Borne(c.v, 0, 1);
					acc += c.effort * Math.Min(3.4, 11 / Math.Max(1.5, c.v));
					if (c.derape) acc -= (c.fini ? 3.2 : 5.2) * Outils.Borne(c.v, 0, 1);
				}
				c.v = Math.Max(0, c.v + acc * dt);
			}
			if (c.effort > 0 && !c.air) c.phase += dt * Outils.Borne(c.v / 1.45, 3.0, 9.5);
			else { double r = Math.Round(c.phase / Math.PI) * Math.PI; c.phase += (r - c.phase) * (1 - Math.Exp(-dt * 7)); } // pedales a plat
			c.danse = Outils.Entre(c.danse, c.effort > 0 && c.v < 11 ? 1 : 0, Math.Min(1, dt * 2.5));
			c.tangue = c.danse * 0.13 * Math.Sin(c.phase);
			c.vit = new V3(Math.Sin(cap) * c.v, c.vy, Math.Cos(cap) * c.v);
			if (c.s > 1500 && c.s < 2020 && c.chute <= 0 && Math.Abs(c.u) > w)
				foreach (var f in P.filaos)
					if (Math.Abs(f.s - c.s) < 0.7 && Math.Abs(f.u - c.u) < 0.55) { c.v *= 0.2; Tomber(c); break; }
			if (!c.fini && c.s >= PisteSable.Arrivee)
			{
				c.fini = true;
				c.temps = temps;
				++arrives;
				if (c.moi) Dire("Arrivée !", 3);
			}
		}
		void Toucher() // les coureurs se poussent, ils ne se traversent pas
		{
			for (int i = 0; i < tous.Count; ++i)
				for (int j = i + 1; j < tous.Count; ++j)
				{
					Coureur a = tous[i], b = tous[j];
					double ds = a.s - b.s, du = a.u - b.u;
					if (Math.Abs(ds) > 1.7 || Math.Abs(du) > 0.72 || a.chute > 0 || b.chute > 0 || Math.Abs(a.y - b.y) > 1.1) continue;
					double trop = 0.72 - Math.Abs(du), n = du >= 0 ? 1 : -1, rel = (a.v * Math.Sin(a.a) - b.v * Math.Sin(b.a)) * -n, vite = Math.Abs(a.v - b.v);
					a.u += n * trop * 0.5; b.u -= n * trop * 0.5;
					a.a += n * 0.012; b.a -= n * 0.012;
					if (rel > 3.6 || vite > 7.5 && Math.Abs(du) < 0.35) { Coureur c = a.moi ? b : b.moi ? a : a.v < b.v ? a : b; Tomber(vite > 7.5 && (a.moi || b.moi) ? moi : c); }
				}
		}
		public int Prix => rang == 1 ? 10000 : rang == 2 ? 6000 : rang == 3 ? 4000 : rang <= 10 ? 2000 : 500;
	}

	// ---------- le velo : avant +z, haut +y, gauche +x ; 0 au sol entre les roues
	public static class Cadre
	{
		public const double Roue = 0.345, Manivelle = 0.17;
		public static readonly V3 Arriere = new V3(0, Roue, -0.50), Avant = new V3(0, Roue, 0.67), Pedalier = new V3(0, 0.335, -0.06), Selle = new V3(0, 0.90, -0.25), Potence = new V3(0, 0.93, 0.42), Poignee = new V3(0.35, 0.985, 0.36);
	}
	public class Cycliste // il tient le guidon, pedale, se dresse, se penche et amortit
	{
		public readonly Squelette S;
		readonly Pose p;
		double temps, regard, assis = 1, plie, buste;
		readonly double rythme;
		readonly V3[] axes, longs, paumes;
		readonly Pose main;
		public double Ecart; // entre la main et la poignee, pour les essais
		public Cycliste(Squelette s, double hasard) { S = s; p = new Pose(s.place.Length); temps = hasard * 10; rythme = 0.9 + 0.2 * hasard; main = new Pose(s.place.Length); s.G[s.sexe + "debout"].Prendre(0, main); axes = Bonhomme.AxesDoigts(s, main, out longs, out paumes); }
		static Q4 X(double a) => Q4.Axe(new V3(1, 0, 0), a);
		static Q4 Y(double a) => Q4.Axe(new V3(0, 1, 0), a);
		static Q4 Z(double a) => Q4.Axe(new V3(0, 0, 1), a);
		public void Poser(Coureur c, double dt, double tourne)
		{
			temps += dt * rythme;
			double e = 1 - Math.Exp(-dt * 7);
			assis += ((c.effort > 0 && c.danse < 0.5 && !c.air ? 1 : 0) - assis) * e;
			plie += ((c.aero ? 1 : 0) - plie) * e;
			buste += ((c.air ? -0.5 : Outils.Borne(c.comprime * 3, 0, 1)) - buste) * (1 - Math.Exp(-dt * 14));
			regard += (Outils.Borne(tourne * 1.1, -0.5, 0.5) - regard) * e;
			S.G["m_volant"].Prendre(0, p); // ses doigts tiennent deja un volant
			double souffle = 0.008 * Math.Sin(temps * 2.4), danse = c.danse * Math.Sin(c.phase);
			V3 b = new V3(0, 1.00, -0.27) * assis + new V3(0, 1.13 - 0.10 * plie, -0.34 - 0.10 * plie + 0.30 * c.danse) * (1 - assis);
			b += new V3(c.penche * 0.10 - danse * 0.05, souffle - 0.17 * buste, -0.05 * buste); // en virage, le velo se couche plus que lui
			p.bassin = b * (1 / S.jambe);
			S.Monde(p);
			double incline = 0.62 + 0.28 * plie + 0.16 * buste - 0.10 * c.danse;
			S.Tourner(p, "Pelvis", X(incline * 0.75) * Z(c.penche * 0.22 + danse * 0.06) * Y(danse * 0.05));
			S.Tourner(p, "Spine", X(incline * 0.30) * Z(c.penche * 0.10));
			S.Tourner(p, "Spine1", X(incline * 0.22 + souffle));
			S.Tourner(p, "Spine2", X(incline * 0.12) * Y(regard * 0.3));
			S.Tourner(p, "Neck", X(-incline * 0.55) * Y(regard * 0.3));
			S.Tourner(p, "Head", X(-incline * 0.55) * Y(regard * 0.5) * Z(c.penche * 0.25));
			// les petits se penchent plus, pour que les deux mains arrivent au guidon
			double bras = ((S.P[S.G.os["L Forearm"]] - S.P[S.G.os["L UpperArm"]]).Len() + (S.P[S.G.os["L Hand"]] - S.P[S.G.os["L Forearm"]]).Len()) * 0.95;
			for (int i = 0; i < 9; ++i)
			{
				V3 m = new V3(Cadre.Poignee.x, Cadre.Poignee.y + 0.05, Cadre.Poignee.z - 0.06);
				double loin = Math.Max((S.P[S.G.os["L UpperArm"]] - m).Len(), (S.P[S.G.os["R UpperArm"]] - new V3(-m.x, m.y, m.z)).Len());
				if (loin < bras) break;
				S.Tourner(p, "Pelvis", X(0.07)); S.Tourner(p, "Spine", X(0.03)); S.Tourner(p, "Neck", X(-0.05)); S.Tourner(p, "Head", X(-0.05));
			}
			Ecart = 0;
			double br = c.braque * 0.35 * Outils.Borne(8 / Math.Max(4, c.v), 0.2, 1) - danse * 0.03;
			for (int i = 0; i < 2; ++i)
			{
				double k = i == 0 ? 1 : -1, f = c.phase + (i == 0 ? 0 : Math.PI);
				string o = i == 0 ? "L " : "R ";
				V3 pied = Cadre.Pedalier + new V3(k * 0.135, Math.Cos(f + Math.PI / 2) * Cadre.Manivelle, Math.Sin(f + Math.PI / 2) * Cadre.Manivelle);
				S.Viser(p, o + "Thigh", o + "Calf", o + "Foot", pied + new V3(0, 0.105, -0.085), new V3(k * (0.16 + Math.Max(0, k * c.penche) * 0.9), 0.35, 1));
				// la semelle reste sur la pedale, pointe un peu vers le bas
				V3 t = S.P[S.G.os[o + "Foot"]], d = S.P[S.G.os[o + "Toe0"]] - t;
				S.Tourner(p, o + "Foot", Q4.Vers(d, new V3(k * 0.02, -0.085 - 0.03 * Math.Sin(f), 0.13)));
				V3 m = Cadre.Potence + Y(br) * (new V3(k * Cadre.Poignee.x, Cadre.Poignee.y, Cadre.Poignee.z) - Cadre.Potence);
				S.Viser(p, o + "UpperArm", o + "Forearm", o + "Hand", m + new V3(0, 0.038, -0.078), new V3(k * 1.0, -0.25 - 0.3 * plie, -0.35));
				Ecart = Math.Max(Ecart, (S.P[S.G.os[o + "Hand"]] - m).Len() - 0.087);
				// la main se pose a plat sur la poignee, puis les doigts se ferment dessus
				int im = S.G.os[o + "Hand"];
				V3 sens = new V3(-k * 0.06, -0.10, 1).Norm();
				S.Tourner(p, o + "Hand", Q4.Vers(S.R[im] * longs[i], sens));
				V3 pa = S.R[im] * paumes[i];
				S.Tourner(p, o + "Hand", Q4.Vers((pa - sens * pa.Dot(sens)).Norm(), (new V3(0, -1, 0) - sens * -sens.y).Norm()));
				for (int g = 0; g < 5; ++g)
				{
					int o0 = S.G.os[o + "Finger" + g], o1 = S.G.os[o + "Finger" + g + "1"];
					double x = g == 0 ? 0.5 : g == 1 ? 0.75 : 1.0; // l index reste pres du frein
					p.r[o0] = Q4.Axe(axes[i * 5 + g], x * 1.05) * main.r[o0];
					p.r[o1] = Q4.Axe(main.r[o0].Inv() * axes[i * 5 + g], x * 1.5) * main.r[o1];
				}
			}
			S.Monde(p);
			S.tissu.Avancer(S, dt, c.v * 0.45);
		}
		public V3 Tete => S.P[S.G.os["Head"]];
		public Q4 TeteQ => S.R[S.G.os["Head"]];
	}
}
