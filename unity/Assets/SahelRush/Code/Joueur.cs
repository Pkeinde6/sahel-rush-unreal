// Ton personnage : a pied, puis dans la voiture. E (ou Y sur la manette) ouvre la portiere. Corps.cs calcule les gestes.
using System;
using System.Collections.Generic;
using Sahel;
using UnityEngine;

namespace SahelRush
{
	[Serializable] public class FicheCorps // un corps avec son squelette
	{
		public Mesh maille;
		public Material matiere;
		public float jambe;
		public bool homme;
		public Vector3[] place;
		public Squelette Squelette(Gestes G)
		{
			var P = new V3[place.Length];
			for (int i = 0; i < P.Length; ++i) P[i] = new V3(place[i].x, place[i].y, place[i].z); // repere du jeu
			return new Squelette(G, jambe, P, homme);
		}
	}

	public class CorpsVisible // le maillage et ses os dans Unity
	{
		public readonly Transform racine;
		readonly SkinnedMeshRenderer peau;
		readonly Transform[] os;
		public CorpsVisible(string nom, Transform pere, int nombre)
		{
			racine = new GameObject(nom).transform;
			racine.SetParent(pere, false);
			os = new Transform[nombre + Tissus.NB]; // les os, puis les parties de l habit
			for (int i = 0; i < os.Length; ++i) { os[i] = new GameObject("os").transform; os[i].SetParent(racine, false); }
			peau = racine.gameObject.AddComponent<SkinnedMeshRenderer>();
			peau.bones = os;
			peau.rootBone = racine;
			peau.updateWhenOffscreen = false;
		}
		public void Habiller(FicheCorps f)
		{
			peau.sharedMesh = f.maille;
			peau.sharedMaterials = new[] { f.matiere };
			peau.localBounds = new Bounds(new Vector3(0, 0.95f, 0), new Vector3(2.4f, 2.4f, 2.4f));
		}
		public Mesh Cuire(string nom) { var m = new Mesh { name = nom }; peau.BakeMesh(m); return m; } // fige la pose, pour la foule
		public Material Matiere => peau.sharedMaterial;
		public bool Visible { set => peau.enabled = value; }
		public void Montrer(Squelette S)
		{
			for (int i = 0; i < os.Length; ++i)
			{
				int t = i - S.P.Length, p = t < 0 ? i : S.G.os[Tissus.Os[t]];
				Q4 q = S.R[p];
				os[i].localPosition = Axes.Vers(t < 0 ? S.P[p] : S.P[p] + S.tissu.d[t]);
				os[i].localRotation = new Quaternion((float)-q.x, (float)-q.y, (float)q.z, (float)q.w); // l axe z est retourne
			}
		}
	}

	[DefaultExecutionOrder(-40)] // apres la voiture, avant la circulation
	public class Joueur : MonoBehaviour
	{
		public Voiture voiture;
		public FicheCorps corps;
		public TextAsset gestes;
		public RueVivante rue;
		[NonSerialized] public V3? essai; // direction imposee, pour les photos
		public Heros H { get; private set; }
		public bool APied => H != null && !H.DansVoiture;

		CorpsVisible vu;
		V3 pos; // dans le monde du jeu
		double cap, capAvant, vitesse, chute, attente, ouverte;
		P2 allant;
		float camCap, camHaut = 10, souris = 9, fondu, message;
		string mot = "";
		Vector3 camP;
		Quaternion camQ;
		readonly List<V3> chemin = new List<V3>();
		readonly Collider[] touches = new Collider[12];
		SphereCollider boule;
		GUIStyle style;
		Gestes G;
		int cible = -1; // voiture de la rue visee, -1 : la mienne
		Vehicule laissee; // voiture deja prise puis quittee
		Vol vol;
		CorpsVisible autre; // le conducteur
		Poursuivant suiveur;
		V3 cadreP;
		Repere cadreB;

