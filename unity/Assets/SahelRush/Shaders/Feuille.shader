Shader "SahelRush/Feuille"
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
		Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }
		Cull Off
		Pass
		{
			Name "Image"
			Tags { "LightMode" = "UniversalForward" }
			ZWrite On
			HLSLPROGRAM
			#pragma target 3.5
			#pragma vertex Sommet
			#pragma fragment Image
			#pragma multi_compile_instancing
			#pragma multi_compile_fog
			#pragma multi_compile _ _ADDITIONAL_LIGHTS
			#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
			#pragma multi_compile_fragment _ _SHADOWS_SOFT
			#pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
			#define GENRE_FEUILLE
			#include "Commun.hlsl"
			ENDHLSL
		}
		Pass
		{
			Name "Ombre"
			Tags { "LightMode" = "ShadowCaster" }
			ZWrite On ColorMask 0
			HLSLPROGRAM
			#pragma target 3.5
			#pragma vertex Sommet
			#pragma fragment Vide
			#pragma multi_compile_instancing
			#define PASSE_OMBRE
			#define GENRE_FEUILLE
			#include "Commun.hlsl"
			ENDHLSL
		}
		Pass
		{
			Name "Profondeur"
			Tags { "LightMode" = "DepthOnly" }
			ZWrite On ColorMask R
			HLSLPROGRAM
			#pragma target 3.5
			#pragma vertex Sommet
			#pragma fragment Vide
			#pragma multi_compile_instancing
			#define GENRE_FEUILLE
			#include "Commun.hlsl"
			ENDHLSL
		}
		Pass
		{
			Name "Normales"
			Tags { "LightMode" = "DepthNormals" }
			ZWrite On
			HLSLPROGRAM
			#pragma target 3.5
			#pragma vertex Sommet
			#pragma fragment Normales
			#pragma multi_compile_instancing
			#define GENRE_FEUILLE
			#include "Commun.hlsl"
			ENDHLSL
		}
	}
}
