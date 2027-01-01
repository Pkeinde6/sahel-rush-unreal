// Dessine le quartier par series : un seul ordre pour des centaines de fenetres. Pres : les vraies pieces. Loin : la facade simple.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SahelRush
{
	public class Series : MonoBehaviour
	{
		public Quartier quartier;
		public Renderer[] simples; // facade simple de chaque bloc
		public float detail = 220;

		MaterialPropertyBlock[] blocs;
		Bounds[] etendues;
		bool[] pres;
		readonly Plane[] plans = new Plane[6];
		public static int Ordres { get; private set; }

		void Start()
		{
			if (Application.isMobilePlatform) detail = 90;
			List<Lot> L = quartier.lots;
			blocs = new MaterialPropertyBlock[L.Count];
			pres = new bool[simples.Length];
			etendues = new Bounds[simples.Length];
			for (int i = 0; i < simples.Length; ++i) if (simples[i]) etendues[i] = simples[i].bounds;
			for (int i = 0; i < L.Count; ++i)
			{
				blocs[i] = new MaterialPropertyBlock();
				blocs[i].SetVectorArray("_Teinte", L[i].teintes);
				if (L[i].fers != null && L[i].fers.Length > 0) blocs[i].SetVectorArray("_Fer", L[i].fers);
				if (L[i].bloc >= 0) etendues[L[i].bloc].Encapsulate(L[i].bornes);
			}
		}

		void LateUpdate()
		{
			Camera cam = Camera.main;
			if (!cam || blocs == null) return;
			Vector3 oeil = cam.transform.position;
			GeometryUtility.CalculateFrustumPlanes(cam, plans);
			for (int i = 0; i < simples.Length; ++i)
			{
				if (!simples[i]) continue;
				float d = Mathf.Sqrt(etendues[i].SqrDistance(oeil));
				pres[i] = d < (pres[i] ? detail + 10 : detail); // petite marge : pas de clignotement
				if (simples[i].enabled == pres[i]) simples[i].enabled = !pres[i];
			}
			Ordres = 0;
			float k = Application.isMobilePlatform ? 0.5f : 1;
			List<Lot> L = quartier.lots;
			for (int i = 0; i < L.Count; ++i)
			{
				Lot l = L[i];
				if (l.bloc >= 0 && !pres[l.bloc]) continue;
				float d = Mathf.Sqrt(l.bornes.SqrDistance(oeil));
				if (l.bloc < 0 && d > l.loin * k) continue;
				bool vu = GeometryUtility.TestPlanesAABB(plans, l.bornes);
				if (!vu && d > 60) continue; // hors du champ mais proche : son ombre peut se voir
				var r = new RenderParams
				{
					matProps = blocs[i],
					worldBounds = l.bornes,
					layer = 0,
					renderingLayerMask = 1,
					receiveShadows = true,
					shadowCastingMode = d > 140 ? ShadowCastingMode.Off : vu ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly,
				};
				Mesh m = l.legere && d > (Application.isMobilePlatform ? 20 : 55) ? l.legere : l.maille;
				for (int s = 0; s < l.matieres.Length; ++s)
				{
					r.material = l.matieres[s];
					Graphics.RenderMeshInstanced(r, m, s, l.poses);
					++Ordres;
				}
			}
		}
	}
}
