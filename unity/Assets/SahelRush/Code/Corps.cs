// Corps avec squelette : gestes (Rocketbox), melange marche / course, bras et jambes qui visent un point, montee en voiture.
// Sans Unity : repere du jeu, x gauche, y haut, z avant.
using System;
using System.Collections.Generic;
using System.Text;

namespace Sahel
{
	public struct Q4
	{
		public double x, y, z, w;
		public Q4(double x, double y, double z, double w) { this.x = x; this.y = y; this.z = z; this.w = w; }
		public static readonly Q4 Un = new Q4(0, 0, 0, 1);
		public static Q4 Axe(V3 n, double a) { double s = Math.Sin(a / 2); return new Q4(n.x * s, n.y * s, n.z * s, Math.Cos(a / 2)); }
		public static Q4 operator *(Q4 a, Q4 b) => new Q4(a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y, a.w * b.y - a.x * b.z + a.y * b.w + a.z * b.x, a.w * b.z + a.x * b.y - a.y * b.x + a.z * b.w, a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
		public static V3 operator *(Q4 q, V3 v) { var u = new V3(q.x, q.y, q.z); V3 t = u.Cross(v) * 2; return v + t * q.w + u.Cross(t); }
		public Q4 Inv() => new Q4(-x, -y, -z, w);
		public Q4 Norm() { double l = Math.Sqrt(x * x + y * y + z * z + w * w); return new Q4(x / l, y / l, z / l, w / l); }
		public static Q4 Entre(Q4 a, Q4 b, double k)
		{
			double s = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w < 0 ? -k : k, r = 1 - k;
			return new Q4(a.x * r + b.x * s, a.y * r + b.y * s, a.z * r + b.z * s, a.w * r + b.w * s).Norm();
		}
		public static Q4 Vers(V3 a, V3 b) // tourne a sur b
		{
			a = a.Norm(); b = b.Norm();
			V3 c = a.Cross(b);
			double d = a.Dot(b);
			if (d < -0.99999) return Axe(Math.Abs(a.x) < 0.9 ? a.Cross(new V3(1, 0, 0)).Norm() : a.Cross(new V3(0, 1, 0)).Norm(), Math.PI);
			return new Q4(c.x, c.y, c.z, 1 + d).Norm();
		}
	}

	public class Pose
	{
		public Q4[] r; // rotation de chaque os dans son parent
		public V3 bassin; // en longueurs de jambe
		public Pose(int n) { r = new Q4[n]; }
		public void Copier(Pose b) { Array.Copy(b.r, r, r.Length); bassin = b.bassin; }
		public void Meler(Pose b, double k) { for (int i = 0; i < r.Length; ++i) r[i] = Q4.Entre(r[i], b.r[i], k); bassin = bassin * (1 - k) + b.bassin * k; }
	}

	public class Geste
	{
		public int n;
		public double duree, pas; // pas : longueur d un cycle, en jambes
		public bool boucle;
		internal float[] q, p;

		public void Prendre(double u, Pose P) // u : 0 debut, 1 fin
		{
			double f;
			int a, b;
			if (boucle) { f = (u - Math.Floor(u)) * n; a = (int)f % n; b = (a + 1) % n; }
			else { f = Outils.Borne(u, 0, 1) * (n - 1); a = (int)f; b = Math.Min(a + 1, n - 1); }
			double k = f - Math.Floor(f);
			int o = P.r.Length, i = a * o * 4, j = b * o * 4;
			for (int e = 0; e < o; ++e, i += 4, j += 4) P.r[e] = Q4.Entre(new Q4(q[i], q[i + 1], q[i + 2], q[i + 3]), new Q4(q[j], q[j + 1], q[j + 2], q[j + 3]), k);
			a *= 3; b *= 3;
			P.bassin = new V3(p[a], p[a + 1], p[a + 2]) * (1 - k) + new V3(p[b], p[b + 1], p[b + 2]) * k;
		}
	}

	public class Gestes
	{
		public int[] parent;
		public readonly Dictionary<string, int> os = new Dictionary<string, int>();
		readonly Dictionary<string, Geste> G = new Dictionary<string, Geste>();
		public Geste this[string n] => G[n];
		public bool A(string n) => G.ContainsKey(n);

		public static Gestes Lire(byte[] b)
		{
			int l = BitConverter.ToInt32(b, 0), d = 4 + l;
			var J = Json.Lire(Encoding.UTF8.GetString(b, 4, l));
			var R = new Gestes();
			foreach (object o in (List<object>)J["os"]) R.os[(string)o] = R.os.Count;
			var P = (List<object>)J["parent"];
			R.parent = new int[P.Count];
			for (int i = 0; i < P.Count; ++i) R.parent[i] = (int)Convert.ToDouble(P[i]);
			foreach (object o in (List<object>)J["gestes"])
			{
				var e = (Dictionary<string, object>)o;
				double N(string k) => Convert.ToDouble(e[k]);
				var g = new Geste { n = (int)N("n"), duree = N("duree"), pas = N("pas"), boucle = (bool)e["boucle"] };
				g.q = new float[g.n * P.Count * 4];
				g.p = new float[g.n * 3];
				int c = d + (int)N("debut");
				for (int i = 0; i < g.q.Length; ++i, c += 2) g.q[i] = BitConverter.ToInt16(b, c) / 32767f;
				for (int i = 0; i < g.p.Length; ++i, c += 4) g.p[i] = BitConverter.ToSingle(b, c);
				R.G[(string)e["nom"]] = g;
			}
			return R;
		}
	}

	public class Squelette // les mesures d une personne
	{
		public Gestes G;
		public double jambe;
		public V3[] place; // chaque os dans son parent, debout
		public string sexe = "m_";
		public Q4[] R; // orientation et place de chaque os dans le repere de la personne
		public V3[] P;
		public readonly Tissus tissu = new Tissus();

		public Squelette(Gestes g, double jambe, V3[] place, bool homme) { G = g; this.jambe = jambe; this.place = place; sexe = homme ? "m_" : "f_"; R = new Q4[place.Length]; P = new V3[place.Length]; }
		public void Monde(Pose p)
		{
			for (int i = 0; i < place.Length; ++i)
			{
				int q = G.parent[i];
				R[i] = q < 0 ? p.r[i] : R[q] * p.r[i];
				P[i] = q < 0 ? p.bassin * jambe : P[q] + R[q] * place[i];
			}
		}
		public void Tourner(Pose p, string os, Q4 t) // dans le repere de la personne
		{
			int i = G.os[os], q = G.parent[i];
			Q4 n = t * R[i];
			p.r[i] = q < 0 ? n : (R[q].Inv() * n).Norm();
			Monde(p);
		}
		// bras ou jambe : a (epaule), b (coude), c (main) vont vers la cible, le coude du cote du pole
		public void Viser(Pose p, string a, string b, string c, V3 cible, V3 pole, double force = 1)
		{
			if (force <= 0) return;
			int ia = G.os[a], ib = G.os[b], ic = G.os[c];
			Q4 main = R[ic];
			cible = P[ic] * (1 - force) + cible * force;
			double l1 = (P[ib] - P[ia]).Len(), l2 = (P[ic] - P[ib]).Len();
			V3 d = cible - P[ia];
			double l = Outils.Borne(d.Len(), Math.Abs(l1 - l2) + 0.02, (l1 + l2) * 0.992);
			V3 u = d.Norm(), coude = P[ib] - P[ia];
			V3 h = (coude - u * coude.Dot(u)) * (1 - force) + (pole - u * pole.Dot(u)).Norm() * force * l1;
			h = (h - u * h.Dot(u)).Norm();
			double cs = Outils.Borne((l1 * l1 + l * l - l2 * l2) / (2 * l1 * l), -1, 1);
			V3 but = P[ia] + u * l;
			Tourner(p, a, Q4.Vers(P[ib] - P[ia], u * cs + h * Math.Sqrt(1 - cs * cs)));
			Tourner(p, b, Q4.Vers(P[ic] - P[ib], but - P[ib]));
			Tourner(p, c, Q4.Entre(Q4.Un, main * R[ic].Inv(), 0.5)); // le poignet suit a moitie
		}
	}

