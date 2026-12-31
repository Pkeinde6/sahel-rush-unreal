#include "../projet/Source/SahelRush/Conduite.h"
#include <cstdio>
using namespace sahel;
static int fautes = 0;
static void voir(const char* n, bool ok, double a, double b = 0) { printf("%s %-38s %.2f %.2f\n", ok ? "OK   " : "FAUTE", n, a, b); fautes += !ok; }
static Conduite neuve(double pente = 0) {
	Conduite c; ferrari(c);
	double k = std::tan(pente);
	c.sol = [k](double, double, double z) { return Sol{true, z * k, V3{0, 1, -k}.norm()}; };
	c.placer({0, 0.3, 0}, {0, 0, 1});
	return c;
}
static void aller(Conduite& c, double s, double dt = 1 / 60.0) { for (int i = 0; i < int(s / dt + .5); i++) c.avancer(dt); }
int main() {
	{ auto c = neuve(); aller(c, 4); voir("repos : hauteur, vitesse", std::fabs(c.pos.y) < .12 && c.vit.len() < .05 && c.au_sol == 4, c.pos.y, c.vit.len()); }
	{ auto c = neuve(); aller(c, 1); c.gaz = 1; double t = 0; while (c.vitesse() < 100 / 3.6 && t < 20) { c.avancer(1 / 60.); t += 1 / 60.; }
	  voir("0 a 100 km/h en s", t > 1 && t < 5, t); aller(c, 40); voir("vitesse max km/h", c.vitesse() * 3.6 > 200 && c.vitesse() * 3.6 < 330, c.vitesse() * 3.6);
	  double z = c.pos.z, v = c.vitesse() * 3.6; c.gaz = 0; c.frein = 1; t = 0; while (c.vitesse() > .5 && t < 20) { c.avancer(1 / 60.); t += 1 / 60.; } voir("freinage depuis vmax : m, s", c.pos.z - z < 250 && t < 8, c.pos.z - z, t); (void)v;
	  aller(c, 3); voir("marche arriere km/h", c.vitesse() < -5 && c.vitesse() >= -14.1, c.vitesse() * 3.6); }
	{ auto c = neuve(); c.gaz = .5; aller(c, 3); c.volant = 1; double y0 = c.B.y.y, mi = y0; for (int i = 0; i < 300; i++) { c.avancer(1 / 60.); mi = std::fmin(mi, c.B.y.y); } voir("virage : reste sur ses roues", mi > .9, mi, c.glisse); voir("volant + : tourne vers +x", c.rot.y > .3, c.rot.y); }
	{ auto c = neuve(); c.gaz = 1; aller(c, 5); double a = c.vitesse(); c.veut_nitro = true; aller(c, 2); voir("nitro : gain km/h, reste", c.vitesse() > a + 5 && c.nitro < .6, (c.vitesse() - a) * 3.6, c.nitro); }
	{ auto c = neuve(); c.gaz = 1; aller(c, 4); c.volant = 1; c.frein_main = true; aller(c, .8); voir("frein a main : glisse m/s", c.glisse > 3, c.glisse, c.derive); }
	{ auto c = neuve(.15); c.placer({0, .3, 0}, {0, 0, 1}); aller(c, 5); voir("a l arret en cote : recul m", std::fabs(c.pos.z) < 1, c.pos.z, c.B.z.y); }
	{ auto c = neuve(); c.pos.y = 6; c.B.pivoter({0, 0, 1}, 2.6); aller(c, 8); voir("tombe sur le toit : se redresse", c.B.y.y > .9 && c.pos.y < .5, c.B.y.y, c.pos.y); }
	{ auto c = neuve(); c.gaz = 1; aller(c, 3); double v = c.vitesse(); c.heurter({0, 0, -1}, c.pos + V3{0.3, .5, 2.2}, .1); voir("mur de face : rebond", c.vit.z < 0 && c.vit.z > -.3 * v && c.choc > .5, c.vit.z, c.choc); double t = 0; while (c.au_sol < 4 && t < 9 || t < .2) { c.avancer(1 / 60.); t += 1 / 60.; } voir("apres le mur : 4 roues au sol en s", t < 1.5 && c.B.y.y > .9, t, c.B.y.y); aller(c, 2); voir("puis elle reste posee", c.au_sol == 4 && c.B.y.y > .98, c.B.y.y); }
	{ double z[3]; int i = 0; for (double f : {30., 60., 120.}) { auto c = neuve(); c.gaz = 1; aller(c, 8, 1 / f); z[i++] = c.pos.z; } voir("meme distance a 30, 60, 120 images/s", std::fabs(z[0] - z[2]) / z[2] < .03, z[0], z[2]); }
	{ auto c = neuve(); unsigned g = 7; bool ok = true; for (int i = 0; i < 60 * 600; i++) { if (i % 40 == 0) { auto r = [&] { g = g * 1103515245 + 12345; return ((g >> 16) & 1023) / 1023.0; }; c.gaz = r(); c.frein = r() > .8; c.volant = r() * 2 - 1; c.frein_main = r() > .85; c.veut_nitro = r() > .7; if (r() > .9) c.heurter(V3{r() - .5, 0, r() - .5}.norm(), c.pos + V3{0, .5, 1}, .1); } c.avancer(1 / 60.); ok = ok && std::isfinite(c.pos.x + c.vit.x + c.B.x.x) && c.pos.y > -1 && c.pos.y < 8; } voir("10 min de commandes au hasard", ok, c.pos.y); }
	printf("%d faute(s)\n", fautes);
	return fautes;
}
