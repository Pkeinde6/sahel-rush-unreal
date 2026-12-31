// Conduite de Sahel Rush, portee de voiture.gd. Aucun lien avec Unreal : se teste seule (essais/essai_conduite.cpp).
// Repere : metres, y vers le haut, l avant de la voiture est l axe z.
#pragma once
#include <cmath>
#include <functional>

namespace sahel {

struct V3 {
	double x = 0, y = 0, z = 0;
	V3 operator+(const V3& o) const { return {x + o.x, y + o.y, z + o.z}; }
	V3 operator-(const V3& o) const { return {x - o.x, y - o.y, z - o.z}; }
	V3 operator*(double k) const { return {x * k, y * k, z * k}; }
	void operator+=(const V3& o) { x += o.x; y += o.y; z += o.z; }
	void operator-=(const V3& o) { x -= o.x; y -= o.y; z -= o.z; }
	double dot(const V3& o) const { return x * o.x + y * o.y + z * o.z; }
	V3 cross(const V3& o) const { return {y * o.z - z * o.y, z * o.x - x * o.z, x * o.y - y * o.x}; }
	double len() const { return std::sqrt(dot(*this)); }
	V3 norm() const { double l = len(); return l > 1e-12 ? *this * (1.0 / l) : V3{0, 1, 0}; }
};

inline double borne(double v, double a, double b) { return v < a ? a : v > b ? b : v; }
inline double entre(double a, double b, double t) { return a + (b - a) * t; }
inline double signe(double v) { return v > 0 ? 1.0 : v < 0 ? -1.0 : 0.0; }
inline double doux(double a, double b, double v) { double t = borne((v - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }
inline V3 tourner(const V3& v, const V3& axe, double a) {
	double c = std::cos(a), s = std::sin(a);
	return v * c + axe.cross(v) * s + axe * (axe.dot(v) * (1 - c));
}

struct Base {
	V3 x{1, 0, 0}, y{0, 1, 0}, z{0, 0, 1};
	V3 vers(const V3& v) const { return x * v.x + y * v.y + z * v.z; }
	V3 depuis(const V3& v) const { return {x.dot(v), y.dot(v), z.dot(v)}; }
	void pivoter(const V3& axe, double a) {
		z = tourner(z, axe, a).norm();
		y = tourner(y, axe, a);
		x = y.cross(z).norm();
		y = z.cross(x);
	}
};

struct Sol { bool touche = false; double haut = 0; V3 n{0, 1, 0}; };
struct Fiche { double masse = 1450, vmax = 68; }; // Ferrari

struct Roue {
	V3 p; double r = 0.36; bool av = false;
	bool sol = false; double c = 0, tour = 0, angle = 0; // enfoncement, rad/s, angle cumule
};

struct Conduite {
	std::function<Sol(double x, double y, double z)> sol; // hauteur du sol sous un point
	Fiche fiche;
	Roue roues[4];
	V3 pos, vit, rot;
	Base B;
	double gaz = 0, frein = 0, volant = 0; // commandes
	bool frein_main = false, veut_nitro = false;
	double braque = 0, angle_av = 0, nitro = 1, feu = 0, choc = 0, glisse = 0, derive = 0, lacet = 0, reste_choc = 0, secousse = 0;
	int au_sol = 0;

	double vitesse() const { return vit.dot(B.z); }

	void placer(const V3& p, const V3& avant) {
		pos = p; vit = rot = V3{};
		B.z = V3{avant.x, 0, avant.z}.norm(); B.y = {0, 1, 0}; B.x = B.y.cross(B.z);
		braque = derive = lacet = reste_choc = 0;
	}

	// v : normale du mur (vers la voiture), ou : point touche, e : enfoncement
	void heurter(const V3& n, const V3& ou, double e) {
		pos += n * e;
		double vn = vit.dot(n);
		if (vn >= 0) return;
		vit -= n * (vn * 1.2);
		vit = vit * 0.985;
		rot += (ou - pos).cross(n * -vn) * 0.10;
		choc = std::fmax(choc, borne(-vn / 16.0, 0, 1));
	}

	void avancer(double dt) {
		const int S = 2;
		const double h = dt / S, m = fiche.masse;
		braque += (volant - braque) * std::fmin(1.0, dt * (std::fabs(volant) > 0.02 ? 5.5 : 8.0));
		reste_choc = borne(reste_choc + rot.dot(B.y) - lacet, -3.2, 3.2);
		angle_av = braque * std::fmax(entre(0.56, 0.10, borne(std::fabs(vitesse()) / 50.0, 0, 1)), 0.16);
		const bool nit = veut_nitro && nitro > 0 && gaz > 0.2;
		nitro = borne(nitro + (nit ? -dt / 4.0 : dt / 18.0), 0, 1);
		if (nit && feu <= 0.01) secousse = 0.25;
		secousse = std::fmax(0.0, secousse - dt);
		feu = nit ? std::fmin(1.0, feu + dt * 9) : std::fmax(0.0, feu - dt * 4);
		choc = std::fmax(0.0, choc - dt * 2.5);
		const double F0 = m * 9.81 * 0.25, debat = 0.34, raide = F0 / 0.115;
		const double amo = 2.0 * 0.42 * std::sqrt(raide * m * 0.25);
		for (int s = 0; s < S; s++) {
			V3 F = V3{0, -9.81 * m, 0} - vit * (vit.len() * 0.42), T;
			const V3 up = B.y, cg = pos + up * 0.62;
			au_sol = 0;
			int devant = 0;
			for (Roue& r : roues) {
				V3 a = pos + B.vers({r.p.x, r.p.y + debat, r.p.z});
				Sol q = sol(a.x, a.y, a.z);
				double L = q.touche ? (a.y - q.haut) / std::fmax(up.y, 0.35) - r.r : 1e9;
				double c = borne(debat + 0.115 - L, 0, debat + 0.09);
				r.sol = c > 0;
				r.c = entre(r.c, borne(debat + 0.115 - L, 0, debat + 0.05), 0.5);
				if (!r.sol) { r.angle += r.tour * h; continue; }
				au_sol++;
				devant += r.av;
				V3 br = a - up * (L + r.r) - cg, vp = vit + rot.cross(br);
				double N = borne(raide * c * (1.0 + std::fmax(0.0, c - 0.26) * 9.0) - amo * vp.dot(q.n), 0, F0 * 7.0);
				F += q.n * N;
				T += br.cross(q.n * N);
				double vd = vp.dot((B.z - q.n * B.z.dot(q.n)).norm());
				r.tour = frein_main && !r.av && vd > 0.8 ? 0.0 : vd / r.r;
				r.angle += r.tour * h;
			}
			if (au_sol >= 2) T += conduire(h, nit) * (devant ? 1.0 : 0.0); // roues avant en l air : le moteur ne la cabre plus
			else T += B.x * ((frein - gaz) * m * 0.5) + up * (braque * m * 0.4);
			// rappel : la caisse revient sur ses roues
			V3 pen = up.cross({0, 1, 0});
			T += (pen * (4.0 + 26.0 * doux(0.88, 0.45, up.y)) - (rot - up * rot.dot(up)) * (1.1 * doux(0.95, 0.6, up.y))) * m;
			if (au_sol < 4 || up.y < 0.9) caisse(cg, F, T);
			vit += F * (h / m);
			V3 tl = B.depuis(T) * (1850.0 / m);
			rot += B.vers({tl.x / 2900, tl.y / 3300, tl.z / 900}) * h;
			rot = rot * (1.0 - h * (au_sol ? 1.4 : 0.7));
			if (rot.len() > 6.0) rot = rot.norm() * 6.0;
			double ang = rot.len() * h;
			V3 cg2 = cg + vit * h;
			if (ang > 1e-6) B.pivoter(rot.norm(), ang);
			pos = cg2 - B.y * 0.62;
		}
		lacet = rot.dot(B.y);
	}

private:
	void caisse(const V3& cg, V3& F, V3& T) { // la caisse touche le sol
		static const V3 C[] = {{.95, .42, 2.05}, {-.95, .42, 2.05}, {.95, .42, -2}, {-.95, .42, -2}, {.7, 1.2, .1}, {-.7, 1.2, .1}, {.7, 1.1, -1.2}, {-.7, 1.1, -1.2}};
		const double m = fiche.masse;
		for (const V3& c : C) {
			V3 w = pos + B.vers(c);
			Sol q = sol(w.x, w.y + 1.0, w.z);
			double e = q.touche ? q.haut - w.y : 0;
			if (e <= 0) continue;
			V3 br = w - cg, vp = vit + rot.cross(br);
			double N = (e * m * 180.0 - std::fmin(vp.y, 0.0) * m * 1.6) * (1.0 - doux(1.0, 3.5, vp.y));
			V3 f{-vp.x * m * 0.5, N, -vp.z * m * 0.5};
			F += f;
			T += br.cross(f);
			if (vp.y < -4) choc = std::fmax(choc, borne(-vp.y / 14.0, 0, 1));
		}
	}

	V3 conduire(double h, bool nit) {
		const double vmx = fiche.vmax * 1.29 * (nit ? 1.35 : 1.0);
		double vf = vit.dot(B.z), vl = vit.dot(B.x);
		const double av0 = vf;
		if (gaz > 0) vf += gaz * 14.0 * std::fmax(-1.0, 1.0 - std::fmax(0.0, vf) / vmx) * h * (vmx / 60.0 + 0.5);
		if (nit) vf += 16.0 * (secousse > 0 ? 1.8 : 1.0) * h;
		if (frein > 0) vf -= frein * (vf > 1 ? 26.0 : 8.0) * h;
		if (frein_main) vf *= std::pow(0.8, h);
		vf *= std::pow(0.985, h * 7.2);
		vf -= signe(vf) * std::fmin(std::fabs(vf), 0.6 * h);
		vf = borne(vf, -14.0, std::fmax(vmx, av0 - 8.0 * h));
		// a l arret ou de travers, la pente ne l emporte pas
		V3 g = B.vers({B.x.y, 0, std::fabs(vf) < 1.5 && gaz <= 0 ? B.z.y : 0.0}) * (9.81 * h);
		derive += ((frein_main && std::fabs(vf) > 10 ? 1.0 : 0.0) - derive) * (1.0 - std::exp(-(frein_main ? 9.0 : 2.6) * h));
		const double sonne = std::fmin(1.0, std::fabs(reste_choc) / 2.5);
		const double cible = braque * std::fmin(1.0, std::fabs(vf) / 5.0) * signe(vf) * std::fmin(2.1, (32.0 + 16.0 * derive) / std::fmax(8.0, std::fabs(vf)));
		const double cote = cible * vf;
		reste_choc *= std::exp(-2.6 * h);
		lacet = cible * (1.0 - 0.7 * sonne) + reste_choc;
		rot += B.y * (lacet - rot.dot(B.y));
		const double n0 = std::sqrt(vf * vf + vl * vl);
		vl *= std::exp(-(6.0 - 4.4 * std::fmax(derive, sonne)) * h);
		const double n1 = std::fmax(0.5, std::sqrt(vf * vf + vl * vl));
		const double kv = n0 > 1 ? 1.0 + (n0 / n1 - 1.0) * 0.8 * (1.0 - sonne) : 1.0; // le virage ne casse pas la vitesse
		glisse = std::fabs(vl);
		vit = B.z * (vf * kv) + B.x * (vl * kv) + B.y * vit.dot(B.y) + g;
		V3 f = B.z * borne((vf - av0) / h, -10, 9) + B.x * borne(cote, -12, 12);
		return (B.y * -0.38).cross(f) * fiche.masse;
	}
};

inline void ferrari(Conduite& c) {
	const V3 P[4] = {{-.83, .36, 1.32}, {-.82, .36, -1.32}, {.83, .36, 1.32}, {.81, .36, -1.32}};
	for (int i = 0; i < 4; i++) { c.roues[i] = Roue{}; c.roues[i].p = P[i]; c.roues[i].av = P[i].z > 0; }
	c.fiche = {1450, 68};
}

} // namespace sahel
