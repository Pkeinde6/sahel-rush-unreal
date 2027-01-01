// Gagner sa vie a Dakar : taxi et livraison, l argent, les clients, et ce que disent les gens dans la rue.
using System;
using System.Collections.Generic;
using Sahel;
using UnityEngine;

namespace Sahel
{
	public class Travail // la logique seule, sans Unity
	{
		public enum Metier { Aucun, Taxi, Livraison }
		public enum Etape { Cherche, Attend, Monte, Roule, Descend }
		public Metier metier;
		public Etape etape;
		public int argent, courses, serie;
		public double humeur, duree, prevu, prix, distance, arret;
		public Passant client;
		public P2 but; // ou il faut s arreter, sur la route
		P2 porte; // ou va le client, sur le trottoir
		public string lieu = "", mot = "", info = "";
		public double temps; // combien de temps le mot reste
		public Action<P2> Guider = p => { };
		readonly Rue R;
		readonly Carte C;
		uint graine = 90210;
		double attente;
		P2 vit;

		public Travail(Rue r, Carte c, int argent, int graine) { R = r; C = c; this.argent = argent; this.graine = (uint)graine | 1; }
		double Hasard() { graine ^= graine << 13; graine ^= graine >> 17; graine ^= graine << 5; return (graine % 1000000) / 1e6; }
		T Un<T>(IList<T> L) => L[Math.Min((int)(Hasard() * L.Count), L.Count - 1)];
		void Dit(string t, double d = 5) { mot = t; temps = d; }
		public static string Francs(double f) => ((int)f).ToString("N0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', ' ') + " F";

		public void Choisir(Metier m)
		{
			Lacher();
			metier = m;
			etape = Etape.Cherche;
			attente = 1.5;
			serie = 0;
			info = m == Metier.Taxi ? "Roule : un client va te faire signe" : m == Metier.Livraison ? "On te cherche une commande" : "";
		}
		void Lacher()
		{
			if (client != null) R.Liberer(client, client.chemin < 0);
			client = null;
		}

		static readonly Dictionary<string, string> Noms = new Dictionary<string, string> { ["pharmacie"] = "la pharmacie", ["banque"] = "la banque", ["restaurant"] = "le restaurant", ["cafe"] = "le café", ["marche"] = "le marché", ["boutique"] = "la boutique", ["coiffeur"] = "le salon de coiffure", ["multiservices"] = "le multiservices", ["pret_a_porter"] = "le magasin d'habits", ["superette"] = "la supérette", ["kiosque_vert"] = "le kiosque" };
		static readonly string[] Cuisine = { "restaurant", "cafe", "marche", "pharmacie", "superette" };

		// le bord de route le plus proche d un lieu : la ou une voiture peut s arreter
		public P2 Bord(P2 p, out double loin)
		{
			double m = 1e9;
			P2 r = p;
			foreach (var f in R.plan.files)
				for (double s = 4; s < f.t.Longueur - 4; s += 3) { P2 q = f.t.A(s); double d = (q - p).Len(); if (d < m) { m = d; r = q; } }
			loin = m;
			return r;
		}
		bool Destination(P2 moi, double pres, double loin, Func<string, bool> ok)
		{
			for (int e = 0; e < 40; ++e)
			{
				Carte.Lieu l = Un(C.lieux);
				double d = (l.p - moi).Len();
				if (!ok(l.genre) || d < pres || d > loin) continue;
				P2 b = Bord(l.p, out double ecart);
				string rue = C.NomRue(b, 30);
				if (ecart > 35 || rue == "") continue; // un vrai lieu, dans une vraie rue connue
				but = b;
				porte = l.p;
				lieu = (Noms.TryGetValue(l.genre, out string n) ? n : "le commerce") + ", " + rue;
				return true;
			}
			return false;
		}

		public void Secousse(double force) // un choc ou un virage trop sec, m/s
		{
			if (metier == Metier.Aucun || etape != Etape.Roule || force < 2.5) return;
			humeur -= Math.Min(0.5, force * 0.05);
			if (metier == Metier.Taxi) Dit(humeur <= 0 ? "Arrête-toi ! Je descends ici." : Un(new[] { "Hé, doucement chauffeur !", "Attention, il y a des gens !", "Tu veux nous tuer ou quoi ?" }), 3);
			else Dit("Le colis a pris un coup", 3);
		}

		public void Avancer(double dt, in Boite j, P2 v, bool auVolant)
		{
			temps -= dt;
			if (metier == Metier.Aucun) { vit = v; return; }
			if (auVolant) Secousse((v - vit).Len());
			vit = v;
			double vitesse = v.Len();
			arret = vitesse < 0.8 && auVolant ? arret + dt : 0;
			if (etape == Etape.Cherche)
			{
				attente -= dt;
				if (attente > 0 || !auVolant) return;
				attente = 1;
				if (metier == Metier.Taxi) Trouver(j); else Commande(j);
				return;
			}
			if (etape == Etape.Attend)
			{
				if (metier == Metier.Livraison)
				{
					if ((j.c - but).Len() < 12 && arret > 1.2) Partir(j.c);
					return;
				}
				double d = (client.pos - j.c).Len();
				if (d > 190) { Lacher(); etape = Etape.Cherche; info = "Ce client est trop loin, un autre va te faire signe"; return; }
				if (d < 11 && arret > 0.5)
				{
					client.appelle = false;
					etape = Etape.Monte;
					attente = 9;
					Dit(Un(new[] { "Nanga def ! Tu vas vers", "Salam chauffeur, je vais à", "Bonjour, tu me déposes à" }) + " " + lieu + " ? " + Francs(prix) + ", d'accord ?", 6);
				}
				return;
			}
			if (etape == Etape.Monte)
			{
				if (vitesse > 2) { client.vers = null; client.appelle = true; etape = Etape.Attend; Dit("Hé ! Attends-moi !", 3); return; }
				P2 droite = j.av.Cote(); // il monte du cote ou il est, a l arriere
				double cote = (client.pos - j.c).Dot(droite) >= 0 ? 1 : -1;
				P2 b = j.c + droite * (cote * (j.w + 0.45)) - j.av * 0.5;
				bool coince = (client.pos - j.c).Dot(droite) * cote < j.w + 0.2; // devant ou derriere : il fait le tour
				client.vers = coince ? j.c + droite * (cote * (j.w + 0.7)) + j.av * (Math.Sign((client.pos - j.c).Dot(j.av)) * (j.l + 0.6)) : b;
				attente -= dt;
				if ((client.pos - b).Len() > 0.45 && attente > 0) return;
				client.vers = null;
				client.chemin = -1;
				client.pos = new P2(1e6, 1e6);
				Partir(j.c);
				return;
			}
			if (etape == Etape.Roule)
			{
				duree += dt;
				if (humeur <= 0)
				{
					if (arret > 0.3 || metier == Metier.Livraison) { serie = 0; Finir(j, 0); }
					return;
				}
				if ((j.c - but).Len() > 15 || arret < 0.6) return;
				double k = Math.Max(0, Math.Min(1, (prevu * 1.5 - duree) / (prevu * 0.5))); // 1 : a l heure, 0 : tres en retard
				double gain = Math.Round(prix * (1 + 0.3 * k * humeur + 0.04 * Math.Min(serie, 5)) / 50) * 50;
				++serie;
				++courses;
				Finir(j, (int)gain);
				return;
			}
			if (etape == Etape.Descend)
			{
				attente -= dt;
				bool entre = client == null || (client.pos - porte).Len() < 1.2;
				if (attente > 0 && !entre) return;
				if (client != null) R.Liberer(client, entre && (client.pos - j.c).Len() > 6);
				client = null;
				etape = Etape.Cherche;
				attente = 3;
				info = metier == Metier.Taxi ? "Roule : un client va te faire signe" : "On te cherche une commande";
			}
		}

		void Trouver(in Boite j) // un vrai passant de la rue, devant la voiture si possible
		{
			Passant choix = null;
			double m = 1e9;
			foreach (Passant g in R.gens)
			{
				if (g.chemin < 0 || g.assis || g.ami != null) continue;
				P2 d = g.pos - j.c;
				double l = d.Len();
				if (l < 28 || l > 130) continue;
				double note = l + (d.Dot(j.av) < 0 ? 90 : 0) + 20 * Hasard();
				if (note < m) { Bord(g.pos, out double e); if (e < 9) { m = note; choix = g; } }
			}
			if (choix == null || !Destination(choix.pos, 220, 950, g => true)) return;
			client = choix;
			client.reserve = client.appelle = true;
			client.vers = null;
			distance = (but - client.pos).Len() * 1.3;
			prix = Math.Round((500 + distance * 1.1) / 100) * 100;
			etape = Etape.Attend;
			info = "Un client te fait signe";
			Guider(Bord(client.pos, out _));
		}
		void Commande(in Boite j)
		{
			if (!Destination(j.c, 60, 600, g => Array.IndexOf(Cuisine, g) >= 0)) return;
			etape = Etape.Attend;
			info = "Va chercher la commande : " + lieu;
			Guider(but);
		}
		void Partir(P2 moi)
		{
			if (metier == Metier.Livraison)
			{
				if (!Destination(moi, 220, 1000, g => true)) return;
				distance = (but - moi).Len() * 1.3;
				prix = Math.Round((400 + distance * 0.9) / 100) * 100;
				Dit("Commande prise. Roule doucement, c'est fragile.", 4);
			}
			humeur = 1;
			duree = 0;
			prevu = 25 + distance / 6.5;
			etape = Etape.Roule;
			info = (metier == Metier.Taxi ? "Dépose ton client : " : "Livre : ") + lieu;
			Guider(but);
		}
		void Finir(in Boite j, int gain)
		{
			argent += gain;
			if (metier == Metier.Taxi)
			{
				P2 q = (porte - j.c).Dot(j.av.Cote()) >= 0 ? j.av.Cote() : j.av.Cote() * -1;
				client.pos = j.c + q * (j.w + 0.5) - j.av * 0.5;
				client.chemin = 0;
				client.cap = Math.Atan2(q.x, q.z);
				client.v = client.vite = 0;
				client.vers = porte;
				Dit(gain == 0 ? "Je ne paie pas, c'est trop dangereux !" : humeur > 0.85 ? "Jërëjëf ! Voilà " + Francs(gain) + ", garde la monnaie." : "Voilà " + Francs(gain) + ".", 5);
			}
			else Dit(gain == 0 ? "Le colis est cassé, pas de paie" : "Livré ! Tu gagnes " + Francs(gain), 5);
			info = gain > 0 ? "+ " + Francs(gain) : "Course perdue";
			etape = Etape.Descend;
			attente = 14;
		}
	}
}

namespace SahelRush
{
	public partial class Affichage
	{
		public Travail Job { get; private set; }
		int garde = -1;
		float parole = 8;
		string entendu = "";
		float entenduReste;
		static readonly string[] Phrases = { // ce qu on entend en marchant pres de gens qui parlent
			"Nanga def ? Maa ngi fi rekk.", "Le match de ce soir, on le regarde chez toi ?", "Il fait trop chaud aujourd'hui.", "Attends, mon crédit est fini.",
			"Le car rapide est passé sans s'arrêter !", "Tu as goûté le thiéb d'hier ? Trop bon.", "Il y a encore un embouteillage vers Sandaga.", "Je finis le thé et j'arrive.",
			"Mon neveu a eu son bac !", "On se voit demain, inch'Allah.", "Waaw waaw, je t'écoute.", "La mer est belle aujourd'hui, allons à la plage." };

