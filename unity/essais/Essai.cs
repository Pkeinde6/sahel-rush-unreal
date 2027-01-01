// Essais sans Unity : conduite, circulation, lecture des modeles. Memes controles que essai_conduite.cpp et essai_rue.cpp.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Sahel;

static class Essai
{
	static int fautes, faits;
	static void Voir(bool ok, string t, double a, double b = 0) { ++faits; if (!ok) ++fautes; Console.WriteLine("{0}  {1,-52} {2,10:F3} {3,10:F3}", ok ? "ok   " : "FAUTE", t, a, b); }

	static Conduite Neuve(double pente = 0)
	{
		double k = Math.Tan(pente);
		var c = new Conduite { sol = (x, y, z) => new Sol { touche = true, haut = z * k, n = new V3(0, 1, -k).Norm() } };
		c.Placer(new V3(0, .3, 0), new V3(0, 0, 1));
		return c;
	}
	static void Aller(Conduite c, double s, double dt = 1 / 60.0) { for (int i = 0; i < (int)(s / dt + .5); i++) c.Avancer(dt); }

	static void Conduire()
	{
		var c = Neuve(); Aller(c, 4); Voir(Math.Abs(c.pos.y) < .12 && c.vit.Len() < .05 && c.au_sol == 4, "repos : hauteur, vitesse", c.pos.y, c.vit.Len());
		c = Neuve(); Aller(c, 1); c.gaz = 1; double t = 0; while (c.Vitesse() < 100 / 3.6 && t < 20) { c.Avancer(1 / 60.0); t += 1 / 60.0; }
		Voir(t > 1 && t < 5, "0 a 100 km/h en s", t); Aller(c, 40); Voir(c.Vitesse() * 3.6 > 200 && c.Vitesse() * 3.6 < 330, "vitesse max km/h", c.Vitesse() * 3.6);
		double z0 = c.pos.z; c.gaz = 0; c.frein = 1; t = 0; while (c.Vitesse() > .5 && t < 20) { c.Avancer(1 / 60.0); t += 1 / 60.0; } Voir(c.pos.z - z0 < 250 && t < 8, "freinage depuis vmax : m, s", c.pos.z - z0, t);
		Aller(c, 3); Voir(c.Vitesse() < -5 && c.Vitesse() >= -14.1, "marche arriere km/h", c.Vitesse() * 3.6);
		c = Neuve(); c.gaz = .5; Aller(c, 3); c.volant = 1; double mi = 1; for (int i = 0; i < 300; i++) { c.Avancer(1 / 60.0); mi = Math.Min(mi, c.B.y.y); } Voir(mi > .9, "virage : reste sur ses roues", mi, c.glisse); Voir(c.rot.y > .3, "volant + : tourne vers +x", c.rot.y);
		c = Neuve(); c.gaz = 1; Aller(c, 5); double a = c.Vitesse(); c.veut_nitro = true; Aller(c, 2); Voir(c.Vitesse() > a + 5 && c.nitro < .6, "nitro : gain km/h, reste", (c.Vitesse() - a) * 3.6, c.nitro);
		c = Neuve(); c.gaz = 1; Aller(c, 4); c.volant = 1; c.frein_main = true; Aller(c, .8); Voir(c.glisse > 3, "frein a main : glisse m/s", c.glisse, c.derive);
		c = Neuve(.15); Aller(c, 5); Voir(Math.Abs(c.pos.z) < 1, "a l arret en cote : recul m", c.pos.z, c.B.z.y);
		c = Neuve(); c.pos.y = 6; c.B.Pivoter(new V3(0, 0, 1), 2.6); Aller(c, 8); Voir(c.B.y.y > .9 && c.pos.y < .5, "tombe sur le toit : se redresse", c.B.y.y, c.pos.y);
		c = Neuve(); c.gaz = 1; Aller(c, 3); double v = c.Vitesse(); c.Heurter(new V3(0, 0, -1), c.pos + new V3(.3, .5, 2.2), .1); Voir(c.vit.z < 0 && c.vit.z > -.3 * v && c.choc > .5, "mur de face : rebond", c.vit.z, c.choc);
		var z = new List<double>(); foreach (double f in new[] { 30.0, 60, 120 }) { c = Neuve(); c.gaz = 1; Aller(c, 8, 1 / f); z.Add(c.pos.z); } Voir(Math.Abs(z[0] - z[2]) / z[2] < .03, "meme distance a 30 et 120 images/s", z[0], z[2]);
	}

	static Rue Monter(Dictionary<string, object> J)
	{
		var R = new Rue { plan = Plan.Lire(J) };
		foreach (var m in new[] { new[] { 2.14, 1.0, 11, 30 }, new[] { 2.9, 1.3, 8.5, 13 }, new[] { 4.2, 1.05, 8, 5 }, new[] { 5.8, 1.35, 8, 4 }, new[] { 2.18, .97, 11.5, 20 }, new[] { 2.45, 1.05, 11, 15 } }) R.modeles.Add(new Modele { l = m[0], w = m[1], vmax = m[2], part = m[3] });
		R.pas.AddRange(new[] { 1.214, 1.214, 1.204, 1.214, 1.457, 1.457, 1.457, 1.204 });
		return R;
	}

