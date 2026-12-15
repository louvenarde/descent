Shader "Descent/Snow Terrain"
{
	Properties
	{
		_SnowTex ("Snow Texture", 2D) = "white" {}
		_RockTex ("Rock Texture", 2D) = "white" {}
		
		_FresnelColor ("Fresnel Color", Color) = (1,0,0,1)
		_FresnelBias ("Fresnel Bias", Float) = 0.0
		_FresnelScale ("Fresnel Scale", Float) = 1.0
		_FresnelPower ("Fresnel Power", Float) = 2.0

		_TessellationEdgeLength ("Tessellation Edge Length", Float) = 20.0
	}
	SubShader
	{
		Tags { "RenderType"="Opaque" }
		LOD 100

		Pass
		{
			Tags {"LightMode" = "ForwardBase"} // todo, impl ForwardAdd

			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag

			#define TESSELATION_ENABLED 0
			//#pragma vertex MyTessellationVertexProgram
			//#pragma fragment frag
			//#pragma hull MyHullProgram
			//#pragma domain MyDomainProgram

			// make fog work
			#pragma multi_compile_fog
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma glsl
			#pragma target 3.0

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
				float4 uv : TEXCOORD0;
				float4 wPos : TEXCOORD1; // xyz: pos	w: snowDepth
				half4 wNorm : TEXCOORD2; // xyz: norm  w: snowAmount

				UNITY_FOG_COORDS(3)
				SHADOW_COORDS(4)
                fixed3 diff : COLOR0;
                fixed3 ambient : COLOR1;
			};

			float4x4 _SnowCameraMatrix;
			sampler2D _SnowTex;
			float4 _SnowTex_ST;
			sampler2D _RockTex;
			float4 _RockTex_ST;

			sampler2D _SnowRT;

			float4 _FresnelColor;
			float _FresnelBias;
			float _FresnelScale;
			float _FresnelPower;
			
			VertexOutput vert (VertexInput v)
			{
				VertexOutput o;
				o.wPos = mul(unity_ObjectToWorld, v.vertex);
				o.uv.xy = TRANSFORM_TEX(o.wPos.xz, _SnowTex);
				o.wNorm.xyz = UnityObjectToWorldNormal(v.normal);
				o.wNorm.w = saturate(abs(o.wNorm.y) * 10 - 7);

				o.uv.zw = mul(_SnowCameraMatrix, o.wPos).xy / 10.0f + 0.5f;

                half depthSnow = tex2Dlod(_SnowRT, float4(o.uv.zw, 0.0, 0.0)).r;
				
				half distToCenter = distance(o.uv.zw, float2(0.5, 0.5)) * 2;
				distToCenter = smoothstep(0.8, 0.95, distToCenter);
				
				//half band = saturate(smoothstep(0, 0.2, depthSnow)-smoothstep(0.2, 0.4, depthSnow));
				//colSnow = lerp(colSnow, float4(1,1,1,1), band);
				depthSnow *= saturate(1.0 - distToCenter) * o.wNorm.w;
				//depthSnow -= band * 0.7f;

				o.wPos.y -= depthSnow * 0.5f;
				o.pos = mul(UNITY_MATRIX_VP, o.wPos);
				o.wPos.w = depthSnow;

				// vertex lighting
                half NdotL = saturate(dot(o.wNorm, _WorldSpaceLightPos0.xyz));
                o.diff = NdotL * _LightColor0.rgb;
                o.ambient = ShadeSH9(half4(o.wNorm.xyz, 1.0f));

                TRANSFER_SHADOW(o);
				UNITY_TRANSFER_FOG(o, o.pos);

				return o;
			}

			fixed4 frag (VertexOutput i) : SV_Target
			{
                fixed4 colSnow = tex2D(_SnowTex, i.uv);
                fixed4 colRock = colSnow * fixed4(0.1, 0.1, 0.1, 1.0); // we will probably want some real rock texture but I'm scared of too many texture lookup on the 360
				
				fixed depthSnowVertex = i.wPos.w;
                fixed depthSnowPixel = tex2Dlod(_SnowRT, float4(i.uv.zw, 0.0, 0.0)).r; // pixel accurate
				
				half noise = saturate(colSnow.r * 20 - 16); // cutout snow texture
				half snowAmount = saturate(i.wNorm.w + noise);

				half distToCenter = distance(i.uv.zw, float2(0.5, 0.5)) * 2;
				distToCenter = smoothstep(0.8, 0.95, distToCenter);

				depthSnowPixel *= 1.0 - distToCenter;
				depthSnowPixel *= snowAmount;
				colSnow = lerp(colSnow, unity_AmbientSky, depthSnowPixel * 0.4f);

				fixed4 col = lerp(colRock, colSnow, snowAmount);

				// add a flat fresnel to highlight the edge of the snow
				half3 I = normalize(i.wPos.xyz - _WorldSpaceCameraPos.xyz);
				half fresnel = _FresnelBias + _FresnelScale * pow(1.0 + dot(I, normalize(i.wNorm)), _FresnelPower);
				col.rgb = lerp(col.rgb, _FresnelColor.rgb, saturate(fresnel) * _FresnelColor.a);

                fixed shadow = SHADOW_ATTENUATION(i) * (1.0 - depthSnowVertex);
				// compute the edge of the vertex displacement
				fixed band = saturate(smoothstep(0, 0.2, depthSnowVertex) - smoothstep(0.2, 0.4, depthSnowVertex));
                // darken light's illumination with shadow, lighten the band around the displacement, keep ambient intact
                fixed3 lighting = i.diff * (shadow + band * 0.4f) + i.ambient;
                col.rgb *= lighting;

				UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
			}

			#if TESSELATION_ENABLED
			float _TessellationEdgeLength;
			struct TessellationControlPoint {
				float4 vertex : INTERNALTESSPOS;
				float3 normal : NORMAL;
				float2 uv : TEXCOORD0;
			};
			struct TessellationFactors {
				float edge[3] : SV_TessFactor;
				float inside : SV_InsideTessFactor;
			};
			TessellationControlPoint MyTessellationVertexProgram (VertexInput v) {
				TessellationControlPoint p;
				p.vertex = v.vertex;
				p.normal = v.normal;
				p.uv = v.uv;
				return p;
			}

			float TessellationEdgeFactor (float3 p0, float3 p1) {
				float edgeLength = distance(p0, p1);

				float3 edgeCenter = (p0 + p1) * 0.5;
				float viewDistance = distance(edgeCenter, _WorldSpaceCameraPos);

				return edgeLength * _ScreenParams.y /
					(_TessellationEdgeLength * viewDistance);
			}

			TessellationFactors MyPatchConstantFunction (
				InputPatch<TessellationControlPoint, 3> patch
			) {
				float3 p0 = mul(unity_ObjectToWorld, patch[0].vertex).xyz;
				float3 p1 = mul(unity_ObjectToWorld, patch[1].vertex).xyz;
				float3 p2 = mul(unity_ObjectToWorld, patch[2].vertex).xyz;
				TessellationFactors f;
				f.edge[0] = TessellationEdgeFactor(p1, p2);
				f.edge[1] = TessellationEdgeFactor(p2, p0);
				f.edge[2] = TessellationEdgeFactor(p0, p1);
				f.inside =
					(TessellationEdgeFactor(p1, p2) +
					TessellationEdgeFactor(p2, p0) +
					TessellationEdgeFactor(p0, p1)) * (1 / 3.0);
				return f;
			}

			[UNITY_domain("tri")]
			[UNITY_outputcontrolpoints(3)]
			[UNITY_outputtopology("triangle_cw")]
			[UNITY_partitioning("fractional_odd")]
			[UNITY_patchconstantfunc("MyPatchConstantFunction")]
			TessellationControlPoint MyHullProgram (
				InputPatch<TessellationControlPoint, 3> patch,
				uint id : SV_OutputControlPointID
			) {
				return patch[id];
			}

			[UNITY_domain("tri")]
			VertexOutput MyDomainProgram (
				TessellationFactors factors,
				OutputPatch<TessellationControlPoint, 3> patch,
				float3 barycentricCoordinates : SV_DomainLocation
			) {
				VertexInput data;

				#define MY_DOMAIN_PROGRAM_INTERPOLATE(fieldName) data.fieldName = \
					patch[0].fieldName * barycentricCoordinates.x + \
					patch[1].fieldName * barycentricCoordinates.y + \
					patch[2].fieldName * barycentricCoordinates.z;

				MY_DOMAIN_PROGRAM_INTERPOLATE(vertex)
				MY_DOMAIN_PROGRAM_INTERPOLATE(normal)
				MY_DOMAIN_PROGRAM_INTERPOLATE(uv)

				return vert(data);
			}
			#endif
			ENDCG
		}
	}
	Fallback "Mobile/Diffuse"
}
