Shader "Desert Lantern/Budget Hotel Brick"
{
    Properties
    {
        _Color ("Brick tone", Color) = (.72,.66,.58,1)
        _Mortar ("Mortar", Color) = (.59,.55,.51,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 180
        CGPROGRAM
        #pragma surface Surf Standard fullforwardshadows
        #pragma target 3.0

        fixed4 _Color, _Mortar;
        struct Input { float3 worldPos; float3 worldNormal; };

        float Pattern(float2 p)
        {
            return frac(sin(dot(p, float2(13.17, 78.23))) * 14378.54);
        }

        void Surf(Input IN, inout SurfaceOutputStandard o)
        {
            float2 wall = float2(abs(IN.worldNormal.x) > abs(IN.worldNormal.z) ? IN.worldPos.z : IN.worldPos.x, IN.worldPos.y);
            float2 brick = wall / float2(.224, .071);
            float row = floor(brick.y);
            brick.x += frac(row * .5);
            float2 cell = frac(brick);
            float2 edge = min(cell, 1.0 - cell);
            float joint = min(edge.x * .224, edge.y * .071);
            float blend = max(fwidth(joint), .0012);
            float solid = smoothstep(.0035 - blend, .005 + blend, joint);
            float shade = .82 + .34 * Pattern(floor(brick));
            float grit = .96 + .08 * Pattern(floor(wall * 145.0));
            o.Albedo = lerp(_Mortar.rgb, _Color.rgb * shade * grit, solid);
            o.Smoothness = .17;
            o.Occlusion = lerp(.81, 1, solid);
        }
        ENDCG
    }
    FallBack "Diffuse"
}
