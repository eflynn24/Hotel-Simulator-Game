Shader "Desert Lantern/Reception CRT"
{
    Properties
    {
        _MainTex ("Desktop", 2D) = "white" {}
        _ReflectionTex ("Lobby reflection", Cube) = "black" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            samplerCUBE _ReflectionTex;

            struct ScreenVertex
            {
                float4 position : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct ScreenFragment
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 worldPosition : TEXCOORD1;
                half3 normal : TEXCOORD2;
            };

            ScreenFragment Vert(ScreenVertex input)
            {
                ScreenFragment output;
                output.position = UnityObjectToClipPos(input.position);
                output.uv = input.uv;
                output.worldPosition = mul(unity_ObjectToWorld, input.position).xyz;
                output.normal = UnityObjectToWorldNormal(input.normal);
                return output;
            }

            half4 Frag(ScreenFragment input) : SV_Target
            {
                float2 desktopUv = TRANSFORM_TEX(input.uv, _MainTex);
                float2 inside = step(0, desktopUv) * step(desktopUv, 1);
                half3 desktop = tex2D(_MainTex, desktopUv).rgb * (inside.x * inside.y);
                float2 grid = float2(input.uv.x * 345.0, input.uv.y * 375.0);
                float visibility = 1.0 - smoothstep(.30, .84, max(fwidth(grid.x), fwidth(grid.y)));
                half scanline = 1.0 - .10 * visibility * (.5 + .5 * cos(grid.y * 6.283185));
                half3 phosphor = .98 + .018 * visibility * cos(grid.x * 6.283185 + half3(0, 2.094, 4.189));
                float2 edge = abs(input.uv * 2 - 1);
                half falloff = 1.0 - .11 * dot(edge, edge);
                half3 direction = normalize(_WorldSpaceCameraPos - input.worldPosition);
                half3 normal = normalize(input.normal);
                half fresnel = pow(1.0 - saturate(dot(normal, direction)), 3.0);
                half3 reflection = texCUBE(_ReflectionTex, reflect(-direction, normal)).rgb;
                half streak = pow(saturate(1.0 - abs(input.uv.y - (.81 - .15 * input.uv.x)) * 2.5), 8);
                half3 glass = reflection * (.045 + .20 * fresnel) + .024 * streak;
                return half4(desktop * phosphor * scanline * falloff * 1.08 + glass, 1.0);
            }
            ENDCG
        }
    }
}
