// Partie commune des matieres de Dakar (URP). Chaque .shader choisit un GENRE_... avant d inclure ce fichier.
// Les uv gardent le sens des fichiers du jeu (v vers le bas) : lire() retourne v au moment de lire l image.
#ifndef SAHEL_COMMUN
#define SAHEL_COMMUN
#if defined(GENRE_OBJET) || defined(GENRE_SIMPLE)
#define AVEC_FEUX
#endif
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Formules.hlsl"

SAMPLER(sampler_Image);
TEXTURE2D(_Image);
TEXTURE2D(_Relief);
TEXTURE2D(_Brillant);
TEXTURE2D(_Bruit);
TEXTURE2D(_Carte);
TEXTURE2D(_Sable);
float4 _Couleur;
float _Rugueux, _Metal, _Lueur, _Coupe, _Sommets, _Blanc;
float3 _LightDirection;

UNITY_INSTANCING_BUFFER_START(Exemplaire)
	UNITY_DEFINE_INSTANCED_PROP(float4, _Teinte) // couleur du mur ou de la voiture ; w : hauteur du sol
	UNITY_DEFINE_INSTANCED_PROP(float4, _Fer)
	UNITY_DEFINE_INSTANCED_PROP(float4, _Feux) // frein, phares, demi longueur, demi largeur ; 0 : pas une voiture
UNITY_INSTANCING_BUFFER_END(Exemplaire)