	// ---------- l habit : onze parties souples, chacune accrochee a un os, en retard sur lui (ordre : outils/tissu.py)
	public class Tissus
	{
		public static readonly string[] Os = { "L Forearm", "R Forearm", "L UpperArm", "R UpperArm", "L Calf", "R Calf", "L Thigh", "R Thigh", "Spine", "Spine", "Spine", "Head" }; // le dernier : les cheveux
		static readonly string[] Bout = { "L Hand", "R Hand", "L Forearm", "R Forearm", "L Foot", "R Foot", "L Calf", "R Calf", null, null, null, null };
		static readonly double[] Mou = { 0.030, 0.030, 0.018, 0.018, 0.034, 0.034, 0.016, 0.016, 0.050, 0.050, 0.055, 0.085 }; // jeu maximum, m
		public const int NB = 12, Cheveux = 11;
		public readonly V3[] d = new V3[NB]; // decalage de chaque partie, repere de la personne
		readonly V3[] v = new V3[NB], avant = new V3[NB], vite = new V3[NB];
		double temps;
		bool pret;
		V3 droite; // le haut de la tete, dans le repere de son os
		// avance : vitesse de la personne vers l avant, pour le vent de la course
		public void Avancer(Squelette S, double dt, double avance)
		{
			if (dt <= 0) return;
			temps += dt;
			Q4 dos = S.R[S.G.os["Spine"]];
			for (int i = 0; i < NB; ++i)
			{
				V3 a = S.P[S.G.os[Os[i]]], b = Bout[i] != null ? S.P[S.G.os[Bout[i]]] : a - new V3(0, 0.15, 0), axe = (b - a).Norm(), m = (a + b * 2) * (1 / 3.0);
				if (!pret) { avant[i] = m; vite[i] = default; }
				V3 w = (m - avant[i]) * (1 / dt);
				if (w.Len() > 12) w = vite[i]; // changement brusque : on ne fouette pas
				V3 acc = (w - vite[i]) * (1 / dt);
				double la = acc.Len();
				if (la > 90) acc *= 90 / la;
				avant[i] = m;
				vite[i] = w;
				double souple = 11 + 1.3 * (i % 4); // chaque partie a son rythme
				V3 air = (w + new V3(0, 0, avance)) * -1;
				double la2 = air.Len();
				double bat = la2 * 0.55 * Math.Sin(temps * (17 + 2.3 * i) + i * 1.9) * (0.6 + 0.4 * Math.Sin(temps * (5.1 + i * 0.7))); // le vent fait claquer
				V3 F = acc * -0.55 + air * 1.1 + air.Cross(axe) * (bat * 0.25 / Math.Max(1, la2)) * 2;
				V3 g = new V3(0, -2.6, 0); // le tissu pend sous le membre
				F += i < 8 ? g - axe * g.Dot(axe) : default;
				F = F - axe * (F.Dot(axe) * (i < 8 ? 0.75 : 0.6)); // il glisse peu le long du membre
				F *= i < 8 ? 0.16 : 0.5;
				if (i == Cheveux) // longs et lourds : ils trainent, se soulevent, et pendent vers le bas quand la tete se penche ou se retourne
				{
					Q4 t = S.R[S.G.os["Head"]];
					if (!pret) droite = t.Inv() * new V3(0, 1, 0);
					F = acc * -0.55 + air * 0.55 + air.Cross(new V3(0, 1, 0)) * (bat * 0.22 / Math.Max(1, la2)) + (t * droite - new V3(0, 1, 0)) * 4.2;
					souple = 7.5;
				}
				double plein = d[i].Len() / Mou[i];
				souple *= 1 + plein * plein * 0.8; // plus il est tendu, plus il tire
				for (double h = Math.Min(dt, 0.05); h > 0; h -= 0.01)
				{
					double e = Math.Min(h, 0.01);
					v[i] += (F - d[i] * (souple * souple) - v[i] * (2 * 0.28 * souple)) * e;
					d[i] += v[i] * e;
				}
				if (i == Cheveux) // ils ne traversent ni la nuque ni le visage
				{
					V3 av = S.R[S.G.os["Head"]] * (droite.Cross(S.R[S.G.os["Head"]].Inv() * new V3(1, 0, 0)) * -1);
					double k = d[i].Dot(av);
					if (k > 0.018) { d[i] -= av * (k - 0.018); double q = v[i].Dot(av); if (q > 0) v[i] -= av * q; }
				}
				else if (i >= 8) // la veste ne rentre pas dans le corps : devant elle part devant, dans le dos derriere
				{
					V3 n = dos * (i == 10 ? new V3(0, 0, -1) : new V3(i == 8 ? 0.45 : -0.45, 0, 0.9));
					n = (i == 10 ? new V3(0, 0, -1) : new V3(i == 8 ? 0.45 : -0.45, 0, 0.9));
					double k = d[i].Dot(n);
					if (k < -0.006) { d[i] -= n * (k + 0.006); double q = v[i].Dot(n); if (q < 0) v[i] -= n * q; }
				}
				double l = d[i].Len();
				if (l > Mou[i]) { d[i] *= Mou[i] / l; v[i] *= 0.6; }
			}
			pret = true;
		}
	}

	public class Bonhomme // une personne animee
	{
		public readonly Squelette S;
		public readonly Pose pose, a, b, vieille;
		public double phase, temps, v;
		double fondu, fonduDuree = 1;
		protected double fonduReste => fondu;
		string enCours = "";
		readonly List<(Geste g, double v)> allures = new List<(Geste, double)>();

