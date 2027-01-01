// Une voiture qu on peut ouvrir et conduire : caisse, portiere du conducteur sur sa charniere, interieur, roues.
using System;
using Sahel;
using UnityEngine;

namespace SahelRush
{
	[Serializable] public class FicheVehicule // pieces preparees par Construire.cs
	{
		public Mesh caisse, porte, interieur;
		public Material[] matieresCaisse, matieresPorte;
		public Material garniture;
		public Vector3 siege; // repere du jeu
		public float demi, toit, longueur;
		public bool Ouvrable => caisse;
	}

	public class Vehicule : MonoBehaviour
	{
		public Transform portiere;
		public GameObject interieur; // montre seulement quand la portiere est ouverte ; null : deja dans le modele
		public Transform[] roues = new Transform[0];
		public BoxCollider choc; // garee : un vrai obstacle
		public Vector3 siege;
		public float demi = 1, toit = 1.2f, longueur = 2.25f;

		// lampes : x frein, y phares, z demi longueur, w demi largeur (voir Commun.hlsl)
		[NonSerialized] public Vector4 teinte = Vector4.one;
		float freinVu = -1, pharesVus = -1;
		public void Allumer(float frein, float phares)
		{
			if (frein == freinVu && phares == pharesVus) return;
			freinVu = frein; pharesVus = phares;
			var b = new MaterialPropertyBlock();
			b.SetVector("_Teinte", teinte);
			b.SetVector("_Feux", new Vector4(frein, phares, longueur, demi));
			foreach (MeshRenderer r in GetComponentsInChildren<MeshRenderer>(true)) if (r.name == "Caisse") r.SetPropertyBlock(b);
		}

		public Habitacle Habitacle => new Habitacle { siege = new V3(siege.x, siege.y, siege.z), demi = demi, toit = toit, longueur = longueur };
		public void Ouvrir(double angle)
		{
			if (portiere) portiere.localRotation = Quaternion.Euler(0, (float)angle * Mathf.Rad2Deg, 0);
			if (interieur && interieur.activeSelf != angle > 0.01) interieur.SetActive(angle > 0.01);
		}
		public Boite Place()
		{
			V3 a = Axes.Depuis(transform.rotation * Vector3.back), p = Axes.Depuis(transform.position);
			return new Boite(new P2(p.x, p.z), new P2(a.x, a.z).Norm(), longueur, demi);
		}

		public static Vehicule Creer(FicheVehicule f, Color teinte, bool peinte)
		{
			var v = new GameObject("Voiture prise").AddComponent<Vehicule>();
			v.siege = f.siege;
			v.demi = f.demi;
			v.toit = f.toit;
			v.longueur = f.longueur;
			var b = new MaterialPropertyBlock();
			v.teinte = peinte ? Color.white : teinte;
			b.SetVector("_Teinte", v.teinte);
			MeshRenderer Piece(string nom, Transform pere, Mesh m, Material[] M)
			{
				var g = new GameObject(nom);
				g.transform.SetParent(pere, false);
				g.AddComponent<MeshFilter>().sharedMesh = m;
				var r = g.AddComponent<MeshRenderer>();
				r.sharedMaterials = M;
				return r;
			}
			Piece("Caisse", v.transform, f.caisse, f.matieresCaisse).SetPropertyBlock(b);
			v.portiere = new GameObject("Portiere").transform;
			v.portiere.SetParent(v.transform, false);
			v.portiere.localPosition = Charniere(f.siege, f.demi);
			MeshRenderer p = Piece("Porte", v.portiere, f.porte, f.matieresPorte);
			p.transform.localPosition = -v.portiere.localPosition;
			p.SetPropertyBlock(b);
			v.interieur = Piece("Interieur", v.transform, f.interieur, new[] { f.garniture }).gameObject;
			v.interieur.SetActive(false);
			v.Solide();
			return v;
		}
		public void Solide()
		{
			var g = new GameObject("Choc") { layer = 9 };
			g.transform.SetParent(transform, false);
			choc = g.AddComponent<BoxCollider>();
			choc.center = new Vector3(0, toit * 0.5f + 0.1f, 0);
			choc.size = new Vector3(demi * 1.9f, toit, longueur * 1.95f);
			choc.enabled = false;
		}
		public static Vector3 Charniere(Vector3 siege, float demi) => new Vector3(demi - 0.05f, 0, -(siege.z + 0.66f));
	}
}
