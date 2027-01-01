// Chute libre : le corps est un ensemble de points lies (os), pousse par la gravite et le sol. Aucune chute n est pareille.
// Un peu de muscle : bras ecartes en l air, puis il se protege ; au sol il devient mou, puis reprend ses esprits.
// Sans Unity : repere du jeu, x gauche, y haut, z avant.
using System;

namespace Sahel
{
	public class CorpsMou
	{
		const int B = 0, N = 1, T = 2, SL = 3, SR = 4, HL = 5, HR = 6, EL = 7, ER = 8, ML = 9, MR = 10, KL = 11, KR = 12, FL = 13, FR = 14, NB = 15;
		static readonly string[] noms = { "Pelvis", "Neck", "Head", "L UpperArm", "R UpperArm", "L Thigh", "R Thigh", "L Forearm", "R Forearm", "L Hand", "R Hand", "L Calf", "R Calf", "L Foot", "R Foot" };
		static readonly double[] rayon = { 0.11, 0.07, 0.10, 0.09, 0.09, 0.11, 0.11, 0.045, 0.045, 0.04, 0.04, 0.06, 0.06, 0.07, 0.07 };
		static readonly double[] leger = { 0.35, 0.6, 0.8, 0.6, 0.6, 0.45, 0.45, 1.3, 1.3, 1.7, 1.7, 0.9, 0.9, 1.2, 1.2 }; // inverse de la masse

		struct Lien { public int a, b; public double l, k; public int sens; } // sens 0 : fixe, 1 : au moins l, -1 : au plus l
		readonly Lien[] liens;
		readonly V3[] p = new V3[NB], vieux = new V3[NB], garde = new V3[NB], tend = new V3[NB];
		readonly Squelette S;
		readonly Pose repos, muscle, sortie;
		readonly int[] os = new int[NB];
		readonly double grain;
		double reste, depuis, calme;
		public double temps { get; private set; }
		public double sol; // hauteur du sol sous lui
		public V3 Centre => p[B];
		public double Vitesse { get; private set; }
		public bool Touche { get; private set; }
		public bool Fini { get; private set; } // couche sur le dos, pret a se relever
		public double attente; // combien de temps il reste sonne

		static V3 Bout(Squelette S) => S.P[S.G.os["Head"]] + S.R[S.G.os["Head"]] * (S.place[S.G.os["Head"]].Norm() * 0.13);

		// part de la pose actuelle, avec sa vitesse et une rotation (rad/s) autour du bassin
		public CorpsMou(Squelette S, V3 pos, double cap, V3 vitesse, V3 tourne, double hasard)
		{
			this.S = S;
			grain = hasard * 6.283;
			int n = S.place.Length;
			repos = new Pose(n); muscle = new Pose(n); sortie = new Pose(n);
			Q4 R = Q4.Axe(new V3(0, 1, 0), cap);
			for (int i = 0; i < NB; ++i) { os[i] = S.G.os[noms[i]]; p[i] = pos + R * (i == T ? Bout(S) : S.P[os[i]]); }
			for (int i = 0; i < NB; ++i) vieux[i] = p[i] - (vitesse + tourne.Cross(p[i] - p[B])) * Pas;
			sol = pos.y;
			S.G[S.sexe + "debout"].Prendre(0.2, repos);
			S.Monde(repos);
			V3 Q(int i) => i == T ? Bout(S) : S.P[os[i]];
			double L(int a, int b) => (Q(a) - Q(b)).Len();
			var l = new System.Collections.Generic.List<Lien>();
			void Os(int a, int b, double k = 1) => l.Add(new Lien { a = a, b = b, l = L(a, b), k = k });
			void Min(int a, int b, double m, double k = 0.5) => l.Add(new Lien { a = a, b = b, l = m, k = k, sens = 1 });
			void Max(int a, int b, double m, double k = 0.5) => l.Add(new Lien { a = a, b = b, l = m, k = k, sens = -1 });
			Os(B, HL); Os(B, HR); Os(HL, HR); Os(SL, SR); Os(N, SL); Os(N, SR); Os(N, T);
			Os(B, N, 0.45); Os(SL, HL, 0.06); Os(SR, HR, 0.06); Os(SL, HR, 0.04); Os(SR, HL, 0.04); // le dos plie et se tord un peu
			Os(SL, EL); Os(SR, ER); Os(EL, ML); Os(ER, MR); Os(HL, KL); Os(HR, KR); Os(KL, FL); Os(KR, FR);
			double bras = L(SL, EL) + L(EL, ML), jambe = L(HL, KL) + L(KL, FL);
			Min(SL, ML, bras * 0.36); Min(SR, MR, bras * 0.36); Min(HL, FL, jambe * 0.42); Min(HR, FR, jambe * 0.42);
			Min(T, SL, 0.20); Min(T, SR, 0.20); Min(T, B, L(B, N) + 0.03, 0.3);
			Min(B, N, L(B, N) * 0.78); Min(SL, HL, L(SL, HL) * 0.62); Min(SR, HR, L(SR, HR) * 0.62); // mais pas trop
			Min(KL, KR, 0.15); Min(FL, FR, 0.14); Min(KL, SL, 0.30); Min(KR, SR, 0.30); Min(EL, B, 0.24); Min(ER, B, 0.24); Min(ML, B, 0.22); Min(MR, B, 0.22);
			Max(KL, SL, L(KL, SL) * 1.02); Max(KR, SR, L(KR, SR) * 1.02); Max(KL, KR, jambe * 0.85);
			liens = l.ToArray();
		}