		public Bonhomme(Squelette s)
		{
			S = s;
			int n = s.place.Length;
			pose = new Pose(n); a = new Pose(n); b = new Pose(n); vieille = new Pose(n);
			allures.Add((s.G[s.sexe + "debout"], 0));
			foreach (string k in new[] { "lent", "marche", "vite", "course", "sprint" })
				if (s.G.A(s.sexe + k)) { Geste g = s.G[s.sexe + k]; allures.Add((g, g.pas * s.jambe / g.duree)); }
			Bouger(0, 0);
		}
		public void AuSol() // aucun os sous le sol
		{
			double bas = 1e9;
			foreach (V3 p in S.P) bas = Math.Min(bas, p.y);
			Lever(0.08 - bas);
		}
		public void Lever(double h) { pose.bassin.y += h / S.jambe; for (int i = 0; i < S.P.Length; ++i) S.P[i].y += h; }
		public void Fondre(double duree) { vieille.Copier(pose); fondu = fonduDuree = duree; }
		void Changer(string n, double duree) { if (enCours == n) return; if (enCours != "") Fondre(duree); enCours = n; }
		protected void Finir(double dt)
		{
			fondu = Math.Max(0, fondu - dt);
			if (fondu > 0) pose.Meler(vieille, Outils.Doux(0, 1, fondu / fonduDuree));
			S.Monde(pose);
			appel += Outils.Borne((Appelle ? 1 : 0) - appel, -3 * dt, 2.2 * dt);
			if (appel > 0) Heler(dt);
			Essuyer(dt);
			Choc(dt);
			if (enCours == "bouge") Mains(dt, 0.16, 0.9); // main ouverte et molle, en marchant comme en courant (GTA 5 et 6)
			else if (enCours == "mou") Mains(dt, mou != null ? 0.38 - 0.50 * Outils.Borne((mou.Vitesse - 1) / 5, 0, 1) : 0.3, 1); // il ecarte les doigts pour se rattraper, puis la main est molle
			else if (Coups.Contains(enCours) || enCours == "pousse") Mains(dt, enCours == "pousse" ? 0.05 : 1.15, 1);
			else if (enCours == "leve") Mains(dt, 0.05, 0.8); // paume a plat au sol
			else Mains(dt, 0.3, 0); // le geste a deja ses doigts : il ne reste que la vie
		}
		// il s essuie le front : apres une chute, et de temps en temps quand il attend au soleil
		public double essuie;
		void Essuyer(double dt)
		{
			if (enCours != "bouge" || v > 2.2 || appel > 0) { essuie = Math.Max(0, essuie - 3 * dt); if (essuie <= 0 || enCours != "bouge") return; }
			else if (essuie <= 0) { if (v < 0.1 && des.NextDouble() < dt / 50) essuie = 1; else return; }
			essuie -= dt / 2.3;
			double t = 1 - essuie, k = Outils.Doux(0, 0.28, t) * Outils.Doux(1, 0.72, t), x = Outils.Doux(0.25, 0.70, t);
			if (k <= 0) return;
			double cote = Math.Sign(S.P[S.G.os["R UpperArm"]].x);
			S.Tourner(pose, "Neck", Q4.Axe(new V3(1, 0, 0), 0.16 * k));
			V3 o = S.P[S.G.os["Head"]];
			S.Viser(pose, "R UpperArm", "R Forearm", "R Hand", o + new V3(cote * (-0.03 + 0.15 * x), 0.095, 0.155), new V3(cote, -0.15, 0.5), k);
			V3 m = S.P[S.G.os["R Finger2"]] - S.P[S.G.os["R Hand"]];
			S.Tourner(pose, "R Hand", Q4.Entre(Q4.Un, Q4.Vers(m, new V3(-cote, 0.25, 0.10)), k * 0.8));
			S.Tourner(pose, "Head", Q4.Axe(new V3(0, 1, 0), -cote * 0.12 * k * (x - 0.5)));
		}
		public bool Appelle; // il leve le bras pour arreter une voiture
		double appel, signe;
		void Heler(double dt)
		{
			signe += dt;
			double k = Outils.Doux(0, 1, appel), cote = Math.Sign(S.P[S.G.os["R UpperArm"]].x), v = Math.Sin(signe * 6.1) * (0.6 + 0.4 * Math.Sin(signe * 0.9));
			void Vers(string a, string b, V3 d)
			{
				V3 c = (S.P[S.G.os[b]] - S.P[S.G.os[a]]).Norm();
				S.Tourner(pose, a, Q4.Vers(c, c * (1 - k) + d.Norm() * k));
			}
			Vers("R UpperArm", "R Forearm", new V3(cote * 0.62, 0.52, 0.50));
			Vers("R Forearm", "R Hand", new V3(cote * (0.12 + 0.30 * v), 1, 0.25));
		}
		public static readonly List<string> Coups = new List<string> { "coup", "direct", "crochet" };
		public static double Impact(string n) => n == "crochet" ? 0.56 : n == "direct" ? 0.30 : 0.24; // l instant ou le poing est au plus loin, mesure
		// ---------- le corps encaisse : tete, buste et bassin partent dans le sens du coup puis reviennent, les pieds tiennent le sol
		readonly V3[] plie = new V3[3], plie1 = new V3[3]; // bassin, buste, tete : rotations
		double genoux, genoux1, garde, phaseRecul;
		public V3 recul; // m/s, repere de la personne : celui qui la deplace l ajoute
		public double sonne { get; private set; } // les coups s additionnent, puis il recupere
		// sens : vers ou le coup pousse ; haut : 0 ventre, 1 tete ; cote : -1 a 1, decentre ; rend vrai s il tombe
		public bool Encaisser(V3 sens, double haut, double cote, double force)
		{
			sens.y = 0;
			sens = sens.Norm();
			V3 axe = new V3(0, 1, 0).Cross(sens), Y = new V3(0, 1, 0);
			double k = force * (0.85 + 0.3 * des.NextDouble());
			plie1[2] += (axe * (3 + 15 * haut) + Y * (cote * 17 * haut)) * k;
			plie1[1] += (axe * (-9 * (1 - haut) + 8 * haut) + Y * (cote * 9)) * k; // ventre : il se plie en deux ; tete : il part en arriere
			plie1[0] += (axe * (-3.5 * (1 - haut) + 1.5 * haut) + Y * (cote * 3)) * k;
			genoux1 += 1.9 * k;
			recul += sens * (2.3 * k);
			garde = 1;
			sonne += force;
			return sonne > 2.6 + 0.8 * des.NextDouble();
		}
		public void Reprendre() { sonne = 0; recul = default; garde = 0; }
		void Choc(double dt)
		{
			sonne = Math.Max(0, sonne - dt * 0.22);
			double reste = genoux * genoux + genoux1 * genoux1 + garde;
			for (int i = 0; i < 3; ++i) reste += plie[i].Dot(plie[i]) + plie1[i].Dot(plie1[i]) * 0.01;
			if (reste < 1e-5 || enCours == "mou" || enCours == "leve") return;
			for (double h = Math.Min(dt, 0.05); h > 0; h -= 0.01)
			{
				double e = Math.Min(h, 0.01);
				for (int i = 0; i < 3; ++i)
				{
					double w = 9 + 2 * i; // mou et lourd : il revient en depassant un peu
					plie1[i] += (plie[i] * (-w * w) - plie1[i] * (2 * 0.45 * w)) * e;
					plie[i] += plie1[i] * e;
					double l = plie[i].Len(), max = i == 2 ? 0.85 : 0.6;
					if (l > max) { plie[i] *= max / l; plie1[i] *= 0.5; }
				}
			}
			Ressort(ref genoux, ref genoux1, 0, dt, 8, 0.5);
			garde = Math.Max(0, garde - dt * 0.9);
			recul *= Math.Exp(-dt * 4.5);
			Q4 T(V3 r) { double l = r.Len(); return l < 1e-6 ? Q4.Un : Q4.Axe(r * (1 / l), l); }
			double pas = Outils.Borne((recul.Len() - 0.25) / 0.9, 0, 1);
			if (pas > 0) // il recule d un pas ou deux pour ne pas tomber
			{
				phaseRecul -= recul.Len() * dt / 0.9;
				S.G[S.sexe + "lent"].Prendre(phaseRecul, b);
				foreach (string n in Jambes) { int i = S.G.os[n]; pose.r[i] = Q4.Entre(pose.r[i], b.r[i], pas); }
				S.Monde(pose);
			}
			V3 fg = S.P[S.G.os["L Foot"]], fd = S.P[S.G.os["R Foot"]];
			pose.bassin.y -= Outils.Borne(genoux, 0, 0.16) / S.jambe;
			S.Monde(pose);
			S.Tourner(pose, "Pelvis", T(plie[0]));
			S.Tourner(pose, "Spine", T(plie[1] * 0.55));
			S.Tourner(pose, "Spine2", T(plie[1] * 0.45));
			S.Tourner(pose, "Head", T(plie[2] - plie[1] * 0.3));
			foreach (string k in new[] { "L", "R" }) S.Tourner(pose, k + " UpperArm", T(plie1[1] * -0.035)); // les bras restent en arriere
			double g = garde * garde * 0.75 * (Coups.Contains(enCours) ? 0 : 1);
			if (g > 0.01) // il leve les bras pour se proteger
			{
				V3 t = S.P[S.G.os["Head"]];
				S.Viser(pose, "L UpperArm", "L Forearm", "L Hand", t + new V3(0.10, -0.02, 0.24), new V3(0.6, -1, 0.1), g);
				S.Viser(pose, "R UpperArm", "R Forearm", "R Hand", t + new V3(-0.12, -0.10, 0.20), new V3(-0.6, -1, 0.1), g * 0.9);
			}
			Planter(fg, fd, 1);
		}
		static readonly string[] Jambes = { "L Thigh", "R Thigh", "L Calf", "R Calf", "L Foot", "R Foot" };
		// ---------- les mains : chaque doigt a son ressort, aucun ne fait pareil
		readonly double[] pli = new double[10], pli1 = new double[10];
		protected readonly double[] prise = new double[2]; // 1 : la main tient quelque chose
		double tempsMain, poids;
		readonly double[] poignet = new double[2], poignet1 = new double[2], balance = new double[2], balance1 = new double[2], mainZ = new double[2];
		V3[] axeDoigt;
		public static V3[] AxesDoigts(Squelette S, Pose q, out V3[] longs, out V3[] paumes) // plier autour de ces axes ramene la pointe vers la paume
		{
			var axe = new V3[10];
			longs = new V3[2]; paumes = new V3[2]; // dans le repere de la main
			for (int c = 0; c < 2; ++c)
			{
				string k = c == 0 ? "L" : "R";
				int d1 = S.G.os[k + " Finger1"], d4 = S.G.os[k + " Finger4"], p0 = S.G.os[k + " Finger0"];
				V3 long_ = (q.r[d1] * S.place[S.G.os[k + " Finger11"]]).Norm(), large = S.place[d4] - S.place[d1];
				large = (large - long_ * large.Dot(long_)).Norm();
				V3 paume = large.Cross(long_).Norm(), pouce = S.place[p0] + q.r[p0] * S.place[S.G.os[k + " Finger01"]];
				if (paume.Dot(pouce - S.place[d1]) < 0) paume = paume * -1; // le pouce est du cote de la paume
				longs[c] = long_; paumes[c] = paume;
				for (int d = 0; d < 5; ++d)
				{
					V3 l = d == 0 ? (q.r[p0] * S.place[S.G.os[k + " Finger01"]]).Norm() : (q.r[S.G.os[k + " Finger" + d]] * S.place[S.G.os[k + " Finger" + d + "1"]]).Norm();
					axe[c * 5 + d] = l.Cross(d == 0 ? (paume + large * 0.8).Norm() : paume).Norm();
				}
			}
			return axe;
		}
		protected void Mains(double dt, double ferme, double force)
		{
			if (!S.G.os.ContainsKey("L Finger1")) return;
			Pose q = Repos();
			axeDoigt ??= AxesDoigts(S, q, out _, out _);
			tempsMain += dt;
			if (dt > 0 && enCours == "bouge") // le poignet traine derriere le bras, les doigts suivent
				for (int c = 0; c < 2; ++c)
				{
					string k = c == 0 ? "L" : "R";
					V3 m = S.P[S.G.os[k + " Hand"]] - S.P[S.G.os["Spine2"]];
					double va = Outils.Borne((m.z - mainZ[c]) / dt, -5, 5);
					mainZ[c] = m.z;
					Ressort(ref poignet[c], ref poignet1[c], Outils.Borne(va * 0.13, -0.45, 0.45), dt, 14, 0.45);
					Ressort(ref balance[c], ref balance1[c], Outils.Borne(m.z * 2.2 + va * 0.12, -0.8, 1), dt, 12, 0.6);
					S.Tourner(pose, k + " Hand", Q4.Axe(new V3(1, 0, 0), poignet[c]));
				}
			poids += (force - poids) * (1 - Math.Exp(-dt * 8));
			for (int i = 0; i < 10; ++i)
			{
				int c = i / 5, d = i % 5;
				string n = (c == 0 ? "L" : "R") + " Finger" + d;
				double vie = 0.10 * Math.Sin(tempsMain * (0.55 + 0.13 * d) + i * 2.1) + 0.06 * Math.Sin(tempsMain * (1.3 + 0.21 * d) + i * 4.7); // jamais tout a fait immobiles
				double but = ferme * (0.75 + 0.11 * d) + (enCours == "bouge" ? balance[c] * (0.20 + 0.05 * d) : 0) + a_[c] * 0.35 * Math.Min(1, v) + vie * (1 - 0.7 * prise[c]);
				but = but * (1 - prise[c]) + (1.05 - 0.05 * d) * prise[c];
				Ressort(ref pli[i], ref pli1[i], Outils.Borne(but, -0.15, 1.2), dt, 13 - d, 0.7);
				int o = S.G.os[n], o1 = S.G.os[n + "1"];
				double f = Math.Max(poids, prise[c]), x = pli[i] * (d == 0 ? 0.45 : 1);
				pose.r[o] = Q4.Entre(Q4.Axe(axeDoigt[i], vie * 0.5) * pose.r[o], Q4.Axe(axeDoigt[i], x * 1.15) * q.r[o], f);
				V3 axe1 = q.r[o].Inv() * axeDoigt[i];
				pose.r[o1] = Q4.Entre(Q4.Axe(axe1, vie * 0.6) * pose.r[o1], Q4.Axe(axe1, x * 1.45) * q.r[o1], f);
			}
			S.Monde(pose);
			S.tissu.Avancer(S, dt, enCours == "bouge" ? v : 0);
		}
		Pose repos_;
		Pose Repos()
		{
			if (repos_ != null) return repos_;
			repos_ = new Pose(S.place.Length);
			S.G[S.sexe + "debout"].Prendre(0, repos_);
			return repos_;
		}
		public void Bouger(double dt, double vitesse, double vire = 0) // vire : rad/s. marche et course : les pieds suivent la distance parcourue
		{
			Changer("bouge", 0.25);
			if (dt > 0)
			{
				// le buste part avant les jambes, les freine apres, et penche dans les virages : ressorts un peu mous
				double pousse = Outils.Borne((vitesse - v) / dt, -9, 9);
				Ressort(ref penche, ref penche1, Outils.Borne(pousse * 0.05, -0.20, 0.26), dt, 9, 0.55);
				Ressort(ref bord, ref bord1, Outils.Borne(-vire * vitesse * 0.030, -0.26, 0.26), dt, 8, 0.6);
				Ressort(ref regard, ref regard1, Outils.Borne(vire * 0.22, -0.7, 0.7), dt, 11, 0.8);
			}
			v = vitesse;
			temps += dt;
			int i = 1;
			while (i < allures.Count - 1 && allures[i].v < v) ++i;
			var (g0, v0) = allures[i - 1];
			var (g1, v1) = allures[i];
			double k = Outils.Borne((v - v0) / (v1 - v0), 0, 1), pas = (i == 1 ? g1.pas : g0.pas * (1 - k) + g1.pas * k) * S.jambe;
			phase += v * dt / (pas * (1 + foulee));
			if (phase >= 1) Foulee();
			phase -= Math.Floor(phase);
			Vivre(dt);
			g0.Prendre(i == 1 ? temps / g0.duree : phase, pose);
			g1.Prendre(phase, a);
			pose.Meler(a, i == 1 ? Math.Min(1, k * 1.6) : k);
			// une deuxieme animation, d un autre acteur, entre et sort au fil des foulees
			string n2 = v > 4.6 ? "m_sprintb" : v > 2.6 ? "m_courseb" : "m_marcheb";
			if (v > 0.4 && S.sexe == "m_" && S.G.A(n2))
			{
				S.G[n2].Prendre(phase + Decalage(n2, i == 1 ? g1 : k > 0.5 ? g1 : g0), a);
				a.bassin = new V3(a.bassin.x, pose.bassin.y, pose.bassin.z);
				foreach (string bras in Bras) { int i2 = S.G.os[bras]; a.r[i2] = Q4.Entre(pose.r[i2], a.r[i2], 0.15); } // ses bras sont trop ecartes : on garde surtout ses jambes et son dos
				pose.Meler(a, autre * 0.75 * Math.Min(1, (v - 0.4) * 2));
			}
			Poids();
			Finir(dt);
		}
		// ---------- un humain, pas une machine : chaque foulee change, il fatigue, il a ses petites manies
		static readonly string[] Bras = { "L Clavicle", "R Clavicle", "L UpperArm", "R UpperArm", "L Forearm", "R Forearm", "L Hand", "R Hand" };
		static int nes;
		static readonly Dictionary<(Geste, Geste), double> decalages = new Dictionary<(Geste, Geste), double>();
		double Decalage(string n, Geste avec) // cale les deux animations sur le meme pied
		{
			Geste g = S.G[n];
			if (decalages.TryGetValue((g, avec), out double d)) return d;
			var q = new Pose(S.place.Length);
			double[] Pied(Geste e)
			{
				var r = new double[32];
				for (int i = 0; i < 32; ++i) { e.Prendre(i / 32.0, q); S.Monde(q); r[i] = S.P[S.G.os["L Foot"]].z - S.P[S.G.os["R Foot"]].z; }
				return r;
			}
			double[] x = Pied(avec), y = Pied(g);
			double mieux = -1e9;
			for (int j = 0; j < 32; ++j)
			{
				double s = 0;
				for (int i = 0; i < 32; ++i) s += x[i] * y[(i + j) % 32];
				if (s > mieux) { mieux = s; d = j / 32.0; }
			}
			return decalages[(g, avec)] = d;
		}
		readonly Random des = new Random(7919 * ++nes);
		readonly double[] veut = new double[6], a_ = new double[6], va = new double[6]; // bras g, bras d, torsion, balance, saut, tete
		int encore;
		double autre, veutAutre;
		double foulee, fouleeVeut, souffle, temps2, manie = -1, prochaine = 4, montee, montee1;
		public double fatigue { get; private set; } // 0 a 1
		public double pente; // du sol devant lui
		int laquelle;
		double Alea() => des.NextDouble() * 2 - 1;
		void Foulee()
		{
			double k = 1 + fatigue * 0.8; // fatigue : moins regulier
			veut[0] = Alea() * 0.22 * k;
			veut[1] = Alea() * 0.22 * k;
			veut[2] = Alea() * 0.15 * k;
			veut[3] = Alea() * 0.10 * k;
			veut[4] = Alea() * 0.03 * k;
			veut[5] = Alea() * 0.18;
			if (--encore <= 0) { encore = 2 + des.Next(5); veutAutre = des.NextDouble() < 0.35 ? 0 : 0.25 + 0.75 * des.NextDouble(); } // quelques foulees, puis une autre facon
			fouleeVeut = Alea() * 0.07 * k;
		}
		void Vivre(double dt)
		{
			if (dt <= 0) return;
			fatigue = Outils.Borne(fatigue + (v > 3.2 ? dt / 28 * v / 5.5 : -dt / 16), 0, 1);
			souffle += dt * (1.6 + 4.5 * fatigue) * (1 + 0.1 * a_[5]); // respiration, rad/s
			autre += (veutAutre - autre) * (1 - Math.Exp(-dt * 2.5));
			foulee += (fouleeVeut - foulee) * (1 - Math.Exp(-dt * 5));
			for (int i = 0; i < 6; ++i) Ressort(ref a_[i], ref va[i], veut[i], dt, 7, 0.75);
			Ressort(ref montee, ref montee1, Outils.Borne(pente * 0.55, -0.22, 0.28) * Math.Min(1, v), dt, 6, 0.9);
			// de temps en temps seulement, et jamais en courant
			if (manie < 0) { prochaine -= dt; if (prochaine < 0 && v < 2.3) { manie = 0; laquelle = des.Next(5); temps2 = 1.5 + des.NextDouble(); } }
			else { manie += dt / temps2; if (manie >= 1 || v > 3) { manie = -1; prochaine = 8 + des.NextDouble() * 14; } }
		}
		double TorsionCourse() => 0.16 * Outils.Borne((S.P[S.G.os["R Foot"]].z - S.P[S.G.os["L Foot"]].z) / 0.7, -1, 1) * -1; // les epaules tournent contre les jambes
		void Humain(V3 X, V3 Y, V3 Z)
		{
			double c = Math.Min(1, v / 1.4), cours = Outils.Borne((v - 2.5) / 2, 0, 1), onde = Math.Sin(phase * 2 * Math.PI), air = Math.Sin(souffle);
			pose.bassin.y += (a_[4] * Math.Abs(onde) - 0.025 * fatigue * cours) * c;
			S.Monde(pose);
			S.Tourner(pose, "Pelvis", Q4.Axe(Y, a_[2] * 0.4 * c) * Q4.Axe(Z, a_[3] * onde * 0.6 * c));
			S.Tourner(pose, "Spine", Q4.Axe(X, montee + 0.20 * fatigue + 0.05 * cours) * Q4.Axe(Y, a_[2] * c) * Q4.Axe(Z, a_[3] * c));
			S.Tourner(pose, "Spine2", Q4.Axe(Y, -TorsionCourse() * cours) * Q4.Axe(X, 0.05 * fatigue - air * (0.008 + 0.035 * fatigue)) * Q4.Axe(Z, -a_[3] * 0.6 * c));
			S.Tourner(pose, "Head", Q4.Axe(X, -montee * 0.7 - 0.05 * fatigue + air * 0.03 * fatigue) * Q4.Axe(Y, a_[5] * c));
			foreach (string k in new[] { "L", "R" })
			{
				double s = k == "L" ? 1 : -1, bras = a_[k == "L" ? 0 : 1];
				S.Tourner(pose, k + " Clavicle", Q4.Axe(Z, s * (0.01 + 0.07 * fatigue) * (air + 0.4 * fatigue)));
				S.Tourner(pose, k + " UpperArm", Q4.Axe(X, bras * s * onde * (0.5 + cours) * c) * Q4.Axe(Z, s * bras * 0.10 * c));
				// vu dans GTA 5 et 6 : derriere le bras se deplie et l epaule monte, devant le coude se ferme
				V3 ep = S.P[S.G.os[k + " UpperArm"]], co = S.P[S.G.os[k + " Forearm"]], ma = S.P[S.G.os[k + " Hand"]];
				double ou = Outils.Borne((co.z - ep.z) / 0.20, -1, 1), droit = Math.Acos(Outils.Borne((co - ep).Norm().Dot((ma - co).Norm()), -1, 1));
				double plier = ou < 0 ? Math.Min(0.75 * -ou, Math.Max(0, droit - 0.35)) : -0.30 * ou;
				S.Tourner(pose, k + " Clavicle", Q4.Axe(Z, s * 0.07 * -ou * cours));
				S.Tourner(pose, k + " Forearm", Q4.Axe(X, (plier + 0.12 * fatigue - bras * 0.35) * cours));
			}
			if (manie < 0) return;
			double e = Math.Sin(manie * Math.PI);
			e *= e;
			if (laquelle == 0) // roule les epaules
				foreach (string k in new[] { "L", "R" })
				{
					double s = k == "L" ? 1 : -1, t = manie * 2 * Math.PI * 1.5 + (k == "L" ? 0 : 0.5);
					S.Tourner(pose, k + " Clavicle", Q4.Axe(Z, s * 0.24 * e * (0.6 + Math.Sin(t))) * Q4.Axe(Y, -s * 0.22 * e * Math.Cos(t)));
				}
			else if (laquelle == 1) // se redresse, ouvre la poitrine
			{
				S.Tourner(pose, "Spine", Q4.Axe(X, -0.11 * e));
				S.Tourner(pose, "Spine2", Q4.Axe(X, -0.13 * e));
				S.Tourner(pose, "L Clavicle", Q4.Axe(Y, -0.20 * e));
				S.Tourner(pose, "R Clavicle", Q4.Axe(Y, 0.20 * e));
				S.Tourner(pose, "Head", Q4.Axe(X, 0.10 * e));
			}
			else if (laquelle == 2) // regarde a cote
			{
				double s = temps2 > 2 ? 1 : -1;
				S.Tourner(pose, "Spine2", Q4.Axe(Y, s * 0.16 * e));
				S.Tourner(pose, "Head", Q4.Axe(Y, s * 0.75 * e));
			}
			else if (laquelle == 3) // penche la tete, detend le cou
				S.Tourner(pose, "Head", Q4.Axe(Z, 0.34 * e * Math.Sin(manie * 2 * Math.PI)) * Q4.Axe(X, 0.12 * e));
			else // s essuie le front
			{
				S.Tourner(pose, "Head", Q4.Axe(X, 0.16 * e));
				V3 t = S.P[S.G.os["Head"]], f = S.R[S.G.os["Head"]] * S.place[S.G.os["Head"]].Norm();
				S.Viser(pose, "R UpperArm", "R Forearm", "R Hand", t + f * 0.13 + new V3(-0.09 + 0.10 * Math.Sin(manie * 9), 0, 0.14), new V3(-1, -0.5, 0.2), e);
			}
		}
		double penche, penche1, bord, bord1, regard, regard1;
		public double raideur; // 0 a 1 : chacun a sa demarche
		static void Ressort(ref double x, ref double v, double but, double dt, double w, double amorti)
		{
			for (double h = Math.Min(dt, 0.05); h > 0; h -= 0.01) { double e = Math.Min(h, 0.01); v += ((but - x) * w * w - 2 * amorti * w * v) * e; x += v * e; }
		}
		void Poids()
		{
			S.Monde(pose);
			V3 X = new V3(1, 0, 0), Y = new V3(0, 1, 0), Z = new V3(0, 0, 1);
			double roule = Math.Sin(phase * 2 * Math.PI) * Math.Min(1, v) * (1 - raideur); // epaules contre bassin, tete stable
			S.Tourner(pose, "Pelvis", Q4.Axe(Z, bord) * Q4.Axe(X, penche * 0.35));
			S.Tourner(pose, "Spine", Q4.Axe(X, penche * 0.5) * Q4.Axe(Y, regard * 0.25 + roule * 0.045) * Q4.Axe(Z, roule * 0.03));
			S.Tourner(pose, "Spine2", Q4.Axe(X, penche * 0.4) * Q4.Axe(Y, regard * 0.25 + roule * 0.045));
			S.Tourner(pose, "Head", Q4.Axe(Y, regard * 0.6 - roule * 0.07) * Q4.Axe(X, -penche * 0.9) * Q4.Axe(Z, -bord * 0.7));
			Humain(X, Y, Z);
			foreach (string k in new[] { "L", "R" }) S.Tourner(pose, k + " UpperArm", Q4.Axe(X, penche1 * 0.06) * Q4.Axe(Z, (k == "L" ? 1 : -1) * 0.03 * Math.Min(1, v))); // les bras trainent
		}
		// ---------- le pied regarde le sol avant de se poser
		double solG, solD, basBassin;
		bool solConnu;
		public void OublierSol() { solConnu = false; }
		// haut(x, z) : hauteur du sol dans le monde. Sol plat : rien ne change. Trottoir, marche, pente : chaque pied a sa hauteur.
		public void PoserPieds(Func<double, double, double> haut, V3 pos, double cap, double dt)
		{
			double si = Math.Sin(cap), co = Math.Cos(cap);
			double H(double x, double z) => Outils.Borne(haut(pos.x + x * co + z * si, pos.z - x * si + z * co) - pos.y, -0.45, 0.45);
			double Pied(string k, out double pente)
			{
				V3 f = S.P[S.G.os[k + " Foot"]], o = S.P[S.G.os[k + " Toe0"]];
				double talon = H(f.x, f.z - 0.05), pointe = H(o.x, o.z + 0.06), m = Math.Max(talon, pointe);
				double leve = Outils.Borne((f.y - 0.11) / 0.10, 0, 1); // pied en l air : il va plus loin, on regarde deja la bas
				if (leve > 0 && v > 0.3) m = Math.Max(m, H(f.x, o.z + 0.06 + Math.Min(0.40, v * 0.16) * leve));
				double ecart = pointe - talon;
				pente = Math.Abs(ecart) < 0.09 ? Math.Atan2(ecart, 0.27) * (1 - leve) : 0; // le bord d une marche n est pas une pente
				return m;
			}
			pente = (H(0, 0.7) - H(0, -0.5)) / 1.2;
			double g = Pied("L", out double pg), d = Pied("R", out double pd);
			if (!solConnu) { solG = g; solD = d; basBassin = Math.Min(g, d); solConnu = true; }
			double Suivre(double x, double but) => x + (but - x) * (1 - Math.Exp(-dt * (but > x ? 30 : 14))); // monte vite, redescend doucement
			solG = Suivre(solG, g);
			solD = Suivre(solD, d);
			basBassin += (Outils.Borne(Math.Min(solG, solD), -0.32, 0.25) - basBassin) * (1 - Math.Exp(-dt * 10)); // la jambe basse doit toucher
			if (Math.Abs(solG) + Math.Abs(solD) + Math.Abs(basBassin) < 0.004) return;
			V3 cg = S.P[S.G.os["L Foot"]] + new V3(0, solG, 0), cd = S.P[S.G.os["R Foot"]] + new V3(0, solD, 0);
			pose.bassin.y += basBassin / S.jambe;
			S.Monde(pose);
			Planter(cg, cd, 1);
			if (pg != 0) S.Tourner(pose, "L Foot", Q4.Axe(new V3(1, 0, 0), -Outils.Borne(pg, -0.45, 0.45)));
			if (pd != 0) S.Tourner(pose, "R Foot", Q4.Axe(new V3(1, 0, 0), -Outils.Borne(pd, -0.45, 0.45)));
		}
		// pieds plantes : dans le repere de la personne
		protected void Planter(V3 gauche, V3 droit, double force)
		{
			S.Viser(pose, "L Thigh", "L Calf", "L Foot", gauche, new V3(0.25, 0.3, 1), force);
			S.Viser(pose, "R Thigh", "R Calf", "R Foot", droit, new V3(-0.25, 0.3, 1), force);
		}
		Geste Cherche(string n) => S.G.A(S.sexe + n) ? S.G[S.sexe + n] : S.G.A("m_" + n) ? S.G["m_" + n] : S.G[S.sexe + "debout"];
		public double DureeDe(string n) => Cherche(n).duree;
		public void Faire(string n, double u, double dt, double passage = 0.15) // un geste a un instant precis, u de 0 a 1
		{
			Changer(n, passage);
			Cherche(n).Prendre(u, pose);
			if (Coups.Contains(n)) { pose.bassin.x *= 0.3; pose.bassin.z *= 0.3; }
			Finir(dt);
		}
		public CorpsMou mou;
		double releve;
		public bool Tombe(double dt, ref V3 pos, ref double cap) // vrai quand il est debout
		{
			if (mou != null)
			{
				enCours = "mou";
				mou.Avancer(dt);
				mou.Ecrire(pose, cap, out pos);
				if (mou.Fini)
				{
					// la pose couchee prend la place du corps mou, dans le meme sens
					Cherche("leve").Prendre(0, a);
					double c = mou.CapPour(a);
					mou.Ecrire(pose, c, out pos);
					S.Monde(a);
					V3 d = Q4.Axe(new V3(0, 1, 0), c) * new V3(a.bassin.x * S.jambe, 0, a.bassin.z * S.jambe);
					pos -= d;
					pose.bassin += new V3(a.bassin.x, 0, a.bassin.z);
					cap = c;
					mou = null;
					releve = 0;
					Fondre(0.7);
					enCours = "leve";
					return false;
				}
				Finir(dt);
				return false;
			}
			releve += dt / (DureeDe("leve") * 1.25);
			double k = releve;
			Faire("leve", Outils.Borne(k - 0.045 * Math.Sin(k * 2 * Math.PI), 0, 1), dt); // lent a partir, lent a finir
			if (releve >= 1) essuie = 1;
			return releve >= 1;
		}
		public void Jouer(string n, double dt) // un geste sur place
		{
			Changer(n, 0.45);
			temps += dt;
			Geste g = Cherche(n);
			g.Prendre(temps / g.duree, pose);
			Finir(dt);
		}
	}