		void Start()
		{
			Gestes G = Gestes.Lire(gestes.bytes);
			H = new Heros(corps.Squelette(G)) { H = voiture.actuel.Habitacle };
			this.G = G;
			vu = new CorpsVisible("Mon personnage", transform, G.parent.Length);
			vu.Habiller(corps);
			var g = new GameObject("Boule") { layer = 2 };
			g.transform.SetParent(transform, false);
			boule = g.AddComponent<SphereCollider>();
			boule.radius = 0.3f;
			boule.isTrigger = true;
			Montrer(0);
		}

		void Cadre() // la voiture visee : la mienne, une laissee ou une de la rue
		{
			cadreP = voiture.C.pos;
			cadreB = voiture.C.B;
			if (cible < 0 && !laissee) return;
			V3 av;
			if (laissee) { cadreP = Axes.Depuis(laissee.transform.position); av = Axes.Depuis(laissee.transform.rotation * Vector3.back); }
			else rue.Repere(cible, out cadreP, out av);
			cadreB.z = av.Norm();
			cadreB.x = new V3(0, 1, 0).Cross(cadreB.z).Norm();
			cadreB.y = cadreB.z.Cross(cadreB.x);
		}

		public Boite Place() => new Boite(new P2(pos.x, pos.z), new P2(0, 1), 0.3, 0.3);
		public P2 VitesseSol() => allant;
		public P2 Regard() => new P2(Math.Sin(cap), Math.Cos(cap));
		public void Dire(string t) { mot = t; message = 2.5f; }

		public void Bouton() // entrer ou sortir
		{
			Conduite C = voiture.C;
			if (H.etat == Heros.Etat.Volant)
			{
				cible = -1;
				laissee = null;
				Cadre();
				H.H = voiture.actuel.Habitacle;
				Vector3 a = Axes.Vers(DansMonde(new V3(H.H.demi + 0.9, 1.0, H.H.siege.z)));
				Vector3 b = Axes.Vers(DansMonde(new V3(0, 1.0, H.H.siege.z)));
				if (Physics.SphereCast(b, 0.25f, (a - b).normalized, out _, (a - b).magnitude, Axes.Murs, QueryTriggerInteraction.Ignore)) { Dire("Pas la place d'ouvrir la portière"); return; }
				voiture.tenue = true;
				Porte();
				if (C.vit.Len() > 2.5) { voiture.folle = true; H.Sauter(1); } // en marche : il saute
				else H.Sortir(1);
				Prendre();
			}
			else if (H.etat == Heros.Etat.Pied)
			{
				if (suiveur != null && H.etat != Heros.Etat.Pied) return;
				if (!Choisir()) return;
				H.H = Fiche();
				double demi = H.H.demi, longueur = H.H.longueur;
				// il fait le tour de la voiture si besoin
				V3 l = DansVoiture(pos);
				chemin.Clear();
				double x = demi + 0.5, z = longueur + 0.5;
				if (l.x < demi)
				{
					double bout = l.z > 0 ? z : -z;
					if (Math.Abs(l.z) < longueur + 0.2) chemin.Add(new V3(-x, 0, bout));
					chemin.Add(new V3(x, 0, bout));
				}
				chemin.Add(H.Attente(1));
				attente = 0;
				H.etat = Heros.Etat.Rejoint;
			}
			else if (H.etat == Heros.Etat.Rejoint) H.etat = Heros.Etat.Pied;
		}

		Habitacle Fiche()
		{
			if (laissee) return laissee.Habitacle;
			if (cible < 0) return voiture.actuel.Habitacle;
			FicheVehicule f = rue.autos[rue.Vie.autos[cible].modele].ouvrable;
			return new Habitacle { siege = new V3(f.siege.x, f.siege.y, f.siege.z), demi = f.demi, toit = f.toit, longueur = f.longueur };
		}

