Shader "Arboreum" {
	Properties{
		_Color("Main Color", Color) = (1,1,1,1)
		_MainTex("Base (RGB) Trans (A)", 2D) = "white" {}
		_BumpMap("Normalmap", 2D) = "bump" {}
		_NormStrength ("Normal Strength",Range (0,1)) = 1
		_AOMap("Mask Map", 2D) = "white" {}
		_AO_Darkness("AO Darkness", Color) = (1,1,1,1)
		_Smoothness ("Smoothness", Range(0,1)) = 1
		_Cutoff("Alpha cutoff", Range(0,1)) = 0.5
		[Toggle(HUE)]_Hue("Hue Variation", int) = 0
		_HueVariation("", Color) = (1,0.25,0,0.1)
		[Toggle(POSITION_BASED)]_Positioned("Based on Position", int) = 0
		[Toggle(ACTIVATE_WIND)]_ActivateWind("Activate Wind", int) = 0
		_Mainlocal("Wind Speed", Range(-10,10)) = 0
		_Turbulencelocal("Turbulence", Range(-10,10)) = 0
		_Pulse_Magnitudelocal("Pulse Magnitude", Range(-10,10)) = 0
		_Pulse_Frequencylocal("Pulse Frequency", Range(-10,10)) = 0
		[HideInInspector]_WindVector("Wind Vector", Vector) = (1, 1, 1, 0)
		[HideInInspector]_WindFreq("Wind Frequency", Vector) = (1, 1, 1, 0)
		
	}

		SubShader{
			Tags{ "Queue" = "AlphaTest" "IgnoreProjector" = "True" "RenderType" = "TransparentCutout" }
			LOD 200
			Cull Off
			CGPROGRAM
			#pragma instancing_options procedural:setup
			#pragma multi_compile GPU_FRUSTUM_ON __

			#include "VS_indirect.cginc"
			#include "UnityCG.cginc"
			#include "UnityShaderVariables.cginc"
			#include "UnityPBSLighting.cginc"
			#include "Lighting.cginc"
			#pragma target 3.0
			#pragma surface surf StandardSpecular  alphatest:_Cutoff vertex:vert addshadow
			#pragma shader_feature ACTIVATE_WIND
			#pragma shader_feature POSITION_BASED
			#pragma shader_feature HUE


			sampler2D _MainTex;
			sampler2D _BumpMap;
			sampler2D _AOMap;
			half _NormStrength;
			fixed4 _Color;
			fixed4 _AO_Darkness;
			float _Smoothness;
			fixed4 _HueVariation;
			uniform float _ArNoiseStrength;
			uniform float _ArWindSpeed;
			uniform float _ArNoiseSpeed;
			uniform float _ArWindYShake;
			float _Mainlocal;
			float _Turbulencelocal;
			float _Pulse_Magnitudelocal;
			float _Pulse_Frequencylocal;
			fixed4 _WindVector;
			fixed4 _WindFreq;
			

			struct Input
			{
				float2 uv_MainTex;
				float2 uv_BumpMap;
				float2 uv_AOMap;
				float3 pos;
			};

			float rand(float3 myVector)
			{
				return frac(sin(dot(myVector, float3(12.9898, 78.233, 45.5432))) * 43758.5453);
			}

			void vert(inout appdata_full v, out Input o)
			{
				UNITY_INITIALIZE_OUTPUT(Input, o);
				#ifdef HUE
				half r = frac(mul(unity_ObjectToWorld, v.vertex).y * v.vertex.y * rand(mul(unity_ObjectToWorld, v.vertex).xyz));
				half g = frac(mul(unity_ObjectToWorld, v.vertex).y * v.vertex.y * rand(mul(unity_ObjectToWorld, v.vertex).xyz));
				half b = frac(mul(unity_ObjectToWorld, v.vertex).y * v.vertex.y * rand(mul(unity_ObjectToWorld, v.vertex).xyz));
				o.pos = half3(r,g,b) * _HueVariation.rgb;
				//o.pos = mul(unity_ObjectToWorld, v.vertex).xyz * step(_HueVariation.r+ _HueVariation.g+ _HueVariation.b,rand(mul(unity_ObjectToWorld, v.vertex).yyy))* _HueVariation.rgb;
				#endif
				#ifdef POSITION_BASED
					o.pos *= saturate(rand(mul(unity_ObjectToWorld, float4(0, 0, 0, 1))));
				#endif
					half gradient = (_ArWindYShake + _Pulse_Magnitudelocal) - mul(unity_ObjectToWorld, v.vertex).y;

				#ifdef ACTIVATE_WIND  
					v.vertex.x += ((((_WindVector.x + rand(v.color.rgb)) * sin(_WindFreq.x * (_Time.x *(_ArWindSpeed + _Mainlocal) + v.vertex.y)))*(rand(v.color.rgb) * (_ArWindSpeed + _Mainlocal)*0.01)) + (sin(_Time.z *(_ArNoiseSpeed + _Pulse_Frequencylocal) + v.vertex.z)*(rand(v.color.rgb) * (_ArNoiseStrength + _Turbulencelocal)*0.1))) * (v.vertex.y - (_ArWindYShake + _Pulse_Magnitudelocal));
					v.vertex.y += ((((_WindVector.y + rand(v.color.rgb)) * sin(_WindFreq.y * (_Time.z *(_ArWindSpeed + _Mainlocal) + v.vertex.x)))*(rand(v.color.rgb) * (_ArWindSpeed + _Mainlocal)*0.01)) + (cos(_Time.y *(_ArNoiseSpeed + _Pulse_Frequencylocal) + v.vertex.z)*(rand(v.color.rgb) * (_ArNoiseStrength + _Turbulencelocal)*0.1))) * (v.vertex.y - (_ArWindYShake + _Pulse_Magnitudelocal));
					v.vertex.z += ((((_WindVector.z + rand(v.color.rgb)) * cos(_WindFreq.z * (_Time.y *(_ArWindSpeed + _Mainlocal) + v.vertex.y)))*(rand(v.color.rgb) * (_ArWindSpeed + _Mainlocal)*0.01)) + (sin(_Time.x *(_ArNoiseSpeed + _Pulse_Frequencylocal) + v.vertex.x)*(rand(v.color.rgb) * (_ArNoiseStrength + _Turbulencelocal)*0.1))) * (v.vertex.y - (_ArWindYShake + _Pulse_Magnitudelocal));
				#endif


			}

			void surf(Input IN, inout SurfaceOutputStandardSpecular o)
			{
				fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
				o.Albedo = c.rgb + (IN.pos * _HueVariation.a);
				o.Alpha = c.a;
				o.Normal = UnpackScaleNormal(tex2D(_BumpMap, IN.uv_BumpMap),_NormStrength);
				fixed4 ao = tex2D(_AOMap, IN.uv_AOMap);
				o.Smoothness = ao.a * _Smoothness;
				o.Occlusion = ao.g * _AO_Darkness;
			}
			ENDCG
		}
			FallBack "Standard"
}