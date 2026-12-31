// Essai de la circulation et des passants, sans Unreal. Lit export/vie_1_-1.json.
#include "../projet/Source/SahelRush/Circulation.h"
#include <chrono>
#include <cstdio>
#include <fstream>
#include <sstream>
#include <string>
using namespace sahel;
static std::string J;
static std::vector<double> nombres(const char* cle)
{
	std::vector<double> R;
	size_t i = J.find(std::string("\"") + cle + "\":");
	if (i == std::string::npos) return R;
	i = J.find(':', i) + 1;
	int prof = 0;
	const char* c = J.c_str() + i;
	do
	{
		if (*c == '[') ++prof, ++c;
		else if (*c == ']') --prof, ++c;
		else if (*c == ',') ++c;
		else { char* f; R.push_back(std::strtod(c, &f)); if (f == c) break; c = f; }
	} while (prof > 0);
	return R;
}
static int fautes = 0, faits = 0;
static void voir(bool ok, const char* t, double v) { ++faits; if (!ok) ++fautes; std::printf("%s  %-58s %.3f\n", ok ? "ok   " : "FAUTE", t, v); }
static Rue monter()
{
	Rue R;
	Plan& P = R.plan;
	auto c = nombres("coin"), r = nombres("relief"), f = nombres("files"), ff = nombres("fins_files"), b = nombres("bouts"), t = nombres("trottoirs"), ft = nombres("fins_trottoirs");
	P.x0 = c[0]; P.z0 = c[1]; P.pas = nombres("pas")[0]; P.nx = int(nombres("nx")[0]);
	for (double h : r) P.relief.push_back(float(h));
	size_t k = 0;
	for (size_t i = 0; i < ff.size(); ++i) { Plan::File F; F.a = int(b[i * 2]); F.b = int(b[i * 2 + 1]); for (; k < size_t(ff[i]); ++k) F.t.ajouter({f[k * 2], f[k * 2 + 1]}); P.files.push_back(F); }
	k = 0;
	for (double e : ft) { Trace T; for (; k < size_t(e); ++k) T.ajouter({t[k * 2], t[k * 2 + 1]}); P.trottoirs.push_back(T); }
	P.relier(int(nombres("noeuds").size() / 2));
	R.modeles = {{2.14, 1.0, 11, 30}, {2.9, 1.3, 8.5, 13}, {4.2, 1.05, 8, 5}, {5.8, 1.35, 8, 4}, {2.18, .97, 11.5, 20}, {2.45, 1.05, 11, 15}};
	R.pas = {1.214, 1.214, 1.204, 1.214, 1.457, 1.457, 1.457, 1.204};
	return R;
}
static void essai(const char* nom, bool bouge, int graine)
{
	Rue R = monter();
	R.graine = graine;
	Boite j{{1065, -315}, P2{1, .17}.norm(), 2.25, 1.0};
	if (!bouge) j.c = {1100, -350}; // gare hors de la chaussee ou non : peu importe, ils doivent l eviter
	R.joueur = j;
	R.demarrer(28, 90);
	const double dt = 1 / 60.0;
	double vs = 0, nv = 0, amax = 0, saut = 0, tourne = 0, lent = 0; int chev = 0, cj = 0, pp = 0, nan = 0, vus = 0, marche = 0, proches = 0; long paires = 0;
	const int N = 60 * 240;
	auto t0 = std::chrono::steady_clock::now();
	double calcul = 0;
	size_t kf = 0; double sj = 0;
	for (int i = 0; i < N; ++i)
	{
		P2 vj;
		if (bouge) // le joueur suit des files a 14 m/s, sans rien eviter
		{
			const Trace& T = R.plan.files[kf].t;
			sj += 14 * dt;
			if (sj > T.longueur()) { sj = 0; auto& S = R.plan.sorties[R.plan.files[kf].b]; kf = S.empty() ? 0 : S[size_t(i) % S.size()]; }
			j.c = R.plan.files[kf].t.a(sj, &j.av);
			vj = j.av * 14;
			P2 n; double trop; const int q = R.touche(j, n, trop);
			if (q >= 0) { R.percuter(q, n, 8); }
		}
		std::vector<P2> pa, aa; std::vector<double> va; std::vector<int> fi;
		for (auto& a : R.autos) { pa.push_back(a.pos); aa.push_back(a.av); va.push_back(a.v); }
		const int rv = R.renvois;
		auto c0 = std::chrono::steady_clock::now();
		R.avancer(dt, j, vj);
		calcul += std::chrono::duration<double>(std::chrono::steady_clock::now() - c0).count();
		for (size_t k = 0; k < R.autos.size(); ++k)
		{
			auto& a = R.autos[k];
			if (!(a.pos.x == a.pos.x) || !(a.v == a.v)) ++nan;
			if (a.file < 0) continue;
			++vus; vs += a.v; ++nv; if (a.v < .2) ++lent;
			if (rv == R.renvois && pa[k].x < 1e5) { saut = std::max(saut, (a.pos - pa[k]).len() - .3); tourne = std::max(tourne, std::acos(std::clamp(a.av.dot(aa[k]), -1., 1.))); }
			for (size_t m = k + 1; m < R.autos.size(); ++m)
			{
				auto& b = R.autos[m]; P2 n; ++paires;
				if (b.file >= 0 && (a.pos - b.pos).len() < 12 && contact(Rue::boite(a, R.modeles), Rue::boite(b, R.modeles), n) > .15) ++chev;
			}
			P2 n; if (!bouge && contact(Rue::boite(a, R.modeles), j, n) > .1) ++cj;
		}
		for (auto& g : R.gens) { if (g.chemin < 0) continue; P2 n; if (contact({g.pos, {0, 1}, .2, .2}, j, n) > .02) ++pp; if (g.pose >= 0) ++marche; if ((g.pos - j.c).len() < 150) ++proches; if (!(g.pos.x == g.pos.x)) ++nan; }
	}
	(void)t0; (void)amax;
	std::printf("\n-- %s : 4 minutes, 28 voitures, 90 passants\n", nom);
	voir(nan == 0, "aucun calcul casse", nan);
	voir(vus > N * 28 * .9, "voitures presentes (sur 28)", double(vus) / N);
	voir(vs / nv > 2.5, "vitesse moyenne, m/s", vs / nv);
	voir(lent / nv < .45, "part du temps a l arret", lent / nv);
	voir(chev < N * 28 * .004, "voitures l une dans l autre, par image", double(chev) / N);
	voir(cj == 0, "voitures dans le joueur arrete, images", cj);
	voir(pp == 0, "passants dans la voiture du joueur, images", pp);
	voir(saut < .25, "plus grand saut d une image a l autre, m en trop", saut);
	voir(tourne < .12, "plus grand coup de volant en une image, rad", tourne);
	voir(double(marche) / N > 45, "passants qui marchent", double(marche) / N);
	voir(R.coinces < 12, "voitures retirees car coincees", R.coinces);
	voir(calcul / N * 1000 < 2.5, "calcul par image, ms", calcul / N * 1000);
}
int main(int n, char** v)
{
	std::ifstream f(n > 1 ? v[1] : "../export/vie_1_-1.json"); std::stringstream s; s << f.rdbuf(); J = s.str();
	if (J.empty()) { std::puts("vie_1_-1.json absent"); return 2; }
	essai("joueur arrete", false, 4177);
	essai("joueur qui fonce", true, 991);
	std::printf("\n%d controles, %d fautes\n", faits, fautes);
	return fautes ? 1 : 0;
}