		void Travailler(float dt)
		{
			if (Job == null)
			{
				Job = new Travail(rue.Vie, C, PlayerPrefs.GetInt("argent", 2000), Environment.TickCount) { Guider = Aller };
				garde = Job.argent;
			}
			if (Input.GetKeyDown(KeyCode.T)) Choisir(Job.metier == Travail.Metier.Aucun ? Travail.Metier.Taxi : Job.metier == Travail.Metier.Taxi ? Travail.Metier.Livraison : Travail.Metier.Aucun);
			Job.Avancer(Math.Min(dt, 0.05), voiture.Place(), voiture.VitesseSol(), !heros.APied);
			if (Job.argent != garde) { garde = Job.argent; PlayerPrefs.SetInt("argent", garde); PlayerPrefs.Save(); }
			entenduReste -= dt;
			parole -= dt;
			if (parole > 0) return;
			parole = 1;
			if (!heros.APied) return;
			foreach (Passant g in rue.Vie.gens)
				if (g.chemin >= 0 && g.ami != null && (g.pos - moi).Len() < 5) { entendu = Phrases[UnityEngine.Random.Range(0, Phrases.Length)]; entenduReste = 4; parole = 14; break; }
		}

		public void Gagner(int f) { if (Job == null) Travailler(0); Job.argent += f; garde = Job.argent; PlayerPrefs.SetInt("argent", garde); PlayerPrefs.Save(); }