	static void Circuler(Dictionary<string, object> J, bool bouge, uint graine)
	{
		Rue R = Monter(J);
		R.graine = graine;
		var j = new Boite(new P2(1065, -315), new P2(1, .17).Norm(), 2.25, 1.0);
		if (!bouge) j.c = new P2(1100, -350);
		R.joueur = j;
		R.Demarrer(28, 90);
		const double dt = 1 / 60.0;
		double vs = 0, nv = 0, saut = 0, tourne = 0, lent = 0, sj = 0; int chev = 0, cj = 0, pp = 0, nan = 0, kf = 0, marche = 0; const int N = 60 * 240;
		var mont = new Stopwatch();
		for (int i = 0; i < N; ++i)
		{
			P2 vj = default;
			if (bouge)
			{
				sj += 14 * dt;
				if (sj > R.plan.files[kf].t.Longueur) { sj = 0; var S = R.plan.sorties[R.plan.files[kf].b]; kf = S.Count == 0 ? 0 : S[i % S.Count]; }
				j.c = R.plan.files[kf].t.A(sj, out j.av);
				vj = j.av * 14;
				int q = R.Touche(j, out P2 nq, out _);
				if (q >= 0) R.Percuter(q, nq, 8);
			}
			var pa = R.autos.Select(a => a.pos).ToArray(); var aa = R.autos.Select(a => a.av).ToArray();
			int rv = R.renvois;
			mont.Start(); R.Avancer(dt, j, vj); mont.Stop();
			for (int k = 0; k < R.autos.Count; ++k)
			{
				Auto a = R.autos[k];
				if (double.IsNaN(a.pos.x) || double.IsNaN(a.v)) ++nan;
				if (a.file < 0) continue;
				vs += a.v; ++nv; if (a.v < .2) ++lent;
				if (rv == R.renvois && pa[k].x < 1e5) { saut = Math.Max(saut, (a.pos - pa[k]).Len() - .3); tourne = Math.Max(tourne, Math.Acos(Outils.Borne(a.av.Dot(aa[k]), -1, 1))); }
				for (int m = k + 1; m < R.autos.Count; ++m)
				{
					Auto b = R.autos[m];
					if (b.file >= 0 && (a.pos - b.pos).Len() < 12 && Boite.Contact(R.BoiteDe(a), R.BoiteDe(b), out _) > .15) ++chev;
				}
				if (!bouge && Boite.Contact(R.BoiteDe(a), j, out _) > .1) ++cj;
			}
			foreach (Passant g in R.gens) { if (g.chemin < 0) continue; if (Boite.Contact(new Boite(g.pos, new P2(0, 1), .2, .2), j, out _) > .02) ++pp; if (g.pose >= 0) ++marche; if (double.IsNaN(g.pos.x)) ++nan; }
		}
		Console.WriteLine("-- " + (bouge ? "joueur qui fonce" : "joueur arrete") + " : 4 minutes, 28 voitures, 90 passants");
		Voir(nan == 0, "aucun calcul casse", nan);
		Voir(nv > N * 28 * .9, "voitures presentes (sur 28)", nv / N);
		Voir(vs / nv > 2.5, "vitesse moyenne, m/s", vs / nv);
		Voir(lent / nv < .45, "part du temps a l arret", lent / nv);
		Voir(chev < N * 28 * .004, "voitures l une dans l autre, par image", (double)chev / N);
		Voir(cj == 0, "voitures dans le joueur arrete, images", cj);
		Voir(pp == 0, "passants dans la voiture du joueur, images", pp);
		Voir(saut < .25, "plus grand saut d une image a l autre, m en trop", saut);
		Voir(tourne < .12, "plus grand coup de volant en une image, rad", tourne);
		Voir((double)marche / N > 45, "passants qui marchent", (double)marche / N);
		Voir(R.coinces < 12, "voitures retirees car coincees", R.coinces);
		Voir(mont.Elapsed.TotalMilliseconds / N < 2.5, "calcul par image, ms", mont.Elapsed.TotalMilliseconds / N);
	}

	static void Modeles(string E)
	{
		int nb = 0, faux = 0; long tri = 0;
		foreach (string f in Directory.GetFiles(E, "*.glb", SearchOption.AllDirectories))
			foreach (Modele3D m in Glb.Lire(f))
				foreach (Morceau p in m.morceaux)
				{
					++nb; tri += p.I.Length / 3;
					int n = p.V.Length / 3;
					if (p.N.Length != p.V.Length || p.matiere == null || p.I.Max() >= n || p.I.Min() < 0 || (p.U != null && p.U.Length != n * 2) || (p.C != null && p.C.Length != n * 4) || p.V.Any(float.IsNaN)) { ++faux; Console.WriteLine(f + " " + m.nom); }
				}
		Voir(faux == 0 && nb > 800, "morceaux de modeles lus, triangles (milliers)", nb, tri / 1000.0);
	}

	static int Main(string[] v)
	{
		string E = v[0], quoi = v[1]; // conduite, arrete, fonce ou modeles : quatre parties independantes
		if (quoi == "conduite") Conduire();
		if (quoi == "arrete" || quoi == "fonce") Circuler(Json.Lire(File.ReadAllText(Path.Combine(E, "vie_1_-1.json"))), quoi == "fonce", quoi == "fonce" ? 991u : 4177u);
		if (quoi == "modeles") Modeles(E);
		if (faits == 0) { Console.WriteLine("partie inconnue : " + quoi); return 2; }
		Console.WriteLine(faits + " controles, " + fautes + " fautes");
		return fautes > 0 ? 1 : 0;
	}
}
