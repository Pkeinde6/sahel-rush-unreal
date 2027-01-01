// Tout ce qui est repete dans un quartier : morceaux de facade, arbres, voitures garees, mobilier. Rempli par Construire.cs.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SahelRush
{
	[Serializable]
	public class Lot // un modele, plusieurs fois dans le meme bloc de 64 m
	{
		public Mesh maille;
		public Mesh legere; // arbres : la meme chose en leger, des 55 m
		public Material[] matieres;
		public Matrix4x4[] poses;
		public Vector4[] teintes, fers; // couleur et hauteur du sol ; couleur des fers
		public Bounds bornes;
		public float loin = 300;  // plus affiche au dela, en metres
		public int bloc = -1;     // facades : le bloc dont la version simple prend le relais
	}

	[PreferBinarySerialization]
	public class Quartier : ScriptableObject
	{
		public List<Lot> lots = new List<Lot>();
	}
}
