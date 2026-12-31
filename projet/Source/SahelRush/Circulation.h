// La vie de la rue : voitures qui roulent a droite et passants sur les trottoirs. Aucun lien avec Unreal : se teste seule (essais/essai_rue.cpp).
// Repere du jeu : metres, x et z au sol, y vers le haut. Les trajets viennent de exporter-vie.mjs.
#pragma once
#include <algorithm>
#include <cmath>
#include <cstdint>
#include <vector>

namespace sahel {

struct P2 {
	double x = 0, z = 0;
	P2 operator+(P2 o) const { return {x + o.x, z + o.z}; }
	P2 operator-(P2 o) const { return {x - o.x, z - o.z}; }
	P2 operator*(double k) const { return {x * k, z * k}; }
	double dot(P2 o) const { return x * o.x + z * o.z; }
	double len() const { return std::sqrt(x * x + z * z); }
	P2 norm() const { const double l = len(); return l > 1e-9 ? P2{x / l, z / l} : P2{0, 1}; }
	P2 cote() const { return {-z, x}; }
};

struct Boite { P2 c, av; double l = 2.2, w = 1; }; // rectangle : centre, avant, demi longueur, demi largeur

// Sort a de b par le plus court chemin. Rend l enfoncement (0 : pas de contact) ; n va de b vers a.
inline double contact(const Boite& a, const Boite& b, P2& n)
{
	const P2 d = a.c - b.c, axes[4] = {a.av, a.av.cote(), b.av, b.av.cote()};
	double pire = 1e9;
	for (const P2& e : axes)
	{
		const double ra = a.l * std::abs(a.av.dot(e)) + a.w * std::abs(a.av.cote().dot(e));
		const double rb = b.l * std::abs(b.av.dot(e)) + b.w * std::abs(b.av.cote().dot(e));
		const double s = d.dot(e), t = ra + rb - std::abs(s);
		if (t <= 0) return 0;
		if (t < pire) { pire = t; n = s < 0 ? e * -1 : e; }
	}
	return pire;
}

struct Trace // une ligne brisee, avec la distance parcourue a chaque point
{
	std::vector<P2> p;
	std::vector<double> s;
	void ajouter(P2 q)
	{
		if (!p.empty() && (q - p.back()).len() < 0.05) return;
		s.push_back(p.empty() ? 0 : s.back() + (q - p.back()).len());
		p.push_back(q);
	}
	double longueur() const { return s.empty() ? 0 : s.back(); }
	P2 a(double d, P2* av = nullptr) const
	{
		if (p.size() < 2) { if (av) *av = {0, 1}; return p.empty() ? P2{} : p[0]; }
		size_t i = std::upper_bound(s.begin(), s.end(), d) - s.begin();
		i = std::clamp<size_t>(i, 1, p.size() - 1);
		const P2 v = p[i] - p[i - 1];
		if (av) *av = v.norm();
		return p[i - 1] + v * std::clamp((d - s[i - 1]) / (s[i] - s[i - 1]), 0.0, 1.0);
	}
};

struct Plan
{
	double x0 = 0, z0 = 0, pas = 3;
	int nx = 0;
	std::vector<float> relief;
	struct File { int a = 0, b = 0; Trace t; };
	std::vector<File> files;
	std::vector<std::vector<int>> sorties; // carrefour -> files qui en partent
	std::vector<int> branches;             // carrefour -> nombre de files qui le touchent
	std::vector<Trace> trottoirs;

