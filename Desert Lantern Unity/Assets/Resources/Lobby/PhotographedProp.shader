Shader "Desert Lantern/Photographed Prop"
{
    Properties
    {
        _MainTex ("Base color", 2D) = "white" {}
        _NormalTex ("Tangent normal", 2D) = "bump" {}
        _SurfaceTex ("Occlusion, roughness, metalness", 2D) = "white" {}
        _Tint ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        sampler2D _MainTex, _NormalTex, _SurfaceTex;
        fixed4 _Tint;
        struct Input { float2 uv_MainTex; };
        void surf (Input input, inout SurfaceOutputStandard output)
        {
            fixed3 surface = tex2D(_SurfaceTex, input.uv_MainTex).rgb;
            output.Albedo = tex2D(_MainTex, input.uv_MainTex).rgb * _Tint.rgb;
            output.Normal = normalize(tex2D(_NormalTex, input.uv_MainTex).rgb * 2 - 1);
            output.Occlusion = lerp(.42, 1, surface.r);
            output.Metallic = surface.b;
            output.Smoothness = 1 - surface.g;
            output.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
