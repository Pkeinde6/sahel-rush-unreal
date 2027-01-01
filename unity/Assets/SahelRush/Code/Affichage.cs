// Ce que le joueur voit par dessus la ville : compteur, petite carte, trajet guide, nom de la rue, grande carte (M) et touches.
using System;
using Sahel;
using UnityEngine;

namespace SahelRush
{
	[DefaultExecutionOrder(50)]
	public partial class Affichage : MonoBehaviour
	{
		public Voiture voiture;
		public Joueur heros;
		public RueVivante rue;
		public TextAsset sol, noms; // carte_<s>.bytes et noms_<s>.json
		public CourseVelo velo;
		public static bool Libre = true; // faux : la grande carte est ouverte, le jeu attend
		public Trajet Guide { get; private set; }

		Carte C;
		Dessin mini, cadran, grande;
		Texture2D tMini, tCadran, tGrande, uni;
		Color32[] tampon = new Color32[0];
		float attente, attenteTrajet, nouveau = 9, arrive, coin;
		string rueVue = "", rueLue = "", conseil = "";
		double metres;
		bool ouverte;
		P2 moi, avant = new P2(0, 1), vers = new P2(0, 1);
		GUIStyle s;
		const int Large = 300, Haute = 190, Grande = 774;

		void Start()
		{
			Libre = true;
			C = Carte.Lire(sol.bytes, Json.Lire(noms.text));
			mini = new Dessin(Large, Haute);
			cadran = new Dessin(180, 180);
			grande = new Dessin(Grande, Grande);
			tMini = Neuve(mini);
			tCadran = Neuve(cadran);
			tGrande = Neuve(grande);
			uni = new Texture2D(1, 1, TextureFormat.RGBA32, false);
			uni.SetPixels32(new[] { new Color32(255, 255, 255, 255) });
			uni.Apply(false);
			Souris(true);
		}

		static Texture2D Neuve(Dessin D) => new Texture2D(D.w, D.h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
		void Envoyer(Dessin D, Texture2D T) // Unity range les lignes depuis le bas
		{
			if (tampon.Length != D.w * D.h) tampon = new Color32[D.w * D.h];
			for (int j = 0; j < D.h; ++j)
				for (int i = 0, a = j * D.w * 4, b = (D.h - 1 - j) * D.w; i < D.w; ++i, a += 4) tampon[b + i] = new Color32(D.p[a], D.p[a + 1], D.p[a + 2], D.p[a + 3]);
			T.SetPixels32(tampon);
			T.Apply(false);
		}

		static void Souris(bool prise)
		{
			if (Application.isMobilePlatform) return;
			Cursor.lockState = prise ? CursorLockMode.Locked : CursorLockMode.None;
			Cursor.visible = !prise;
		}

		public void Ouvrir(bool oui) // grande carte : la ville s arrete
		{
			ouverte = oui;
			Libre = !oui;
			voiture.enabled = heros.enabled = rue.enabled = !oui;
			Souris(!oui);
			attente = 0;
		}

		public void Aller(P2 but)
		{
			Guide = Trajet.Chercher(rue.Vie.plan, moi, avant, but);
			attenteTrajet = 1;
			if (Guide == null) heros.Dire("Pas de route jusque là");
		}

		void Update()
		{
			if (rue.Vie == null || C == null) return;
			if (Input.GetKeyDown(KeyCode.K) && !ouverte) { velo.Commencer(); return; }
			if (Input.GetKeyDown(KeyCode.M) || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton7)) Ouvrir(!ouverte);
			float dt = Time.deltaTime;
			Boite b = heros.APied ? heros.Place() : voiture.Place();
			moi = b.c;
			P2 v = heros.APied ? heros.Regard() : b.av;
			avant = v;
			// la carte tourne avec toi, sans a coup
			vers = (vers + v * Math.Min(1.0, dt * 5)).Norm();
			if (Guide != null && !ouverte)
			{
				double ecart = Guide.Suivi(moi);
				attenteTrajet -= dt;
				if (Guide.Reste < 14 && ecart < 20 || (Guide.but - moi).Len() < 8) { Guide = null; arrive = 4; }
				else if (ecart > 16 && attenteTrajet < 0) Aller(Guide.but); // sorti du chemin : on en cherche un autre
			}
			if (!ouverte) Travailler(dt);
			arrive -= dt;
			nouveau += dt;
			attente -= dt;
			if (attente > 0) return;
			attente = ouverte ? 0.2f : 1 / 15f;
			conseil = Guide != null ? Guide.Conseil(out metres) : "";
			string r = C.NomRue(moi);
			if (r != "" && r == rueLue && r != rueVue) { rueVue = r; nouveau = 0; } // vue deux fois : pas de clignotement aux carrefours
			rueLue = r;
			if (ouverte)
			{
				C.Peindre(grande, new P2(C.x0 + C.Taille / 2, C.z0 + C.Taille / 2), new P2(0, -1), C.Taille / Grande, 0.5, Guide, moi, avant, 1.1);
				Envoyer(grande, tGrande);
				return;
			}
			double vit = Math.Abs(voiture.C.Vitesse());
			C.Peindre(mini, moi, vers, heros.APied ? 0.55 : 0.75 + Math.Min(vit, 50) * 0.012, 0.68, Guide, moi, avant, 1);
			Envoyer(mini, tMini);
			if (heros.APied) return;
			Carte.Compteur(cadran, Math.Min(1, vit * 3.6 / 260), voiture.C.nitro);
			Envoyer(cadran, tCadran);
		}