		bool Choisir() // ma voiture d abord, puis celles que j ai laissees, puis la rue
		{
			cible = -1;
			laissee = null;
			Cadre();
			if (Pres(voiture.actuel.demi, voiture.actuel.longueur) && voiture.C.vit.Len() < 1) return true;
			if (!rue || rue.Vie == null) return false;
			foreach (Vehicule v in rue.laissees)
			{
				laissee = v;
				Cadre();
				if (Pres(v.demi, v.longueur)) return true;
			}
			laissee = null;
			cible = rue.Proche(new P2(pos.x, pos.z), 2.2);
			Cadre();
			return cible >= 0;
		}

		bool Pres(double demi, double longueur)
		{
			V3 l = DansVoiture(pos);
			return Math.Abs(l.x) < demi + 2 && Math.Abs(l.z) < longueur + 1.8 && Math.Abs(l.y) < 1.5;
		}
		V3 DansMonde(V3 l) => cadreP + cadreB.Vers(l);
		V3 DansVoiture(V3 p) { V3 d = p - cadreP; Repere B = cadreB; return new V3(d.Dot(B.x), d.Dot(B.y), d.Dot(B.z)); }
		double CapVoiture() => Math.Atan2(cadreB.z.x, cadreB.z.z);

		void Porte() // hauteur du sol devant la portiere
		{
			Vector3 p = Axes.Vers(DansMonde(H.Attente(1) + new V3(0, 1, 0)));
			H.solPorte = Physics.Raycast(p, Vector3.down, out RaycastHit h, 2.5f, Axes.Sol) ? Outils.Borne(DansVoiture(Axes.Depuis(h.point)).y, -0.6, 0.35) : 0;
		}

		void Prendre() // la camera part de la ou elle est
		{
			if (!voiture.vue) return;
			camP = voiture.vue.transform.position;
			camQ = voiture.vue.transform.rotation;
			fondu = 1;
		}

		static double T(params KeyCode[] L) { foreach (KeyCode k in L) if (Input.GetKey(k)) return 1; return 0; }

