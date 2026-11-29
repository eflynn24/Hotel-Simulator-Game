Shader "Desert Lantern/Forecourt Mark"
{
    Properties
    {
        _Tint ("Pigment", Color) = (1,1,1,1)
        _WearTex ("Aggregate", 2D) = "gray" {}
        _DamageTex ("Photographed road wear", 2D) = "gray" {}
        _Stain ("Stain", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent-12" "RenderType"="Transparent" }
        ZWrite Off Offset -1, -1 Cull Off
        Blend SrcAlpha OneMinusSrcAlpha
        CGPROGRAM
        #pragma surface surf Lambert alpha:fade noforwardadd
        sampler2D _WearTex, _DamageTex;
        fixed4 _Tint;
        half _Stain;
        struct Input { float2 uv_WearTex; float3 worldPos; };
        void surf(Input input, inout SurfaceOutput output)
        {
            float2 uv = input.uv_WearTex;
            half chips = tex2D(_WearTex, input.worldPos.xz * 1.7).r;
            half coarse = tex2D(_WearTex, input.worldPos.xz * .34).r;
            half paint = smoothstep(.135,.29,chips + coarse*.18);
            half wear = smoothstep(.015,.10,min(uv.x,1-uv.x)) * smoothstep(.01,.07,min(uv.y,1-uv.y));
            half puddle = 1-smoothstep(.12,.52,length(uv-.5) + .41*(coarse-.23));
            if (_Stain > 1.5)
            {
                half3 patch = tex2D(_DamageTex,uv * .44 + frac(input.worldPos.x * .043) * .14).rgb;
                half hollow = smoothstep(.18,.31,length((uv-.5)*half2(1,.84)));
                output.Albedo = patch * _Tint.rgb * lerp(.43,1,hollow);
                output.Alpha = _Tint.a * puddle;
            }
            else
            {
                output.Albedo = _Tint.rgb;
                output.Alpha = _Tint.a * lerp(wear * paint,puddle * (.44 + chips),_Stain);
            }
        }
        ENDCG
    }
}