	public struct Habitacle // la voiture, dans son repere : siege du conducteur, demi largeur, hauteur du toit
	{
		public V3 siege;
		public double demi, toit, longueur;
		public V3 Poignee(double c, double angle) // tourne avec la portiere
		{
			double hx = demi - 0.05, hz = siege.z + 0.66, x = 0.08, z = -0.93, s = Math.Sin(angle), k = Math.Cos(angle);
			return new V3(c * (hx + x * k - z * s), toit * 0.60, hz + x * s + z * k);
		}
	}

	public class Heros : Bonhomme
	{
		public enum Etat { Volant, Pied, Rejoint, Entre, Sort, Saute, Chute, Vole }
		public Etat etat = Etat.Volant;
		public V3 pos; // a pied : dans le monde. En voiture : dans le repere de la voiture
		public double cap, portiere, cote = 1, t, volant;
		public Habitacle H;
		public double solPorte; // hauteur du sol a la portiere, dans le repere de la voiture
		public const double Duree = 3.4;
		public bool DansVoiture => etat == Etat.Volant || etat == Etat.Entre || etat == Etat.Sort || etat == Etat.Saute || etat == Etat.Vole;
		public double rythme = 1.25, arret; // vitesse du geste ; ou s arreter en sortant
		public double lutte; // le buste tire vers la portiere (+) ou s accroche (-)
		double vu, ts;