	// memes triangles que le sol exporte
	double haut(double x, double z) const
	{
		if (nx < 2 || relief.size() < size_t(nx) * nx) return 0;
		const double u = std::clamp((x - x0) / pas, 0.0, nx - 1.001), v = std::clamp((z - z0) / pas, 0.0, nx - 1.001);
		const int i = int(u), j = int(v);
		const double s = u - i, t = v - j, a = relief[j * nx + i], b = relief[j * nx + i + 1], c = relief[(j + 1) * nx + i], d = relief[(j + 1) * nx + i + 1];
		return s + t <= 1 ? a + (b - a) * s + (c - a) * t : d + (c - d) * (1 - s) + (b - d) * (1 - t);
	}
	void relier(int carrefours)
	{
		sorties.assign(carrefours, {});
		branches.assign(carrefours, 0);
		for (int i = 0; i < int(files.size()); ++i)
		{
			sorties[files[i].a].push_back(i);
			++branches[files[i].a];
			++branches[files[i].b];
		}
	}
};

struct Modele { double l = 2.2, w = 1, vmax = 10; double part = 1; }; // demi longueur, demi largeur, m/s, part du trafic

struct Auto
{
	int modele = 0, teinte = 0, file = -1;
	Trace route;
	struct Passage { int noeud; double entre, sort; bool tenu = false; };
	std::vector<Passage> passages;
	double s = 0, v = 0, vmax = 10, bloque = 0, arret = 0;
	P2 ecart, pousse;      // apres un choc, la voiture quitte sa file puis y revient
	P2 pos, av{0, 1};
};

struct Passant
{
	int qui = 0, tenue = 0, chemin = -1;
	double s = 0, sens = 1, v = 0, allure = 1.2, cote = 0, taille = 1, phase = 0, cap = 0, pose = 0;
	P2 ecart, pos;
};

struct Rue
{
	Plan plan;
	std::vector<Modele> modeles;
	std::vector<double> pas; // longueur d un pas complet, par personne
	std::vector<Auto> autos;
	std::vector<Passant> gens;
	std::vector<int> tenus; // carrefour -> voiture qui passe, -1 si libre
	Boite joueur;
	P2 vit_joueur;
	double proche = 60, loin = 230, loin_gens = 150;
	int renvois = 0, coinces = 0;

	uint32_t graine = 4177;
	double hasard() { graine ^= graine << 13; graine ^= graine >> 17; graine ^= graine << 5; return (graine % 1000000) / 1e6; }

	static Boite boite(const Auto& a, const std::vector<Modele>& M) { return {a.pos, a.av, M[a.modele].l, M[a.modele].w}; }

	void demarrer(int nb_autos, int nb_gens)
	{
		tenus.assign(plan.sorties.size(), -1);
		autos.assign(plan.files.empty() || modeles.empty() ? 0 : nb_autos, {});
		gens.assign(plan.trottoirs.empty() || pas.empty() ? 0 : nb_gens, {});
		double total = 0;
		for (const Modele& m : modeles) total += m.part;
		for (Auto& a : autos)
		{
			double t = hasard() * total;
			for (a.modele = 0; a.modele + 1 < int(modeles.size()) && (t -= modeles[a.modele].part) > 0;) ++a.modele;
			a.teinte = int(hasard() * 12);
			a.vmax = modeles[a.modele].vmax * (0.85 + 0.3 * hasard());
			naitre(a, 14);
		}
		for (size_t i = 0; i < gens.size(); ++i)
		{
			Passant& g = gens[i];
			g.qui = int(i % pas.size());
			g.tenue = int(hasard() * 7);
			g.taille = 0.94 + 0.1 * hasard();
			g.allure = hasard() < 0.18 ? 0 : 1.0 + 0.45 * hasard(); // certains attendent
			g.cote = 0.15 + 0.25 * hasard();
			g.phase = hasard();
			naitre(g, 6);
		}
	}

