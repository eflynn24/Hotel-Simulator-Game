Shader "Desert Lantern/Lobby Room Finish"
{
    Properties
    {
        _MainTex ("Base color", 2D) = "white" {}
        _NormalTex ("Normal", 2D) = "bump" {}
        _SurfaceTex ("Ambient occlusion, roughness, metallic", 2D) = "white" {}
        _Tint ("Pigment", Color) = (1,1,1,1)
        _Scale ("Tiles per metre", Vector) = (1,1,0,0)
        _NormalStrength ("Normal strength", Range(0,2)) = 0.55
        _Grain ("Panel seam strength", Range(0,1)) = 0
        _Contact ("Boundary contact", Range(0,1)) = .7
        _Variation ("Pigment variation", Range(0,1)) = .5
        _Saturation ("Saturation", Range(0,1)) = .8
        _Textile ("Woven accent stripes", Float) = 0
        _ContactBounds ("Contact bounds XZ", Vector) = (-11.87,4.18,-7.43,9.43)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0
        sampler2D _MainTex, _NormalTex, _SurfaceTex;
        half4 _Tint;
        float4 _Scale, _ContactBounds;
        half _NormalStrength, _Grain, _Contact, _Variation, _Saturation, _Textile;
        struct Input { float3 worldPos; float3 worldNormal; INTERNAL_DATA };

        void surf(Input input, inout SurfaceOutputStandard output)
        {
            float3 n = normalize(WorldNormalVector(input,float3(0,0,1)));
            float3 axis = abs(n);
            float3 u = float3(1,0,0), v = float3(0,1,0);
            if (axis.y > max(axis.x, axis.z)) v = float3(0,0,-1);
            else if (axis.x > axis.z) u = float3(0,0,1);
            float2 projected = float2(dot(input.worldPos,u),dot(input.worldPos,v));
            float2 uv = projected * _Scale.xy;
            half3 ink = tex2D(_MainTex,uv).rgb;
            half gray = dot(ink,half3(.299,.587,.114));
            ink = lerp(gray.xxx,ink,_Saturation);
            half3 material = tex2D(_SurfaceTex,uv).rgb;
            half3 relief = tex2D(_NormalTex,uv).rgb * 2 - 1;
            float3 normal = normalize(n * max(.3,relief.z) + (u*relief.x + v*relief.y)*_NormalStrength);
            float3 tangent = normalize(WorldNormalVector(input,float3(1,0,0)));
            float3 bitangent = normalize(WorldNormalVector(input,float3(0,1,0)));
            output.Normal = normalize(float3(dot(normal,tangent),dot(normal,bitangent),dot(normal,n)));
            float2 wall = min(input.worldPos.xz-_ContactBounds.xy,_ContactBounds.zw-input.worldPos.xz);
            half border = exp(-max(0,min(wall.x,wall.y))*13);
            half margin = exp(-max(0,min(input.worldPos.y,2.91-input.worldPos.y))*11);
            half contact = 1 - _Contact * lerp(margin*.20,border*.19,axis.y);
            half seam = smoothstep(.009,.045,min(frac(projected.x*8),1-frac(projected.x*8)));
            half plank = frac(sin(floor(projected.x*8)*74.83)*1251.59);
            half oak = lerp(.63,1,seam)*lerp(.79,1.13,plank);
            output.Albedo = lerp(half3(.62,.62,.62),ink,_Variation) * _Tint.rgb * lerp(1,oak,_Grain) * contact;
            if (_Textile > .5)
            {
                float stripe = abs(frac(input.worldPos.x * .77 + .25) - .50);
                half band = 1 - smoothstep(.16, .17, stripe);
                half piping = 1 - smoothstep(.015,.026,abs(stripe-.215));
                half pinstripe = 1 - smoothstep(.006,.014,abs(stripe-.27));
                half brokenWeft = .83 + ink.r * .32;
                output.Albedo = lerp(output.Albedo, half3(.62,.38,.22) * brokenWeft, band*.74);
                output.Albedo = lerp(output.Albedo, half3(.76,.64,.45) * brokenWeft, max(piping,pinstripe)*.75);
            }
            output.Emission = output.Albedo * .085;
            output.Occlusion = lerp(.30,1,material.r) * contact;
            output.Smoothness = 1 - material.g;
            output.Metallic = material.b * .2;
            output.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
