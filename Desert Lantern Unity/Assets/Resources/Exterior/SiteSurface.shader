Shader "Desert Lantern/Exterior Surface"
{
    Properties
    {
        _MainTex ("Base color", 2D) = "white" {}
        _NormalTex ("Normal", 2D) = "bump" {}
        _SurfaceTex ("Occlusion, roughness, metallic", 2D) = "white" {}
        _Tint ("Pigment", Color) = (1,1,1,1)
        _Scale ("Tiles per metre", Vector) = (1,1,0,0)
        _NormalStrength ("Normal strength", Range(0,1)) = .55
        _LotLighting ("Parking surface", Float) = 0
        _Night ("Night", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard noforwardadd
        #pragma target 3.0
        sampler2D _MainTex, _NormalTex, _SurfaceTex;
        half4 _Tint;
        float4 _Scale;
        half _NormalStrength, _LotLighting, _Night;
        struct Input { float3 worldPos; float3 worldNormal; INTERNAL_DATA };

        void surf(Input input, inout SurfaceOutputStandard output)
        {
            float3 n = WorldNormalVector(input,float3(0,0,1));
            float3 axis = abs(n);
            float3 u = float3(1,0,0), v = float3(0,1,0);
            if (axis.y > max(axis.x,axis.z)) v = float3(0,0,-1);
            else if (axis.x > axis.z) u = float3(0,0,1);
            float2 uv = float2(dot(input.worldPos,u),dot(input.worldPos,v)) * _Scale.xy;
            half3 relief = tex2D(_NormalTex,uv).rgb * 2 - 1;
            float3 tangent = WorldNormalVector(input,float3(1,0,0));
            float3 bitangent = WorldNormalVector(input,float3(0,1,0));
            float3 gradient = u * relief.x + v * relief.y;
            output.Normal = normalize(float3(dot(gradient,tangent) * _NormalStrength,
                dot(gradient,bitangent) * _NormalStrength, max(.5,relief.z)));
            half3 material = tex2D(_SurfaceTex,uv).rgb;
            half3 diffuse = tex2D(_MainTex,uv).rgb;
            output.Albedo = lerp(dot(diffuse,half3(.299,.587,.114)).xxx,diffuse,.84) * _Tint.rgb;
            output.Occlusion = .25 + .75*material.r;
            output.Smoothness = 1-material.g;
            output.Metallic = material.b * .2;
            output.Alpha = 1;

            // Wide ground meshes share the two overhead light pools in the base pass.
            float2 a = (input.worldPos.xz - float2(-12.15,-2.47)) * float2(.17,.16);
            float2 b = (input.worldPos.xz - float2(13.10,-2.47)) * float2(.17,.16);
            half wash = max(0,1-min(dot(a,a),dot(b,b)));
            output.Emission = output.Albedo * (.045 + wash * wash * _Night * _LotLighting * half3(.66,.40,.19) * saturate(n.y));
        }
        ENDCG
    }
    FallBack "Diffuse"
}
