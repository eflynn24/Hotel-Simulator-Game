Shader "Desert Lantern/Reception Glazing"
{
    Properties
    {
        _Sky ("Sky reflection", 2D) = "black" {}
        _Window ("Window glass", Float) = 0
    }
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

            sampler2D _Sky;
            half _Window, _DesertGlassDaylight;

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
                half3 eye = normalize(input.eye);
                half3 normal = normalize(input.normal);
                half facing = abs(dot(normal, eye));
                half rim = pow(1 - facing, 3);
                if (_Window < .5)
                    return fixed4(.62, .74, .72, .032 + rim * .23);
                half3 ray = reflect(-eye, normal);
                float2 uv = float2(atan2(ray.z, ray.x) * .159155 + .77, asin(ray.y) * .318310 + .5);
                half3 reflection = lerp(half3(.08,.105,.16), tex2D(_Sky, uv).rgb, _DesertGlassDaylight);
                return half4(reflection, .10 + rim*.42);
            }
            ENDCG
        }
    }
}
