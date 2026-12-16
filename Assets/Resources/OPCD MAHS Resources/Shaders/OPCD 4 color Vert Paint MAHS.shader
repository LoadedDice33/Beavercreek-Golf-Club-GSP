// Made with Amplify Shader Editor
// Available at the Unity Asset Store - http://u3d.as/y3X 
Shader "OPCD/OPCD 4 color Vert Paint MAHS"
{
	Properties
	{
		_TerrainSize("Terrain Size", Float) = 0
		_SatelliteOffsetX("Satellite Offset X", Range( -1 , 1)) = 0
		_SatelliteOffsetY("Satellite Offset Y", Range( -1 , 1)) = 0
		[Toggle]_SlopeShading("Slope Shading", Float) = 1
		_SlopeShadeTint("Slope Shade Tint", Color) = (0,0,0,0)
		_SlopePower("Slope Power", Range( 0 , 2)) = 1
		_OverallDesaturate("Overall Desaturate", Range( 0 , 1)) = 0
		[NoScaleOffset][Header(INPUT TEXTURES)][Space(5)]_BaseArray("Base Array", 2DArray) = "white" {}
		[NoScaleOffset]_DetailArray("Detail Array", 2DArray) = "white" {}
		[NoScaleOffset][Normal]_NormalArray("Normal Array", 2DArray) = "bump" {}
		[NoScaleOffset]_Satellite("Satellite", 2D) = "white" {}
		[Header(Height Textures)][NoScaleOffset]_RedHeightTexture("Red Height Texture", 2D) = "white" {}
		[NoScaleOffset]_GreenHeightTexture("Green Height Texture", 2D) = "white" {}
		[NoScaleOffset]_BlueHeightTexture("Blue Height Texture", 2D) = "white" {}
		[NoScaleOffset]_BlackHeightTexture("Black Height Texture", 2D) = "white" {}
		[Space(10)][Header(CHANNEL TEXTURE SETUP)][Header(Red)][Toggle]_RedUseSatelliteforBase("Red Use Satellite for Base", Float) = 0
		_RedBaseIndex("Red Base Index", Int) = 0
		[Toggle]_RedBaseBlend("Red Base Blend", Float) = 1
		_RedDetailIndex("Red Detail Index", Int) = 0
		_RedDetailOpacity("Red Detail Opacity", Range( 0 , 1)) = 0.6
		_RedDetailDistance("Red Detail Distance", Float) = 10
		_RedDetailFalloff("Red Detail Falloff", Range( 0 , 10)) = 3
		_RedNRMBlendDistance("Red NRM Blend Distance", Float) = 20
		_RedNRMFalloff("Red NRM Falloff", Range( 0 , 10)) = 0.1
		[Space(10)][Header(Green)][Toggle]_GreenUseSatelliteforBase("Green Use Satellite for Base", Float) = 0
		_GreenBaseIndex("Green Base Index", Int) = 0
		[Toggle]_GreenBaseBlend("Green Base Blend", Float) = 1
		_GreenDetailIndex("Green Detail Index", Int) = 0
		_GreenDetailOpacity("Green Detail Opacity", Range( 0 , 1)) = 0.6
		_GreenDetailDistance("Green Detail Distance", Float) = 20
		_GreenDetailFalloff("Green Detail Falloff", Range( 0 , 10)) = 0.1
		_GreenNRMBlendDistance("Green NRM Blend Distance", Float) = 20
		_GreenNRMFalloff("Green NRM Falloff", Range( 0 , 10)) = 0.1
		[Space(10)][Header(Blue)][Toggle]_BlueUseSatelliteforBase("Blue Use Satellite for Base", Float) = 0
		_BlueBaseIndex("Blue Base Index", Int) = 0
		[Toggle]_BlueBaseBlend("Blue Base Blend", Float) = 1
		_BlueDetailIndex("Blue Detail Index", Int) = 0
		_BlueDetailOpacity("Blue Detail Opacity", Range( 0 , 1)) = 0.6
		_BlueDetailDistance("Blue Detail Distance", Float) = 20
		_BlueDetailFalloff("Blue Detail Falloff", Range( 0 , 10)) = 0.1
		_BlueNRMBlendDistance("Blue NRM Blend Distance", Float) = 20
		_BlueNRMFalloff("Blue NRM Falloff", Range( 0 , 10)) = 0.1
		[Space(10)][Header(Black)][Toggle]_BlackUseSatelliteforBase("Black Use Satellite for Base", Float) = 0
		_BlackBaseIndex("Black Base Index", Int) = 0
		[Toggle]_BlackBaseBlend("Black Base Blend", Float) = 1
		_BlackDetailIndex("Black Detail Index", Int) = 0
		_BlackDetailOpacity("Black Detail Opacity", Range( 0 , 1)) = 0.6
		_BlackDetailDistance("Black Detail Distance", Float) = 20
		_BlackDetailFalloff("Black Detail Falloff", Range( 0 , 10)) = 0.1
		_BlackNRMBlendDistance("Black NRM Blend Distance", Float) = 20
		_BlackNRMFalloff("Black NRM Falloff", Range( 0 , 10)) = 0.1
		[Header(Channel Blends)]_RedBlendStrength("Red Blend Strength", Range( 0.001 , 10)) = 1
		_GreenBlendStrength("Green Blend Strength", Range( 0.001 , 10)) = 1
		_BlueBlendStrength("Blue Blend Strength", Range( 0.001 , 10)) = 1
		_BlackBlendStrength("Black Blend Strength", Range( 0.001 , 10)) = 1
		[Space(10)][Header(Red)]_RedOverallColor("Red Overall Color", Color) = (1,1,1,0)
		_RedOverallColorStrength("Red Overall Color Strength", Range( 0 , 10)) = 1
		[Header(Green)]_GreenOverallColor("Green Overall Color", Color) = (1,1,1,0)
		_GreenOverallColorStrength("Green Overall Color Strength", Range( 0 , 10)) = 1
		[Header(Blue)]_BlueOverallColor("Blue Overall Color", Color) = (1,1,1,0)
		_BlueOverallColorStrength("Blue Overall Color Strength", Range( 0 , 10)) = 1
		[Header(Black)]_BlackOverallColor("Black Overall Color", Color) = (1,1,1,0)
		_BlackOverallColorStrength("Black Overall Color Strength", Range( 0 , 10)) = 1
		[Space(10)][Header(CHANNEL DETAILS)][Header(Red)]_RedBaseColorTint("Red Base Color Tint", Color) = (0,0,0,0)
		_RedBaseTiling("Red Base Tiling", Float) = 0
		_RedDetailDesaturate("Red Detail Desaturate", Range( 0 , 1)) = 0
		_RedDetailColorTint("Red Detail Color Tint", Color) = (0,0,0,0)
		_RedDetailTiling("Red Detail Tiling", Float) = 1
		_RedNearNRMStrength("Red Near NRM Strength", Range( 0 , 5)) = 0
		_RedFarNRMTiling("Red Far NRM Tiling", Float) = 1
		_RedFarNRMStrength("Red Far NRM Strength", Range( 0 , 5)) = 0
		_RedMowlineTiling("Red Mowline Tiling", Float) = 0
		[Toggle]_RedMowlineVertCross("Red Mowline Vert/Cross", Float) = 0
		[Toggle]_RedMowlineAge("Red Mowline Age", Float) = 0
		_RedMowlineOpacity("Red Mowline Opacity", Range( 0 , 1)) = 0.2
		_RedMowlineRotation("Red Mowline Rotation", Float) = 0
		_RedMowlineOffset("Red Mowline Offset", Float) = 0
		_RedSurfaceTiling("Red Surface Tiling", Float) = 1
		_RedSurfaceOpacity("Red Surface Opacity", Range( 0 , 1)) = 0
		_RedSurfaceBrightness("Red Surface Brightness", Range( 0 , 3)) = 0
		_RedAOBrightness("Red AO Brightness", Float) = 0
		_RedSmoothness("Red Smoothness", Range( 0 , 1)) = 0
		[Header(Green Channel Parameters)]_GreenBaseColorTint("Green Base Color Tint", Color) = (0,0,0,0)
		_GreenBaseTiling("Green Base Tiling", Float) = 0
		_GreenDetailDesaturate("Green Detail Desaturate", Range( 0 , 1)) = 0
		_GreenDetailColorTint("Green Detail Color Tint", Color) = (0,0,0,0)
		_GreenDetailTiling("Green Detail Tiling", Float) = 0
		_GreenNearNRMStrength("Green Near NRM Strength", Range( 0 , 5)) = 0
		_GreenFarNRMTiling("Green Far NRM Tiling", Float) = 1
		_GreenFarNRMStrength("Green Far NRM Strength", Range( 0 , 5)) = 0
		_GreenMowlineTiling("Green Mowline Tiling", Float) = 0
		[Toggle]_GreenMowlineVertCross("Green Mowline Vert/Cross", Float) = 0
		[Toggle]_GreenMowlineAge("Green Mowline Age", Float) = 0
		_GreenMowlineOpacity("Green Mowline Opacity", Range( 0 , 1)) = 0.2
		_GreenMowlineRotation("Green Mowline Rotation", Float) = 0
		_GreenMowlineOffset("Green Mowline Offset", Float) = 0
		_GreenSurfaceTiling("Green Surface Tiling", Float) = 1
		_GreenSurfaceOpacity("Green Surface Opacity", Range( 0 , 1)) = 0
		_GreenSurfaceBrightness("Green Surface Brightness", Range( 0 , 3)) = 0
		_GreenAOBrightness("Green AO Brightness", Float) = 0
		_GreenSmoothness("Green Smoothness", Range( 0 , 1)) = 0
		[Header(Blue Channel Parameters)]_BlueBaseColorTint("Blue Base Color Tint", Color) = (0,0,0,0)
		_BlueBaseTiling("Blue Base Tiling", Float) = 0
		_BlueDetailDesaturate("Blue Detail Desaturate", Range( 0 , 1)) = 0
		_BlueDetailColorTint("Blue Detail Color Tint", Color) = (0,0,0,0)
		_BlueDetailTiling("Blue Detail Tiling", Float) = 1
		_BlueNearNRMStrength("Blue Near NRM Strength", Range( 0 , 5)) = 0
		_BlueFarNRMTiling("Blue Far NRM Tiling", Float) = 1
		_BlueFarNRMStrength("Blue Far NRM Strength", Range( 0 , 10)) = 0
		_BlueMowlineTiling("Blue Mowline Tiling", Float) = 0
		[Toggle]_BlueMowlineVertCross("Blue Mowline Vert/Cross", Float) = 0
		[Toggle]_BlueMowlineAge("Blue Mowline Age", Float) = 0
		_BlueMowlineOpacity("Blue Mowline Opacity", Range( 0 , 1)) = 0.2
		_BlueMowlineRotation("Blue Mowline Rotation", Float) = 0
		_BlueMowlineOffset("Blue Mowline Offset", Float) = 0
		_BlueSurfaceTiling("Blue Surface Tiling", Float) = 1
		_BlueSurfaceOpacity("Blue Surface Opacity", Range( 0 , 1)) = 0
		_BlueSurfaceBrightness("Blue Surface Brightness", Range( 0 , 3)) = 0
		_BlueAOBrightness("Blue AO Brightness", Float) = 0
		_BlueSmoothness("Blue Smoothness", Range( 0 , 1)) = 0
		[Header(Black Channel Parameters)]_BlackBaseColorTint("Black Base Color Tint", Color) = (0,0,0,0)
		_BlackBaseTiling("Black Base Tiling", Float) = 0
		_BlackDetailDesaturate("Black Detail Desaturate", Range( 0 , 1)) = 0
		_BlackDetailColorTint("Black Detail Color Tint", Color) = (0,0,0,0)
		_BlackDetailTiling("Black Detail Tiling", Float) = 1
		_BlackNearNRMStrength("Black Near NRM Strength", Range( 0 , 5)) = 0
		_BlackFarNRMTiling("Black Far NRM Tiling", Float) = 1
		_BlackFarNRMStrength("Black Far NRM Strength", Range( 0 , 5)) = 0
		_BlackMowlineTiling("Black Mowline Tiling", Float) = 0
		[Toggle]_BlackMowlineVertCross("Black Mowline Vert/Cross", Float) = 0
		[Toggle]_BlackMowlineAge("Black Mowline Age", Float) = 0
		_BlackMowlineOpacity("Black Mowline Opacity", Range( 0 , 1)) = 0.2
		_BlackMowlineRotation("Black Mowline Rotation", Float) = 0
		_BlackMowlineOffset("Black Mowline Offset", Float) = 0
		_BlackSurfaceTiling("Black Surface Tiling", Float) = 1
		_BlackSurfaceOpacity("Black Surface Opacity", Range( 0 , 1)) = 0
		_BlackSurfaceBrightness("Black Surface Brightness", Range( 0 , 3)) = 0
		_BlackAOBrightness("Black AO Brightness", Float) = 0
		_BlackSmoothness("Black Smoothness", Range( 0 , 1)) = 0
		[HideInInspector] __dirty( "", Int ) = 1
	}

	SubShader
	{
		Tags{ "RenderType" = "Opaque"  "Queue" = "Geometry+0" }
		Cull Back
		CGINCLUDE
		#include "UnityStandardUtils.cginc"
		#include "UnityShaderVariables.cginc"
		#include "UnityPBSLighting.cginc"
		#include "Lighting.cginc"
		#pragma target 3.5
		#if defined(SHADER_API_D3D11) || defined(SHADER_API_XBOXONE) || defined(UNITY_COMPILER_HLSLCC) || defined(SHADER_API_PSSL) || (defined(SHADER_TARGET_SURFACE_ANALYSIS) && !defined(SHADER_TARGET_SURFACE_ANALYSIS_MOJOSHADER))//ASE Sampler Macros
		#define SAMPLE_TEXTURE2D_ARRAY(tex,samplerTex,coord) tex.Sample(samplerTex,coord)
		#else//ASE Sampling Macros
		#define SAMPLE_TEXTURE2D_ARRAY(tex,samplertex,coord) tex2DArray(tex,coord)
		#endif//ASE Sampling Macros

		#ifdef UNITY_PASS_SHADOWCASTER
			#undef INTERNAL_DATA
			#undef WorldReflectionVector
			#undef WorldNormalVector
			#define INTERNAL_DATA half3 internalSurfaceTtoW0; half3 internalSurfaceTtoW1; half3 internalSurfaceTtoW2;
			#define WorldReflectionVector(data,normal) reflect (data.worldRefl, half3(dot(data.internalSurfaceTtoW0,normal), dot(data.internalSurfaceTtoW1,normal), dot(data.internalSurfaceTtoW2,normal)))
			#define WorldNormalVector(data,normal) half3(dot(data.internalSurfaceTtoW0,normal), dot(data.internalSurfaceTtoW1,normal), dot(data.internalSurfaceTtoW2,normal))
		#endif
		struct Input
		{
			float3 worldPos;
			float4 vertexColor : COLOR;
			float3 worldNormal;
			INTERNAL_DATA
		};

		UNITY_DECLARE_TEX2DARRAY_NOSAMPLER(_NormalArray);
		uniform float _BlackFarNRMTiling;
		uniform int _BlackDetailIndex;
		SamplerState sampler_NormalArray;
		uniform float _BlackFarNRMStrength;
		uniform float _BlackDetailTiling;
		uniform float _BlackNearNRMStrength;
		uniform float _BlackNRMBlendDistance;
		uniform float _BlackNRMFalloff;
		uniform float _RedFarNRMTiling;
		uniform int _RedDetailIndex;
		uniform float _RedFarNRMStrength;
		uniform float _RedDetailTiling;
		uniform float _RedNearNRMStrength;
		uniform float _RedNRMBlendDistance;
		uniform float _RedNRMFalloff;
		uniform sampler2D _RedHeightTexture;
		uniform float _RedBlendStrength;
		uniform float _GreenFarNRMTiling;
		uniform int _GreenDetailIndex;
		uniform float _GreenFarNRMStrength;
		uniform float _GreenDetailTiling;
		uniform float _GreenNearNRMStrength;
		uniform float _GreenNRMBlendDistance;
		uniform float _GreenNRMFalloff;
		uniform sampler2D _GreenHeightTexture;
		uniform float _GreenBlendStrength;
		uniform float _BlueFarNRMTiling;
		uniform int _BlueDetailIndex;
		uniform float _BlueFarNRMStrength;
		uniform float _BlueDetailTiling;
		uniform float _BlueNearNRMStrength;
		uniform float _BlueNRMBlendDistance;
		uniform float _BlueNRMFalloff;
		uniform sampler2D _BlueHeightTexture;
		uniform float _BlueBlendStrength;
		uniform sampler2D _BlackHeightTexture;
		uniform float _BlackBlendStrength;
		uniform float _SlopeShading;
		uniform float4 _BlackOverallColor;
		uniform float _BlackSurfaceBrightness;
		UNITY_DECLARE_TEX2DARRAY_NOSAMPLER(_BaseArray);
		uniform float _BlackSurfaceTiling;
		SamplerState sampler_BaseArray;
		uniform float _BlackBaseBlend;
		uniform float4 _BlackDetailColorTint;
		UNITY_DECLARE_TEX2DARRAY_NOSAMPLER(_DetailArray);
		SamplerState sampler_DetailArray;
		uniform float _BlackDetailDesaturate;
		uniform float _BlackAOBrightness;
		uniform float4 _BlackBaseColorTint;
		uniform float _BlackUseSatelliteforBase;
		uniform float _BlackBaseTiling;
		uniform int _BlackBaseIndex;
		uniform sampler2D _Satellite;
		uniform float _SatelliteOffsetX;
		uniform float _TerrainSize;
		uniform float _SatelliteOffsetY;
		uniform float _BlackDetailDistance;
		uniform float _BlackDetailFalloff;
		uniform float _BlackDetailOpacity;
		uniform float _BlackMowlineAge;
		uniform float _BlackMowlineVertCross;
		uniform float _BlackMowlineTiling;
		uniform float _BlackMowlineOffset;
		uniform float _BlackMowlineRotation;
		uniform float _BlackMowlineOpacity;
		uniform float _BlackSurfaceOpacity;
		uniform float _BlackOverallColorStrength;
		uniform float4 _RedOverallColor;
		uniform float _RedSurfaceBrightness;
		uniform float _RedSurfaceTiling;
		uniform float _RedBaseBlend;
		uniform float4 _RedDetailColorTint;
		uniform float _RedDetailDesaturate;
		uniform float _RedAOBrightness;
		uniform float4 _RedBaseColorTint;
		uniform float _RedUseSatelliteforBase;
		uniform float _RedBaseTiling;
		uniform int _RedBaseIndex;
		uniform float _RedDetailDistance;
		uniform float _RedDetailFalloff;
		uniform float _RedDetailOpacity;
		uniform float _RedMowlineAge;
		uniform float _RedMowlineVertCross;
		uniform float _RedMowlineTiling;
		uniform float _RedMowlineOffset;
		uniform float _RedMowlineRotation;
		uniform float _RedMowlineOpacity;
		uniform float _RedSurfaceOpacity;
		uniform float _RedOverallColorStrength;
		uniform float4 _GreenOverallColor;
		uniform float _GreenSurfaceBrightness;
		uniform float _GreenSurfaceTiling;
		uniform float _GreenBaseBlend;
		uniform float4 _GreenDetailColorTint;
		uniform float _GreenDetailDesaturate;
		uniform float _GreenAOBrightness;
		uniform float4 _GreenBaseColorTint;
		uniform float _GreenUseSatelliteforBase;
		uniform float _GreenBaseTiling;
		uniform int _GreenBaseIndex;
		uniform float _GreenDetailDistance;
		uniform float _GreenDetailFalloff;
		uniform float _GreenDetailOpacity;
		uniform float _GreenMowlineAge;
		uniform float _GreenMowlineVertCross;
		uniform float _GreenMowlineTiling;
		uniform float _GreenMowlineOffset;
		uniform float _GreenMowlineRotation;
		uniform float _GreenMowlineOpacity;
		uniform float _GreenSurfaceOpacity;
		uniform float _GreenOverallColorStrength;
		uniform float4 _BlueOverallColor;
		uniform float _BlueSurfaceBrightness;
		uniform float _BlueSurfaceTiling;
		uniform float _BlueBaseBlend;
		uniform float4 _BlueDetailColorTint;
		uniform float _BlueDetailDesaturate;
		uniform float _BlueAOBrightness;
		uniform float4 _BlueBaseColorTint;
		uniform float _BlueUseSatelliteforBase;
		uniform float _BlueBaseTiling;
		uniform int _BlueBaseIndex;
		uniform float _BlueDetailDistance;
		uniform float _BlueDetailFalloff;
		uniform float _BlueDetailOpacity;
		uniform float _BlueMowlineAge;
		uniform float _BlueMowlineVertCross;
		uniform float _BlueMowlineTiling;
		uniform float _BlueMowlineOffset;
		uniform float _BlueMowlineRotation;
		uniform float _BlueMowlineOpacity;
		uniform float _BlueSurfaceOpacity;
		uniform float _BlueOverallColorStrength;
		uniform float4 _SlopeShadeTint;
		uniform float _SlopePower;
		uniform float _OverallDesaturate;
		uniform float _BlackSmoothness;
		uniform float _RedSmoothness;
		uniform float _GreenSmoothness;
		uniform float _BlueSmoothness;


		float4 CalculateContrast( float contrastValue, float4 colorTarget )
		{
			float t = 0.5 * ( 1.0 - contrastValue );
			return mul( float4x4( contrastValue,0,0,t, 0,contrastValue,0,t, 0,0,contrastValue,t, 0,0,0,1 ), colorTarget );
		}

		void surf( Input i , inout SurfaceOutputStandardSpecular o )
		{
			float3 ase_worldPos = i.worldPos;
			float2 appendResult75 = (float2(ase_worldPos.x , ase_worldPos.z));
			float2 XZProjection76 = appendResult75;
			int temp_output_994_0 = ( _BlackDetailIndex / 2 );
			float2 temp_output_925_0 = ( XZProjection76 / _BlackDetailTiling );
			float2 BlackUV1118 = temp_output_925_0;
			float clampResult8_g778 = clamp( pow( ( distance( ase_worldPos , _WorldSpaceCameraPos ) / _BlackNRMBlendDistance ) , -_BlackNRMFalloff ) , 0.0 , 1.0 );
			float3 lerpResult1061 = lerp( UnpackScaleNormal( SAMPLE_TEXTURE2D_ARRAY( _NormalArray, sampler_NormalArray, float3(( XZProjection76 / _BlackFarNRMTiling ),(float)temp_output_994_0) ), _BlackFarNRMStrength ) , UnpackScaleNormal( SAMPLE_TEXTURE2D_ARRAY( _NormalArray, sampler_NormalArray, float3(BlackUV1118,(float)temp_output_994_0) ), _BlackNearNRMStrength ) , clampResult8_g778);
			float3 BlackNormal999 = lerpResult1061;
			int temp_output_1166_0 = ( _RedDetailIndex / 2 );
			float2 temp_output_544_0 = ( XZProjection76 / _RedDetailTiling );
			float2 RedUV1011 = temp_output_544_0;
			float clampResult8_g777 = clamp( pow( ( distance( ase_worldPos , _WorldSpaceCameraPos ) / _RedNRMBlendDistance ) , -_RedNRMFalloff ) , 0.0 , 1.0 );
			float3 lerpResult1018 = lerp( UnpackScaleNormal( SAMPLE_TEXTURE2D_ARRAY( _NormalArray, sampler_NormalArray, float3(( XZProjection76 / _RedFarNRMTiling ),(float)temp_output_1166_0) ), _RedFarNRMStrength ) , UnpackScaleNormal( SAMPLE_TEXTURE2D_ARRAY( _NormalArray, sampler_NormalArray, float3(RedUV1011,(float)temp_output_1166_0) ), _RedNearNRMStrength ) , clampResult8_g777);
			float3 RedNormal1159 = lerpResult1018;
			float4 tex2DNode2053 = tex2D( _RedHeightTexture, RedUV1011 );
			float RedHeight413 = tex2DNode2053.r;
			float clampResult1877 = clamp( ( RedHeight413 * ( i.vertexColor.r * _RedBlendStrength ) ) , 0.0 , 1.0 );
			float RedChannelBlend1881 = clampResult1877;
			float3 lerpResult409 = lerp( BlackNormal999 , RedNormal1159 , RedChannelBlend1881);
			int temp_output_517_0 = ( _GreenDetailIndex / 2 );
			float2 temp_output_564_0 = ( XZProjection76 / _GreenDetailTiling );
			float2 GreenUV1113 = temp_output_564_0;
			float clampResult8_g779 = clamp( pow( ( distance( ase_worldPos , _WorldSpaceCameraPos ) / _GreenNRMBlendDistance ) , -_GreenNRMFalloff ) , 0.0 , 1.0 );
			float3 lerpResult1093 = lerp( UnpackScaleNormal( SAMPLE_TEXTURE2D_ARRAY( _NormalArray, sampler_NormalArray, float3(( XZProjection76 / _GreenFarNRMTiling ),(float)temp_output_517_0) ), _GreenFarNRMStrength ) , UnpackScaleNormal( SAMPLE_TEXTURE2D_ARRAY( _NormalArray, sampler_NormalArray, float3(GreenUV1113,(float)temp_output_517_0) ), _GreenNearNRMStrength ) , clampResult8_g779);
			float3 GreenNormal175 = lerpResult1093;
			float GreenHeight149 = tex2D( _GreenHeightTexture, GreenUV1113 ).r;
			float clampResult1880 = clamp( ( GreenHeight149 * ( i.vertexColor.g * _GreenBlendStrength ) ) , 0.0 , 1.0 );
			float GreenChannelBlend1882 = clampResult1880;
			float3 lerpResult99 = lerp( lerpResult409 , GreenNormal175 , GreenChannelBlend1882);
			int temp_output_694_0 = ( _BlueDetailIndex / 2 );
			float2 temp_output_645_0 = ( XZProjection76 / _BlueDetailTiling );
			float2 BlueUV1116 = temp_output_645_0;
			float clampResult8_g780 = clamp( pow( ( distance( ase_worldPos , _WorldSpaceCameraPos ) / _BlueNRMBlendDistance ) , -_BlueNRMFalloff ) , 0.0 , 1.0 );
			float3 lerpResult1076 = lerp( UnpackScaleNormal( SAMPLE_TEXTURE2D_ARRAY( _NormalArray, sampler_NormalArray, float3(( XZProjection76 / _BlueFarNRMTiling ),(float)temp_output_694_0) ), _BlueFarNRMStrength ) , UnpackScaleNormal( SAMPLE_TEXTURE2D_ARRAY( _NormalArray, sampler_NormalArray, float3(BlueUV1116,(float)temp_output_694_0) ), _BlueNearNRMStrength ) , clampResult8_g780);
			float3 BlueNormal698 = lerpResult1076;
			float BlueHeight687 = tex2D( _BlueHeightTexture, BlueUV1116 ).r;
			float clampResult1883 = clamp( ( BlueHeight687 * ( i.vertexColor.b * _BlueBlendStrength ) ) , 0.0 , 1.0 );
			float BlueChannelBlend1884 = clampResult1883;
			float3 lerpResult92 = lerp( lerpResult99 , BlueNormal698 , BlueChannelBlend1884);
			float BlackHeight978 = tex2D( _BlackHeightTexture, BlackUV1118 ).r;
			float clampResult2628 = clamp( ( BlackHeight978 * ( ( 1.0 - saturate( ( i.vertexColor.r + i.vertexColor.g + i.vertexColor.b ) ) ) * _BlackBlendStrength ) ) , 0.0 , 1.0 );
			float BlackChannelBlend1281 = clampResult2628;
			float3 lerpResult2630 = lerp( lerpResult92 , BlackNormal999 , BlackChannelBlend1281);
			float3 FinalNormal1045 = lerpResult2630;
			o.Normal = FinalNormal1045;
			float4 tex2DArrayNode977 = SAMPLE_TEXTURE2D_ARRAY( _BaseArray, sampler_BaseArray, float3(( XZProjection76 / _BlackSurfaceTiling ),0.0) );
			float4 temp_cast_8 = (tex2DArrayNode977.r).xxxx;
			float3 desaturateInitialColor2700 = SAMPLE_TEXTURE2D_ARRAY( _DetailArray, sampler_DetailArray, float3(BlackUV1118,(float)_BlackDetailIndex) ).rgb;
			float desaturateDot2700 = dot( desaturateInitialColor2700, float3( 0.299, 0.587, 0.114 ));
			float3 desaturateVar2700 = lerp( desaturateInitialColor2700, desaturateDot2700.xxx, _BlackDetailDesaturate );
			float4 tex2DArrayNode953 = SAMPLE_TEXTURE2D_ARRAY( _DetailArray, sampler_DetailArray, float3(BlackUV1118,(float)( _BlackDetailIndex + 1 )) );
			float4 temp_output_966_0 = ( ( _BlackDetailColorTint * float4( desaturateVar2700 , 0.0 ) ) * ( tex2DArrayNode953.g * _BlackAOBrightness ) );
			float2 break2679 = ( XZProjection76 / _TerrainSize );
			float4 appendResult2684 = (float4((_SatelliteOffsetX*1.0 + break2679.x) , (_SatelliteOffsetY*1.0 + break2679.y) , 0.0 , 0.0));
			float4 SatelliteParams2687 = appendResult2684;
			float4 temp_output_1189_0 = ( _BlackBaseColorTint * (( _BlackUseSatelliteforBase )?( tex2D( _Satellite, SatelliteParams2687.xy ) ):( SAMPLE_TEXTURE2D_ARRAY( _BaseArray, sampler_BaseArray, float3(( XZProjection76 / _BlackBaseTiling ),(float)_BlackBaseIndex) ) )) );
			float clampResult8_g618 = clamp( pow( ( distance( ase_worldPos , _WorldSpaceCameraPos ) / _BlackDetailDistance ) , -_BlackDetailFalloff ) , 0.0 , 1.0 );
			float4 lerpResult970 = lerp( temp_output_1189_0 , temp_output_966_0 , clampResult8_g618);
			float4 lerpResult971 = lerp( temp_output_1189_0 , lerpResult970 , _BlackDetailOpacity);
			float cos951 = cos( _BlackMowlineRotation );
			float sin951 = sin( _BlackMowlineRotation );
			float2 rotator951 = mul( (( XZProjection76 / _BlackMowlineTiling )*1.0 + _BlackMowlineOffset) - float2( 0.5,0.5 ) , float2x2( cos951 , -sin951 , sin951 , cos951 )) + float2( 0.5,0.5 );
			float4 tex2DArrayNode958 = SAMPLE_TEXTURE2D_ARRAY( _BaseArray, sampler_BaseArray, float3(rotator951,1.0) );
			float2 appendResult962 = (float2(tex2DArrayNode958.r , tex2DArrayNode958.g));
			float2 appendResult963 = (float2(tex2DArrayNode958.b , tex2DArrayNode958.a));
			float2 break975 = (( _BlackMowlineVertCross )?( appendResult963 ):( appendResult962 ));
			float4 lerpResult988 = lerp( (( _BlackBaseBlend )?( lerpResult971 ):( temp_output_966_0 )) , ( (( _BlackBaseBlend )?( lerpResult971 ):( temp_output_966_0 )) * (( _BlackMowlineAge )?( break975.y ):( break975.x )) ) , _BlackMowlineOpacity);
			float4 blendOpSrc993 = CalculateContrast(_BlackSurfaceBrightness,temp_cast_8);
			float4 blendOpDest993 = lerpResult988;
			float4 lerpBlendMode993 = lerp(blendOpDest993,(( blendOpDest993 > 0.5 ) ? ( 1.0 - 2.0 * ( 1.0 - blendOpDest993 ) * ( 1.0 - blendOpSrc993 ) ) : ( 2.0 * blendOpDest993 * blendOpSrc993 ) ),_BlackSurfaceOpacity);
			float4 blendOpSrc996 = _BlackOverallColor;
			float4 blendOpDest996 = ( saturate( lerpBlendMode993 ));
			float4 lerpBlendMode996 = lerp(blendOpDest996,( blendOpSrc996 * blendOpDest996 ),_BlackOverallColorStrength);
			float4 BlackAlbedo998 = ( saturate( lerpBlendMode996 ));
			float4 tex2DArrayNode34 = SAMPLE_TEXTURE2D_ARRAY( _BaseArray, sampler_BaseArray, float3(( XZProjection76 / _RedSurfaceTiling ),0.0) );
			float4 temp_cast_19 = (tex2DArrayNode34.r).xxxx;
			float3 desaturateInitialColor2692 = SAMPLE_TEXTURE2D_ARRAY( _DetailArray, sampler_DetailArray, float3(RedUV1011,(float)_RedDetailIndex) ).rgb;
			float desaturateDot2692 = dot( desaturateInitialColor2692, float3( 0.299, 0.587, 0.114 ));
			float3 desaturateVar2692 = lerp( desaturateInitialColor2692, desaturateDot2692.xxx, _RedDetailDesaturate );
			float4 tex2DArrayNode459 = SAMPLE_TEXTURE2D_ARRAY( _DetailArray, sampler_DetailArray, float3(RedUV1011,(float)( _RedDetailIndex + 1 )) );
			float4 temp_output_50_0 = ( ( _RedDetailColorTint * float4( desaturateVar2692 , 0.0 ) ) * ( tex2DArrayNode459.g * _RedAOBrightness ) );
			float4 temp_output_1164_0 = ( _RedBaseColorTint * (( _RedUseSatelliteforBase )?( tex2D( _Satellite, SatelliteParams2687.xy ) ):( SAMPLE_TEXTURE2D_ARRAY( _BaseArray, sampler_BaseArray, float3(( XZProjection76 / _RedBaseTiling ),(float)_RedBaseIndex) ) )) );
			float clampResult8_g617 = clamp( pow( ( distance( ase_worldPos , _WorldSpaceCameraPos ) / _RedDetailDistance ) , -_RedDetailFalloff ) , 0.0 , 1.0 );
			float4 lerpResult620 = lerp( temp_output_1164_0 , temp_output_50_0 , clampResult8_g617);
			float4 lerpResult428 = lerp( temp_output_1164_0 , lerpResult620 , _RedDetailOpacity);
			float cos192 = cos( _RedMowlineRotation );
			float sin192 = sin( _RedMowlineRotation );
			float2 rotator192 = mul( (( XZProjection76 / _RedMowlineTiling )*1.0 + _RedMowlineOffset) - float2( 0.5,0.5 ) , float2x2( cos192 , -sin192 , sin192 , cos192 )) + float2( 0.5,0.5 );
			float4 tex2DArrayNode153 = SAMPLE_TEXTURE2D_ARRAY( _BaseArray, sampler_BaseArray, float3(rotator192,1.0) );
			float2 appendResult610 = (float2(tex2DArrayNode153.r , tex2DArrayNode153.g));
			float2 appendResult614 = (float2(tex2DArrayNode153.b , tex2DArrayNode153.a));
			float2 break613 = (( _RedMowlineVertCross )?( appendResult614 ):( appendResult610 ));
			float4 lerpResult47 = lerp( (( _RedBaseBlend )?( lerpResult428 ):( temp_output_50_0 )) , ( (( _RedBaseBlend )?( lerpResult428 ):( temp_output_50_0 )) * (( _RedMowlineAge )?( break613.y ):( break613.x )) ) , _RedMowlineOpacity);
			float4 blendOpSrc331 = CalculateContrast(_RedSurfaceBrightness,temp_cast_19);
			float4 blendOpDest331 = lerpResult47;
			float4 lerpBlendMode331 = lerp(blendOpDest331,(( blendOpDest331 > 0.5 ) ? ( 1.0 - 2.0 * ( 1.0 - blendOpDest331 ) * ( 1.0 - blendOpSrc331 ) ) : ( 2.0 * blendOpDest331 * blendOpSrc331 ) ),_RedSurfaceOpacity);
			float4 blendOpSrc220 = _RedOverallColor;
			float4 blendOpDest220 = ( saturate( lerpBlendMode331 ));
			float4 lerpBlendMode220 = lerp(blendOpDest220,( blendOpSrc220 * blendOpDest220 ),_RedOverallColorStrength);
			float4 RedAlbedo81 = ( saturate( lerpBlendMode220 ));
			float4 lerpResult2663 = lerp( BlackAlbedo998 , RedAlbedo81 , RedChannelBlend1881);
			float4 temp_cast_30 = (SAMPLE_TEXTURE2D_ARRAY( _BaseArray, sampler_BaseArray, float3(( XZProjection76 / _GreenSurfaceTiling ),0.0) ).g).xxxx;
			float3 desaturateInitialColor2696 = SAMPLE_TEXTURE2D_ARRAY( _DetailArray, sampler_DetailArray, float3(GreenUV1113,(float)_GreenDetailIndex) ).rgb;
			float desaturateDot2696 = dot( desaturateInitialColor2696, float3( 0.299, 0.587, 0.114 ));
			float3 desaturateVar2696 = lerp( desaturateInitialColor2696, desaturateDot2696.xxx, _GreenDetailDesaturate );
			float4 tex2DArrayNode121 = SAMPLE_TEXTURE2D_ARRAY( _DetailArray, sampler_DetailArray, float3(GreenUV1113,(float)( _GreenDetailIndex + 1 )) );
			float4 temp_output_129_0 = ( ( _GreenDetailColorTint * float4( desaturateVar2696 , 0.0 ) ) * ( tex2DArrayNode121.g * _GreenAOBrightness ) );
			float4 temp_output_1178_0 = ( _GreenBaseColorTint * (( _GreenUseSatelliteforBase )?( tex2D( _Satellite, SatelliteParams2687.xy ) ):( SAMPLE_TEXTURE2D_ARRAY( _BaseArray, sampler_BaseArray, float3(( XZProjection76 / _GreenBaseTiling ),(float)_GreenBaseIndex) ) )) );
			float clampResult8_g619 = clamp( pow( ( distance( ase_worldPos , _WorldSpaceCameraPos ) / _GreenDetailDistance ) , -_GreenDetailFalloff ) , 0.0 , 1.0 );
			float4 lerpResult133 = lerp( temp_output_1178_0 , temp_output_129_0 , clampResult8_g619);
			float4 lerpResult603 = lerp( temp_output_1178_0 , lerpResult133 , _GreenDetailOpacity);
			float cos244 = cos( _GreenMowlineRotation );
			float sin244 = sin( _GreenMowlineRotation );
			float2 rotator244 = mul( (( XZProjection76 / _GreenMowlineTiling )*1.0 + _GreenMowlineOffset) - float2( 0.5,0.5 ) , float2x2( cos244 , -sin244 , sin244 , cos244 )) + float2( 0.5,0.5 );
			float4 tex2DArrayNode179 = SAMPLE_TEXTURE2D_ARRAY( _BaseArray, sampler_BaseArray, float3(rotator244,1.0) );
			float2 appendResult624 = (float2(tex2DArrayNode179.r , tex2DArrayNode179.g));
			float2 appendResult625 = (float2(tex2DArrayNode179.b , tex2DArrayNode179.a));
			float2 break628 = (( _GreenMowlineVertCross )?( appendResult625 ):( appendResult624 ));
			float4 lerpResult142 = lerp( (( _GreenBaseBlend )?( lerpResult603 ):( temp_output_129_0 )) , ( (( _GreenBaseBlend )?( lerpResult603 ):( temp_output_129_0 )) * (( _GreenMowlineAge )?( break628.y ):( break628.x )) ) , _GreenMowlineOpacity);
			float4 blendOpSrc333 = CalculateContrast(_GreenSurfaceBrightness,temp_cast_30);
			float4 blendOpDest333 = lerpResult142;
			float4 lerpBlendMode333 = lerp(blendOpDest333,(( blendOpDest333 > 0.5 ) ? ( 1.0 - 2.0 * ( 1.0 - blendOpDest333 ) * ( 1.0 - blendOpSrc333 ) ) : ( 2.0 * blendOpDest333 * blendOpSrc333 ) ),_GreenSurfaceOpacity);
			float4 blendOpSrc185 = _GreenOverallColor;
			float4 blendOpDest185 = ( saturate( lerpBlendMode333 ));
			float4 lerpBlendMode185 = lerp(blendOpDest185,( blendOpSrc185 * blendOpDest185 ),_GreenOverallColorStrength);
			float4 GreenAlbedo88 = ( saturate( lerpBlendMode185 ));
			float4 lerpResult2666 = lerp( lerpResult2663 , GreenAlbedo88 , GreenChannelBlend1882);
			float4 tex2DArrayNode677 = SAMPLE_TEXTURE2D_ARRAY( _BaseArray, sampler_BaseArray, float3(( XZProjection76 / _BlueSurfaceTiling ),0.0) );
			float4 temp_cast_41 = (tex2DArrayNode677.g).xxxx;
			float3 desaturateInitialColor2698 = SAMPLE_TEXTURE2D_ARRAY( _DetailArray, sampler_DetailArray, float3(BlueUV1116,(float)_BlueDetailIndex) ).rgb;
			float desaturateDot2698 = dot( desaturateInitialColor2698, float3( 0.299, 0.587, 0.114 ));
			float3 desaturateVar2698 = lerp( desaturateInitialColor2698, desaturateDot2698.xxx, _BlueDetailDesaturate );
			float4 tex2DArrayNode656 = SAMPLE_TEXTURE2D_ARRAY( _DetailArray, sampler_DetailArray, float3(BlueUV1116,(float)( _BlueDetailIndex + 1 )) );
			float4 temp_output_663_0 = ( ( _BlueDetailColorTint * float4( desaturateVar2698 , 0.0 ) ) * ( tex2DArrayNode656.g * _BlueAOBrightness ) );
			float4 temp_output_1185_0 = ( _BlueBaseColorTint * (( _BlueUseSatelliteforBase )?( tex2D( _Satellite, SatelliteParams2687.xy ) ):( SAMPLE_TEXTURE2D_ARRAY( _BaseArray, sampler_BaseArray, float3(( XZProjection76 / _BlueBaseTiling ),(float)_BlueBaseIndex) ) )) );
			float clampResult8_g620 = clamp( pow( ( distance( ase_worldPos , _WorldSpaceCameraPos ) / _BlueDetailDistance ) , -_BlueDetailFalloff ) , 0.0 , 1.0 );
			float4 lerpResult669 = lerp( temp_output_1185_0 , temp_output_663_0 , clampResult8_g620);
			float4 lerpResult673 = lerp( temp_output_1185_0 , lerpResult669 , _BlueDetailOpacity);
			float cos655 = cos( _BlueMowlineRotation );
			float sin655 = sin( _BlueMowlineRotation );
			float2 rotator655 = mul( (( XZProjection76 / _BlueMowlineTiling )*1.0 + _BlueMowlineOffset) - float2( 0.5,0.5 ) , float2x2( cos655 , -sin655 , sin655 , cos655 )) + float2( 0.5,0.5 );
			float4 tex2DArrayNode660 = SAMPLE_TEXTURE2D_ARRAY( _BaseArray, sampler_BaseArray, float3(rotator655,1.0) );
			float2 appendResult666 = (float2(tex2DArrayNode660.r , tex2DArrayNode660.g));
			float2 appendResult664 = (float2(tex2DArrayNode660.b , tex2DArrayNode660.a));
			float2 break674 = (( _BlueMowlineVertCross )?( appendResult664 ):( appendResult666 ));
			float4 lerpResult683 = lerp( (( _BlueBaseBlend )?( lerpResult673 ):( temp_output_663_0 )) , ( (( _BlueBaseBlend )?( lerpResult673 ):( temp_output_663_0 )) * (( _BlueMowlineAge )?( break674.y ):( break674.x )) ) , _BlueMowlineOpacity);
			float4 blendOpSrc692 = CalculateContrast(_BlueSurfaceBrightness,temp_cast_41);
			float4 blendOpDest692 = lerpResult683;
			float4 lerpBlendMode692 = lerp(blendOpDest692,(( blendOpDest692 > 0.5 ) ? ( 1.0 - 2.0 * ( 1.0 - blendOpDest692 ) * ( 1.0 - blendOpSrc692 ) ) : ( 2.0 * blendOpDest692 * blendOpSrc692 ) ),_BlueSurfaceOpacity);
			float4 blendOpSrc695 = _BlueOverallColor;
			float4 blendOpDest695 = ( saturate( lerpBlendMode692 ));
			float4 lerpBlendMode695 = lerp(blendOpDest695,( blendOpSrc695 * blendOpDest695 ),_BlueOverallColorStrength);
			float4 BlueAlbedo696 = ( saturate( lerpBlendMode695 ));
			float4 lerpResult2669 = lerp( lerpResult2666 , BlueAlbedo696 , BlueChannelBlend1884);
			float4 lerpResult2671 = lerp( lerpResult2669 , BlackAlbedo998 , BlackChannelBlend1281);
			float3 ase_worldNormal = WorldNormalVector( i, float3( 0, 0, 1 ) );
			float3 ase_normWorldNormal = normalize( ase_worldNormal );
			float dotResult2704 = dot( ase_normWorldNormal , float3(0,1,0) );
			float4 lerpResult2712 = lerp( lerpResult2671 , _SlopeShadeTint , ( acos( dotResult2704 ) * _SlopePower ));
			float3 desaturateInitialColor2714 = (( _SlopeShading )?( lerpResult2712 ):( lerpResult2671 )).rgb;
			float desaturateDot2714 = dot( desaturateInitialColor2714, float3( 0.299, 0.587, 0.114 ));
			float3 desaturateVar2714 = lerp( desaturateInitialColor2714, desaturateDot2714.xxx, _OverallDesaturate );
			float3 FinalAlbedo2672 = desaturateVar2714;
			o.Albedo = FinalAlbedo2672;
			float3 temp_cast_53 = (0.0).xxx;
			o.Specular = temp_cast_53;
			float BlackSmoothness990 = tex2DArrayNode953.a;
			float temp_output_585_0 = ( _BlackSmoothness * BlackSmoothness990 );
			float RedSmoothness584 = tex2DArrayNode459.a;
			float lerpResult578 = lerp( temp_output_585_0 , ( _RedSmoothness * RedSmoothness584 ) , RedChannelBlend1881);
			float GreenSmoothness593 = tex2DArrayNode121.a;
			float lerpResult787 = lerp( lerpResult578 , ( _GreenSmoothness * GreenSmoothness593 ) , GreenChannelBlend1882);
			float BlueSmoothness699 = tex2DArrayNode656.a;
			float lerpResult788 = lerp( lerpResult787 , ( _BlueSmoothness * BlueSmoothness699 ) , BlueChannelBlend1884);
			float lerpResult2634 = lerp( lerpResult788 , temp_output_585_0 , BlackChannelBlend1281);
			float FinalSmoothness1102 = lerpResult2634;
			o.Smoothness = FinalSmoothness1102;
			o.Alpha = 1;
		}

		ENDCG
		CGPROGRAM
		#pragma surface surf StandardSpecular keepalpha fullforwardshadows 

		ENDCG
		Pass
		{
			Name "ShadowCaster"
			Tags{ "LightMode" = "ShadowCaster" }
			ZWrite On
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma target 3.5
			#pragma multi_compile_shadowcaster
			#pragma multi_compile UNITY_PASS_SHADOWCASTER
			#pragma skip_variants FOG_LINEAR FOG_EXP FOG_EXP2
			#include "HLSLSupport.cginc"
			#if ( SHADER_API_D3D11 || SHADER_API_GLCORE || SHADER_API_GLES3 || SHADER_API_METAL || SHADER_API_VULKAN )
				#define CAN_SKIP_VPOS
			#endif
			#include "UnityCG.cginc"
			#include "Lighting.cginc"
			#include "UnityPBSLighting.cginc"
			struct v2f
			{
				V2F_SHADOW_CASTER;
				float4 tSpace0 : TEXCOORD1;
				float4 tSpace1 : TEXCOORD2;
				float4 tSpace2 : TEXCOORD3;
				half4 color : COLOR0;
				UNITY_VERTEX_INPUT_INSTANCE_ID
				UNITY_VERTEX_OUTPUT_STEREO
			};
			v2f vert( appdata_full v )
			{
				v2f o;
				UNITY_SETUP_INSTANCE_ID( v );
				UNITY_INITIALIZE_OUTPUT( v2f, o );
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO( o );
				UNITY_TRANSFER_INSTANCE_ID( v, o );
				float3 worldPos = mul( unity_ObjectToWorld, v.vertex ).xyz;
				half3 worldNormal = UnityObjectToWorldNormal( v.normal );
				half3 worldTangent = UnityObjectToWorldDir( v.tangent.xyz );
				half tangentSign = v.tangent.w * unity_WorldTransformParams.w;
				half3 worldBinormal = cross( worldNormal, worldTangent ) * tangentSign;
				o.tSpace0 = float4( worldTangent.x, worldBinormal.x, worldNormal.x, worldPos.x );
				o.tSpace1 = float4( worldTangent.y, worldBinormal.y, worldNormal.y, worldPos.y );
				o.tSpace2 = float4( worldTangent.z, worldBinormal.z, worldNormal.z, worldPos.z );
				TRANSFER_SHADOW_CASTER_NORMALOFFSET( o )
				o.color = v.color;
				return o;
			}
			half4 frag( v2f IN
			#if !defined( CAN_SKIP_VPOS )
			, UNITY_VPOS_TYPE vpos : VPOS
			#endif
			) : SV_Target
			{
				UNITY_SETUP_INSTANCE_ID( IN );
				Input surfIN;
				UNITY_INITIALIZE_OUTPUT( Input, surfIN );
				float3 worldPos = float3( IN.tSpace0.w, IN.tSpace1.w, IN.tSpace2.w );
				half3 worldViewDir = normalize( UnityWorldSpaceViewDir( worldPos ) );
				surfIN.worldPos = worldPos;
				surfIN.worldNormal = float3( IN.tSpace0.z, IN.tSpace1.z, IN.tSpace2.z );
				surfIN.internalSurfaceTtoW0 = IN.tSpace0.xyz;
				surfIN.internalSurfaceTtoW1 = IN.tSpace1.xyz;
				surfIN.internalSurfaceTtoW2 = IN.tSpace2.xyz;
				surfIN.vertexColor = IN.color;
				SurfaceOutputStandardSpecular o;
				UNITY_INITIALIZE_OUTPUT( SurfaceOutputStandardSpecular, o )
				surf( surfIN, o );
				#if defined( CAN_SKIP_VPOS )
				float2 vpos = IN.pos;
				#endif
				SHADOW_CASTER_FRAGMENT( IN )
			}
			ENDCG
		}
	}
	Fallback "Diffuse"
	//CustomEditor "ASEMaterialInspector"
}