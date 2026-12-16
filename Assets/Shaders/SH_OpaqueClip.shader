Shader "Descent/Opaque Clip" {
Properties {
    _MainTex ("Base (RGB)", 2D) = "white" {}
	_Color("Tint", Color) = (1,1,1,1)
}
SubShader {
    Tags { "Queue"="Geometry" "IgnoreProjector"="True" "RenderType"="Opaque" }
	Fog { Mode Off }
	Cull Off
	ZWrite On
	Blend Off
	
	Pass
	{
		Tags {"LightMode" = "ForwardBase"}

		CGPROGRAM
		#pragma vertex vert
		#pragma fragment frag

		#pragma multi_compile_fog
        #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
        #pragma glsl
		#pragma target 3.0

		sampler2D _MainTex;
		float4 _MainTex_ST;
		
		half4 _Color;
		
        #include "UnityCG.cginc"
        #include "Lighting.cginc"
        #include "AutoLight.cginc"

		struct VertexInput {
			float4 vertex : POSITION;
			float3 normal : NORMAL;
			float2 uv : TEXCOORD0;
		};
		
		struct VertexOutput
		{
			float4 pos : SV_POSITION;
			float2 uv : TEXCOORD0;

			UNITY_FOG_COORDS(3)
			SHADOW_COORDS(4)
            fixed3 diff : COLOR0;
            fixed3 ambient : COLOR1;
		};
		
		VertexOutput vert (VertexInput v) {
			VertexOutput o;
			o.pos = mul(UNITY_MATRIX_MVP, v.vertex);
			o.uv = TRANSFORM_TEX(v.uv, _MainTex);
			
			// vertex lighting
			float3 wNorm = UnityObjectToWorldNormal(v.normal);
            half NdotL = saturate(dot(wNorm, _WorldSpaceLightPos0.xyz));
            o.diff = NdotL * _LightColor0.rgb;
            o.ambient = ShadeSH9(half4(wNorm, 1.0f));

            TRANSFER_SHADOW(o);
			UNITY_TRANSFER_FOG(o, o.pos);

			return o;
		}
		
		fixed4 frag (VertexOutput i) : SV_Target
		{
			fixed4 c = tex2D(_MainTex, i.uv);
			clip(c.a - 0.5);

			c.rgb *= _Color.rgb;
			
            fixed shadow = SHADOW_ATTENUATION(i);
			fixed3 lighting = i.diff * shadow + i.ambient;
            c.rgb *= lighting;

			UNITY_APPLY_FOG(i.fogCoord, c);

            return c;
		}
		ENDCG
	}

	Pass
	{
		Tags {"LightMode" = "ShadowCaster"}

		CGPROGRAM
		#pragma vertex vert
		#pragma fragment frag
		
		#pragma multi_compile_shadowcaster
        #pragma glsl
		#pragma target 3.0

		sampler2D _MainTex;
		float4 _MainTex_ST;
		
        #include "UnityCG.cginc"

		struct VertexInput {
			float4 vertex : POSITION;
			float3 normal : NORMAL;
			float2 uv : TEXCOORD0;
		};
		
		struct VertexOutput
		{
			V2F_SHADOW_CASTER;
			float2 uv : TEXCOORD0;
		};
		
		VertexOutput vert (VertexInput v) {
			VertexOutput o;
			TRANSFER_SHADOW_CASTER_NORMALOFFSET(o);
			o.uv = TRANSFORM_TEX(v.uv, _MainTex);
			return o;
		}
		
		fixed4 frag (VertexOutput i) : SV_Target
		{
			fixed4 c = tex2D(_MainTex, i.uv);
			clip(c.a - 0.5);
			SHADOW_CASTER_FRAGMENT(i)
		}
		ENDCG
	}
}

Fallback "Mobile/Diffuse"
}
