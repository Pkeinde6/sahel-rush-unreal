# Ecrit Formules.hlsl (les memes formules de couleur que export/formules.json) et un .shader par matiere.
import json, os
ICI = os.path.dirname(os.path.abspath(__file__))
D = os.path.join(ICI, "Assets", "SahelRush", "Shaders")
F = json.load(open(os.path.join(ICI, "..", "export", "formules.json"), encoding="utf-8"))
ENTREES = dict(sol="float2 P, float3 N1, float3 N2, float3 K, float3 A, float3 B", trottoir="float2 R, float2 Q, float3 T, float3 N1, float3 N2",
    objet="float3 T, float3 V, float A, float3 C", feuille="float3 T, float3 V", facade="float3 T, float3 V, float3 C", peint="float3 V",
    mur="float3 T, float3 V, float3 C, float3 N1, float3 N2, float3 N3, float H",
    toit="float3 c, float3 N",
    sable="float2 S, float2 P, float3 V, float3 N1, float3 N2, float3 B, float R",
    lointain="float3 V, float2 U, float2 W, float3 N")
t = "// Fabrique par fabriquer-shaders.py depuis export/formules.json : ne pas modifier ici.\n#ifndef SAHEL_FORMULES\n#define SAHEL_FORMULES\n"
for n, e in ENTREES.items():
    t += "float3 f_%s(%s)\n{\n%s\n}\n" % (n, e, F[n])
open(os.path.join(D, "Formules.hlsl"), "w", encoding="utf-8", newline="\n").write(t + "#endif\n")

PASSE = '''		Pass
		{
			Name "%s"
			Tags { "LightMode" = "%s" }
			%s
			HLSLPROGRAM
			#pragma target 3.5
			#pragma vertex Sommet
			#pragma fragment %s
			#pragma multi_compile_instancing
%s			#define GENRE_%s
			#include "Commun.hlsl"
			ENDHLSL
		}
'''
LUMIERE = "".join("\t\t\t#pragma %s\n" % p for p in ("multi_compile_fog", "multi_compile _ _ADDITIONAL_LIGHTS", "multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN", "multi_compile_fragment _ _SHADOWS_SOFT", "multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION"))
for g in ("Mur", "Fer", "Sol", "Trottoir", "Boutique", "Peint", "Objet", "Feuille", "Simple", "Immeuble", "Lointain", "Mer", "Sable", "Toit"):
    G = g.upper()
    coupe = g in ("Feuille", "Simple")
    s = '''Shader "SahelRush/%s"
{
	Properties
	{
		_Image ("Image", 2D) = "white" {}
		[NoScaleOffset] _Relief ("Relief", 2D) = "bump" {}
		[NoScaleOffset] _Brillant ("Brillant", 2D) = "white" {}
		[NoScaleOffset] _Bruit ("Bruit", 2D) = "gray" {}
		[NoScaleOffset] _Carte ("Carte du sol", 2D) = "black" {}
		[NoScaleOffset] _Sable ("Sable", 2D) = "white" {}
		_Couleur ("Couleur", Vector) = (1, 1, 1, 1)
		_Rugueux ("Rugueux", Float) = 0.85
		_Metal ("Metal", Float) = 0
		_Lueur ("Lueur", Float) = 0
		_Coupe ("Coupe", Float) = 0
		_Sommets ("Couleur des sommets", Float) = 0
		_Blanc ("Sans teinte", Float) = 0
		_Teinte ("Teinte", Vector) = (1, 1, 1, 0)
		_Fer ("Fer", Vector) = (1, 1, 1, 0)
		_Feux ("Feux", Vector) = (0, 0, 0, 0)
	}
	SubShader
	{
		Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "%s" "Queue" = "%s" }
		Cull Off
''' % (g, "TransparentCutout" if coupe else "Opaque", "AlphaTest" if coupe else "Geometry")
    s += PASSE % ("Image", "UniversalForward", "ZWrite On", "Image", LUMIERE, G)
    s += PASSE % ("Ombre", "ShadowCaster", "ZWrite On ColorMask 0", "Vide", "\t\t\t#define PASSE_OMBRE\n", G)
    s += PASSE % ("Profondeur", "DepthOnly", "ZWrite On ColorMask R", "Vide", "", G)
    s += PASSE % ("Normales", "DepthNormals", "ZWrite On", "Normales", "", G)
    open(os.path.join(D, g + ".shader"), "w", encoding="utf-8", newline="\n").write(s + "\t}\n}\n")
print("13 shaders ecrits")
