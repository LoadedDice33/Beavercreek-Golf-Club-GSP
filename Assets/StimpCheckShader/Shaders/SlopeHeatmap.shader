Shader "ShimonTools/SlopeHeatmap"
{
Properties
{
	_maxAngle ("Slope at pure red (degrees)", Range(0, 90)) = 2.0
}

SubShader {
Tags { "RenderType"="Opaque" }
LOD 200

CGPROGRAM
#pragma surface surf Lambert

float _maxAngle; // User-defined max "safe" angle

struct Input {
	float3 worldNormal;
	INTERNAL_DATA
};

void surf(Input IN, inout SurfaceOutput o) {
	const half3 green = half3(0,1,0);
	const half3 yellow = half3(1,1,0);
	const half3 red = half3(1,0,0);
	const float halfPi = 3.14159 / 2.0;

	// Compute slope angle in degrees
	float slope = acos(dot(normalize(IN.worldNormal), float3(0,1,0))) * (180.0 / 3.14159); // Convert to degrees

	// Compute new max angle (Unsafe region begins here)
	float newMaxAngle = _maxAngle / 0.69;

	// Clamp angle to prevent out-of-range errors
	slope = clamp(slope, 0.0, 90.0);

	if (slope <= _maxAngle) {
		o.Albedo = green;  // Safe region (Green)
	}
	else if (slope <= newMaxAngle) {
		float blendFactor = (slope - _maxAngle) / (newMaxAngle - _maxAngle);
		o.Albedo = lerp(green, yellow, saturate(blendFactor)); // Transition (Green to Yellow)
	}
	else {
		float blendFactor = (slope - newMaxAngle) / (90.0 - newMaxAngle);
		o.Albedo = lerp(red, red, saturate(blendFactor)); // Transition (Yellow to Red)
	}

	o.Alpha = 1;
}
ENDCG
}
FallBack "Diffuse"
}