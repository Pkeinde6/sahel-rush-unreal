// Montre la circulation et les passants calcules par Circulation.cs.
using System;
using Sahel;
using UnityEngine;

namespace SahelRush
{
	public class RueVivante : MonoBehaviour
	{
		[Serializable] public class FicheAuto { public Mesh maille; public Material[] matieres; public Modele modele; public bool peinte; }
		[Serializable] public class Personne { public Mesh[] poses; public Material matiere; public float pas; } // 24 poses de marche, puis debout

		public TextAsset trajets; // vie_i_j.json
		public FicheAuto[] autos;
		public Personne[] personnes;
		public Color[] teintes;
		public Voiture joueur;
		public int nombreAutos = 28, nombrePassants = 90;
		const double HautTrottoir = 0.152;

		public Rue Vie { get; private set; }
		Transform[] caisses, corps;
		MeshFilter[] mailles;
		int[] vues;

		void Start()
		{
			if (Application.isMobilePlatform) { nombreAutos = 16; nombrePassants = 40; }
			Vie = new Rue { plan = Plan.Lire(Json.Lire(trajets.text)) };
			foreach (FicheAuto a in autos) Vie.modeles.Add(a.modele);
			foreach (Personne p in personnes) Vie.pas.Add(p.pas);
			Vie.joueur = joueur.Place();
			Vie.Demarrer(nombreAutos, nombrePassants);
			caisses = new Transform[Vie.autos.Count];
			for (int i = 0; i < caisses.Length; ++i)
			{
				Auto a = Vie.autos[i];
				FicheAuto f = autos[a.modele];
				MeshRenderer r = Objet("Auto " + i, f.maille, f.matieres, out _);
				var b = new MaterialPropertyBlock();
				b.SetVector("_Teinte", f.peinte ? Color.white : teintes[a.teinte % teintes.Length]); // deja lineaire
				r.SetPropertyBlock(b);
				caisses[i] = r.transform;
			}
			corps = new Transform[Vie.gens.Count];
			mailles = new MeshFilter[corps.Length];
			vues = new int[corps.Length];
			for (int i = 0; i < corps.Length; ++i)
			{
				Personne p = personnes[Vie.gens[i].qui];
				corps[i] = Objet("Passant " + i, p.poses[24], new[] { p.matiere }, out mailles[i]).transform;
				vues[i] = 24;
			}
			Montrer();
		}

		MeshRenderer Objet(string nom, Mesh m, Material[] M, out MeshFilter f)
		{
			var g = new GameObject(nom);
			g.transform.SetParent(transform, false);
			f = g.AddComponent<MeshFilter>();
			f.sharedMesh = m;
			var r = g.AddComponent<MeshRenderer>();
			r.sharedMaterials = M;
			return r;
		}

		void Update()
		{
			Vie.Avancer(Math.Min(Time.deltaTime, 0.05), joueur.Place(), joueur.VitesseSol());
			int i = Vie.Touche(joueur.Place(), out P2 n, out double trop);
			if (i >= 0)
			{
				Auto a = Vie.autos[i];
				double force = (a.av * a.v - joueur.VitesseSol()).Dot(n);
				joueur.Choc(n, trop);
				Vie.Percuter(i, n, Math.Max(0.0, force));
			}
			Montrer();
		}

		void Montrer()
		{
			Plan P = Vie.plan;
			double H(P2 q) => P.Haut(q.x, q.z);
			for (int i = 0; i < caisses.Length; ++i)
			{
				Auto a = Vie.autos[i];
				if (a.file < 0) { caisses[i].position = new Vector3(0, -1000, 0); continue; } // sans trajet : sous la carte
				// les quatre roues suivent la pente
				Modele M = Vie.modeles[a.modele];
				P2 l = a.av * (M.l * 0.6), w = a.av.Cote() * (M.w * 0.8);
				double av = H(a.pos + l), ar = H(a.pos - l), co = H(a.pos + w), op = H(a.pos - w);
				V3 avant = new V3(l.x * 2, av - ar, l.z * 2), haut = avant.Cross(new V3(w.x * 2, co - op, w.z * 2));
				if (haut.y < 0) haut *= -1;
				caisses[i].SetPositionAndRotation(Axes.Vers(new V3(a.pos.x, (av + ar) * 0.5, a.pos.z)), Axes.Rotation(avant, haut));
			}
			for (int i = 0; i < corps.Length; ++i)
			{
				Passant g = Vie.gens[i];
				if (g.chemin < 0) { corps[i].position = new Vector3(0, -1000, 0); continue; }
				int pose = g.pose < 0 ? 24 : Math.Min((int)(g.pose * 24), 23);
				if (pose != vues[i]) { vues[i] = pose; mailles[i].sharedMesh = personnes[g.qui].poses[pose]; }
				corps[i].SetPositionAndRotation(Axes.Vers(new V3(g.pos.x, H(g.pos) + HautTrottoir, g.pos.z)), Axes.Rotation(new V3(Math.Sin(g.cap), 0, Math.Cos(g.cap)), new V3(0, 1, 0)));
				corps[i].localScale = Vector3.one * (float)g.taille;
			}
		}
	}
}
