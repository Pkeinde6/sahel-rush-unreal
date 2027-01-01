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
		float cap, images = 60;
		SphereCollider boule;
		GUIStyle style;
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
			images = Mathf.Lerp(images, 1 / Mathf.Max(Time.unscaledDeltaTime, 1e-4f), 0.05f);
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
			// camera : derriere, un peu au dessus, sans entrer dans les murs
			float v = (float)C.Vitesse();
			cap = Mathf.LerpAngle(cap, Cap(), 1 - Mathf.Exp(-5 * dt));
			Quaternion q = Quaternion.Euler(9, cap, 0);
			Vector3 pivot = transform.position + Vector3.up * 1.3f, arriere = q * Vector3.back;
			float l = 5.6f + 1.2f * Mathf.Clamp01(v / 60);
			if (Physics.SphereCast(pivot, 0.2f, arriere, out RaycastHit h, l, Axes.Murs | Axes.Sol, QueryTriggerInteraction.Ignore)) l = Mathf.Max(1.5f, h.distance);
			vue.transform.SetPositionAndRotation(pivot + arriere * l, q);
			vue.fieldOfView = 52 + 12 * Mathf.Clamp01(v / 70) + 5 * (float)C.feu;
		}

		void OnGUI()
		{
			if (!vue || !vue.enabled || tenue) return;
			style ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.LowerRight };
			style.fontSize = Screen.height / 22;
			string t = Mathf.RoundToInt(Mathf.Abs((float)C.Vitesse()) * 3.6f) + " km/h\nnitro " + Mathf.RoundToInt((float)C.nitro * 100) + " %\n" + Mathf.RoundToInt(images) + " images/s";
			var r = new Rect(0, 0, Screen.width - 24, Screen.height - 18);
			style.normal.textColor = Color.black;
			GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), t, style);
			style.normal.textColor = Color.white;
			GUI.Label(r, t, style);
		}
	}
}
