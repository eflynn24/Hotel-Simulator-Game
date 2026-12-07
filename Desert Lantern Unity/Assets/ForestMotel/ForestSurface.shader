Shader "Forest Motel/World Surface"
{
    Properties {
        _Color ("Tint", Color) = (1,1,1,1)
        _MainTex ("Photographic surface", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _MetersPerTile ("Metres per tile", Float) = 3
        _Glossiness ("Smoothness", Range(0,1)) = .12
    }
    SubShader {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        #pragma multi_compile_instancing
        sampler2D _MainTex, _BumpMap;
        fixed4 _Color;
        half _Glossiness, _MetersPerTile;
        struct Input { float3 worldPos; };
        void surf(Input IN, inout SurfaceOutputStandard o) {
            float2 uv = IN.worldPos.xz / _MetersPerTile;
            o.Albedo = tex2D(_MainTex, uv).rgb * _Color.rgb;
            o.Normal = UnpackNormal(tex2D(_BumpMap, uv));
            o.Smoothness = _Glossiness;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
