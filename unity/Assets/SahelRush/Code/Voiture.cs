// La voiture du joueur : Conduite.cs calcule, cette classe lit les touches, touche le decor et montre la voiture.
using Sahel;
using UnityEngine;

namespace SahelRush
{
	public static class Axes // jeu (x, y, z) -> Unity (x, y, -z)
	{
		// hauteur du sol sous un point (repere du jeu), cherchee autour de la hauteur y ; y si rien
		public static double SolSous(double x, double y, double z) => Physics.Raycast(Vers(new V3(x, y + 0.6, z)), Vector3.down, out RaycastHit h, 1.1f, Sol) ? h.point.y : y;

		public const int Sol = 1 << 8, Murs = 1 << 9; // couches posees par Construire.cs
		public static Vector3 Vers(V3 v) => new Vector3((float)v.x, (float)v.y, (float)-v.z);
		public static V3 Depuis(Vector3 v) => new V3(v.x, v.y, -v.z);
		// les modeles gardent leur avant sur l axe -z d Unity
		public static Quaternion Rotation(V3 avant, V3 haut) => Quaternion.LookRotation(-Vers(avant), Vers(haut));
	}

	[DefaultExecutionOrder(-50)] // avant la circulation
	public class Voiture : MonoBehaviour
	{
		public Vehicule actuel;
		Transform[] roues => actuel.roues;
		public Camera vue;
		public Conduite C { get; private set; }
		[System.NonSerialized] public double gazForce = -1; // pour les photos automatiques
		[System.NonSerialized] public bool tenue; // personne au volant
		[System.NonSerialized] public bool folle; // le conducteur a saute : elle continue seule
		V3 depart, departAvant;
		double reste;
		float cap;
		// ---------- camera : V change de vue, la souris tourne autour, B regarde derriere
		public static int Vue; // 0 : derriere, 1 : plus loin, 2 : capot (ses yeux a pied)
		public static float Zoom = 1;
		float tour, haut = 9, souris = 9, recul, penche, secoue, chocAvant, derriere;
		[System.NonSerialized] public bool phares;
		Light[] feux;
		SphereCollider boule;
		readonly Collider[] touches = new Collider[16];

		void Awake()
		{
			C = new Conduite { sol = Hauteur };
			// boule d essai pour sortir des murs ; jamais dans le decor
			var g = new GameObject("Boule") { layer = 2 };
			g.transform.SetParent(transform, false);
			boule = g.AddComponent<SphereCollider>();
			boule.radius = 0.85f;
			boule.isTrigger = true;
			Vector3 p = transform.position;
			if (Physics.Raycast(p + Vector3.up * 50, Vector3.down, out RaycastHit h, 300, Axes.Sol)) p.y = h.point.y;
			depart = Axes.Depuis(p) + new V3(0, 0.3, 0);
			departAvant = Axes.Depuis(-transform.forward);
			C.Placer(depart, departAvant);
			cap = Cap();
			Montrer(0);
		}

		static Sol Hauteur(double x, double y, double z)
		{
			if (!Physics.Raycast(new Vector3((float)x, (float)y + 0.3f, (float)-z), Vector3.down, out RaycastHit h, 4, Axes.Sol) || h.normal.y < 0.3f) return default;
			return new Sol { touche = true, haut = h.point.y, n = Axes.Depuis(h.normal) };
		}

		static double T(params KeyCode[] L)
		{
			foreach (KeyCode k in L) if (Input.GetKey(k)) return 1;
			return 0;
		}

