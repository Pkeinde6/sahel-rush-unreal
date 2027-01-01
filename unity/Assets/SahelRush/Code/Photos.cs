// Photos et mesures automatiques : SahelRush.exe -photos C:\dossier . Prend les vues, mesure la fluidite, puis ferme le jeu.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Sahel;
using UnityEngine;

namespace SahelRush
{
	public class Photos : MonoBehaviour
	{
		public Voiture voiture;
		public RueVivante rue;
		public Joueur heros;
		string dossier;
		readonly List<string> bilan = new List<string>();

		void Start()
		{
			string[] A = Environment.GetCommandLineArgs();
			int i = Array.IndexOf(A, "-photos");
			if (i < 0 || i + 1 >= A.Length) return;
			dossier = A[i + 1];
			Directory.CreateDirectory(dossier);
			Application.logMessageReceived += (m, pile, t) => { if (t == LogType.Error || t == LogType.Exception) bilan.Add("ERREUR " + m + " " + pile); };
			QualitySettings.vSyncCount = 0;
			Application.runInBackground = true;
			StartCoroutine(Tout());
		}

		void Update()
		{
			if (dossier == null && Input.GetKeyDown(KeyCode.F12)) ScreenCapture.CaptureScreenshot("SahelRush_" + DateTime.Now.ToString("HHmmss") + ".png");
		}

		IEnumerator Photo(string nom)
		{
			for (int k = 0; k < 15; ++k) yield return null;
			ScreenCapture.CaptureScreenshot(Path.Combine(dossier, nom + ".png"));
			yield return null;
			yield return null;
		}

		IEnumerator Mesure(string nom, float duree)
		{
			var T = new List<float>();
			for (float t = 0; t < duree; t += Time.unscaledDeltaTime) { yield return null; T.Add(Time.unscaledDeltaTime); }
			T.Sort();
			bilan.Add(nom + " : " + Mathf.RoundToInt(T.Count / T.Sum()) + " images/s, pires moments " + Mathf.RoundToInt(1 / T[(int)(T.Count * 0.99f)]) + ", " + Series.Ordres + " series, " + Mathf.RoundToInt((float)voiture.C.Vitesse() * 3.6f) + " km/h");
		}

		IEnumerator Tout()
		{
			bilan.Add(SystemInfo.graphicsDeviceName + ", " + SystemInfo.graphicsMemorySize + " Mo, " + Screen.width + " x " + Screen.height + ", Unity " + Application.unityVersion);
			yield return new WaitForSecondsRealtime(3);
			yield return Photo("1-depart");
			yield return Mesure("arrete", 4);
			voiture.gazForce = 0.6;
			yield return new WaitForSecondsRealtime(3);
			yield return Photo("2-conduite");
			yield return Mesure("conduite", 3);
			voiture.gazForce = 0;
			yield return new WaitForSecondsRealtime(4);
			voiture.Poser(voiture.C.pos, voiture.C.B.z); // arretee net
			yield return new WaitForSecondsRealtime(1);
			heros.Bouton();
			yield return new WaitForSecondsRealtime(1.5f);
			yield return Photo("descend");
			yield return new WaitForSecondsRealtime(3);
			heros.essai = voiture.C.B.z * 1.5;
			yield return new WaitForSecondsRealtime(2);
			yield return Photo("marche");
			heros.essai = voiture.C.B.z * -4.5;
			yield return new WaitForSecondsRealtime(1);
			yield return Photo("court");
			yield return Mesure("a pied", 1);
			heros.essai = null;
			yield return new WaitForSecondsRealtime(0.5f);
			heros.Bouton();
			for (int k = 0; k < 600 && heros.H.etat != Heros.Etat.Volant; ++k) { if (k == 300) yield return Photo("monte"); yield return null; }
			bilan.Add("remonte dans la voiture : " + (heros.H.etat == Heros.Etat.Volant ? "oui" : "NON, " + heros.H.etat));
			// au niveau des yeux, sur le bord des rues les plus longues
			Plan P = rue.Vie.plan;
			var choisies = new List<P2>();
			int n = 3;
			foreach (Plan.File f in P.files.OrderByDescending(q => q.t.Longueur))
			{
				P2 p = f.t.A(f.t.Longueur * 0.3, out P2 av);
				if (choisies.Any(q => (q - p).Len() < 120)) continue;
				choisies.Add(p);
				P2 o = p + av.Cote() * 2.5;
				voiture.Poser(new V3(p.x + av.x * 14, P.Haut(p.x + av.x * 14, p.z + av.z * 14) + 0.3, p.z + av.z * 14), new V3(av.x, 0, av.z));
				voiture.vue.enabled = true;
				yield return new WaitForSecondsRealtime(4); // la circulation se place
				Camera c = voiture.vue;
				voiture.vue = null; // la camera est tenue a la main
				c.fieldOfView = 58;
				c.transform.SetPositionAndRotation(Axes.Vers(new V3(o.x, P.Haut(o.x, o.z) + 1.7, o.z)), Quaternion.LookRotation(Axes.Vers(new V3(av.x, 0.03, av.z))));
				yield return Photo(n++ + "-rue");
				if (choisies.Count == 4)
				{
					c.transform.position += Vector3.up * 45;
					c.transform.rotation = Quaternion.LookRotation(Axes.Vers(new V3(av.x, -0.45, av.z)));
					yield return Photo(n++ + "-en-hauteur");
					yield return Mesure("en hauteur", 2);
				}
				voiture.vue = c;
				if (choisies.Count == 4) break;
			}
			if (!bilan.Any(b => b.StartsWith("ERREUR"))) bilan.Add("aucune erreur");
			File.WriteAllLines(Path.Combine(dossier, "resultat-photos.txt"), bilan);
			Application.Quit();
		}
	}
}