		void Update()
		{
			if (H == null) return;
			double dt = Math.Min(Time.deltaTime, 0.05);
			message -= Time.deltaTime;
			if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.JoystickButton3)) Bouton();
			if (cible >= 0) rue.Vie.autos[cible].arret = Math.Max(rue.Vie.autos[cible].arret, 0.5); // elle attend, surprise
			Cadre();
			if (H.etat == Heros.Etat.Pied && coup < 0 && (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.JoystickButton2))) Frapper();
			Suivre(dt);
			if (H.etat == Heros.Etat.Chute) Chuter(dt);
			else if (H.DansVoiture)
			{
				Heros.Etat avant = H.etat;
				H.volant = voiture.C.volant;
				if (vol != null) Lutter(dt);
				else H.EnVoiture(dt);
				pos = DansMonde(H.pos);
				cap = CapVoiture() + H.cap;
				allant = default;
				if (avant != H.etat)
				{
					vitesse = 0;
					if (H.etat == Heros.Etat.Volant) { voiture.tenue = false; Prendre(); }
					else if (H.etat == Heros.Etat.Chute)
					{
						double k = UnityEngine.Random.value, v = voiture.C.vit.Len();
						V3 dehors = cadreB.x, avance = voiture.C.vit * 0.92;
						V3 tourne = dehors.Cross(new V3(0, 1, 0)) * -(1.5 + k) + new V3(0, 1, 0).Cross(cadreB.z) * (Math.Min(v, 14) * 0.22) + new V3(0, 2 - 4 * k, 0);
						H.Tomber(pos, cap, avance + dehors * 2.8 + new V3(0, 1.1, 0), tourne, k, 0.25 + Math.Min(0.9, v * 0.03));
					}
					else camCap = Cap(cap);
				}
			}
			else Marcher(dt);
			Montrer(Time.deltaTime);
		}

		double Sol(V3 q, double defaut) => Physics.Raycast(Axes.Vers(q + new V3(0, 1.0, 0)), Vector3.down, out RaycastHit h, 6, Axes.Sol) ? h.point.y : defaut;
		void Chuter(double dt) // corps mou, puis il se releve
		{
			H.pos = pos;
			H.cap = cap;
			if (H.mou != null)
			{
				H.mou.sol = Sol(H.mou.Centre, H.mou.sol);
				V3 c = H.mou.Centre, e = HorsDesMurs(new V3(c.x, H.mou.sol, c.z)) - new V3(c.x, H.mou.sol, c.z);
				e.y = 0;
				H.mou.Decaler(e, true);
			}
			V3 avant = pos;
			H.Chuter(dt);
			pos = H.pos;
			cap = H.cap;
			if (H.mou == null) pos.y = Sol(pos, pos.y);
			V3 fait = (pos - avant) * (1 / Math.Max(dt, 1e-4));
			allant = H.mou == null ? default : new P2(fait.x, fait.z);
			vitesse = chute = 0;
		}

		void Lutter(double dt)
		{
			bool assis = vol.Avancer(dt);
			V3 p = DansMonde(vol.v.pos);
			double c = CapVoiture() + vol.v.cap;
			if (!vol.sorti)
			{
				Transform t = voiture.transform;
				autre.racine.SetPositionAndRotation(t.position + t.rotation * Axes.Vers(vol.v.pos), t.rotation * Axes.Rotation(new V3(Math.Sin(vol.v.cap), 0, Math.Cos(vol.v.cap)), new V3(0, 1, 0)));
				autre.Montrer(vol.v.S);
			}
			else if (suiveur == null) suiveur = new Poursuivant(vol.v, p, c, cadreB.Vers(vol.jet), cadreB.Vers(vol.vrille), UnityEngine.Random.value);
			if (assis) vol = null;
		}

		// ---------- se battre : F ou carre
		double coup = -1;
		bool porte;
		string gesteCoup = "coup";
		void Frapper()
		{
			coup = 0;
			porte = false;
			gesteCoup = Bonhomme.Coups[UnityEngine.Random.Range(0, 3)];
			V3 f = new V3(Math.Sin(cap), 0, Math.Cos(cap));
			if (suiveur != null && (suiveur.pos - pos).Len() < 2) cap = Cap2(suiveur.pos - pos); // il se tourne vers l autre
			else if (suiveur == null || suiveur.etat == Poursuivant.Etat.Renonce)
			{
				if (!rue.Bagarre(pos + f * 0.6, 1.1, out Bonhomme b, out FicheCorps fiche, out V3 p, out double c)) return;
				if (autre == null) autre = new CorpsVisible("Conducteur", transform, G.parent.Length);
				autre.Habiller(fiche);
				autre.Visible = true;
				suiveur = new Poursuivant(b, p, c);
				cap = Cap2(p - pos);
			}
		}
		static double Cap2(V3 d) => Math.Atan2(d.x, d.z);
		void Recevoir(V3 sens, double haut, double cote, double force) // le coup arrive sur moi
		{
			coup = -1;
			vitesse *= 0.3;
			V3 l = Q4.Axe(new V3(0, 1, 0), cap).Inv() * sens;
			if (!H.Encaisser(l, haut, cote, force)) return;
			H.Reprendre();
			H.Tomber(pos, cap, sens * (1.6 + 1.2 * force) + new V3(0, 0.5, 0), new V3(0, 1, 0).Cross(sens) * (2.5 * haut) + new V3(0, cote * 3, 0), UnityEngine.Random.value, 0.5);
		}
		void Cogner(double dt) // mon coup avance, et touche a l instant ou le poing arrive
		{
			coup += dt / (H.DureeDe(gesteCoup) * 0.9);
			if (!porte && coup > Bonhomme.Impact(gesteCoup))
			{
				porte = true;
				V3 d = suiveur != null ? suiveur.pos - pos : default, f = new V3(Math.Sin(cap), 0, Math.Cos(cap));
				if (suiveur != null && d.Len() < 1.35 && d.Norm().Dot(f) > 0.5)
					suiveur.Prendre(d.Norm(), UnityEngine.Random.value < 0.7f ? 0.9 : 0.15, (gesteCoup == "coup" ? 0.4 : -0.7) * (0.6 + 0.6 * UnityEngine.Random.value), gesteCoup == "crochet" ? 1.25 : gesteCoup == "direct" ? 1.0 : 0.7);
			}
			H.Faire(gesteCoup, Math.Min(coup, 1), dt, 0.10);
			if (coup >= 1) coup = -1;
		}

		void Suivre(double dt) // le conducteur court apres sa voiture
		{
			if (suiveur == null) return;
			bool auVolant = H.DansVoiture;
			V3 but = pos;
			if (auVolant) { Habitacle h = voiture.actuel.Habitacle; but = voiture.C.pos + voiture.C.B.Vers(new V3(h.demi + 0.55, 0, h.siege.z)); }
			suiveur.contreJoueur = !auVolant;
			V3 d = suiveur.Avancer(H.etat == Heros.Etat.Chute ? dt * 0.999 : dt, but), p = suiveur.pos + d;
			if (suiveur.frappe > 0 && H.etat == Heros.Etat.Pied && (pos - suiveur.pos).Len() < 1.35) Recevoir((pos - suiveur.pos).Norm(), suiveur.hautCoup, suiveur.coteCoup, suiveur.frappe);
			if (suiveur.etat == Poursuivant.Etat.Court || suiveur.etat == Poursuivant.Etat.Renonce)
			{
				p = HorsDesMurs(p);
				Boite b = voiture.Place();
				double trop = Boite.Contact(new Boite(new P2(p.x, p.z), new P2(0, 1), 0.25, 0.25), b, out P2 n);
				if (trop > 0) { V3 cote = new V3(n.z, 0, -n.x); p += new V3(n.x * trop, 0, n.z * trop) + cote * ((d.Dot(cote) < 0 ? -1 : 1) * 2.5 * dt); } // il contourne la voiture
			}
			if (suiveur.b.mou is CorpsMou mou) // il roule par terre
			{
				mou.sol = Sol(mou.Centre, mou.sol);
				V3 m = new V3(mou.Centre.x, mou.sol, mou.Centre.z), e = HorsDesMurs(m) - m;
				double trop = Boite.Contact(new Boite(new P2(m.x, m.z), new P2(0, 1), 0.25, 0.25), voiture.Place(), out P2 n);
				if (trop > 0) e += new V3(n.x * trop, 0, n.z * trop);
				e.y = 0;
				mou.Decaler(e, true);
			}
			else p.y += (Sol(p, p.y) - p.y) * (1 - Math.Exp(-18 * dt));
			suiveur.pos = p;
			autre.racine.SetPositionAndRotation(Axes.Vers(p), Axes.Rotation(new V3(Math.Sin(suiveur.cap), 0, Math.Cos(suiveur.cap)), new V3(0, 1, 0)));
			autre.Montrer(suiveur.b.S);
			if (suiveur.Fini || (pos - p).Len() > 150) { suiveur = null; autre.Visible = false; }
		}

		void Voler() // la voiture de la rue devient la mienne, son conducteur avec
		{
			rue.Repere(cible, out V3 p, out V3 av);
			Vehicule v = rue.Sortir(cible);
			cible = -1;
			rue.laissees.Add(voiture.actuel);
			voiture.Prendre(v, p, av);
			voiture.tenue = true;
			voiture.folle = false;
			Cadre();
			int q = UnityEngine.Random.Range(1, 4); // un autre visage que le mien
			FicheCorps f = rue.personnes[q].corps;
			if (autre == null) autre = new CorpsVisible("Conducteur", transform, G.parent.Length);
			autre.Habiller(f);
			autre.Visible = true;
			suiveur = null;
			vol = new Vol(H, new Heros(f.Squelette(G)), UnityEngine.Random.value);
		}

		V3 HorsDesMurs(V3 q)
		{
			Vector3 p = Axes.Vers(q + new V3(0, 0.95, 0));
			int n = Physics.OverlapSphereNonAlloc(p, 0.3f, touches, Axes.Murs, QueryTriggerInteraction.Ignore);
			for (int i = 0; i < n; ++i)
			{
				Collider m = touches[i];
				if (Physics.ComputePenetration(boule, p, Quaternion.identity, m, m.transform.position, m.transform.rotation, out Vector3 d, out float trop)) q += Axes.Depuis(new Vector3(d.x, 0, d.z) * trop);
			}
			return q;
		}

		void Marcher(double dt)
		{
			V3 veut = default;
			double allure = 0;
			if (H.etat == Heros.Etat.Rejoint)
			{
				attente += dt;
				V3 but = DansMonde(chemin[0]), d = but - pos;
				d.y = 0;
				bool dernier = chemin.Count == 1;
				if (d.Len() < (dernier ? 0.03 : 0.35))
				{
					if (!dernier) chemin.RemoveAt(0);
					else
					{
						double face = CapVoiture() - Math.PI / 2, reste = Math.IEEERemainder(face - cap, 2 * Math.PI);
						cap += Outils.Borne(reste, -9 * dt, 9 * dt);
						if (Math.Abs(reste) < 0.05)
						{
							Porte();
							if (cible >= 0) Voler();
							else
							{
								if (laissee) // je reprends une voiture que j avais laissee
								{
									rue.laissees.Remove(laissee);
									rue.laissees.Add(voiture.actuel);
									voiture.Prendre(laissee, cadreP, cadreB.z);
									laissee = null;
									Cadre();
								}
								voiture.tenue = true;
								H.Entrer(1);
							}
							vitesse = 0;
							return;
						}
					}
				}
				else { veut = d * (1 / d.Len()); allure = Math.Min(dernier ? 1.7 : 2.6, d.Len() / Math.Max(dt, 1e-3)); }
				if (attente > 7) { H.etat = Heros.Etat.Pied; cible = -1; laissee = null; Dire("Impossible d'atteindre la portière"); }
			}
			else
			{
				double x = T(KeyCode.RightArrow, KeyCode.D) - T(KeyCode.LeftArrow, KeyCode.Q, KeyCode.A), y = T(KeyCode.UpArrow, KeyCode.Z, KeyCode.W) - T(KeyCode.DownArrow, KeyCode.S);
				if (x == 0 && y == 0) { x = Input.GetAxisRaw("Horizontal"); y = Input.GetAxisRaw("Vertical"); }
				for (int i = 0; i < Input.touchCount; ++i) // telephone : le pouce gauche dirige
				{
					Vector2 p = Input.GetTouch(i).position;
					if (p.x > Screen.width * 0.4f) continue;
					x = Outils.Borne((p.x / Screen.width - 0.17) * 8, -1, 1);
					y = Outils.Borne((p.y / Screen.height - 0.28) * 5, -1, 1);
				}
				double l = Math.Sqrt(x * x + y * y);
				if (l > 0.15)
				{
					Vector3 a = Quaternion.Euler(0, camCap, 0) * new Vector3((float)x, 0, (float)y);
					veut = Axes.Depuis(a).Norm();
					allure = T(KeyCode.LeftShift, KeyCode.RightShift, KeyCode.JoystickButton0) > 0 ? 5.6 : Math.Min(l, 1) * 1.6;
				}
				if (essai is V3 e) { allure = e.Len(); if (allure > 0) veut = e.Norm(); }
			}
			if (allure > 0)
			{
				double reste = Math.IEEERemainder(Math.Atan2(veut.x, veut.z) - cap, 2 * Math.PI);
				cap += Outils.Borne(reste, -10 * dt, 10 * dt);
				if (H.etat == Heros.Etat.Pied) { allure *= Math.Max(0.15, Math.Cos(reste)); veut = new V3(Math.Sin(cap), 0, Math.Cos(cap)); }
			}
			vitesse += Outils.Borne(allure - vitesse, -14 * dt, 7 * dt);
			if (allure == 0) veut = new V3(Math.Sin(cap), 0, Math.Cos(cap));
			V3 depart = pos;
			if (coup >= 0) vitesse *= Math.Exp(-8 * dt);
			pos += veut * (vitesse * dt) + Q4.Axe(new V3(0, 1, 0), cap) * H.recul * dt;
			Obstacles();
			Sol(dt);
			V3 fait = pos - depart;
			double v = Math.Sqrt(fait.x * fait.x + fait.z * fait.z) / Math.Max(dt, 1e-4);
			allant = new P2(fait.x, fait.z) * (1 / Math.Max(dt, 1e-4));
			if (vitesse - v > 2.2 && coup < 0) { H.Encaisser(new V3(0, 0, -1), 0.5, 0, 0.12 * (vitesse - v)); vitesse = 0; } // il rentre dans un mur en courant : tout le corps le sent
			vitesse = Math.Min(vitesse, v + 0.6); // contre un mur il ne court pas sur place
			if (coup >= 0) Cogner(dt);
			else H.Bouger(dt, Math.Min(v, vitesse), dt > 0 ? Math.IEEERemainder(cap - capAvant, 2 * Math.PI) / dt : 0);
			capAvant = cap;
			double pied = pos.y;
			H.PoserPieds((x, z) => Axes.SolSous(x, pied, z), pos, cap, dt);
			if (pos.y < voiture.C.pos.y - 60) pos = DansMonde(H.Attente(1)) + new V3(0, 0.5, 0);
		}

		void Obstacles()
		{
			pos = HorsDesMurs(pos);
			if (H.etat != Heros.Etat.Rejoint || cible >= 0 || laissee) Sortir(voiture.Place());
			if (!rue || rue.Vie == null) return;
			for (int i = 0; i < rue.Vie.autos.Count; ++i) if (i != cible && rue.Vie.autos[i].file >= 0) Sortir(rue.Vie.BoiteDe(rue.Vie.autos[i]));
		}
		void Sortir(in Boite b)
		{
			double trop = Boite.Contact(new Boite(new P2(pos.x, pos.z), new P2(0, 1), 0.25, 0.25), b, out P2 n);
			if (trop > 0) pos += new V3(n.x * trop, 0, n.z * trop);
		}

		void Sol(double dt)
		{
			if (Physics.Raycast(Axes.Vers(pos + new V3(0, 0.6, 0)), Vector3.down, out RaycastHit h, 1.1f + (float)Math.Max(0, -chute * dt), Axes.Sol))
			{
				double k = h.point.y - pos.y;
				pos.y = k < -0.45 ? pos.y + Math.Max(k, chute * dt) : pos.y + k * (1 - Math.Exp(-18 * dt)); // trottoir : il monte en souplesse
				chute = k < -0.45 ? chute - 9.81 * dt : 0;
			}
			else { chute -= 9.81 * dt; pos.y += chute * dt; }
		}

		static float Cap(double c) => (float)(Math.Atan2(Math.Sin(c), -Math.Cos(c)) * 180 / Math.PI); // jeu -> Unity

		void Montrer(float dt)
		{
			if (H.DansVoiture) voiture.actuel.Ouvrir(H.portiere);
			else voiture.actuel.Ouvrir(ouverte = H.etat == Heros.Etat.Chute ? 1.15 : Math.Max(0, ouverte - dt * 2)); // elle se rabat toute seule
			if (H.DansVoiture)
			{
				// la voiture est dessinee un peu en avance sur le calcul : on suit son image
				Transform t = voiture.transform;
				vu.racine.SetPositionAndRotation(t.position + t.rotation * Axes.Vers(H.pos), t.rotation * Axes.Rotation(new V3(Math.Sin(H.cap), 0, Math.Cos(H.cap)), new V3(0, 1, 0)));
			}
			else vu.racine.SetPositionAndRotation(Axes.Vers(pos), Axes.Rotation(new V3(Math.Sin(cap), 0, Math.Cos(cap)), new V3(0, 1, 0)));
			vu.Montrer(H.S);
		}

		void LateUpdate()
		{
			if (H == null || !voiture.vue || !voiture.vue.enabled) return;
			float dt = Time.deltaTime;
			Transform c = voiture.vue.transform;
			if (H.etat != Heros.Etat.Volant)
			{
				if (Input.GetKeyDown(KeyCode.V) || Input.GetKeyDown(KeyCode.JoystickButton9)) voiture.ChangerVue();
				souris = Voiture.Tourner(ref camCap, ref camHaut, -45, 0) ? 0 : souris + dt;
				if (souris > 1.2f && Mathf.Abs((float)vitesse) > 0.5f) camCap = Mathf.LerpAngle(camCap, Cap(cap), 1 - Mathf.Exp(-0.9f * dt)); // elle revient dans son dos
				bool retourne = Input.GetKey(KeyCode.B) || Input.GetKey(KeyCode.JoystickButton4);
				Quaternion q = Quaternion.Euler(camHaut, camCap + (retourne ? 180 : 0), 0);
				Vector3 tete = Axes.Vers(pos + new V3(0, 1.5, 0)), cote = q * new Vector3(0.35f, 0, 0), arriere = q * Vector3.back;
				bool yeux = Voiture.Vue == 2 && H.etat == Heros.Etat.Pied;
				float l = (H.DansVoiture || H.etat == Heros.Etat.Rejoint ? 4.2f : Voiture.Vue == 1 ? 5.0f : 3.1f) * Voiture.Zoom;
				if (Physics.SphereCast(tete, 0.18f, arriere, out RaycastHit h, l, Axes.Murs | Axes.Sol, QueryTriggerInteraction.Ignore)) l = Mathf.Max(0.6f, h.distance);
				if (yeux) // ses yeux : la tete bouge avec les pas
				{
					V3 t = H.S.P[G.os["Head"]];
					double cs = Math.Cos(cap), sn = Math.Sin(cap);
					Vector3 o = Axes.Vers(pos + new V3(t.x * cs + t.z * sn, t.y + 0.07, t.z * cs - t.x * sn));
					Vector3 devant = Quaternion.Euler(0, camCap + (retourne ? 180 : 0), 0) * new Vector3(0, 0, 0.17f);
					c.SetPositionAndRotation(o + devant, q);
				}
				else c.SetPositionAndRotation(tete + cote + arriere * l, q);
				voiture.vue.fieldOfView = yeux ? 68 : 55 + Mathf.Clamp01(((float)vitesse - 2) / 4) * 5;
			}
			if (fondu > 0) // passage doux entre la voiture et le personnage
			{
				fondu = Mathf.Max(0, fondu - dt / 0.8f);
				float k = fondu * fondu * (3 - 2 * fondu);
				c.SetPositionAndRotation(Vector3.Lerp(c.position, camP, k), Quaternion.Slerp(c.rotation, camQ, k));
			}
		}

		void OnGUI()
		{
			if (H == null || !voiture.vue || !voiture.vue.enabled) return;
			style ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.LowerCenter };
			style.fontSize = Screen.height / 28;
			string t = message > 0 ? mot : H.etat == Heros.Etat.Pied && Choisir() ? (cible >= 0 ? "E : prendre cette voiture" : "E : monter dans la voiture") : H.etat == Heros.Etat.Volant && voiture.C.vit.Len() < 1.5 ? "E : descendre" : "";
			if (H.etat == Heros.Etat.Pied) { cible = -1; laissee = null; Cadre(); }
			if (t == "") return;
			var r = new Rect(Screen.width * 0.3f, Screen.height * 0.8f, Screen.width * 0.4f, Screen.height * 0.1f);
			style.normal.textColor = Color.black;
			GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), t, style);
			style.normal.textColor = Color.white;
			GUI.Label(r, t, style);
			if (Application.isMobilePlatform && GUI.Button(r, "")) Bouton();
		}
	}
}