		// ---------- dessin a l ecran ; u : 1 pour un ecran de 1080 lignes
		float u;
		void Plat(Rect r, Color c) { GUI.color = c; GUI.DrawTexture(r, uni); GUI.color = Color.white; }
		void Ecrire(Rect r, string t, float taille, TextAnchor ou, Color c, bool ombre = true)
		{
			s.fontSize = Mathf.RoundToInt(taille * u);
			s.alignment = ou;
			if (ombre) { s.normal.textColor = new Color(0, 0, 0, c.a * 0.75f); GUI.Label(new Rect(r.x + 2 * u, r.y + 2 * u, r.width, r.height), t, s); }
			s.normal.textColor = c;
			GUI.Label(r, t, s);
		}
		static string Metres(double d) => d >= 1000 ? (d / 1000).ToString("0.0").Replace('.', ',') + " km" : Math.Round(d / 10) * 10 + " m";

		void OnGUI()
		{
			if (C == null || rue.Vie == null || voiture.vue == null || !voiture.vue.enabled) return;
			s ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, wordWrap = false };
			u = Screen.height / 1080f;
			float L = Screen.width, H = Screen.height, bord = 28 * u;
			if (ouverte) { GrandeCarte(L, H); return; }
			bool tel = Application.isMobilePlatform;
			// petite carte : en bas a gauche ; en haut sur telephone, le pouce est en bas
			var m = new Rect(bord, tel ? bord : H - bord - Haute * u, Large * u, Haute * u);
			Plat(new Rect(m.x - 3 * u, m.y - 3 * u, m.width + 6 * u, m.height + 6 * u), new Color(0.08f, 0.07f, 0.06f, 0.85f));
			GUI.DrawTexture(m, tMini);
			if (Guide != null || arrive > 0)
			{
				var g = new Rect(m.x - 3 * u, tel ? m.y + m.height + 6 * u : m.y - 62 * u, m.width + 6 * u, 56 * u);
				Plat(g, new Color(0.08f, 0.07f, 0.06f, 0.85f));
				Plat(new Rect(g.x, g.y, 6 * u, g.height), new Color(0.91f, 0.39f, 0.11f, 1));
				Ecrire(new Rect(g.x + 18 * u, g.y, g.width - 30 * u, g.height), Guide == null ? "Tu es arrivé" : conseil, 24, TextAnchor.MiddleLeft, Color.white, false);
				if (Guide != null) Ecrire(new Rect(g.x, g.y, g.width - 12 * u, g.height), Metres(metres), 24, TextAnchor.MiddleRight, new Color(1, 0.79f, 0.24f, 1), false);
			}
			if (!heros.APied)
			{
				float c = 190 * u;
				var d = new Rect(L - bord - c, H - bord - c, c, c);
				GUI.DrawTexture(d, tCadran);
				Ecrire(new Rect(d.x, d.y + c * 0.22f, c, c * 0.42f), Mathf.RoundToInt(Mathf.Abs((float)voiture.C.Vitesse()) * 3.6f).ToString(), 60, TextAnchor.MiddleCenter, Color.white);
				Ecrire(new Rect(d.x, d.y + c * 0.60f, c, c * 0.16f), voiture.C.Vitesse() < -0.5 ? "recule" : "km/h", 20, TextAnchor.MiddleCenter, new Color(0.9f, 0.88f, 0.84f, 1));
			}
			if (nouveau < 4 && rueVue != "") // nom de la rue, qui s efface
				Ecrire(new Rect(L * 0.4f, H - bord - 250 * u, L * 0.6f - bord, 44 * u), rueVue, 34, TextAnchor.MiddleRight, new Color(1, 1, 1, Mathf.Clamp01(Mathf.Min(nouveau * 3, 4 - nouveau))));
			DessinerTravail(L, H, bord, tel);
			if (!tel) return;
			if (GUI.Button(new Rect(L - bord - 110 * u, bord, 110 * u, 70 * u), "Carte")) Ouvrir(true);
			if (GUI.Button(new Rect(L - bord - 230 * u, bord, 110 * u, 70 * u), "Vue")) voiture.ChangerVue();
		}

