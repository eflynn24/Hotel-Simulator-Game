Shader "Desert Lantern/Reception Glazing"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vertex
            #pragma fragment fragment
            #include "UnityCG.cginc"

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 normal : TEXCOORD0;
                float3 eye : TEXCOORD1;
            };

            Varyings vertex(appdata_base input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.normal = UnityObjectToWorldNormal(input.normal);
                output.eye = WorldSpaceViewDir(input.vertex);
                return output;
            }

            fixed4 fragment(Varyings input) : SV_Target
            {
                half rim = pow(1 - abs(dot(normalize(input.normal), normalize(input.eye))), 3);
                return fixed4(.62, .74, .72, .032 + rim * .23);
            }
            ENDCG
        }
    }
}