		void LireTouches()
		{
			if (tenue)
			{
				C.gaz = C.frein = C.volant = 0;
				C.frein_main = !folle;
				C.frein = folle ? 0.12 : 0;
				if (folle && C.vit.Len() < 1.5) folle = false;
				C.veut_nitro = false;
				return;
			}
			C.gaz = T(KeyCode.UpArrow, KeyCode.Z, KeyCode.W, KeyCode.JoystickButton0);
			C.frein = T(KeyCode.DownArrow, KeyCode.S, KeyCode.JoystickButton2);
			float manche = Input.GetAxisRaw("Horizontal"); // manette
			C.volant = T(KeyCode.LeftArrow, KeyCode.Q, KeyCode.A) - T(KeyCode.RightArrow, KeyCode.D);
			if (C.volant == 0 && Mathf.Abs(manche) > 0.15f) C.volant = -manche;
			C.frein_main = T(KeyCode.Space, KeyCode.JoystickButton1) > 0;
			C.veut_nitro = T(KeyCode.LeftShift, KeyCode.RightShift, KeyCode.JoystickButton5) > 0;
			for (int i = 0; i < Input.touchCount; ++i) // telephone : a gauche le volant, a droite gaz (haut) et frein (bas)
			{
				Vector2 p = Input.GetTouch(i).position;
				if (p.x < Screen.width * 0.5f) C.volant = Outils.Borne((0.25 - p.x / Screen.width) * 6, -1, 1);
				else if (p.y > Screen.height * 0.72f) continue; // le haut de l ecran tourne la vue
				else if (p.y > Screen.height * 0.35f) C.gaz = 1;
				else C.frein = 1;
			}
			if (gazForce >= 0) C.gaz = gazForce;
			if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.JoystickButton6)) Revenir();
		}

		public void Revenir() { C.Placer(depart, departAvant); cap = Cap(); }
		public void Poser(V3 p, V3 avant) { C.Placer(p, avant); cap = Cap(); }

		public void Prendre(Vehicule v, V3 p, V3 avant) // change de voiture ; l ancienne reste ou elle est
		{
			if (actuel != v)
			{
				actuel.transform.SetParent(null, true);
				actuel.choc.enabled = true;
				actuel.Ouvrir(0);
				actuel = v;
				v.choc.enabled = false;
			}
			C.Placer(p, avant);
			cap = Cap();
			transform.SetPositionAndRotation(Axes.Vers(p), Axes.Rotation(C.B.z, C.B.y));
			v.transform.SetParent(transform, false);
			v.transform.localPosition = Vector3.zero;
			v.transform.localRotation = Quaternion.identity;
		}

		void Murs(V3 avant)
		{
			foreach (double z in new[] { 1.35, 0.0, -1.3 })
			{
				// boule a 1,05 m du sol : elle passe au dessus des trottoirs
				V3 d = C.B.Vers(new V3(0, 1.05, z));
				Vector3 a = Axes.Vers(avant + d), b = Axes.Vers(C.pos + d), va = b - a;
				float l = va.magnitude;
				if (l > 1e-4f && Physics.SphereCast(a, 0.85f, va / l, out RaycastHit h, l, Axes.Murs, QueryTriggerInteraction.Ignore) && Mathf.Abs(h.normal.y) < 0.6f)
				{
					Vector3 n = new Vector3(h.normal.x, 0, h.normal.z).normalized;
					float trop = Mathf.Max(0, -Vector3.Dot(b - (a + va / l * h.distance), n));
					C.Heurter(Axes.Depuis(n), C.pos + C.B.Vers(new V3(0, 0.5, z)), Mathf.Min(trop + 0.01f, 1.5f));
					b = Axes.Vers(C.pos + d);
				}
				int nb = Physics.OverlapSphereNonAlloc(b, 0.85f, touches, Axes.Murs, QueryTriggerInteraction.Ignore);
				for (int i = 0; i < nb; ++i)
				{
					Collider m = touches[i];
					if (!Physics.ComputePenetration(boule, b, Quaternion.identity, m, m.transform.position, m.transform.rotation, out Vector3 n, out float trop) || Mathf.Abs(n.y) > 0.6f) continue;
					n = new Vector3(n.x, 0, n.z).normalized;
					C.Heurter(Axes.Depuis(n), C.pos + C.B.Vers(new V3(0, 0.5, z)), Mathf.Min(trop, 0.5f));
				}
			}
		}

		public Boite Place() => new Boite(new P2(C.pos.x, C.pos.z), new P2(C.B.z.x, C.B.z.z).Norm(), actuel.longueur, actuel.demi);
		public P2 VitesseSol() => new P2(C.vit.x, C.vit.z);
		public void Choc(P2 n, double trop)
		{
			var v = new V3(n.x, 0, n.z);
			C.Heurter(v, C.pos - v + new V3(0, 0.5, 0), System.Math.Min(trop, 0.5));
		}

		void Update()
		{
			LireTouches();
			// pas fixe : la voiture se conduit pareil sur un petit et un gros PC
			const double pas = 1.0 / 60.0;
			reste = System.Math.Min(reste + Time.deltaTime, 0.1);
			while (reste >= pas)
			{
				V3 avant = C.pos;
				C.Avancer(pas);
				Murs(avant);
				reste -= pas;
			}
			if (C.pos.y < depart.y - 60) Revenir();
			Montrer(Time.deltaTime);
			Feux();
		}

		float Cap() { Vector3 v = Axes.Vers(C.B.z); return Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg; }

		void Montrer(float dt)
		{
			transform.SetPositionAndRotation(Axes.Vers(C.pos + C.vit * reste), Axes.Rotation(C.B.z, C.B.y));
			for (int i = 0; i < roues.Length; ++i)
			{
				Roue r = C.roues[i];
				var haut = new V3(0, 1, 0);
				double br = r.av ? C.angle_av : 0;
				V3 x = Outils.Tourner(new V3(1, 0, 0), haut, br), z = Outils.Tourner(new V3(0, 0, 1), haut, br);
				roues[i].localPosition = Axes.Vers(r.p + new V3(0, r.c - 0.115, 0));
				roues[i].localRotation = Axes.Rotation(Outils.Tourner(z, x, r.angle), Outils.Tourner(haut, x, r.angle));
			}
			if (!vue || !vue.enabled || tenue) return;
			Filmer(dt);
		}

		public void ChangerVue() { Vue = (Vue + 1) % 3; souris = 9; }

		// souris, molette et doigt : communs a la voiture et au personnage ; vrai si la vue a ete tournee
		public static bool Tourner(ref float c, ref float h, float bas, float partie)
		{
			float x = Input.GetAxisRaw("Mouse X") * 2.2f, y = Input.GetAxisRaw("Mouse Y") * 1.8f;
			Zoom = Mathf.Clamp(Zoom * (1 - Input.GetAxisRaw("Mouse ScrollWheel") * 0.8f), 0.7f, 2.2f);
			for (int i = 0; i < Input.touchCount; ++i)
			{
				Touch d = Input.GetTouch(i);
				if (d.position.x < Screen.width * 0.5f || d.position.y < Screen.height * partie) continue;
				x += d.deltaPosition.x * 200f / Screen.width;
				y += d.deltaPosition.y * 120f / Screen.height;
			}
			c += x;
			h = Mathf.Clamp(h - y, bas, 60);
			return Mathf.Abs(x) + Mathf.Abs(y) > 0.02f;
		}

		void Filmer(float dt)
		{
			if (Input.GetKeyDown(KeyCode.V) || Input.GetKeyDown(KeyCode.JoystickButton9)) ChangerVue();
			float v = (float)C.Vitesse();
			float k(float vite) => 1 - Mathf.Exp(-vite * dt);
			// elle suit la direction ou la voiture va vraiment : en derapage on voit la voiture de travers
			float glisse = Mathf.Clamp(Mathf.Atan2((float)C.vit.Dot(C.B.x), Mathf.Max(6, Mathf.Abs(v))) * Mathf.Rad2Deg, -35, 35);
			cap = Mathf.LerpAngle(cap, Cap() - glisse * 0.5f, k(5));
			souris = Tourner(ref tour, ref haut, -4, 0.72f) ? 0 : souris + dt;
			if (souris > (Mathf.Abs(v) > 4 ? 1.6f : 6)) // sans la souris, elle revient derriere
			{
				tour = Mathf.LerpAngle(tour, 0, k(2.5f));
				haut = Mathf.Lerp(haut, 9, k(2.5f));
			}
			bool retourne = Input.GetKey(KeyCode.B) || Input.GetKey(KeyCode.JoystickButton4);
			derriere = retourne ? 180 : 0;
			recul = Mathf.Lerp(recul, Mathf.Clamp((float)(C.gaz - C.frein) * 0.45f + (float)C.feu * 0.9f, -0.6f, 1.2f), k(3)); // l elan l eloigne, le frein la rapproche
			penche = Mathf.Lerp(penche, Mathf.Clamp((float)C.rot.Dot(C.B.y) * v * 0.10f, -3.5f, 3.5f), k(4));
			float choc = (float)C.choc;
			if (choc > chocAvant) secoue = Mathf.Max(secoue, choc);
			chocAvant = choc;
			secoue *= Mathf.Exp(-4.5f * dt);
			float t = Time.time, force = secoue * 2.2f + Mathf.Clamp01((Mathf.Abs(v) - 30) / 40) * 0.10f + (float)C.feu * 0.12f;
			Quaternion tremble = Quaternion.Euler(force * Mathf.Sin(t * 41), force * Mathf.Sin(t * 33 + 1), penche + force * 0.6f * Mathf.Sin(t * 27 + 2));
			float large = 52 + 12 * Mathf.Clamp01(v / 70) + 5 * (float)C.feu;
			if (Vue == 2) // sur le capot
			{
				Quaternion r = transform.rotation * Quaternion.Euler(0, 180 + tour + derriere, 0) * Quaternion.Euler(Mathf.Clamp(haut - 7, -20, 30), 0, 0);
				float z = retourne ? actuel.longueur + 0.2f : -(actuel.longueur * 0.42f);
				vue.transform.SetPositionAndRotation(transform.position + transform.rotation * new Vector3(0, actuel.toit * 0.72f + 0.28f, z), r * tremble);
				vue.fieldOfView = large + 8;
				return;
			}
			Quaternion q = Quaternion.Euler(haut, cap + tour + derriere, 0);
			float taille = actuel.longueur / 2.25f; // un car rapide demande plus de recul qu une berline
			Vector3 pivot = transform.position + Vector3.up * (actuel.toit * 0.55f + 0.62f), arriere = q * Vector3.back;
			float l = ((Vue == 1 ? 9.0f : 5.6f) * taille + 1.2f * Mathf.Clamp01(v / 60) + recul) * Zoom;
			if (Physics.SphereCast(pivot, 0.2f, arriere, out RaycastHit h, l, Axes.Murs | Axes.Sol, QueryTriggerInteraction.Ignore)) l = Mathf.Max(1.5f, h.distance);
			vue.transform.SetPositionAndRotation(pivot + arriere * l, q * tremble);
			vue.fieldOfView = large;
		}

		void Feux() // phares (L) et lumiere rouge du freinage sur la route ; les lampes elles memes s allument dans Commun.hlsl
		{
			if (Input.GetKeyDown(KeyCode.L) && !tenue) phares = !phares;
			if (feux == null)
			{
				feux = new Light[3];
				for (int i = 0; i < 3; ++i)
				{
					var g = new GameObject("Feu " + i);
					g.transform.SetParent(transform, false);
					feux[i] = g.AddComponent<Light>();
					feux[i].type = i < 2 ? LightType.Spot : LightType.Point;
					feux[i].color = i < 2 ? new Color(1, 0.93f, 0.80f, 1) : new Color(1, 0.06f, 0.03f, 1);
					feux[i].range = i < 2 ? 45 : 5;
					if (i < 2) feux[i].spotAngle = 62;
					feux[i].shadows = LightShadows.None;
				}
			}
			float L = actuel.longueur, W = actuel.demi;
			for (int i = 0; i < 2; ++i)
			{
				feux[i].transform.localPosition = new Vector3((i * 2 - 1) * W * 0.68f, 0.68f, -L - 0.05f);
				feux[i].transform.localRotation = Quaternion.Euler(-7, 180, 0);
				feux[i].intensity = phares ? 60 : 0;
				feux[i].enabled = phares;
			}
			float frein = !tenue && (C.frein > 0.05 || C.frein_main) ? 1 : 0;
			feux[2].transform.localPosition = new Vector3(0, 0.7f, L + 0.35f);
			feux[2].intensity = frein * 5 + (phares ? 1 : 0);
			feux[2].enabled = frein > 0 || phares;
			actuel.Allumer(Mathf.Max(frein, phares ? 0.3f : 0), phares ? 1 : 0);
		}
	}
}