		const double Pas = 1 / 240.0;
		public void Decaler(V3 d, bool mur) // pousse hors d un mur : il perd sa vitesse vers le mur
		{
			if (d.Len() < 1e-6) return;
			V3 n = d.Norm();
			for (int i = 0; i < NB; ++i)
			{
				V3 v = p[i] - vieux[i];
				double k = v.Dot(n);
				if (mur && k < 0) v -= n * (k * 1.25);
				p[i] += d;
				vieux[i] = p[i] - v;
			}
		}

		V3 Devant() => (p[SL] - p[SR] + p[HL] - p[HR]).Cross((p[N] - p[B]).Norm()).Norm(); // ou regarde le ventre
		static Repere Base(V3 cote, V3 haut)
		{
			var R = new Repere();
			R.y = haut.Norm();
			R.z = cote.Cross(R.y).Norm();
			R.x = R.y.Cross(R.z).Norm();
			return R;
		}
		static Q4 Tour(in Repere a, in Repere b) // amene a sur b
		{
			Q4 q = Q4.Vers(a.y, b.y);
			V3 x = q * a.x;
			double s = b.y.Dot(x.Cross(b.x)), c = x.Dot(b.x);
			return Q4.Axe(b.y, Math.Atan2(s, c)) * q;
		}

		void Muscles(double force, Pose veut) // tire doucement les membres vers une pose, sans pousser le corps entier
		{
			S.Monde(veut);
			Repere a = Base(S.P[os[SL]] - S.P[os[SR]] + S.P[os[HL]] - S.P[os[HR]], S.P[os[N]] - S.P[os[B]]), b = Base(p[SL] - p[SR] + p[HL] - p[HR], p[N] - p[B]);
			Q4 q = Tour(a, b);
			for (int i = 0; i < NB; ++i) tend[i] = p[B] + q * ((i == T ? Bout(S) : S.P[os[i]]) - S.P[os[B]]);
		}

		void Petit(double force)
		{
			bool touche = false;
			double frein = Touche ? 0.9975 - 0.02 * Outils.Borne(1 - Vitesse / 1.5, 0, 1) - 0.006 * Outils.Borne((temps - 1.8) / 2, 0, 1) : 0.9997; // a bout de course, tout se pose
			for (int i = 0; i < NB; ++i)
			{
				V3 v = (p[i] - vieux[i]) * frein;
				vieux[i] = p[i];
				p[i] += v + new V3(0, -9.81 * Pas * Pas, 0);
			}
			if (force > 0)
			{
				V3 m = default;
				double w = 0;
				for (int i = T; i < NB; ++i) { V3 d = (tend[i] - p[i]) * force; p[i] += d; m += d * (1 / leger[i]); }
				for (int i = 0; i < NB; ++i) w += 1 / leger[i];
				for (int i = 0; i < NB; ++i) p[i] -= m * (1 / w); // la quantite de mouvement reste la meme
			}
			V3 f = Devant();
			for (int tour = 0; tour < 7; ++tour)
			{
				foreach (Lien q in liens)
				{
					V3 d = p[q.b] - p[q.a];
					double l = Math.Max(1e-6, d.Len()), e = l - q.l;
					if (q.sens > 0 && e >= 0 || q.sens < 0 && e <= 0) continue;
					double wa = leger[q.a], wb = leger[q.b];
					d *= e / l * q.k / (wa + wb);
					p[q.a] += d * wa;
					p[q.b] -= d * wb;
				}
				// genoux vers l avant, coudes vers l arriere
				Plier(HL, KL, FL, f, 1); Plier(HR, KR, FR, f, 1); Plier(SL, EL, ML, f, -1); Plier(SR, ER, MR, f, -1);
				for (int i = 0; i < NB; ++i)
				{
					double h = sol + rayon[i] - p[i].y;
					if (h <= 0) continue;
					touche = true;
					p[i].y += h;
					V3 t = p[i] - vieux[i];
					double tl = Math.Sqrt(t.x * t.x + t.z * t.z);
					if (tl > 1e-9) { double k = Math.Min(1, (h * 1.1 + 0.00003) / tl); p[i].x -= t.x * k; p[i].z -= t.z * k; }
				}
			}
			for (int i = 0; i < NB; ++i) // petit rebond, et pas de vitesse folle
			{
				V3 v = p[i] - vieux[i];
				if (p[i].y <= sol + rayon[i] + 1e-6 && v.y > 0) { v.y *= 0.45; vieux[i].y = p[i].y - v.y; }
			}
			if (touche) { if (!Touche) depuis = 0; Touche = true; }
		}
		void Plier(int a, int b, int c, V3 f, double sens)
		{
			V3 m = (p[a] + p[c]) * 0.5;
			double d = (p[b] - m).Dot(f) * sens;
			if (d >= -0.01) return;
			V3 k = f * (sens * (-d - 0.01) * 0.25);
			p[b] += k;
			p[a] -= k * 0.3;
			p[c] -= k * 0.5;
		}

