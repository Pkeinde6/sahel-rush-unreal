// Partie commune des matieres de Dakar (URP). Chaque .shader choisit un GENRE_... avant d inclure ce fichier.
// Les uv gardent le sens des fichiers du jeu (v vers le bas) : lire() retourne v au moment de lire l image.
#ifndef SAHEL_COMMUN
#define SAHEL_COMMUN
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
#if defined(GENRE_MUR) || defined(GENRE_FER)
	float3 T = LIRE(_Image, u).rgb;
	m.uvn = u;
	m.relief = 1;
	m.rugueux = LIRE(_Brillant, u).g;
	#ifdef GENRE_MUR
	float4 q = UNITY_ACCESS_INSTANCED_PROP(Exemplaire, _Teinte);
	// coulures verticales, grandes taches, hauteur au dessus du sol ; l axe z d Unity est l inverse de celui du jeu
	float x = i.w.x - i.w.z;
	float3 N1 = LIRE(_Bruit, float2(x * 0.55, i.w.y * 0.04)).rgb, N2 = LIRE(_Bruit, float2(x * 0.11, i.w.y * 0.13)).rgb;
	m.couleur = f_mur(T, i.c.rgb, lerp(q.rgb, 1.0, _Blanc), N1, N2, i.w.y - q.w);
	#else
	m.couleur = f_facade(T, i.c.rgb, UNITY_ACCESS_INSTANCED_PROP(Exemplaire, _Fer).rgb);
	#endif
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
	return m;
}

// la normale regarde toujours la camera ; le relief de l image s ajoute sans tangentes dans le modele
float3 Normale(Milieu i, Matiere m, float3 vue)
{
	float3 dx = ddx(i.w), dy = ddy(i.w), g = cross(dx, dy), n = SafeNormalize(i.n);
	g *= dot(g, vue) < 0 ? -1.0 : 1.0;
	n *= dot(n, g) < 0 ? -1.0 : 1.0;
	#if defined(GENRE_MUR) || defined(GENRE_FER) || defined(GENRE_SOL) || defined(GENRE_TROTTOIR)
	float2 ux = ddx(m.uvn), uy = ddy(m.uvn);
	float3 py = cross(dy, n), px = cross(n, dx), t = py * ux.x + px * uy.x, b = -(py * ux.y + px * uy.y); // image : vert vers le haut, v vers le bas
	float k = max(dot(t, t), dot(b, b));
	float3 r = LIRE(_Relief, m.uvn).rgb * 2.0 - 1.0;
	float sens = dot(cross(dx, dy), n) < 0 ? -1.0 : 1.0;
	if (k > 1e-20) n = normalize((t * r.x + b * r.y) * (sens / sqrt(k)) + n * max(r.z, 0.2));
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