	// ---------- voitures
	void lacher(int moi)
	{
		for (int& t : tenus) if (t == moi) t = -1;
	}
	bool naitre(Auto& a, double loin_du_joueur)
	{
		const int moi = int(&a - autos.data());
		lacher(moi);
		a.file = -1;
		a.route = {};
		a.passages.clear();
		a.ecart = a.pousse = {};
		a.v = a.bloque = a.arret = 0;
		for (int e = 0; e < 60; ++e)
		{
			const int f = std::min(int(hasard() * plan.files.size()), int(plan.files.size()) - 1);
			const Trace& t = plan.files[f].t;
			if (t.longueur() < 14) continue;
			const double s = 6 + hasard() * (t.longueur() - 12);
			const P2 p = t.a(s);
			const double d = (p - joueur.c).len();
			if (d < loin_du_joueur || d > loin) continue;
			bool libre = true;
			for (const Auto& b : autos)
				if (&b != &a && b.file >= 0 && (b.pos - p).len() < modeles[b.modele].l + modeles[a.modele].l + 5) libre = false;
			if (!libre) continue;
			a.file = f;
			a.route = t;
			a.s = s;
			a.v = a.vmax * 0.5;
			a.pos = t.a(s, &a.av);
			prolonger(a);
			return true;
		}
		a.pos = {1e6, 1e6};
		return false;
	}
	bool prolonger(Auto& a) // ajoute la file suivante, avec un virage arrondi
	{
		const Plan::File& F = plan.files[a.file];
		P2 d0;
		F.t.a(F.t.longueur(), &d0);
		double total = 0;
		std::vector<std::pair<int, double>> L;
		for (int q : plan.sorties[F.b])
		{
			const bool retour = plan.files[q].b == F.a;
			P2 d1;
			plan.files[q].t.a(0, &d1);
			const double c = d0.dot(d1);
			const double k = retour ? 0.0001 : c < -0.5 ? 0.0002 : 0.15 + std::max(0.0, c) * std::max(0.0, c) * 2; // demi tour seulement dans une impasse
			L.push_back({q, k});
			total += k;
		}
		if (L.empty()) return false;
		double t = hasard() * total;
		int choix = L.back().first;
		for (auto& q : L) if ((t -= q.second) <= 0) { choix = q.first; break; }
		const Trace& N = plan.files[choix].t;
		P2 d1;
		N.a(0, &d1);
		const P2 A = F.t.p.back(), B = N.p.front();
		const double ouvre = std::max(1.0, (B - A).len() * 0.45), entre = a.route.longueur();
		const P2 A1 = A + d0 * ouvre, B1 = B - d1 * ouvre;
		for (int i = 1; i < 10; ++i)
		{
			const double u = i / 10.0, w = 1 - u;
			a.route.ajouter(A * (w * w * w) + A1 * (3 * w * w * u) + B1 * (3 * w * u * u) + B * (u * u * u));
		}
		for (const P2& q : N.p) a.route.ajouter(q);
		if (plan.branches[F.b] > 4) a.passages.push_back({F.b, entre, a.route.longueur() - N.longueur()});
		a.file = choix;
		return true;
	}
	void avancer(Auto& a, double dt)
	{
		const int moi = int(&a - autos.data());
		const Modele& M = modeles[a.modele];
		if (a.arret > 0) a.arret -= dt;
		while (a.route.longueur() - a.s < 55 && prolonger(a)) {}
		const double nez = a.s + M.l, vue = std::max(14.0, a.v * a.v / 4 + a.v * 1.6 + 8);
		// ce qui se trouve devant, sur mon trajet
		double libre = 1e9, vd = 0;
		auto devant = [&](const Boite& b, double v)
		{
			if ((b.c - a.pos).len() > vue + b.l + M.l + 2) return;
			for (double d = 0.4; d < vue; d += 0.8)
			{
				P2 t;
				const P2 p = a.route.a(nez + d, &t), r = p - b.c;
				if (std::abs(r.dot(b.av)) < b.l + 0.3 + M.w * std::abs(t.cote().dot(b.av)) && std::abs(r.dot(b.av.cote())) < b.w + 0.2 + M.w * std::abs(t.cote().dot(b.av.cote())))
				{
					if (d < libre) { libre = d; vd = std::max(0.0, v * t.dot(b.av)); }
					return;
				}
			}
		};
		for (const Auto& b : autos)
			if (&b != &a && b.file >= 0) devant(boite(b, modeles), b.v);
		devant(joueur, vit_joueur.dot(joueur.av));
		for (const Passant& g : gens)
			if ((g.pos - a.pos).len() < vue + 4) devant({g.pos, {0, 1}, 0.3, 0.3}, 0);
		// carrefours : une voiture a la fois, et seulement si la sortie est degagee
		for (Auto::Passage& q : a.passages)
		{
			if (q.tenu || q.entre - nez > a.v * a.v / 5 + 6) continue;
			int& t = tenus[q.noeud];
			bool passe = t < 0 || t == moi;
			for (const Auto& b : autos)
			{
				if (!passe) break;
				if (&b == &a || b.file < 0 || b.v > 1.5) continue;
				for (double d = q.sort; d < q.sort + 2 * M.l + 1; d += 1.5)
					if ((a.route.a(d) - b.pos).len() < modeles[b.modele].l + 0.8) passe = false;
			}
			if (passe || nez > q.entre + 0.5) { if (t < 0) t = moi; q.tenu = true; continue; }
			if (q.entre - nez < libre) { libre = std::max(0.05, q.entre - nez); vd = 0; }
			break;
		}
		while (!a.passages.empty() && a.s - M.l > a.passages[0].sort + 0.5)
		{
			const int n = a.passages[0].noeud;
			a.passages.erase(a.passages.begin());
			if (tenus[n] == moi && std::none_of(a.passages.begin(), a.passages.end(), [n](const Auto::Passage& q) { return q.noeud == n && q.tenu; })) tenus[n] = -1;
		}
		// virages : il ralentit avant
		double v0 = a.vmax;
		P2 u0;
		a.route.a(a.s, &u0);
		for (double d = 2; d < 26; d += 2)
		{
			P2 u;
			a.route.a(a.s + d, &u);
			const double an = std::acos(std::clamp(u0.dot(u), -1.0, 1.0));
			if (an > 0.03) v0 = std::min(v0, std::sqrt(std::pow(std::max(1.8, std::sqrt(2.4 * 2 / an)), 2) + 2 * 1.8 * std::max(0.0, d - 2)));
			u0 = u;
		}
		if (a.route.longueur() - a.s < 25) v0 = std::min(v0, std::max(1.5, (a.route.longueur() - a.s) * 0.5));
		// conduite calme : distance de securite, freinage souple, freinage fort si besoin
		const double garde = 2.0 + a.v * 1.1 + a.v * (a.v - vd) / (2 * std::sqrt(1.8 * 2.6));
		double acc = 1.8 * (1 - std::pow(a.v / std::max(0.5, v0), 4) - (libre < 1e8 ? std::pow(std::max(0.5, garde) / std::max(0.1, libre), 2) : 0));
		acc = std::clamp(acc, -8.0, 1.8);
		if (a.arret > 0) acc = -8;
		a.v = std::max(0.0, a.v + acc * dt);
		if (libre < 0.7) a.v = 0;
		a.s += a.v * dt;
		// apres un choc : glisse, s arrete, puis rejoint sa file
		const double g = a.pousse.len();
		if (g > 0) a.pousse = a.pousse * (std::max(0.0, g - 6 * dt) / g);
		a.ecart = a.ecart + a.pousse * dt;
		const double e = a.ecart.len();
		if (e > 0 && a.arret <= 0) a.ecart = a.ecart * (std::max(0.0, e - std::min(1.2, a.v * 0.4) * dt) / e);
		P2 ar, avn;
		const P2 p = a.route.a(a.s);
		avn = a.route.a(a.s + M.l * 0.6);
		ar = a.route.a(a.s - M.l * 0.6);
		a.av = (avn - ar).norm(); // l avant suit les deux essieux : pas d a coup dans les virages
		a.pos = p + a.ecart;
		a.bloque = a.v < 0.2 && a.arret <= 0 ? a.bloque + dt : 0;
		const double dj = (a.pos - joueur.c).len();
		const bool fini = a.route.longueur() - a.s < 0.6;
		if (fini || dj > loin * 1.25 || (a.bloque > 14 && dj > 45))
		{
			if (a.bloque > 14) ++coinces;
			++renvois;
			naitre(a, proche);
		}
	}
	// Le joueur touche-t-il une voiture ? n : du trafic vers le joueur.
	int touche(const Boite& j, P2& n, double& trop)
	{
		int r = -1;
		trop = 0;
		for (int i = 0; i < int(autos.size()); ++i)
		{
			P2 m;
			if (autos[i].file < 0 || (autos[i].pos - j.c).len() > 9) continue;
			const double t = contact(j, boite(autos[i], modeles), m);
			if (t > trop) { trop = t; n = m; r = i; }
		}
		return r;
	}
	void percuter(int i, P2 n, double force) // force : vitesse du choc, m/s
	{
		Auto& a = autos[i];
		if (force > 1) a.pousse = n * -std::min(7.0, force * 0.45 * 2.2 / modeles[a.modele].l);
		a.v *= 0.3;
		a.arret = std::max(a.arret, 1.5 + std::min(5.0, force * 0.4));
	}

