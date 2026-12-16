// Made with Amplify Shader Editor
// Available at the Unity Asset Store - http://u3d.as/y3X 
Shader "OPCDWater"
{
	Properties
	{
		_BaseColor("Base Color", Color) = (0,0,0,0)
		_RelfectionColor("Relfection Color", Color) = (0.254902,0.2666667,0.3137255,0)
		_Clarity("Clarity", Range( 0 , 100)) = 4
		_Distortion("Distortion", Range( 0 , 10)) = 5
		_NormalMap("Normal Map", 2D) = "bump" {}
		_NormalMap1Strength("Normal Map 1 Strength", Float) = 1
		_NormalMap2Strength("Normal Map 2 Strength", Float) = 1
		_AnimateUV1XYUV2ZW("Animate UV1 (XY) UV2 (ZW)", Vector) = (0,0,0,0)
		_UV1TilingXYScaleZW("UV1 Tiling (XY) Scale (ZW)", Vector) = (1,1,1,1)
		_UV2TilingXYScaleZW("UV2 Tiling (XY) Scale (ZW)", Vector) = (1,1,1,1)
		_CubeMapReflection("CubeMapReflection", CUBE) = "white" {}
		[Toggle]_ShallowWater("Shallow Water", Float) = 0
		[HideInInspector] __dirty( "", Int ) = 1
	}

	SubShader
	{
		Tags{ "RenderType" = "Transparent"  "Queue" = "Transparent+0" "IgnoreProjector" = "True" }
		Cull Off
		GrabPass{ }
		CGPROGRAM
		#include "UnityPBSLighting.cginc"
		#include "UnityShaderVariables.cginc"
		#include "UnityCG.cginc"
		#include "UnityStandardUtils.cginc"
		#pragma target 3.0
		#if defined(UNITY_STEREO_INSTANCING_ENABLED) || defined(UNITY_STEREO_MULTIVIEW_ENABLED)
		#define ASE_DECLARE_SCREENSPACE_TEXTURE(tex) UNITY_DECLARE_SCREENSPACE_TEXTURE(tex);
		#else
		#define ASE_DECLARE_SCREENSPACE_TEXTURE(tex) UNITY_DECLARE_SCREENSPACE_TEXTURE(tex)
		#endif
		#pragma surface surf StandardCustomLighting alpha:fade keepalpha noshadow vertex:vertexDataFunc 
		struct Input
		{
			float4 screenPos;
			float3 worldPos;
			float3 worldRefl;
			INTERNAL_DATA
			float eyeDepth;
		};

		struct SurfaceOutputCustomLightingCustom
		{
			half3 Albedo;
			half3 Normal;
			half3 Emission;
			half Metallic;
			half Smoothness;
			half Occlusion;
			half Alpha;
			Input SurfInput;
			UnityGIInput GIData;
		};

		ASE_DECLARE_SCREENSPACE_TEXTURE( _GrabTexture )
		uniform sampler2D _NormalMap;
		uniform float4 _AnimateUV1XYUV2ZW;
		uniform float4 _UV1TilingXYScaleZW;
		uniform float _NormalMap1Strength;
		UNITY_DECLARE_DEPTH_TEXTURE( _CameraDepthTexture );
		uniform float4 _CameraDepthTexture_TexelSize;
		uniform float _Clarity;
		uniform float4 _UV2TilingXYScaleZW;
		uniform float _NormalMap2Strength;
		uniform float _Distortion;
		uniform float4 _BaseColor;
		uniform samplerCUBE _CubeMapReflection;
		uniform float4 _RelfectionColor;
		uniform float _ShallowWater;


		inline float4 ASE_ComputeGrabScreenPos( float4 pos )
		{
			#if UNITY_UV_STARTS_AT_TOP
			float scale = -1.0;
			#else
			float scale = 1.0;
			#endif
			float4 o = pos;
			o.y = pos.w * 0.5f;
			o.y = ( pos.y - o.y ) * _ProjectionParams.x * scale + o.y;
			return o;
		}


		void vertexDataFunc( inout appdata_full v, out Input o )
		{
			UNITY_INITIALIZE_OUTPUT( Input, o );
			o.eyeDepth = -UnityObjectToViewPos( v.vertex.xyz ).z;
		}

		inline half4 LightingStandardCustomLighting( inout SurfaceOutputCustomLightingCustom s, half3 viewDir, UnityGI gi )
		{
			UnityGIInput data = s.GIData;
			Input i = s.SurfInput;
			half4 c = 0;
			float4 ase_screenPos = float4( i.screenPos.xyz , i.screenPos.w + 0.00000000001 );
			float4 ase_grabScreenPos = ASE_ComputeGrabScreenPos( ase_screenPos );
			float4 ase_grabScreenPosNorm = ase_grabScreenPos / ase_grabScreenPos.w;
			float2 appendResult6 = (float2(ase_grabScreenPosNorm.r , ase_grabScreenPosNorm.g));
			float3 ase_worldPos = i.worldPos;
			float2 temp_output_20_0 = (ase_worldPos).xz;
			float2 appendResult25 = (float2(( _Time.x * _AnimateUV1XYUV2ZW.x ) , ( _Time.x * _AnimateUV1XYUV2ZW.y )));
			float2 appendResult30 = (float2(_UV1TilingXYScaleZW.x , _UV1TilingXYScaleZW.y));
			float2 appendResult31 = (float2(_UV1TilingXYScaleZW.z , _UV1TilingXYScaleZW.w));
			float2 UV132 = ( ( ( temp_output_20_0 + appendResult25 ) * appendResult30 ) / appendResult31 );
			float4 ase_screenPosNorm = ase_screenPos / ase_screenPos.w;
			ase_screenPosNorm.z = ( UNITY_NEAR_CLIP_VALUE >= 0 ) ? ase_screenPosNorm.z : ase_screenPosNorm.z * 0.5 + 0.5;
			float screenDepth72 = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE( _CameraDepthTexture, ase_screenPosNorm.xy ));
			float distanceDepth72 = saturate( abs( ( screenDepth72 - LinearEyeDepth( ase_screenPosNorm.z ) ) / ( ( _Clarity / 5.0 ) ) ) );
			float depthFade73 = distanceDepth72;
			float2 appendResult35 = (float2(( _Time.x * _AnimateUV1XYUV2ZW.z ) , ( _Time.x * _AnimateUV1XYUV2ZW.w )));
			float2 appendResult41 = (float2(_UV2TilingXYScaleZW.x , _UV2TilingXYScaleZW.y));
			float2 appendResult42 = (float2(_UV2TilingXYScaleZW.z , _UV2TilingXYScaleZW.w));
			float2 UV239 = ( ( ( temp_output_20_0 + appendResult35 ) * appendResult41 ) / appendResult42 );
			float3 lerpResult7 = lerp( UnpackScaleNormal( tex2D( _NormalMap, UV132 ), ( _NormalMap1Strength * depthFade73 ) ) , UnpackScaleNormal( tex2D( _NormalMap, UV239 ), ( _NormalMap2Strength * depthFade73 ) ) , ( _Distortion / 10.0 ));
			float3 normalMapping9 = lerpResult7;
			float2 screenUV11 = ( appendResult6 - ( (normalMapping9).xy * 0.1 ) );
			float4 screenColor1 = UNITY_SAMPLE_SCREENSPACE_TEXTURE(_GrabTexture,screenUV11);
			float screenDepth124 = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE( _CameraDepthTexture, ase_screenPosNorm.xy ));
			float distanceDepth124 = saturate( abs( ( screenDepth124 - LinearEyeDepth( ase_screenPosNorm.z ) ) / ( 0.01 ) ) );
			float ShallowWater125 = distanceDepth124;
			float cameraDepthFade78 = (( i.eyeDepth -_ProjectionParams.y - 0.0 ) / 100.0);
			float clampResult132 = clamp( cameraDepthFade78 , 0.0 , 1.0 );
			float cameraDepthFade81 = clampResult132;
			float clampResult131 = clamp( max( (( _ShallowWater )?( ShallowWater125 ):( depthFade73 )) , cameraDepthFade81 ) , 0.0 , 1.0 );
			float4 lerpResult49 = lerp( ( screenColor1 * _BaseColor ) , ( texCUBE( _CubeMapReflection, WorldReflectionVector( i , normalMapping9 ) ) * _RelfectionColor ) , clampResult131);
			c.rgb = lerpResult49.rgb;
			c.a = 1;
			return c;
		}

		inline void LightingStandardCustomLighting_GI( inout SurfaceOutputCustomLightingCustom s, UnityGIInput data, inout UnityGI gi )
		{
			s.GIData = data;
		}

		void surf( Input i , inout SurfaceOutputCustomLightingCustom o )
		{
			o.SurfInput = i;
			o.Normal = float3(0,0,1);
		}

		ENDCG
	}
	CustomEditor "ASEMaterialInspector"
}
/*ASEBEGIN
Version=18800
7;23;1906;1010;-984.9636;786.4868;1;True;False
Node;AmplifyShaderEditor.CommentaryNode;43;-2275.692,-251.7278;Inherit;False;2022.028;1331.946;Animated UVs;24;39;32;38;28;31;27;37;42;21;41;36;30;35;29;20;25;40;33;23;19;34;24;22;26;;1,1,1,1;0;0
Node;AmplifyShaderEditor.Vector4Node;26;-1751.192,333.1164;Inherit;False;Property;_AnimateUV1XYUV2ZW;Animate UV1 (XY) UV2 (ZW);7;0;Create;True;0;0;0;False;0;False;0,0,0,0;1,-1,-2,2;0;5;FLOAT4;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.TimeNode;22;-1641.192,190.1162;Inherit;False;0;5;FLOAT4;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;24;-1356.192,305.1163;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;34;-1351.093,566.8013;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.CommentaryNode;75;713.906,-596.0552;Inherit;False;1186.171;193;Depth Fade Distance;4;73;72;74;135;;1,1,1,1;0;0
Node;AmplifyShaderEditor.WorldPosInputsNode;19;-1603.326,9.89889;Inherit;False;0;4;FLOAT3;0;FLOAT;1;FLOAT;2;FLOAT;3
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;23;-1357.192,193.1162;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;33;-1347.531,459.9512;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.ComponentMaskNode;20;-1375.569,5.134805;Inherit;False;True;False;True;True;1;0;FLOAT3;0,0,0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.DynamicAppendNode;25;-1189.192,193.1162;Inherit;False;FLOAT2;4;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;0;False;3;FLOAT;0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.Vector4Node;40;-1406.594,705.5186;Inherit;False;Property;_UV2TilingXYScaleZW;UV2 Tiling (XY) Scale (ZW);9;0;Create;True;0;0;0;False;0;False;1,1,1,1;1,1,6,6;0;5;FLOAT4;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.Vector4Node;29;-1417.253,-201.7278;Inherit;False;Property;_UV1TilingXYScaleZW;UV1 Tiling (XY) Scale (ZW);8;0;Create;True;0;0;0;False;0;False;1,1,1,1;1,1,6,6;0;5;FLOAT4;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.DynamicAppendNode;35;-1178.352,474.1979;Inherit;False;FLOAT2;4;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;0;False;3;FLOAT;0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.RangedFloatNode;74;743.541,-531.5808;Inherit;False;Property;_Clarity;Clarity;2;0;Create;True;0;0;0;False;0;False;4;4;0;100;0;1;FLOAT;0
Node;AmplifyShaderEditor.DynamicAppendNode;30;-1043.907,-170.3514;Inherit;False;FLOAT2;4;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;0;False;3;FLOAT;0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.SimpleAddOpNode;36;-1062.598,324.6077;Inherit;False;2;2;0;FLOAT2;0,0;False;1;FLOAT2;0,0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.SimpleDivideOpNode;135;1097.83,-527.392;Inherit;False;2;0;FLOAT;0;False;1;FLOAT;5;False;1;FLOAT;0
Node;AmplifyShaderEditor.DynamicAppendNode;41;-1038.915,581.7421;Inherit;False;FLOAT2;4;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;0;False;3;FLOAT;0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.SimpleAddOpNode;21;-1073.192,40.1163;Inherit;False;2;2;0;FLOAT2;0,0;False;1;FLOAT2;0,0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.DynamicAppendNode;42;-859.9157,568.7421;Inherit;False;FLOAT2;4;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;0;False;3;FLOAT;0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;37;-911.2278,321.0461;Inherit;False;2;2;0;FLOAT2;0,0;False;1;FLOAT2;0,0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.DepthFade;72;1383.121,-546.0552;Inherit;False;True;True;True;2;1;FLOAT3;0,0,0;False;0;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;27;-908.0221,100.4711;Inherit;False;2;2;0;FLOAT2;0,0;False;1;FLOAT2;0,0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.DynamicAppendNode;31;-839.6298,-127.2645;Inherit;False;FLOAT2;4;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;0;False;3;FLOAT;0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.SimpleDivideOpNode;28;-721.0223,162.4711;Inherit;False;2;0;FLOAT2;0,0;False;1;FLOAT2;0,0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.CommentaryNode;10;-210.6219,454.4178;Inherit;False;1354.654;627.2259;Normal Mapping;13;87;86;85;9;7;8;2;3;48;47;44;45;128;;1,1,1,1;0;0
Node;AmplifyShaderEditor.RegisterLocalVarNode;73;1657.077,-544.6855;Inherit;False;depthFade;-1;True;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleDivideOpNode;38;-722.4598,324.6078;Inherit;False;2;0;FLOAT2;0,0;False;1;FLOAT2;0,0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.RegisterLocalVarNode;32;-496.6649,114.0097;Inherit;False;UV1;-1;True;1;0;FLOAT2;0,0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.RangedFloatNode;47;-152.22,635.7269;Inherit;False;Property;_NormalMap1Strength;Normal Map 1 Strength;5;0;Create;True;0;0;0;False;0;False;1;1;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.GetLocalVarNode;87;-143.9194,953.5164;Inherit;False;73;depthFade;1;0;OBJECT;;False;1;FLOAT;0
Node;AmplifyShaderEditor.RegisterLocalVarNode;39;-498.3646,333.0677;Inherit;False;UV2;-1;True;1;0;FLOAT2;0,0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.RangedFloatNode;48;-152.22,836.7269;Inherit;False;Property;_NormalMap2Strength;Normal Map 2 Strength;6;0;Create;True;0;0;0;False;0;False;1;1;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.GetLocalVarNode;44;-124.5403,534.0405;Inherit;False;32;UV1;1;0;OBJECT;;False;1;FLOAT2;0
Node;AmplifyShaderEditor.RangedFloatNode;8;186.4907,980.8104;Inherit;False;Property;_Distortion;Distortion;3;0;Create;True;0;0;0;False;0;False;5;5;0;10;0;1;FLOAT;0
Node;AmplifyShaderEditor.GetLocalVarNode;45;-128.5403,750.0405;Inherit;False;39;UV2;1;0;OBJECT;;False;1;FLOAT2;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;86;136.0806,818.5164;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;85;123.0806,624.5164;Inherit;False;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SamplerNode;3;298.7646,705.4174;Inherit;True;Property;_TextureSample0;Texture Sample 0;4;0;Create;True;0;0;0;False;0;False;-1;None;None;True;0;False;white;Auto;True;Instance;2;Auto;Texture2D;8;0;SAMPLER2D;;False;1;FLOAT2;0,0;False;2;FLOAT;0;False;3;FLOAT2;0,0;False;4;FLOAT2;0,0;False;5;FLOAT;1;False;6;FLOAT;0;False;7;SAMPLERSTATE;;False;5;FLOAT3;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.SamplerNode;2;300.7646,504.4178;Inherit;True;Property;_NormalMap;Normal Map;4;0;Create;True;0;0;0;False;0;False;-1;c2bf0bc0e11857945a0ecaa99535fb79;c2bf0bc0e11857945a0ecaa99535fb79;True;0;True;bump;Auto;True;Object;-1;Auto;Texture2D;8;0;SAMPLER2D;;False;1;FLOAT2;0,0;False;2;FLOAT;0;False;3;FLOAT2;0,0;False;4;FLOAT2;0,0;False;5;FLOAT;1;False;6;FLOAT;0;False;7;SAMPLERSTATE;;False;5;FLOAT3;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.SimpleDivideOpNode;128;541.8574,966.0219;Inherit;False;2;0;FLOAT;0;False;1;FLOAT;10;False;1;FLOAT;0
Node;AmplifyShaderEditor.LerpOp;7;667.7638,602.4174;Inherit;False;3;0;FLOAT3;0,0,0;False;1;FLOAT3;0,0,0;False;2;FLOAT;0;False;1;FLOAT3;0
Node;AmplifyShaderEditor.RegisterLocalVarNode;9;908.7639,629.4175;Inherit;False;normalMapping;-1;True;1;0;FLOAT3;0,0,0;False;1;FLOAT3;0
Node;AmplifyShaderEditor.CommentaryNode;12;-176.9393,-180.1206;Inherit;False;1018.671;584.7578;Screen UVs;8;15;14;13;11;4;6;5;17;;1,1,1,1;0;0
Node;AmplifyShaderEditor.CommentaryNode;122;1943.134,-503.2118;Inherit;False;838.171;183;Depth Fade Distance;3;125;124;123;;1,1,1,1;0;0
Node;AmplifyShaderEditor.GetLocalVarNode;13;-132.395,45.96896;Inherit;False;9;normalMapping;1;0;OBJECT;;False;1;FLOAT3;0
Node;AmplifyShaderEditor.CommentaryNode;82;477.9316,-828.0764;Inherit;False;1042.873;244.447;Camera Depth Fade;5;78;80;79;81;132;;1,1,1,1;0;0
Node;AmplifyShaderEditor.RangedFloatNode;80;492.7806,-698.6295;Inherit;False;Constant;_CameraDepthFadeOffset;Camera Depth Fade Offset;13;0;Create;True;0;0;0;False;0;False;0;0;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;79;488.9316,-779.0764;Inherit;False;Constant;_CameraDepthFadeLength;Camera Depth Fade Length;12;0;Create;True;0;0;0;False;0;False;100;100;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.RangedFloatNode;15;-99.94328,184.1924;Inherit;False;Constant;_constant01;constant0.1;2;0;Create;True;0;0;0;False;0;False;0.1;0;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.GrabScreenPosition;4;-125.9392,-138.1208;Inherit;False;0;0;5;FLOAT4;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.RangedFloatNode;123;1988.769,-437.7374;Inherit;False;Constant;_Float1;Float 1;10;0;Create;True;0;0;0;False;0;False;0.01;0;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.ComponentMaskNode;17;103.1325,46.58337;Inherit;False;True;True;False;True;1;0;FLOAT3;0,0,0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;14;336.5405,48.61777;Inherit;False;2;2;0;FLOAT2;0,0;False;1;FLOAT;0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.CameraDepthFade;78;813.5775,-768.4282;Inherit;False;3;2;FLOAT3;0,0,0;False;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.DepthFade;124;2264.35,-453.2118;Inherit;False;True;True;True;2;1;FLOAT3;0,0,0;False;0;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.DynamicAppendNode;6;141.0606,-98.12081;Inherit;False;FLOAT2;4;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;0;False;3;FLOAT;0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.RegisterLocalVarNode;125;2538.306,-451.8421;Inherit;False;ShallowWater;-1;True;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.ClampOpNode;132;1095.462,-764.6956;Inherit;False;3;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleSubtractOpNode;5;509.4573,-42.08071;Inherit;False;2;0;FLOAT2;0,0;False;1;FLOAT2;0,0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.GetLocalVarNode;77;1326.841,690.8142;Inherit;False;73;depthFade;1;0;OBJECT;;False;1;FLOAT;0
Node;AmplifyShaderEditor.RegisterLocalVarNode;11;620.6265,175.6852;Inherit;False;screenUV;-1;True;1;0;FLOAT2;0,0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.GetLocalVarNode;70;858.87,166.0353;Inherit;False;9;normalMapping;1;0;OBJECT;;False;1;FLOAT3;0
Node;AmplifyShaderEditor.RegisterLocalVarNode;81;1280.548,-767.7978;Inherit;False;cameraDepthFade;-1;True;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.GetLocalVarNode;126;1290.617,811.9204;Inherit;False;125;ShallowWater;1;0;OBJECT;;False;1;FLOAT;0
Node;AmplifyShaderEditor.ToggleSwitchNode;119;1566.387,764.9519;Inherit;False;Property;_ShallowWater;Shallow Water;11;0;Create;True;0;0;0;False;0;False;0;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.GetLocalVarNode;16;1088.204,-229.2678;Inherit;False;11;screenUV;1;0;OBJECT;;False;1;FLOAT2;0
Node;AmplifyShaderEditor.GetLocalVarNode;83;1287.974,969.9236;Inherit;False;81;cameraDepthFade;1;0;OBJECT;;False;1;FLOAT;0
Node;AmplifyShaderEditor.WorldReflectionVector;107;1094.933,163.3216;Inherit;False;False;1;0;FLOAT3;0,0,0;False;4;FLOAT3;0;FLOAT;1;FLOAT;2;FLOAT;3
Node;AmplifyShaderEditor.ScreenColorNode;1;1361.737,-235.7148;Inherit;False;Global;_GrabScreen0;Grab Screen 0;0;0;Create;True;0;0;0;False;0;False;Object;-1;False;False;1;0;FLOAT2;0,0;False;5;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.ColorNode;112;1332.592,-42.3063;Inherit;False;Property;_BaseColor;Base Color;0;0;Create;True;0;0;0;False;0;False;0,0,0,0;0.9150943,0.9150943,0.9150943,0;True;0;5;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.SimpleMaxOpNode;134;1774.204,939.9252;Inherit;False;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SamplerNode;109;1387.933,192.3216;Inherit;True;Property;_CubeMapReflection;CubeMapReflection;10;0;Create;True;0;0;0;False;0;False;-1;9e25f96cbb028e94598e0f8a6d9fe808;9e25f96cbb028e94598e0f8a6d9fe808;True;0;False;white;Auto;False;Object;-1;Auto;Cube;8;0;SAMPLERCUBE;;False;1;FLOAT3;0,0,0;False;2;FLOAT;0;False;3;FLOAT3;0,0,0;False;4;FLOAT3;0,0,0;False;5;FLOAT;1;False;6;FLOAT;0;False;7;SAMPLERSTATE;;False;5;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.ColorNode;50;1201.702,372.6762;Inherit;False;Property;_RelfectionColor;Relfection Color;1;0;Create;True;0;0;0;False;0;False;0.254902,0.2666667,0.3137255,0;0.604886,0.6360425,0.6509434,0;True;0;5;COLOR;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.ClampOpNode;131;2240.88,543.9472;Inherit;False;3;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;111;1703.933,349.3216;Inherit;True;2;2;0;COLOR;0,0,0,0;False;1;COLOR;0,0,0,0;False;1;COLOR;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;115;1842.943,-34.37622;Inherit;False;2;2;0;COLOR;0,0,0,0;False;1;COLOR;0,0,0,0;False;1;COLOR;0
Node;AmplifyShaderEditor.CommentaryNode;61;-1811.61,-838.3899;Inherit;False;2142.612;402.8839;Fresnel;15;60;58;59;57;56;55;54;53;67;68;65;63;52;64;127;;1,1,1,1;0;0
Node;AmplifyShaderEditor.SaturateNode;56;-450.9982,-686.3899;Inherit;False;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.ViewDirInputsCoordNode;53;-1081.998,-788.3899;Inherit;False;Tangent;False;0;4;FLOAT3;0;FLOAT;1;FLOAT;2;FLOAT;3
Node;AmplifyShaderEditor.DynamicAppendNode;63;-1456.794,-784.871;Inherit;False;FLOAT2;4;0;FLOAT;0;False;1;FLOAT;0;False;2;FLOAT;0;False;3;FLOAT;0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.RegisterLocalVarNode;60;88.00156,-685.3899;Inherit;False;fresnel;-1;True;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.NormalVertexDataNode;52;-1699.242,-783.2122;Inherit;False;0;5;FLOAT3;0;FLOAT;1;FLOAT;2;FLOAT;3;FLOAT;4
Node;AmplifyShaderEditor.DynamicAppendNode;67;-1049.396,-619.5255;Inherit;False;FLOAT3;4;0;FLOAT2;0,0;False;1;FLOAT;0;False;2;FLOAT;0;False;3;FLOAT;0;False;1;FLOAT3;0
Node;AmplifyShaderEditor.RangedFloatNode;59;-532.8441,-595.2359;Float;False;Constant;_ClarityFresnel;ClarityFresnel;2;0;Create;True;0;0;0;False;0;False;0.2;2;0;5;0;1;FLOAT;0
Node;AmplifyShaderEditor.OneMinusNode;57;-294.9982,-686.3899;Inherit;False;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleDivideOpNode;127;-242.1665,-589.656;Inherit;False;2;0;FLOAT;0;False;1;FLOAT;5;False;1;FLOAT;0
Node;AmplifyShaderEditor.ComponentMaskNode;65;-1501.113,-609.298;Inherit;False;True;True;False;True;1;0;FLOAT3;0,0,0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.LerpOp;49;2146.801,328.6385;Inherit;False;3;0;COLOR;0,0,0,0;False;1;COLOR;0,0,0,0;False;2;FLOAT;0;False;1;COLOR;0
Node;AmplifyShaderEditor.RangedFloatNode;130;2512.214,775.0839;Inherit;False;Constant;_Float0;Float 0;14;0;Create;True;0;0;0;False;0;False;10;0;0;0;0;1;FLOAT;0
Node;AmplifyShaderEditor.AbsOpNode;55;-594.9988,-686.3899;Inherit;False;1;0;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.PowerNode;58;-101.9981,-685.3899;Inherit;False;False;2;0;FLOAT;0;False;1;FLOAT;1;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleMultiplyOpNode;76;2218.531,757.3873;Inherit;True;2;2;0;FLOAT;0;False;1;FLOAT;0;False;1;FLOAT;0
Node;AmplifyShaderEditor.DotProductOpNode;54;-802.9988,-686.3899;Inherit;True;2;0;FLOAT3;0,0,0;False;1;FLOAT3;0,0,0;False;1;FLOAT;0
Node;AmplifyShaderEditor.SimpleSubtractOpNode;68;-1243.72,-706.46;Inherit;False;2;0;FLOAT2;0,0;False;1;FLOAT2;0,0;False;1;FLOAT2;0
Node;AmplifyShaderEditor.GetLocalVarNode;62;1652,639.9717;Inherit;False;60;fresnel;1;0;OBJECT;;False;1;FLOAT;0
Node;AmplifyShaderEditor.GetLocalVarNode;64;-1729.529,-609.298;Inherit;False;9;normalMapping;1;0;OBJECT;;False;1;FLOAT3;0
Node;AmplifyShaderEditor.StandardSurfaceOutputNode;0;2699.947,96.64421;Float;False;True;-1;2;ASEMaterialInspector;0;0;CustomLighting;OPCDWater;False;False;False;False;False;False;False;False;False;False;False;False;False;False;True;False;False;False;False;False;False;Off;0;False;-1;0;False;-1;False;0;False;-1;0;False;-1;False;0;Transparent;0.5;True;False;0;False;Transparent;;Transparent;All;14;all;True;True;True;True;0;False;-1;False;0;False;-1;255;False;-1;255;False;-1;0;False;-1;0;False;-1;0;False;-1;0;False;-1;0;False;-1;0;False;-1;0;False;-1;0;False;-1;False;2;15;10;25;False;0.5;False;2;5;False;-1;10;False;-1;0;0;False;-1;0;False;-1;0;False;-1;0;False;-1;0;False;0;0,0,0,0;VertexOffset;True;False;Cylindrical;False;Relative;0;;-1;-1;-1;-1;0;False;0;0;False;-1;-1;0;False;-1;0;0;0;False;0.1;False;-1;0;False;-1;False;15;0;FLOAT3;0,0,0;False;1;FLOAT3;0,0,0;False;2;FLOAT3;0,0,0;False;3;FLOAT3;0,0,0;False;4;FLOAT;0;False;6;FLOAT3;0,0,0;False;7;FLOAT3;0,0,0;False;8;FLOAT;0;False;9;FLOAT;0;False;10;FLOAT;0;False;13;FLOAT3;0,0,0;False;11;FLOAT3;0,0,0;False;12;FLOAT3;0,0,0;False;14;FLOAT4;0,0,0,0;False;15;FLOAT3;0,0,0;False;0
WireConnection;24;0;22;1
WireConnection;24;1;26;2
WireConnection;34;0;22;1
WireConnection;34;1;26;4
WireConnection;23;0;22;1
WireConnection;23;1;26;1
WireConnection;33;0;22;1
WireConnection;33;1;26;3
WireConnection;20;0;19;0
WireConnection;25;0;23;0
WireConnection;25;1;24;0
WireConnection;35;0;33;0
WireConnection;35;1;34;0
WireConnection;30;0;29;1
WireConnection;30;1;29;2
WireConnection;36;0;20;0
WireConnection;36;1;35;0
WireConnection;135;0;74;0
WireConnection;41;0;40;1
WireConnection;41;1;40;2
WireConnection;21;0;20;0
WireConnection;21;1;25;0
WireConnection;42;0;40;3
WireConnection;42;1;40;4
WireConnection;37;0;36;0
WireConnection;37;1;41;0
WireConnection;72;0;135;0
WireConnection;27;0;21;0
WireConnection;27;1;30;0
WireConnection;31;0;29;3
WireConnection;31;1;29;4
WireConnection;28;0;27;0
WireConnection;28;1;31;0
WireConnection;73;0;72;0
WireConnection;38;0;37;0
WireConnection;38;1;42;0
WireConnection;32;0;28;0
WireConnection;39;0;38;0
WireConnection;86;0;48;0
WireConnection;86;1;87;0
WireConnection;85;0;47;0
WireConnection;85;1;87;0
WireConnection;3;1;45;0
WireConnection;3;5;86;0
WireConnection;2;1;44;0
WireConnection;2;5;85;0
WireConnection;128;0;8;0
WireConnection;7;0;2;0
WireConnection;7;1;3;0
WireConnection;7;2;128;0
WireConnection;9;0;7;0
WireConnection;17;0;13;0
WireConnection;14;0;17;0
WireConnection;14;1;15;0
WireConnection;78;0;79;0
WireConnection;78;1;80;0
WireConnection;124;0;123;0
WireConnection;6;0;4;1
WireConnection;6;1;4;2
WireConnection;125;0;124;0
WireConnection;132;0;78;0
WireConnection;5;0;6;0
WireConnection;5;1;14;0
WireConnection;11;0;5;0
WireConnection;81;0;132;0
WireConnection;119;0;77;0
WireConnection;119;1;126;0
WireConnection;107;0;70;0
WireConnection;1;0;16;0
WireConnection;134;0;119;0
WireConnection;134;1;83;0
WireConnection;109;1;107;0
WireConnection;131;0;134;0
WireConnection;111;0;109;0
WireConnection;111;1;50;0
WireConnection;115;0;1;0
WireConnection;115;1;112;0
WireConnection;56;0;55;0
WireConnection;63;0;52;1
WireConnection;63;1;52;2
WireConnection;60;0;58;0
WireConnection;67;0;68;0
WireConnection;67;2;52;3
WireConnection;57;0;56;0
WireConnection;127;0;59;0
WireConnection;65;0;64;0
WireConnection;49;0;115;0
WireConnection;49;1;111;0
WireConnection;49;2;131;0
WireConnection;55;0;54;0
WireConnection;58;0;57;0
WireConnection;58;1;127;0
WireConnection;54;0;53;0
WireConnection;54;1;67;0
WireConnection;68;0;63;0
WireConnection;68;1;65;0
WireConnection;0;13;49;0
ASEEND*/
//CHKSM=EB2F4B73B5B353BEE3422774E8F26B3400C1B718