		void Choisir(Travail.Metier m)
		{
			Job.Choisir(m);
			Guide = null;
			heros.Dire(m == Travail.Metier.Taxi ? "Métier : taxi" : m == Travail.Metier.Livraison ? "Métier : livreur" : "Métier terminé");
		}

		void DessinerTravail(float L, float H, float bord, bool tel)
		{
			if (Job == null) return;
			float x = L - bord - 420 * u, y = tel ? bord + 90 * u : bord;
			Ecrire(new Rect(x, y, 420 * u, 50 * u), Travail.Francs(Job.argent), 38, TextAnchor.MiddleRight, new Color(1, 0.79f, 0.24f, 1));
			if (Job.metier != Travail.Metier.Aucun)
			{
				Ecrire(new Rect(L * 0.2f, bord, L * 0.6f, 44 * u), Job.info, 28, TextAnchor.MiddleCenter, Color.white);
				if (Job.etape == Travail.Etape.Roule) // l humeur du client, et le temps
				{
					var b = new Rect(L * 0.5f - 130 * u, bord + 50 * u, 260 * u, 8 * u);
					Plat(b, new Color(0, 0, 0, 0.55f));
					float h = Mathf.Clamp01((float)Job.humeur);
					Plat(new Rect(b.x, b.y, b.width * h, b.height), h > 0.5f ? new Color(0.30f, 0.72f, 0.38f, 1) : new Color(0.91f, 0.39f, 0.11f, 1));
					int reste = (int)(Job.prevu - Job.duree);
					Ecrire(new Rect(b.x, b.y + 12 * u, b.width, 30 * u), reste >= 0 ? reste + " s" : "en retard", 20, TextAnchor.MiddleCenter, new Color(0.95f, 0.92f, 0.86f, 1));
				}
			}
			string t = Job.temps > 0 ? Job.mot : entenduReste > 0 ? entendu : "";
			if (t != "") Ecrire(new Rect(L * 0.15f, H * 0.80f, L * 0.7f, 44 * u), t, 28, TextAnchor.MiddleCenter, Color.white);
		}

		void BoutonsTravail(float x, float y)
		{
			if (Job == null) return;
			if (GUI.Button(new Rect(x + 540 * u, y, 200 * u, 50 * u), "Course de vélo")) { Ouvrir(false); velo.Commencer(); return; }
			string[] n = { "Arrêter", "Taxi", "Livraison" };
			for (int i = 1; i <= 3; ++i)
			{
				var m = (Travail.Metier)(i % 3);
				if (m == Job.metier) continue;
				if (GUI.Button(new Rect(x + (i - 1) * 180 * u, y, 170 * u, 50 * u), n[i % 3])) { Choisir(m); Ouvrir(false); return; }
			}
		}
	}
}
