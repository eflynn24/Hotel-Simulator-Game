Shader "Desert Lantern/Photographed Prop"
{
    Properties
    {
        _MainTex ("Base color", 2D) = "white" {}
        _NormalTex ("Tangent normal", 2D) = "bump" {}
        _SurfaceTex ("Occlusion, roughness, metalness", 2D) = "white" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        _EmissionMap ("Emission map", 2D) = "white" {}
        _EmissionColor ("Emission", Color) = (0,0,0,0)
        _GltfFinish ("Imported glTF finish", Float) = 0
        _PackedNormal ("Imported packed normal", Float) = 0
        _NormalStrength ("Normal strength", Range(0,1)) = 1
        _Roughness ("Roughness factor", Range(0,1)) = 1
        _Metalness ("Metal factor", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        sampler2D _MainTex, _NormalTex, _SurfaceTex, _EmissionMap;
        half4 _Tint, _EmissionColor;
        half _GltfFinish, _PackedNormal, _NormalStrength, _Roughness, _Metalness;
        struct Input { float2 uv_MainTex; };
        void surf (Input input, inout SurfaceOutputStandard output)
        {
            half3 surface = tex2D(_SurfaceTex, input.uv_MainTex).rgb;
            half4 normal = tex2D(_NormalTex, input.uv_MainTex);
            output.Albedo = tex2D(_MainTex, input.uv_MainTex).rgb * _Tint.rgb;
            half3 relief = lerp(normal.rgb * 2 - 1, UnpackNormal(normal), _PackedNormal);
            output.Normal = normalize(lerp(half3(0,0,1), relief, _NormalStrength));
            output.Occlusion = lerp(lerp(.42, 1, surface.r), 1, _GltfFinish);
            output.Metallic = surface.b * _Metalness;
            output.Smoothness = 1 - surface.g * _Roughness;
            output.Emission = _EmissionColor.rgb * tex2D(_EmissionMap, input.uv_MainTex).rgb + output.Albedo * (.10 * _GltfFinish);
            output.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
