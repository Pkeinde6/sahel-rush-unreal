// Conduite de Sahel Rush, portee de Conduite.h. Aucun lien avec Unity : se teste seule (essais/essayer.bat).
// Repere du jeu : metres, y vers le haut, l avant de la voiture est l axe z.
using System;

namespace Sahel
{
	public struct V3
	{
		public double x, y, z;
		public V3(double x, double y, double z) { this.x = x; this.y = y; this.z = z; }
		public static V3 operator +(V3 a, V3 b) => new V3(a.x + b.x, a.y + b.y, a.z + b.z);
		public static V3 operator -(V3 a, V3 b) => new V3(a.x - b.x, a.y - b.y, a.z - b.z);
		public static V3 operator *(V3 a, double k) => new V3(a.x * k, a.y * k, a.z * k);
		public double Dot(V3 o) => x * o.x + y * o.y + z * o.z;
		public V3 Cross(V3 o) => new V3(y * o.z - z * o.y, z * o.x - x * o.z, x * o.y - y * o.x);
		public double Len() => Math.Sqrt(Dot(this));
		public V3 Norm() { double l = Len(); return l > 1e-12 ? this * (1.0 / l) : new V3(0, 1, 0); }
	}

	public static class Outils
	{
		public static double Borne(double v, double a, double b) => v < a ? a : v > b ? b : v;
		public static double Entre(double a, double b, double t) => a + (b - a) * t;
		public static double Signe(double v) => v > 0 ? 1.0 : v < 0 ? -1.0 : 0.0;
		public static double Doux(double a, double b, double v) { double t = Borne((v - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }
		public static V3 Tourner(V3 v, V3 axe, double a)
		{
			double c = Math.Cos(a), s = Math.Sin(a);
			return v * c + axe.Cross(v) * s + axe * (axe.Dot(v) * (1 - c));
		}
	}

	public struct Repere
	{
		public V3 x, y, z;
		public V3 Vers(V3 v) => x * v.x + y * v.y + z * v.z;
		public V3 Depuis(V3 v) => new V3(x.Dot(v), y.Dot(v), z.Dot(v));
		public void Pivoter(V3 axe, double a)
		{
			z = Outils.Tourner(z, axe, a).Norm();
			y = Outils.Tourner(y, axe, a);
			x = y.Cross(z).Norm();
			y = z.Cross(x);
		}
	}

	public struct Sol { public bool touche; public double haut; public V3 n; }

	public class Roue
	{
		public V3 p;
		public double r = 0.36;
		public bool av, sol;
		public double c, tour, angle; // enfoncement, rad/s, angle cumule
	}

	public class Conduite
	{
		public Func<double, double, double, Sol> sol; // hauteur du sol sous un point
		public double masse = 1450, vmax = 68;
		public Roue[] roues;
		public V3 pos, vit, rot;
		public Repere B = new Repere { x = new V3(1, 0, 0), y = new V3(0, 1, 0), z = new V3(0, 0, 1) };
		public double gaz, frein, volant; // commandes ; volant positif = vers +x du jeu
		public bool frein_main, veut_nitro;
		public double angle_av, nitro = 1, feu, choc, glisse, derive;
		double braque, lacet, reste_choc, secousse;
		public int au_sol;

		static readonly V3[] Coins = { new V3(.95, .42, 2.05), new V3(-.95, .42, 2.05), new V3(.95, .42, -2), new V3(-.95, .42, -2), new V3(.7, 1.2, .1), new V3(-.7, 1.2, .1), new V3(.7, 1.1, -1.2), new V3(-.7, 1.1, -1.2) };

		public Conduite()
		{
			var P = new[] { new V3(-.83, .36, 1.32), new V3(-.82, .36, -1.32), new V3(.83, .36, 1.32), new V3(.81, .36, -1.32) };
			roues = new Roue[4];
			for (int i = 0; i < 4; i++) roues[i] = new Roue { p = P[i], av = P[i].z > 0 };
		}

		public double Vitesse() => vit.Dot(B.z);

		public void Placer(V3 p, V3 avant)
		{
			pos = p;
			vit = rot = default;
			B.z = new V3(avant.x, 0, avant.z).Norm();
			B.y = new V3(0, 1, 0);
			B.x = B.y.Cross(B.z);
			braque = derive = lacet = reste_choc = 0;
		}

		// n : normale du mur (vers la voiture), ou : point touche, e : enfoncement
		public void Heurter(V3 n, V3 ou, double e)
		{
			pos += n * e;
			double vn = vit.Dot(n);
			if (vn >= 0) return;
			vit -= n * (vn * 1.2);
			vit *= 0.985;
			rot += (ou - pos).Cross(n * -vn) * 0.10;
			choc = Math.Max(choc, Outils.Borne(-vn / 16.0, 0, 1));
		}

		public void Avancer(double dt)
		{
			const int S = 2;
			double h = dt / S, m = masse;
			braque += (volant - braque) * Math.Min(1.0, dt * (Math.Abs(volant) > 0.02 ? 5.5 : 8.0));
			reste_choc = Outils.Borne(reste_choc + rot.Dot(B.y) - lacet, -3.2, 3.2);
			angle_av = braque * Math.Max(Outils.Entre(0.56, 0.10, Outils.Borne(Math.Abs(Vitesse()) / 50.0, 0, 1)), 0.16);
			bool nit = veut_nitro && nitro > 0 && gaz > 0.2;
			nitro = Outils.Borne(nitro + (nit ? -dt / 4.0 : dt / 18.0), 0, 1);
			if (nit && feu <= 0.01) secousse = 0.25;
			secousse = Math.Max(0.0, secousse - dt);
			feu = nit ? Math.Min(1.0, feu + dt * 9) : Math.Max(0.0, feu - dt * 4);
			choc = Math.Max(0.0, choc - dt * 2.5);
			const double debat = 0.34;
			double F0 = m * 9.81 * 0.25, raide = F0 / 0.115;
			double amo = 2.0 * 0.42 * Math.Sqrt(raide * m * 0.25);
			for (int s = 0; s < S; s++)
			{
				V3 F = new V3(0, -9.81 * m, 0) - vit * (vit.Len() * 0.42), T = default;
				V3 up = B.y, cg = pos + up * 0.62;
				au_sol = 0;
				int devant = 0;
				foreach (Roue r in roues)
				{
					V3 a = pos + B.Vers(new V3(r.p.x, r.p.y + debat, r.p.z));
					Sol q = sol(a.x, a.y, a.z);
					double L = q.touche ? (a.y - q.haut) / Math.Max(up.y, 0.35) - r.r : 1e9;
					double c = Outils.Borne(debat + 0.115 - L, 0, debat + 0.09);
					r.sol = c > 0;
					r.c = Outils.Entre(r.c, Outils.Borne(debat + 0.115 - L, 0, debat + 0.05), 0.5);
					if (!r.sol) { r.angle += r.tour * h; continue; }
					au_sol++;
					if (r.av) devant++;
					V3 br = a - up * (L + r.r) - cg, vp = vit + rot.Cross(br);
					double N = Outils.Borne(raide * c * (1.0 + Math.Max(0.0, c - 0.26) * 9.0) - amo * vp.Dot(q.n), 0, F0 * 7.0);
					F += q.n * N;
					T += br.Cross(q.n * N);
					double vd = vp.Dot((B.z - q.n * B.z.Dot(q.n)).Norm());
					r.tour = frein_main && !r.av && vd > 0.8 ? 0.0 : vd / r.r;
					r.angle += r.tour * h;
				}
				if (au_sol >= 2) T += Conduire(h, nit) * (devant > 0 ? 1.0 : 0.0); // roues avant en l air : le moteur ne la cabre plus
				else T += B.x * ((frein - gaz) * m * 0.5) + up * (braque * m * 0.4);
				// rappel : la caisse revient sur ses roues
				V3 pen = up.Cross(new V3(0, 1, 0));
				T += (pen * (4.0 + 26.0 * Outils.Doux(0.88, 0.45, up.y)) - (rot - up * rot.Dot(up)) * (1.1 * Outils.Doux(0.95, 0.6, up.y))) * m;
				if (au_sol < 4 || up.y < 0.9) Caisse(cg, ref F, ref T);
				vit += F * (h / m);
				V3 tl = B.Depuis(T) * (1850.0 / m);
				rot += B.Vers(new V3(tl.x / 2900, tl.y / 3300, tl.z / 900)) * h;
				rot *= 1.0 - h * (au_sol > 0 ? 1.4 : 0.7);
				if (rot.Len() > 6.0) rot = rot.Norm() * 6.0;
				double ang = rot.Len() * h;
				V3 cg2 = cg + vit * h;
				if (ang > 1e-6) B.Pivoter(rot.Norm(), ang);
				pos = cg2 - B.y * 0.62;
			}
			lacet = rot.Dot(B.y);
		}

		void Caisse(V3 cg, ref V3 F, ref V3 T) // la caisse touche le sol
		{
			double m = masse;
			foreach (V3 c in Coins)
			{
				V3 w = pos + B.Vers(c);
				Sol q = sol(w.x, w.y + 1.0, w.z);
				double e = q.touche ? q.haut - w.y : 0;
				if (e <= 0) continue;
				V3 br = w - cg, vp = vit + rot.Cross(br);
				double N = (e * m * 180.0 - Math.Min(vp.y, 0.0) * m * 1.6) * (1.0 - Outils.Doux(1.0, 3.5, vp.y));
				var f = new V3(-vp.x * m * 0.5, N, -vp.z * m * 0.5);
				F += f;
				T += br.Cross(f);
				if (vp.y < -4) choc = Math.Max(choc, Outils.Borne(-vp.y / 14.0, 0, 1));
			}
		}

		V3 Conduire(double h, bool nit)
		{
			double vmx = vmax * 1.29 * (nit ? 1.35 : 1.0);
			double vf = vit.Dot(B.z), vl = vit.Dot(B.x), av0 = vf;
			if (gaz > 0) vf += gaz * 14.0 * Math.Max(-1.0, 1.0 - Math.Max(0.0, vf) / vmx) * h * (vmx / 60.0 + 0.5);
			if (nit) vf += 16.0 * (secousse > 0 ? 1.8 : 1.0) * h;
			if (frein > 0) vf -= frein * (vf > 1 ? 26.0 : 8.0) * h;
			if (frein_main) vf *= Math.Pow(0.8, h);
			vf *= Math.Pow(0.985, h * 7.2);
			vf -= Outils.Signe(vf) * Math.Min(Math.Abs(vf), 0.6 * h);
			vf = Outils.Borne(vf, -14.0, Math.Max(vmx, av0 - 8.0 * h));
			// a l arret ou de travers, la pente ne l emporte pas
			V3 g = B.Vers(new V3(B.x.y, 0, Math.Abs(vf) < 1.5 && gaz <= 0 ? B.z.y : 0.0)) * (9.81 * h);
			derive += ((frein_main && Math.Abs(vf) > 10 ? 1.0 : 0.0) - derive) * (1.0 - Math.Exp(-(frein_main ? 9.0 : 2.6) * h));
			double sonne = Math.Min(1.0, Math.Abs(reste_choc) / 2.5);
			double cible = braque * Math.Min(1.0, Math.Abs(vf) / 5.0) * Outils.Signe(vf) * Math.Min(2.1, (32.0 + 16.0 * derive) / Math.Max(8.0, Math.Abs(vf)));
			double cote = cible * vf;
			reste_choc *= Math.Exp(-2.6 * h);
			lacet = cible * (1.0 - 0.7 * sonne) + reste_choc;
			rot += B.y * (lacet - rot.Dot(B.y));
			double n0 = Math.Sqrt(vf * vf + vl * vl);
			vl *= Math.Exp(-(6.0 - 4.4 * Math.Max(derive, sonne)) * h);
			double n1 = Math.Max(0.5, Math.Sqrt(vf * vf + vl * vl));
			double kv = n0 > 1 ? 1.0 + (n0 / n1 - 1.0) * 0.8 * (1.0 - sonne) : 1.0; // le virage ne casse pas la vitesse
			glisse = Math.Abs(vl);
			vit = B.z * (vf * kv) + B.x * (vl * kv) + B.y * vit.Dot(B.y) + g;
			V3 f = B.z * Outils.Borne((vf - av0) / h, -10, 9) + B.x * Outils.Borne(cote, -12, 12);
			return (B.y * -0.38).Cross(f) * masse;
		}
	}
}