struct Entree
{
	float4 pos : POSITION;
	float3 n : NORMAL;
	float2 u0 : TEXCOORD0;
	float2 u1 : TEXCOORD1;
	float2 u2 : TEXCOORD2;
	float4 c : COLOR;
	UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Milieu
{
	float4 sv : SV_POSITION;
	float3 w : TEXCOORD0;
	float3 n : TEXCOORD1;
	float4 u01 : TEXCOORD2;
	float3 u2 : TEXCOORD3; // z : brume
	float4 c : TEXCOORD4;
	UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Matiere { float3 couleur; float rugueux, metal, alpha; float3 lueur; float2 uvn; float relief; };

float4 lire(TEXTURE2D_PARAM(t, s), float2 uv) { return SAMPLE_TEXTURE2D(t, s, float2(uv.x, 1.0 - uv.y)); }
#define LIRE(t, uv) lire(TEXTURE2D_ARGS(t, sampler_Image), uv)

// normale juste meme si la piece est etiree
float3 NormaleMonde(float3 n)
{
	float3x3 m = (float3x3)GetObjectToWorldMatrix();
	float3 a = float3(m[0][0], m[1][0], m[2][0]), b = float3(m[0][1], m[1][1], m[2][1]), c = float3(m[0][2], m[1][2], m[2][2]);
	float3 r = cross(b, c) * n.x + cross(c, a) * n.y + cross(a, b) * n.z;
	return r * (dot(a, cross(b, c)) < 0 ? -1.0 : 1.0);
}

Milieu Sommet(Entree e)
{
	Milieu o = (Milieu)0;
	UNITY_SETUP_INSTANCE_ID(e);
	UNITY_TRANSFER_INSTANCE_ID(e, o);
	o.w = TransformObjectToWorld(e.pos.xyz);
	o.n = SafeNormalize(NormaleMonde(e.n));
	#ifdef PASSE_OMBRE
	o.sv = TransformWorldToHClip(ApplyShadowBias(o.w, o.n, _LightDirection));
	#if UNITY_REVERSED_Z
	o.sv.z = min(o.sv.z, o.sv.w * UNITY_NEAR_CLIP_VALUE);
	#else
	o.sv.z = max(o.sv.z, o.sv.w * UNITY_NEAR_CLIP_VALUE);
	#endif
	#else
	o.sv = TransformWorldToHClip(o.w);
	#endif
	o.u01 = float4(e.u0, e.u1);
	o.u2 = float3(e.u2, ComputeFogFactor(o.sv.z));
	#ifdef AVEC_FEUX
	o.u01.zw = e.pos.xy;
	o.u2.x = e.pos.z;
	#endif
	o.c = e.c;
	return o;
}

Matiere Lire(Milieu i)
{
	Matiere m = (Matiere)0;
	m.rugueux = _Rugueux;
	m.metal = _Metal;
	m.alpha = 1;
	float2 u = i.u01.xy;
#if defined(GENRE_MUR) || defined(GENRE_FER) || defined(GENRE_IMMEUBLE)
	float2 ho = i.n.xz; // le long du mur, quelle que soit la direction de la rue
	float tour = (floor(atan2(ho.y, ho.x) * 7.6394 + 0.37) + 0.13) / 7.6394; // 48 directions : pas de bande brouillee dans l arrondi des coins
	ho = dot(ho, ho) > 0.04 ? float2(cos(tour), sin(tour)) : float2(0.707, 0.707);
	float x = i.w.z * ho.x - i.w.x * ho.y;
	float3 N1 = LIRE(_Bruit, float2(x * 0.55, i.w.y * 0.04)).rgb, N2 = LIRE(_Bruit, float2(x * 0.11, i.w.y * 0.13)).rgb, N3 = LIRE(_Bruit, float2(x, i.w.y) * 0.37).rgb;
#endif
#if defined(GENRE_MUR) || defined(GENRE_FER)
	float3 T = LIRE(_Image, u).rgb;
	m.uvn = u;
	m.relief = 1;
	m.rugueux = LIRE(_Brillant, u).g;
	#ifdef GENRE_MUR
	float4 q = UNITY_ACCESS_INSTANCED_PROP(Exemplaire, _Teinte);
	m.couleur = f_mur(T, i.c.rgb, lerp(q.rgb, 1.0, _Blanc), N1, N2, N3, i.w.y - q.w);
	m.couleur = lerp(i.c.rgb * float3(0.34, 0.305, 0.262), m.couleur, i.c.a);
	m.couleur = lerp(m.couleur, f_toit(m.couleur, LIRE(_Bruit, i.w.xz / 9.0).rgb), smoothstep(0.7, 0.9, i.n.y) * step(2.6, i.w.y - q.w)); // alpha 0 : ciment nu des coins casses
	#else
	m.couleur = f_facade(T, i.c.rgb, UNITY_ACCESS_INSTANCED_PROP(Exemplaire, _Fer).rgb);
	#endif
#elif defined(GENRE_IMMEUBLE)
	// immeuble vu de loin et murs aveugles ; alpha de l image : partie peinte ; alpha des sommets : hauteur / 12 m
	float4 T = LIRE(_Image, u);
	m.uvn = u;
	m.relief = 1;
	m.couleur = lerp(T.rgb * 0.8, f_mur(T.rgb, i.c.rgb, 1.0, N1, N2, N3, i.c.a * 12.0), T.a);
	m.couleur = lerp(m.couleur, f_toit(m.couleur, LIRE(_Bruit, i.w.xz / 9.0).rgb), smoothstep(0.7, 0.9, i.n.y)); // terrasse en ciment sale
#elif defined(GENRE_TOIT)
	m.couleur = f_toit(_Couleur.rgb, LIRE(_Bruit, i.w.xz / 9.0).rgb);
#elif defined(GENRE_LOINTAIN)
	m.couleur = f_lointain(i.c.rgb, u, fwidth(u) / float2(3.0, 3.1), LIRE(_Bruit, i.w.xz / 37.0 + i.w.y * 0.03).rgb);
#elif defined(GENRE_MER)
	m.couleur = _Couleur.rgb;
#elif defined(GENRE_SABLE)
	m.uvn = i.w.xz / 1.7;
	m.relief = 1;
	m.couleur = f_sable(u, i.w.xz, i.c.rgb, LIRE(_Bruit, i.w.xz / 5.7).rgb, LIRE(_Bruit, i.w.xz / 53.0).rgb, LIRE(_Sable, m.uvn).rgb, LIRE(_Bruit, float2(u.y / 1.3, u.x / 90.0)).g * 0.6 + LIRE(_Bruit, float2(u.y / 4.3 + 0.37, u.x / 160.0)).r * 0.4);
	m.rugueux = lerp(_Rugueux, 0.30, i.c.g * i.c.g); // sable mouille
#elif defined(GENRE_SOL)
	float2 P = u * 774.0;
	m.uvn = P / 4.0;
	m.relief = 1;
	m.couleur = f_sol(P, LIRE(_Bruit, P / 5.3).rgb, LIRE(_Bruit, P / 41.0).rgb, LIRE(_Carte, u).rgb, LIRE(_Image, m.uvn).rgb, LIRE(_Sable, m.uvn).rgb);
#elif defined(GENRE_TROTTOIR)
	float2 P = i.u2.xy;
	m.uvn = P / 1.9;
	m.relief = 1;
	m.couleur = f_trottoir(u, i.u01.zw, LIRE(_Image, m.uvn).rgb, LIRE(_Bruit, P / 4.1).rgb, LIRE(_Bruit, P / 29.0).rgb);
#elif defined(GENRE_BOUTIQUE)
	m.couleur = u.x < -0.01 ? i.c.rgb : LIRE(_Image, u).rgb; // uv negatif : toile de l auvent
#elif defined(GENRE_PEINT)
	m.couleur = f_peint(i.c.rgb);
#elif defined(GENRE_OBJET)
	// alpha des sommets : 1 peinture, 0.75 vitre, 0.5 metal, 0 mat
	float A = i.c.a;
	m.couleur = f_objet(LIRE(_Image, u).rgb, i.c.rgb, A, UNITY_ACCESS_INSTANCED_PROP(Exemplaire, _Teinte).rgb);
	m.rugueux = A > 0.85 ? _Rugueux : (A > 0.7 ? 0.08 : (A > 0.4 ? 0.4 : 0.85));
	m.metal = A > 0.4 && A < 0.7 ? 0.75 : 0.0;
#elif defined(GENRE_FEUILLE)
	float4 T = LIRE(_Image, u);
	m.couleur = f_feuille(T.rgb, i.c.rgb);
	m.alpha = T.a;
#else // GENRE_SIMPLE
	float4 T = LIRE(_Image, u) * _Couleur;
	m.couleur = T.rgb * lerp(1.0, i.c.rgb, _Sommets);
	m.alpha = T.a;
	m.lueur = m.couleur * _Lueur;
#endif
#ifdef AVEC_FEUX // les lampes : rouge aux coins arriere, claire aux coins avant (l avant est -z)
	float4 F = UNITY_ACCESS_INSTANCED_PROP(Exemplaire, _Feux);
	if (F.x + F.y > 0.0)
	{
		float3 p = float3(abs(i.u01.z), i.u01.w, i.u2.x), c = m.couleur;
		float coin = smoothstep(0.42, 0.55, p.x / F.w) * smoothstep(0.42, 0.50, p.y) * (1.0 - smoothstep(1.15, 1.25, p.y));
		float rouge = saturate((c.r - 2.2 * max(c.g, c.b)) * 8.0) * saturate(c.r * 6.0 - 0.3);
		float clair = saturate(min(c.r, min(c.g, c.b)) * 5.0 - 0.9);
		m.lueur += float3(5.0, 0.25, 0.12) * (F.x * coin * rouge * smoothstep(F.z - 0.45, F.z - 0.25, p.z));
		m.lueur += float3(5.0, 4.6, 3.9) * (F.y * coin * clair * smoothstep(F.z - 0.45, F.z - 0.25, -p.z));
	}
#endif
	return m;
}

// la normale regarde toujours la camera ; le relief de l image s ajoute sans tangentes dans le modele
float3 Normale(Milieu i, Matiere m, float3 vue)
{
	float3 dx = ddx(i.w), dy = ddy(i.w), g = cross(dx, dy), n = SafeNormalize(i.n);
	g *= dot(g, vue) < 0 ? -1.0 : 1.0;
	n *= dot(n, g) < 0 ? -1.0 : 1.0;
	#if defined(GENRE_MUR) || defined(GENRE_FER) || defined(GENRE_SOL) || defined(GENRE_TROTTOIR) || defined(GENRE_IMMEUBLE) || defined(GENRE_SABLE)
	float2 ux = ddx(m.uvn), uy = ddy(m.uvn);
	float3 py = cross(dy, n), px = cross(n, dx), t = py * ux.x + px * uy.x, b = -(py * ux.y + px * uy.y); // image : vert vers le haut, v vers le bas
	float k = max(dot(t, t), dot(b, b));
	float3 r = LIRE(_Relief, m.uvn).rgb * 2.0 - 1.0;
	float sens = dot(cross(dx, dy), n) < 0 ? -1.0 : 1.0;
	if (k > 1e-20) n = normalize((t * r.x + b * r.y) * (sens / sqrt(k)) + n * max(r.z, 0.2));
	#endif
	#ifdef GENRE_SABLE // rides du vent, ornieres de la piste ; effacees au loin
	float2 P = i.w.xz, S = i.u01.xy;
	float no = LIRE(_Bruit, P / 3.1).r, f1 = P.x * 0.78 + P.y * 0.62 + no * 0.16, l1 = saturate(1.0 - fwidth(f1) * 9.0), l2 = saturate(1.0 - fwidth(S.y) * 7.0);
	n.xz += float2(0.78, 0.62) * (cos(f1 * 52.0) * 0.17 * l1 * i.c.b);
	n += SafeNormalize(cross(ddx(i.w) * ddy(S.x) - ddy(i.w) * ddx(S.x), n)) * ((LIRE(_Bruit, float2(S.y / 1.3, S.x / 90.0)).g - 0.48) * 0.55 * l2 * i.c.r);
	n = normalize(n);
	#endif
	#ifdef GENRE_MER // trois houles qui se croisent, plus calmes au loin
	float2 p = i.w.xz, v = (LIRE(_Bruit, p / 61.0 + _Time.y * float2(0.011, 0.007)).rg + LIRE(_Bruit, p / 23.0 - _Time.y * float2(0.016, 0.021)).gr + LIRE(_Bruit, p / 7.3 + _Time.y * float2(-0.03, 0.05)).rg) / 3.0 - 0.48;
	n = normalize(float3(v.x, 1.0, v.y) * float3(1.6, 1.0, 1.6));
	#endif
	return n;
}

float4 Image(Milieu i) : SV_Target
{
	UNITY_SETUP_INSTANCE_ID(i);
	Matiere m = Lire(i);
	clip(m.alpha - _Coupe);
	float3 vue = GetWorldSpaceNormalizeViewDir(i.w);
	InputData d = (InputData)0;
	d.positionWS = i.w;
	d.positionCS = i.sv;
	d.normalWS = Normale(i, m, vue);
	d.viewDirectionWS = vue;
	d.shadowCoord = TransformWorldToShadowCoord(i.w);
	d.fogCoord = i.u2.z;
	d.bakedGI = SampleSH(d.normalWS);
	d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.sv);
	d.shadowMask = 1;
	SurfaceData s = (SurfaceData)0;
	s.albedo = saturate(m.couleur);
	s.metallic = m.metal;
	s.smoothness = 1.0 - m.rugueux;
	s.occlusion = 1;
	s.emission = m.lueur;
	s.alpha = 1;
	#ifdef GENRE_FEUILLE // le soleil passe a travers les feuilles
	Light l = GetMainLight(d.shadowCoord);
	s.emission += s.albedo * l.color * (saturate(-dot(d.normalWS, l.direction)) * 0.30 * l.shadowAttenuation);
	#endif
	float4 c = UniversalFragmentPBR(d, s);
	c.rgb = min(max(c.rgb, 0.0), 8.0); // max d abord : un calcul rate donne du noir et non un halo blanc ; 8 : borne des reflets du soleil
	return float4(MixFog(c.rgb, d.fogCoord), 1);
}

float4 Vide(Milieu i) : SV_Target
{
	#if defined(GENRE_FEUILLE) || defined(GENRE_SIMPLE)
	clip(Lire(i).alpha - _Coupe);
	#endif
	return 0;
}

float4 Normales(Milieu i) : SV_Target
{
	#if defined(GENRE_FEUILLE) || defined(GENRE_SIMPLE)
	clip(Lire(i).alpha - _Coupe);
	#endif
	float3 n = SafeNormalize(i.n);
	return float4(dot(n, GetWorldSpaceNormalizeViewDir(i.w)) < 0 ? -n : n, 0);
}
#endif