	// ---------- passants
	bool naitre(Passant& g, double loin_du_joueur)
	{
		for (int e = 0; e < 60; ++e)
		{
			const int c = std::min(int(hasard() * plan.trottoirs.size()), int(plan.trottoirs.size()) - 1);
			const Trace& t = plan.trottoirs[c];
			if (hasard() * 60 > t.longueur()) continue;
			const double s = hasard() * t.longueur();
			P2 av;
			const P2 p = t.a(s, &av);
			const double d = (p - joueur.c).len();
			if (d < loin_du_joueur || d > loin_gens) continue;
			bool libre = true;
			for (const Passant& b : gens)
				if (&b != &g && b.chemin >= 0 && (b.pos - p).len() < 1.2) libre = false;
			if (!libre) continue;
			g.chemin = c;
			g.s = s;
			g.sens = hasard() < 0.5 ? -1 : 1;
			g.ecart = {};
			g.pos = p;
			g.cap = std::atan2(av.x * g.sens, av.z * g.sens);
			if (g.allure == 0) g.cap = hasard() * 6.283;
			return true;
		}
		g.chemin = -1;
		g.pos = {1e6, 1e6};
		return false;
	}
	void avancer(Passant& g, double dt)
	{
		if (g.chemin < 0) { naitre(g, proche); return; }
		const Trace& t = plan.trottoirs[g.chemin];
		const P2 avant = g.pos;
		// la voiture du joueur arrive sur lui : il se jette de cote
		bool fuit = false;
		const double vj = vit_joueur.len();
		if (vj > 3)
		{
			const P2 d = vit_joueur * (1 / vj), r = g.pos - joueur.c;
			const double x = r.dot(d), y = r.dot(d.cote());
			if (x > 0 && x < vj * 1.3 + 3 && std::abs(y) < 1.9 && g.ecart.len() < 2.4)
			{
				g.ecart = g.ecart + d.cote() * ((y < 0 ? -1 : 1) * 3.6 * dt);
				fuit = true;
			}
		}
		if (!fuit)
		{
			const double e = g.ecart.len();
			if (e > 0) g.ecart = g.ecart * (std::max(0.0, e - 0.9 * dt) / e);
		}
		double but = fuit ? 0 : g.allure;
		P2 av;
		t.a(g.s, &av);
		av = av * g.sens;
		for (const Passant& b : gens) // il ne marche pas dans le dos de quelqu un
		{
			if (&b == &g || b.chemin < 0) continue;
			const P2 r = b.pos - g.pos;
			const double x = r.dot(av), y = r.dot(av.cote());
			if (x > 0 && x < 1.3 && std::abs(y) < 0.5)
			{
				const P2 w{std::sin(b.cap), std::cos(b.cap)};
				if (b.allure > 0 && w.dot(av) > 0) but = std::min(but, b.v * 0.9);
				else g.ecart = g.ecart + av.cote() * ((y > 0 ? -1 : 1) * 0.7 * dt); // il le contourne
			}
		}
		const double cap = std::atan2(av.x, av.z);
		double tourne = 0;
		if (g.allure > 0)
		{
			tourne = std::remainder(cap - g.cap, 6.283185307179586);
			g.cap += std::clamp(tourne, -4 * dt, 4 * dt);
		}
		but *= std::max(0.0, std::cos(tourne));
		g.v += std::clamp(but - g.v, -4 * dt, 2 * dt);
		g.s += g.v * g.sens * dt;
		if (g.s < 0.3 || g.s > t.longueur() - 0.3) { g.s = std::clamp(g.s, 0.3, t.longueur() - 0.3); g.sens = -g.sens; }
		// chacun tient sa droite ; le coin des trottoirs est arrondi
		P2 b1;
		const P2 p1 = t.a(g.s + 0.8), p0 = t.a(g.s - 0.8);
		b1 = (p1 - p0).norm().cote() * (g.allure > 0 ? g.cote * std::cos(g.cap - std::atan2(p1.x - p0.x, p1.z - p0.z)) : 0);
		g.pos = (p1 + p0) * 0.5 + b1 + g.ecart;
		P2 n;
		const double trop = contact({g.pos, {0, 1}, 0.25, 0.25}, joueur, n); // jamais dans la voiture
		if (trop > 0) { g.pos = g.pos + n * trop; g.ecart = g.ecart + n * trop; }
		// les pieds ne glissent pas : la pose suit la distance parcourue
		const double fait = std::min((g.pos - avant).len(), 0.3);
		g.phase += fait / (pas[g.qui] * g.taille);
		g.phase -= std::floor(g.phase);
		const bool debout = fait < 0.15 * dt;
		g.pose = debout ? -1 : g.phase;
		const double d = (g.pos - joueur.c).len();
		if (d > loin_gens * 1.2) naitre(g, proche);
	}

	void avancer(double dt, const Boite& j, P2 vj)
	{
		joueur = j;
		vit_joueur = vj;
		for (Auto& a : autos)
		{
			if (a.file < 0) naitre(a, proche);
			else avancer(a, dt);
		}
		for (Passant& g : gens) avancer(g, dt);
	}
};

} // namespace sahel
