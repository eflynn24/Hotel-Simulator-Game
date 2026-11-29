Shader "Hidden/Desert Lantern/Roadside Grade"
{
    Properties { _MainTex ("Scene", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment grade
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex, _CameraDepthNormalsTexture;
            float4 _MainTex_TexelSize, _CameraDepthNormalsTexture_TexelSize;
            float4 _ViewScale;
            half _OcclusionSamples;

            float3 viewPosition(float2 uv, float depth)
            {
                return float3((uv * 2 - 1) * _ViewScale.xy * depth, -depth);
            }

            void sampleSurface(float2 uv, out float depth, out float3 normal)
            {
                DecodeDepthNormal(tex2D(_CameraDepthNormalsTexture, uv), depth, normal);
                depth *= _ProjectionParams.z;
            }

            half contactShade(float2 uv)
            {
                float depth;
                float3 normal;
                sampleSurface(uv, depth, normal);
                if (depth < .09 || depth > 21) return 1;
                float3 anchor = viewPosition(uv, depth);
                float radius = min(.037, .29 / max(depth, 1.9));
                float2 footprint = min(radius * float2(_ViewScale.z,1), float2(.033,.043));
                half occlusion = 0;
                [unroll] for (int index = 0; index < 8; index++)
                {
                    if (index >= _OcclusionSamples) break;
                    float theta = index * (_OcclusionSamples > 5 ? .785398 : 1.570796);
                    float2 offset = float2(cos(theta),sin(theta)) * footprint * (index % 2 ? .73 : 1);
                    float sampleDepth;
                    float3 unused;
                    float2 nearby = saturate(uv + offset);
                    sampleSurface(nearby, sampleDepth, unused);
                    float3 separation = viewPosition(nearby, sampleDepth) - anchor;
                    float distance = length(separation);
                    half hemisphere = saturate((dot(normal,separation / max(.001,distance)) - .12) * 1.85);
                    half weight = (1-smoothstep(.24,.89,distance)) * smoothstep(.003,.030,depth - sampleDepth);
                    occlusion += hemisphere * weight;
                }
                return 1 - (occlusion / max(1,_OcclusionSamples)) * .64;
            }

            fixed4 grade(v2f_img input) : SV_Target
            {
                half3 color = tex2D(_MainTex, input.uv).rgb;
                half luma = dot(color, half3(.2126, .7152, .0722));
                half3 balanced = lerp(luma.xxx, color, 1.035) * half3(1.025, 1.009, .981);
                float2 depthUV = input.uv;
                #if UNITY_UV_STARTS_AT_TOP
                if (_MainTex_TexelSize.y < 0) depthUV.y = 1 - depthUV.y;
                #endif
                half contact = _OcclusionSamples > 0 ? contactShade(depthUV) : 1;
                half2 offset = (input.uv - .5) * 2;
                half edge = smoothstep(.45, 1.72, dot(offset, offset));
                return fixed4(saturate(balanced * contact * (1 - .063 * edge)), 1);
            }
            ENDCG
        }
    }
}