		public void Avancer(double dt)
		{
			temps += dt;
			depuis += dt;
			V3 avant = p[B];
			for (int i = 0; i < NB; ++i) garde[i] = p[i];
			// ce que veut le corps
			double force;
			double souffle = Math.Sin(temps * 9 + grain) * 0.5 + Math.Sin(temps * 14.3 + grain * 2) * 0.5;
			if (!Touche) { S.G["m_roule"].Prendre(0.03, muscle); force = 0.012; } // plonge, les mains devant
			else
			{
				S.G["m_roule"].Prendre(0.50 + 0.10 * souffle, muscle); // se met en boule, plus ou moins
				double boule = Outils.Borne((Vitesse - 1.0) / 5, 0, 1);
				muscle.Meler(repos, 0.65 - 0.50 * boule);
				force = 0.0090 * boule; // a bout de course il ne force plus
			}
			Muscles(force, muscle);
			reste += dt;
			while (reste >= Pas)
			{
				reste -= Pas;
				Petit(force);
				for (int i = 0; i < NB; ++i) tend[i] += p[i] - vieux[i];
			}
			double v = 0;
			for (int i = 0; i < NB; ++i) v += (p[i] - garde[i]).Len();
			Vitesse += (v / NB / Math.Max(dt, 1e-4) - Vitesse) * Math.Min(1, dt * 12);
			if (Touche && Vitesse < 0.9 || temps > 4.5) calme += dt;
			if (calme > 0.45 + attente) Retourner(dt);
		}

		void Retourner(double dt) // il roule sur le dos avant de se relever
		{
			V3 axe = p[N] - p[B];
			axe.y = 0;
			axe = axe.Norm();
			V3 f = Devant();
			f = (f - axe * f.Dot(axe)).Norm();
			double a = Math.Atan2(new V3(0, 1, 0).Cross(f).Dot(axe), f.y); // 0 : sur le dos
			if (sens == 0) sens = a > 0 ? -1 : 1; // il choisit un cote et n en change plus
			if (Math.Abs(a) > 2.4 && a * sens > 0) a = -sens * (2 * Math.PI - Math.Abs(a));
			elan = Math.Min(elan + dt * 5, 9); // il force de plus en plus jusqu a y arriver
			double d = Outils.Borne(-a, -elan * dt, elan * dt);
			Q4 q = Q4.Axe(axe, d);
			V3 c = p[B], roule = new V3(0, 1, 0).Cross(axe) * (-d * 0.12);
			for (int i = 0; i < NB; ++i) { V3 w = p[i] - vieux[i]; p[i] = c + q * (p[i] - c) + roule; vieux[i] = p[i] - w * 0.9; }
			if (Math.Abs(a) < 0.35) Fini = true;
		}
		double elan, sens;

		// ecrit la pose ; les points restent dans le monde, le repere de la personne est au sol sous le bassin
		public void Ecrire(Pose s, double cap, out V3 pos)
		{
			pos = new V3(p[B].x, sol, p[B].z);
			Q4 R = Q4.Axe(new V3(0, 1, 0), cap).Inv();
			V3 o = pos;
			V3 C(int i) => R * (p[i] - o);
			s.Copier(repos);
			S.Monde(s);
			V3 Q(int i) => i == T ? Bout(S) : S.P[os[i]];
			// bassin, puis le dos en trois morceaux, puis les membres
			V3 dos = C(N) - C(B);
			S.Tourner(s, "Pelvis", Tour(Base(Q(HL) - Q(HR), Q(N) - Q(B)), Base(C(HL) - C(HR), dos)));
			Q4 buste = Tour(Base(Q(SL) - Q(SR), Q(N) - Q(B)), Base(C(SL) - C(SR), dos));
			foreach (string k in new[] { "Spine", "Spine1", "Spine2" }) S.Tourner(s, k, Q4.Entre(Q4.Un, buste, 1 / 3.0));
			void Os(string nom, int a, int b) => S.Tourner(s, nom, Q4.Vers(Q(b) - Q(a), C(b) - C(a)));
			S.Tourner(s, "Head", Q4.Vers(Q(T) - Q(N), C(T) - C(N)));
			Os("L UpperArm", SL, EL); Os("L Forearm", EL, ML); Os("R UpperArm", SR, ER); Os("R Forearm", ER, MR);
			Os("L Thigh", HL, KL); Os("L Calf", KL, FL); Os("R Thigh", HR, KR); Os("R Calf", KR, FR);
			s.bassin = C(B) * (1 / S.jambe);
			S.Monde(s);
		}
		public double CapPour(Pose couche) // le cap qui met la pose couchee dans le meme sens que lui
		{
			S.Monde(couche);
			V3 a = S.P[os[N]] - S.P[os[B]], b = p[N] - p[B];
			return Math.Atan2(b.x, b.z) - Math.Atan2(a.x, a.z);
		}
	}
}