		void GrandeCarte(float L, float H)
		{
			Plat(new Rect(0, 0, L, H), new Color(0.07f, 0.06f, 0.05f, 1));
			float c = 980 * u;
			var m = new Rect(50 * u, 50 * u, c, c);
			GUI.DrawTexture(m, tGrande);
			double k = c / C.Taille;
			foreach (Carte.Rue r in C.rues) // les noms des grandes rues
			{
				if (r.Longueur < 150) continue;
				int i = r.p.Length / 4 * 2;
				float x = m.x + (float)((r.p[i] - C.x0) * k), y = m.y + (float)((r.p[i + 1] - C.z0) * k);
				if (x < m.x + 90 * u || y < m.y + 10 * u || x > m.x + c - 90 * u || y > m.y + c - 10 * u) continue;
				Ecrire(new Rect(x - 200 * u, y - 14 * u, 400 * u, 28 * u), r.nom, 15, TextAnchor.MiddleCenter, new Color(0.2f, 0.16f, 0.12f, 1), false);
			}
			float d = m.x + c + 60 * u, l = L - d - 40 * u;
			Ecrire(new Rect(d, 60 * u, l, 70 * u), "Dakar, le Plateau", 48, TextAnchor.MiddleLeft, Color.white, false);
			Ecrire(new Rect(d, 130 * u, l, 40 * u), rueVue, 26, TextAnchor.MiddleLeft, new Color(1, 0.79f, 0.24f, 1), false);
			Ecrire(new Rect(d, 180 * u, l, 40 * u), Guide == null ? "Touche la carte pour choisir où aller" : "Arrivée à " + Metres(Guide.Reste), 24, TextAnchor.MiddleLeft, Color.white, false);
			string[] T = { "Conduire : flèches ou ZQSD", "Frein à main : Espace     Nitro : Maj", "Regarder autour : souris     Derrière : B", "Changer de vue : V     Zoom : molette", "Phares : L     Remettre la voiture : R", "Monter, descendre : E     Frapper : F", "Carte : M     Métier : T     Course de vélo : K" };
			if (!Application.isMobilePlatform)
				for (int i = 0; i < T.Length; ++i) Ecrire(new Rect(d, (270 + 42 * i) * u, l, 40 * u), T[i], 22, TextAnchor.MiddleLeft, new Color(0.85f, 0.82f, 0.77f, 1), false);
			string[] G = { "pharmacie", "Pharmacie", "banque", "Banque", "restaurant", "Restaurant, café", "marche", "Marché", "boutique", "Autre commerce" };
			for (int i = 0; i < G.Length; i += 2)
			{
				uint v = Carte.Couleur(G[i]);
				float y = (610 + 19 * i) * u;
				Plat(new Rect(d, y + 10 * u, 18 * u, 18 * u), new Color((v >> 16) / 255f, (v >> 8 & 255) / 255f, (v & 255) / 255f, 1));
				Ecrire(new Rect(d + 32 * u, y, l, 38 * u), G[i + 1], 20, TextAnchor.MiddleLeft, Color.white, false);
			}
			BoutonsTravail(d, 790 * u);
			if (GUI.Button(new Rect(d, 850 * u, 260 * u, 60 * u), "Retour au jeu")) Ouvrir(false);
			if (Guide != null && GUI.Button(new Rect(d + 280 * u, 850 * u, 260 * u, 60 * u), "Effacer le trajet")) { Guide = null; attente = 0; }
			if (!Application.isMobilePlatform && GUI.Button(new Rect(d, 930 * u, 260 * u, 60 * u), "Quitter")) Application.Quit();
			Vector2 p = Input.mousePosition;
			p.y = H - p.y;
			if (Input.GetMouseButtonDown(0) && p.x > m.x && p.y > m.y && p.x < m.x + c && p.y < m.y + c && coin != Time.unscaledTime) // OnGUI passe plusieurs fois par image
			{
				coin = Time.unscaledTime;
				Aller(new P2(C.x0 + (p.x - m.x) / k, C.z0 + (p.y - m.y) / k));
				attente = 0;
			}
			Ecrire(new Rect(m.x, m.y + c, c, 24 * u), "Rues et lieux : OpenStreetMap", 14, TextAnchor.MiddleRight, new Color(0.7f, 0.68f, 0.64f, 1), false);
		}
	}
}
