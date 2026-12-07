Shader "Desert Lantern/Motel Sky"
{
    Properties
    {
        _DaySky ("Daytime sky photograph", 2D) = "white" {}
        _EveningSky ("Evening sky photograph", 2D) = "white" {}
        _Daylight ("Daylight", Range(0,1)) = 1
        _Horizon ("Horizon", Color) = (.66,.75,.82,1)
        _GoldenHour ("Golden hour", Range(0,1)) = 0
        _Overcast ("Overcast", Range(0,1)) = 0
        _SunDirection ("Sun direction", Vector) = (0,1,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _DaySky, _EveningSky;
            half _Daylight, _GoldenHour, _Overcast;
            half4 _Horizon;
            float4 _SunDirection;
            struct Interpolator { float4 position : SV_POSITION; float3 ray : TEXCOORD0; };

            Interpolator vert(appdata_base input)
            {
                Interpolator output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.ray = input.vertex.xyz;
                return output;
            }

            fixed4 frag(Interpolator input) : SV_Target
            {
                float3 ray = normalize(input.ray);
                const float inversePi = .318309886;
                float2 uv = float2(atan2(ray.z, ray.x) * (.5 * inversePi) + .77,
                    asin(ray.y) * inversePi + .5);
                half3 photograph = tex2D(_DaySky, uv).rgb;
                half height = saturate(ray.y);
                half horizonGlow = 1 - smoothstep(.01, .33, height);
                half3 evening = tex2D(_EveningSky, uv + float2(.29,0)).rgb;
                half3 clouds = lerp(photograph, evening * half3(1.04,.95,1.06), _GoldenHour * .89);
                half3 day = lerp(clouds, _Horizon.rgb, horizonGlow * .77);
                half cloudLuma = dot(clouds, half3(.2126,.7152,.0722));
                half3 overcast = lerp(_Horizon.rgb, half3(.53,.59,.63), height) * (.88 + .22 * cloudLuma);
                day = lerp(day, overcast, _Overcast);
                half3 deepBlue = lerp(_Horizon.rgb, half3(.014,.026,.069), saturate(sqrt(height) * 1.65));
                float2 grid = uv * float2(770,386);
                float2 cell = floor(grid);
                float stars = frac(dot(frac(cell * float2(.1471,.1157)),float2(17.831,9.744)));
                float sparkle = step(.995,stars) * (1 - smoothstep(.07,.29,length(frac(grid)-.5)));
                deepBlue += sparkle * smoothstep(.03,.25,height) * half3(.37,.43,.54);
                half solarHalo = pow(saturate(dot(ray, _SunDirection.xyz)), 24);
                day += solarHalo * _GoldenHour * half3(.21,.095,.04);
                return fixed4(lerp(deepBlue, day, max(_Daylight, _GoldenHour * .58)), 1);
            }
            ENDCG
        }
    }
}
