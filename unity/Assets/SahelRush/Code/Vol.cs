// Prendre une voiture occupee : il ouvre, le conducteur s accroche au volant, il le sort, puis le conducteur le poursuit.
// Sans Unity : repere du jeu. La lutte se calcule dans le repere de la voiture, la poursuite dans le monde.
using System;

namespace Sahel
{
	public class Vol
	{
		public readonly Heros h, v; // le joueur, le conducteur
		public double T;
		public bool sorti; // le conducteur est dehors : a donner a Poursuivant
		public const double Ouvre = 0.85, Lutte = 1.35, Dehors = 0.62;
		public V3 jet, vrille; // vitesse du conducteur quand il est jete, repere de la voiture
		readonly double[] coups = new double[3]; // instants ou il tire
		bool tire;
		double reste;

		public Vol(Heros joueur, Heros conducteur, double hasard)
		{
			h = joueur;
			v = conducteur;
			v.H = h.H;
			v.solPorte = h.solPorte;
			v.etat = Heros.Etat.Volant;
			coups[0] = 0.22 + 0.10 * hasard;
			coups[1] = 0.66 + 0.14 * (1 - hasard);
			coups[2] = Lutte - 0.12; // le dernier l arrache
			jet = new V3(2.5 + 0.7 * hasard, 0.9, -0.5 - 0.9 * hasard);
			vrille = new V3(-1.2 + 2.0 * hasard, 1.6 - 3.0 * hasard, -2.4);
			h.Entrer(1);
		}

		double Coup(double t) // chaque coup monte vite et retombe lentement ; il prend de l elan juste avant
		{
			double f = 0;
			for (int i = 0; i < 3; ++i)
			{
				double u = t - coups[i], g = 0.7 + 0.25 * i;
				if (u > -0.16 && u < 0) f -= 0.35 * g * Math.Sin((u + 0.16) / 0.16 * Math.PI);
				if (u >= 0) f += g * (1 - Math.Exp(-u * 22)) * Math.Exp(-u * (i == 2 ? 1.0 : 4.5));
			}
			return f;
		}

		public bool Avancer(double dt) // vrai quand le joueur commence a s asseoir
		{
			T += dt * (T < Ouvre ? 1.3 : 1); // il arrive decide
			double demi = h.H.demi, sz = h.H.siege.z, a = -Math.PI / 2, t = T - Ouvre, f = t > 0 ? Coup(t) : 0;
			if (!sorti)
			{
				// il s accroche au volant : chaque coup le deporte, il se rattrape moins bien a chaque fois
				double fatigue = Outils.Borne(t / Lutte, 0, 1);
				double but = t <= 0 ? 0 : t < Lutte ? 0.40 * f - 0.14 * (1 - fatigue) * Outils.Doux(0, 0.3, t) : reste * Math.Max(0, 1 - (t - Lutte) * 4);
				if (t < Lutte) reste = but;
				v.lutte = but;
				if (t >= Lutte && v.etat == Heros.Etat.Volant) { v.rythme = (Heros.Duree - 1.15) / Dehors; v.arret = 1.15; v.Sortir(1); }
				v.EnVoiture(dt);
			}
			if (t < 0) { h.EnVoiture(dt); return false; }
			h.portiere = 1.15;
			V3 P(double x, double z) => new V3(demi + x, 0, sz + z);
			V3 p0 = h.Attente(1), corps = P(0.30, -0.10), cote = P(0.66, -0.78);
			V3 bras = v.Os("L Forearm"), epaule = v.Os("L UpperArm");
			if (t < Lutte)
			{
				double e = Outils.Doux(0, 0.28, t);
				if (!tire) { tire = true; h.etat = Heros.Etat.Vole; h.Fondre(0.2); }
				h.Tirer(dt, (p0 + new V3(0.16, 0, 0)) * (1 - e) + corps * e, a, bras, epaule, e, (0.72 - 0.38 * f) * e, 0.5 * (1 - e), e * (0.45 + 0.75 * f), 0.30 * f);
				return false;
			}
			t -= Lutte;
			if (t < Dehors) // tout son corps pivote et jette le conducteur
			{
				double e = Outils.Doux(0, Dehors, t), vite = Outils.Borne(t / Dehors, 0, 1);
				vite *= vite;
				h.Tirer(dt, corps * (1 - e) + cote * e, a * (1 - vite) + 0.35 * vite, bras, epaule, 1 - 0.15 * vite, 0.50 * (1 - e) + 0.28, 0, 1, 0.45 + 0.55 * e);
				return false;
			}
			if (!sorti) { sorti = true; h.Fondre(0.16); }
			t -= Dehors;
			// les bras suivent le lancer, il reprend son equilibre, puis va au siege
			double s = Math.Exp(-t * 5), r = Outils.Doux(0.30, 0.85, t);
			V3 loin = new V3(demi + 1.35, 1.15 + h.solPorte, sz - 0.25);
			V3 fin = P(0.42 + 0.16, -0.12);
			double c0 = 0.35 + 0.75 * (1 - Math.Exp(-t * 7));
			h.Tirer(dt, cote * (1 - r) + fin * r, c0 * (1 - r) + a * r, loin, loin + new V3(0, -0.15, -0.2), 0.75 * s, 0.30 * s + 0.08, Math.Sin(r * Math.PI), s, 0.9 * s);
			if (t < 0.85) return false;
			h.Entrer(1, Ouvre);
			return true;
		}
	}

