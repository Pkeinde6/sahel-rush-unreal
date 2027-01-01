Shader "SahelRush/Nuage"
{
	// nuages : couleur et force dans les sommets, bord doux, sans brume
	SubShader
	{
		Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-50" }
		Pass
		{
			Tags { "LightMode" = "UniversalForward" }
			Blend SrcAlpha OneMinusSrcAlpha
			ZWrite Off
			Cull Off
			HLSLPROGRAM
			#pragma target 3.5
			#pragma vertex Sommet
			#pragma fragment Image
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
				return float4(i.c.rgb * lerp(1.0, _MainLightColor.rgb / max(_MainLightColor.r, 0.001), 0.6), i.c.a * a * a * saturate(i.w.y / 260.0));
			}
			ENDHLSL
		}
	}
}
