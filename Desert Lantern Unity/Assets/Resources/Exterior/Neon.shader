Shader "Desert Lantern/Neon Tube"
{
    Properties
    {
        _Tint ("Phosphor", Color) = (1,.5,.2,1)
        _Intensity ("Voltage", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent+2" "RenderType"="Transparent" }
        Blend SrcAlpha One
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half4 _Tint;
            half _Intensity;
            struct Varyings { float4 position : SV_POSITION; half across : TEXCOORD0; };
            Varyings vert(appdata_base v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.across = v.texcoord.y;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                half center = saturate(1 - abs(i.across * 2 - 1));
                half edge = smoothstep(0,.57,center);
                return half4(lerp(_Tint.rgb,half3(1,.95,.76),center*center*.7), _Tint.a * edge * _Intensity);
            }
            ENDCG
        }
    }
}