	public class Poursuivant // dans le monde
	{
		public readonly Bonhomme b;
		public V3 pos;
		public double cap, temps;
		public enum Etat { Tombe, Court, Tape, Renonce }
		public Etat etat = Etat.Tombe;
		public bool Fini => etat == Etat.Renonce && temps > 25;
		double poursuite, v, vire, attend;
		readonly Random des = new Random();
		string geste = "coup";
		bool porte;
		public bool contreJoueur; // vrai : un vrai combat, faux : il tape a la vitre
		public double frappe; // > 0 pendant une image : son coup arrive
		public double hautCoup, coteCoup;
		public int chutes;
		public Poursuivant(Bonhomme b, V3 pos, double cap) { this.b = b; this.pos = pos; this.cap = cap; b.Fondre(0.2); etat = Etat.Court; } // un passant qu on a frappe
		// il prend un coup : sens dans le monde
		public void Prendre(V3 sens, double haut, double cote, double force)
		{
			if (etat == Etat.Tombe) return;
			V3 l = Q4.Axe(new V3(0, 1, 0), cap).Inv() * sens;
			attend = 0.35 + 0.5 * des.NextDouble();
			porte = true; // son propre coup est casse
			if (etat == Etat.Tape) temps = 9;
			if (!b.Encaisser(l, haut, cote, force)) return;
			b.Reprendre();
			b.mou = new CorpsMou(b.S, pos, cap, sens * (1.6 + 1.2 * force) + new V3(0, 0.5, 0), new V3(0, 1, 0).Cross(sens) * (2.5 * haut) + new V3(0, cote * 3, 0), des.NextDouble()) { attente = 0.5 + 0.9 * des.NextDouble() };
			++chutes;
			v = 0;
			Passer(Etat.Tombe);
		}

		public Poursuivant(Bonhomme b, V3 pos, double cap, V3 vitesse, V3 tourne, double hasard)
		{
			this.b = b;
			this.pos = pos;
			this.cap = cap;
			b.Fondre(0.10);
			b.mou = new CorpsMou(b.S, pos, cap, vitesse, tourne, hasard) { attente = 0.15 + 0.5 * hasard };
		}
		void Passer(Etat e) { etat = e; temps = 0; }

		// cible : la portiere, ou le joueur s il est a pied. Rend le deplacement voulu ; le decor est gere par Unity.
		public V3 Avancer(double dt, V3 cible)
		{
			temps += dt;
			frappe = 0;
			V3 f = new V3(Math.Sin(cap), 0, Math.Cos(cap)), d = cible - pos, pousse = Q4.Axe(new V3(0, 1, 0), cap) * b.recul * dt;
			d.y = 0;
			double loin = d.Len();
			if (etat == Etat.Tombe)
			{
				V3 avant = pos;
				if (b.Tombe(dt, ref pos, ref cap)) { b.Fondre(0.3); Passer(chutes >= 2 ? Etat.Renonce : Etat.Court); }
				V3 fait = pos - avant;
				pos = avant;
				return fait;
			}
			poursuite += dt;
			double reste = Math.IEEERemainder(Math.Atan2(d.x, d.z) - cap, 2 * Math.PI);
			vire = Outils.Borne(reste * 9, -6, 6);
			if (Math.Abs(vire * dt) > Math.Abs(reste)) vire = reste / dt;
			cap += vire * dt;
			if (etat != Etat.Renonce && (poursuite > 30 || loin > 70)) { Passer(Etat.Renonce); }
			if (etat == Etat.Court)
			{
				v += Outils.Borne(5.2 * Math.Max(0.1, Math.Cos(reste)) - v, -12 * dt, 5 * dt);
				b.Bouger(dt, v, vire);
				if (loin < (contreJoueur ? 0.95 : 0.75)) { Passer(Etat.Tape); attend = 0.1 + 0.3 * des.NextDouble(); temps = 9; }
				return f * Math.Min(v * dt, loin) + pousse;
			}
			if (etat == Etat.Tape) // il frappe a la vitre
			{
				v = 0;
				double duree = b.DureeDe(geste) * 0.95, u = temps / duree;
				if (u < 1) // le coup part lentement, claque, revient
				{
					b.Faire(geste, u, dt, 0.10);
					if (!porte && u > Bonhomme.Impact(geste)) { porte = true; frappe = (geste == "crochet" ? 1.25 : geste == "direct" ? 1.0 : 0.7) * (0.8 + 0.4 * des.NextDouble()); hautCoup = des.NextDouble() < 0.65 ? 0.9 : 0.15; coteCoup = (geste == "coup" ? 0.4 : -0.7) * (0.6 + 0.6 * des.NextDouble()); }
					return f * (u > 0.05 && u < Bonhomme.Impact(geste) && loin > 0.62 ? 1.6 * dt : 0) + pousse;
				}
				if (loin > 1.5) { Passer(Etat.Court); return pousse; }
				attend -= dt; // entre deux coups il bouge, il regarde, jamais le meme rythme
				double ecart = loin - (contreJoueur ? 0.95 : 0.7), va = Outils.Borne(ecart * 2, -0.5, 0.9);
				b.Bouger(dt, Math.Abs(va) < 0.1 ? 0 : Math.Abs(va), vire);
				if (attend < 0) { temps = 0; porte = false; geste = Bonhomme.Coups[des.Next(3)]; attend = 0.25 + 0.9 * des.NextDouble() * des.NextDouble() + 0.3 * b.sonne; }
				return f * (va * dt) + pousse;
			}
			v = Math.Max(0, v - 4 * dt); // essouffle, il rale
			if (v > 0.1) b.Bouger(dt, v); else b.Jouer("discute", dt);
			return f * (v * dt) + pousse;
		}
	}
}
