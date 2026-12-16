Shader "BCGC/EdgeRibbonLit" {
  Properties { _MainTex ("Albedo (RGB) Alpha (A)", 2D) = "white" {} _Color ("Tint", Color) = (1,1,1,1) }
  SubShader {
    Tags { "Queue"="Transparent-550" "IgnoreProjector"="True" "RenderType"="Transparent" }
    LOD 200
    CGPROGRAM
    #pragma surface surf Lambert alpha:fade
    sampler2D _MainTex; fixed4 _Color;
    struct Input { float2 uv_MainTex; float4 color : COLOR; };
    void surf (Input IN, inout SurfaceOutput o) {
      fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
      o.Albedo = c.rgb; o.Alpha = IN.color.a;
    }
    ENDCG
  }
}