		public Heros(Squelette s) : base(s) { }
		public V3 Attente(double c) => new V3(c * (H.demi + 0.42), 0, H.siege.z - 0.12); // ou il se tient pour ouvrir
		public void Entrer(double c, double depart = 0) { etat = Etat.Entre; cote = c; t = vu = debut = depart; Fondre(0.25); }
		double debut;
		public void Sortir(double c) { etat = Etat.Sort; cote = c; t = Duree; vu = Duree; }

		// ---------- sauter en marche
		public void Sauter(double c) { etat = Etat.Saute; cote = c; ts = 0; Fondre(0.12); }
		void EnSaut(double dt) // la portiere s ouvre d un coup, il se jette dehors
		{
			ts += dt;
			portiere = 1.15 * Outils.Doux(0, 0.14, ts);
			double k = Outils.Doux(0.04, 0.40, ts);
			S.G["m_volant"].Prendre(0, pose);
			S.G["m_roule"].Prendre(0.02, a);
			pose.Meler(a, k * 0.8);
			S.Monde(pose);
			cap = cote * 0.35 * k;
			// il se couche vers l exterieur : la tete et les mains sortent d abord, les jambes trainent
			S.Tourner(pose, "Pelvis", Q4.Axe(new V3(0, 0, 1), -cote * 1.15 * k) * Q4.Axe(new V3(1, 0, 0), 0.25 * k));
			S.Tourner(pose, "Spine", Q4.Axe(new V3(0, 0, 1), -cote * 0.45 * Math.Sin(k * Math.PI)));
			pos = H.siege + new V3(cote * (H.demi + 0.35 - H.siege.x) * k, 0.12 * k + 0.08 * Math.Sin(k * Math.PI), 0) - Q4.Axe(new V3(0, 1, 0), cap) * S.P[0];
			if (ts >= 0.34) etat = Etat.Chute;
		}
		// ---------- tomber : corps mou, puis il se releve
		public void Tomber(V3 ou, double versCap, V3 vitesse, V3 tourne, double hasard, double attente)
		{
			etat = Etat.Chute;
			pos = ou;
			cap = versCap;
			mou = new CorpsMou(S, ou, versCap, vitesse, tourne, hasard) { attente = attente };
			Fondre(0.10);
		}
		public void Chuter(double dt) // pos et cap dans le monde
		{
			if (Tombe(dt, ref pos, ref cap)) { etat = Etat.Pied; Fondre(0.3); }
		}

