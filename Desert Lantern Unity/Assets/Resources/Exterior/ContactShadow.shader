Shader "Desert Lantern/Contact Shadow"
{
    SubShader
    {
        Tags { "Queue"="Transparent-13" "RenderType"="Transparent" }
        ZWrite Off Offset -1, -1 Cull Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; UNITY_FOG_COORDS(1) };
            Varyings vert(appdata_base input)
            {
                Varyings output;
                output.pos = UnityObjectToClipPos(input.vertex);
                output.uv = input.texcoord.xy;
                UNITY_TRANSFER_FOG(output, output.pos);
                return output;
            }
            fixed4 frag(Varyings input) : SV_Target
            {
                half2 spread = abs(input.uv - .5) * 2;
                half mask = 1 - smoothstep(.63, 1, max(spread.x, spread.y) + .08 * dot(spread, spread));
                fixed4 shade = fixed4(.035,.030,.025,mask*.57);
                UNITY_APPLY_FOG(input.fogCoord, shade);
                return shade;
            }
            ENDCG
        }
    }
}
