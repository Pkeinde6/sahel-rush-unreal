Shader "SahelRush/Poussiere"
{
	// poussiere et traces de pneus : couleur et force dans les sommets, bord doux, eclaire par le soleil
	SubShader
	{
		Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
		Pass
		{
			Tags { "LightMode" = "UniversalForward" }
			Blend SrcAlpha OneMinusSrcAlpha
			ZWrite Off
			Cull Off
			Offset -1, -1
			HLSLPROGRAM
			#pragma target 3.5
			#pragma vertex Sommet
			#pragma fragment Image
			#pragma multi_compile_fog
			#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
			struct Entree { float4 pos : POSITION; float2 u : TEXCOORD0; float4 c : COLOR; };
			struct Milieu { float4 sv : SV_POSITION; float3 w : TEXCOORD0; float3 u : TEXCOORD1; float4 c : TEXCOORD2; };
			Milieu Sommet(Entree e)
			{
				Milieu o;
				o.w = TransformObjectToWorld(e.pos.xyz);
				o.sv = TransformWorldToHClip(o.w);
				o.u = float3(e.u, ComputeFogFactor(o.sv.z));
				o.c = e.c;
				return o;
			}
			float4 Image(Milieu i) : SV_Target
			{
				float2 q = i.u.xy * 2.0 - 1.0;
				float a = saturate(1.0 - dot(q, q));
				Light l = GetMainLight(TransformWorldToShadowCoord(i.w));
				float3 c = i.c.rgb * (l.color * (0.30 * l.shadowAttenuation) + SampleSH(float3(0, 1, 0)));
				return float4(MixFog(c, i.u.z), i.c.a * a);
			}
			ENDHLSL
		}
	}
}