		// ---------- tirer un conducteur dehors : cible dans le repere de la voiture
		// effort 0 a 1 : jambes ecartees, bassin bas et en arriere, buste tourne
		public void Tirer(double dt, V3 ou, double versCap, V3 mainG, V3 mainD, double force, double penche, double marche, double effort = 0, double torse = 0)
		{
			temps += dt;
			phase += marche * dt;
			S.G[S.sexe + "debout"].Prendre(temps / 6, pose);
			S.G[S.sexe + "lent"].Prendre(phase, a);
			pose.Meler(a, Outils.Borne(marche, 0, 0.9));
			S.Monde(pose);
			double ecart = Outils.Borne(effort, 0, 1);
			V3 fg = S.P[S.G.os["L Foot"]], fd = S.P[S.G.os["R Foot"]];
			pose.bassin += new V3(0.02, -0.13 * ecart, -0.16 * effort);
			S.Monde(pose);
			S.Tourner(pose, "Pelvis", Q4.Axe(new V3(0, 1, 0), torse * 0.35) * Q4.Axe(new V3(1, 0, 0), penche * 0.25));
			S.Tourner(pose, "Spine", Q4.Axe(new V3(0, 1, 0), torse * 0.35) * Q4.Axe(new V3(1, 0, 0), penche * 0.45));
			S.Tourner(pose, "Spine2", Q4.Axe(new V3(0, 1, 0), torse * 0.3) * Q4.Axe(new V3(1, 0, 0), penche * 0.3));
			S.Tourner(pose, "Head", Q4.Axe(new V3(1, 0, 0), -penche * 0.35));
			double plante = Outils.Borne(1 - marche * 1.2, 0, 1);
			Planter(fg * (1 - ecart) + new V3(0.17, fg.y, 0.26) * ecart, fd * (1 - ecart) + new V3(-0.20, fd.y, -0.30) * ecart, plante);
			cap = versCap;
			pos = ou + new V3(0, solPorte, 0);
			Q4 R = Q4.Axe(new V3(0, 1, 0), cap).Inv();
			S.Viser(pose, "L UpperArm", "L Forearm", "L Hand", R * (mainG - pos), new V3(0.9, -0.8, -0.35), force);
			S.Viser(pose, "R UpperArm", "R Forearm", "R Hand", R * (mainD - pos), new V3(-0.9, -0.8, -0.35), force);
			prise[0] = prise[1] = Outils.Borne((force - 0.6) * 3, 0, 1); // les doigts serrent quand la main est arrivee
			if (fonduReste > 0) Finir(dt); else Mains(dt, 0.1, 1);
			prise[0] = prise[1] = 0;
		}
		public V3 Os(string n) => pos + Q4.Axe(new V3(0, 1, 0), cap) * S.P[S.G.os[n]]; // place d un os dans le repere de pos

		public void EnVoiture(double dt)
		{
			if (etat == Etat.Saute) { EnSaut(dt); return; }
			if (etat == Etat.Volant) t = Duree;
			else t = Outils.Borne(t + (etat == Etat.Entre ? dt : -dt) * rythme, etat == Etat.Sort ? arret : 0, Duree);
			double D(double x, double y) => Outils.Doux(x, y, t);
			double c = cote, g = solPorte;
			double elan = Outils.Borne((t - 0.36) / 0.30, 0, 1), rebond = t > 0.66 && t < 1.2 ? 0.05 * Math.Sin((t - 0.66) * 14) * Math.Exp(-(t - 0.66) * 7) : 0;
			double claque = Outils.Borne((t - 2.92) / 0.34, 0, 1); // il tire, elle prend de la vitesse, elle claque
			portiere = etat == Etat.Volant ? 0 : Math.Max(0, 1.15 * (1 - (1 - elan) * (1 - elan)) + rebond) * (1 - claque * claque);
			// ou il est : devant la portiere, puis contre le siege, puis assis
			V3 p0 = Attente(c), p1 = new V3(c * (H.demi + 0.22), 0, H.siege.z - 0.02);
			double u = D(0.85, 1.40), assis = D(1.30, 2.05), rentre = D(1.95, 2.85);
			V3 d = p0 * (1 - u) + p1 * u + new V3(c * 0.16 * D(0.30, 0.70) * (1 - u), 0, 0);
			cap = c * (-Math.PI / 2 + D(0.80, 1.45) * 2.62 - rentre * (2.62 - Math.PI / 2)); // il passe par l avant, s assoit de cote, puis rentre les jambes
			double av = Outils.Borne((t - 0.85) / 0.55, 0, 1);
			phase += Math.Abs(t - vu) * (av > 0 && av < 1 ? 1.1 : 0);
			vu = t;
			temps += dt;
			S.G[S.sexe + "debout"].Prendre(temps / S.G[S.sexe + "debout"].duree, pose);
			S.G[S.sexe + "lent"].Prendre(phase, a);
			pose.Meler(a, 0.8 * Math.Sin(av * Math.PI));
			S.G["m_assis"].Prendre(temps / S.G["m_assis"].duree, a);
			pose.Meler(a, assis);
			S.G["m_volant"].Prendre(0, a);
			pose.Meler(a, rentre);
			S.Monde(pose);
			double tenir = D(0.02, 0.30) * (1 - D(0.80, 1.25));
			double penche = Math.Sin(Outils.Borne((t - 1.25) / 1.15, 0, 1) * Math.PI);
			S.Tourner(pose, "Spine", Q4.Axe(new V3(1, 0, 0), 0.62 * penche + 0.42 * tenir * (1 - penche)) * Q4.Axe(new V3(0, 1, 0), c * (0.30 * D(0.05, 0.32) - 0.62 * D(0.34, 0.60) + 0.32 * D(0.62, 1.05))));
			S.Tourner(pose, "Head", Q4.Axe(new V3(1, 0, 0), -0.15 * penche) * Q4.Axe(new V3(0, 1, 0), -c * 0.35 * tenir));
			if (tenir > 0) // un pied recule, le bassin descend, il tire avec le poids
			{
				V3 fg = S.P[S.G.os["L Foot"]], fd = S.P[S.G.os["R Foot"]];
				double e = tenir * D(0.15, 0.42);
				pose.bassin += new V3(0, -0.06 * e, -0.10 * e);
				S.Monde(pose);
				Planter(fg + new V3(0.07, 0, c > 0 ? 0.16 : -0.20) * e, fd + new V3(-0.07, 0, c > 0 ? -0.20 : 0.16) * e, e);
			}
			if (lutte != 0) { S.Tourner(pose, "Spine", Q4.Axe(new V3(0, 0, 1), -lutte)); S.Tourner(pose, "Head", Q4.Axe(new V3(0, 1, 0), 0.5)); }
			// le bassin va sur le siege ; il descend une fois au dessus
			Q4 R = Q4.Axe(new V3(0, 1, 0), cap);
			V3 hanches = S.P[0], debout = d + new V3(0, g, 0) + R * hanches;
			V3 but = debout * (1 - assis) + H.siege * assis;
			pos = but - R * hanches;
			V3 Chez(V3 q) => R.Inv() * (q - pos);
			// pieds : jamais sous le sol, ni sous le plancher
			foreach (string k in new[] { "L", "R" })
			{
				V3 f = pos + R * S.P[S.G.os[k + " Foot"]];
				double bas = (g * (1 - rentre) + 0.10 * rentre) + 0.09;
				if (f.y < bas) S.Viser(pose, k + " Thigh", k + " Calf", k + " Foot", Chez(new V3(f.x, bas, f.z)), new V3(k == "L" ? 0.15 : -0.15, 0.3, 1));
			}
			// main sur la poignee, puis sur la portiere, puis au volant
			string m = c > 0 ? "R" : "L", o = c > 0 ? "L" : "R";
			V3 Coude(string k) => new V3(k == "L" ? 0.7 : -0.7, -1, -0.35);
			double tirer = D(2.50, 2.85) * (1 - D(3.15, 3.4));
			S.Viser(pose, m + " UpperArm", m + " Forearm", m + " Hand", Chez(H.Poignee(c, portiere)), Coude(m), tenir);
			double vo = D(2.55, 3.35);
			foreach (string k in new[] { "L", "R" })
			{
				double s = k == "L" ? 1 : -1, w = volant * 0.9;
				V3 main = H.siege + new V3(0, 0.33, 0.43) + new V3(Math.Cos(w) * 0.165 * s, Math.Sin(w) * -0.165 * s * 0.9 + 0.03, Math.Sin(w) * 0.165 * s * 0.4);
				if (k == o && tirer > 0) main = main * (1 - tirer) + (H.Poignee(c, portiere) + new V3(-c * 0.10, -0.05, 0.25)) * tirer;
				S.Viser(pose, k + " UpperArm", k + " Forearm", k + " Hand", Chez(main), Coude(k), k == o ? Math.Max(vo, tirer) : vo);
			}
			prise[c > 0 ? 1 : 0] = Math.Max(Outils.Borne((tenir - 0.6) * 3, 0, 1), vo);
			prise[c > 0 ? 0 : 1] = Math.Max(Outils.Borne((tirer - 0.6) * 3, 0, 1), vo);
			Mains(dt, 0.15, 1);
			prise[0] = prise[1] = 0;
			if (etat == Etat.Entre && t >= Duree) etat = Etat.Volant;
			if (etat == Etat.Sort && arret == 0 && t <= 0) { etat = Etat.Pied; Fondre(0.25); }
			if (etat == Etat.Entre && t < debut + 0.25) { pose.Meler(vieille, 1 - (t - debut) / 0.25); S.Monde(pose); }
		}
	}
}
