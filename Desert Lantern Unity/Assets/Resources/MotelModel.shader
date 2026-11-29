Shader "Desert Lantern/Weathered Surface"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _EmissionColor ("Emission", Color) = (0,0,0,0)
        _Wear ("Wear", Range(0,1)) = .35
        _Grain ("Grain size", Float) = 5
        _Smoothness ("Smoothness", Range(0,1)) = .18
        _Metallic ("Metallic", Range(0,1)) = 0
        _GrainStretch ("Vertical grain scale", Range(.1,1)) = 1
        _StuccoWear ("Exposed stucco undercoat", Range(0,1)) = 0
        _RoofCourses ("Asphalt shingle courses", Range(0,1)) = 0
        _DetailMap ("Photographic detail (RGB) and roughness (A)", 2D) = "gray" {}
        _DetailScale ("Detail repeats per metre", Float) = .5
        _DetailStrength ("Detail strength", Range(0,1)) = 0
        _Terracotta ("Reception terracotta", Range(0,1)) = 0
        _LobbyContact ("Reception contact darkening", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        fixed4 _Color;
        fixed4 _EmissionColor;
        half _Wear;
        half _Grain;
        half _Smoothness;
        half _Metallic;
        half _GrainStretch;
        half _StuccoWear;
        half _RoofCourses;
        sampler2D _DetailMap;
        half _DetailScale;
        half _DetailStrength;
        half _Terracotta;
        half _LobbyContact;
        struct Input { float3 worldPos; float3 worldNormal; INTERNAL_DATA };
        float hash(float3 p) { return frac(sin(dot(p, float3(127.1, 311.7, 74.7))) * 43758.5453); }
        float noise(float3 p)
        {
            float3 i = floor(p);
            float3 f = frac(p);
            f = f*f*(3-2*f);
            float x = lerp(lerp(hash(i),hash(i+float3(1,0,0)),f.x),
                           lerp(hash(i+float3(0,1,0)),hash(i+float3(1,1,0)),f.x),f.y);
            float y = lerp(lerp(hash(i+float3(0,0,1)),hash(i+float3(1,0,1)),f.x),
                           lerp(hash(i+float3(0,1,1)),hash(i+float3(1,1,1)),f.x),f.y);
            return lerp(x,y,f.z);
        }
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float3 p = IN.worldPos * _Grain;
            p.y *= _GrainStretch;
            float patches = noise(p * .12);
            float grain = noise(p);
            float micro = noise(p * 5.5);
            float weather = .57 * patches + .31 * grain + .12 * micro;
            half3 albedo = _Color.rgb * lerp(1, .68 + weather * .48, _Wear);
            half smoothness = _Smoothness + (grain - .5) * .24 * _Wear;
            if (_DetailStrength > 0.0)
            {
                float3 worldNormal = normalize(WorldNormalVector(IN, float3(0, 0, 1)));
                float3 normal = abs(worldNormal);
                float2 uv = IN.worldPos.xy;
                if (normal.y > max(normal.x, normal.z))
                    uv = IN.worldPos.xz;
                else if (normal.x > normal.z)
                    uv = IN.worldPos.zy;

                fixed4 detail = tex2D(_DetailMap, uv * _DetailScale);
                albedo *= lerp(1.0, .36 + detail.r * 1.23, _DetailStrength);
                smoothness = lerp(smoothness, 1.0 - detail.a, _DetailStrength * .65);

                // Derive a surface gradient from the photographed detail in world units.
                float3 dx = ddx(IN.worldPos);
                float3 dy = ddy(IN.worldPos);
                float3 acrossX = cross(dy, worldNormal);
                float3 acrossY = cross(worldNormal, dx);
                float determinant = dot(dx, acrossX);
                float3 gradient = sign(determinant) * (ddx(detail.r) * acrossX + ddy(detail.r) * acrossY)
                    / max(abs(determinant), .000001);
                float3 tangent = normalize(WorldNormalVector(IN, float3(1, 0, 0)));
                float3 bitangent = normalize(WorldNormalVector(IN, float3(0, 1, 0)));
                float2 relief = clamp(float2(dot(gradient, tangent), dot(gradient, bitangent)) * .011 * _DetailStrength,
                    -.33, .33);
                o.Normal = normalize(float3(-relief, 1));
            }
            if (_StuccoWear > 0)
            {
                float3 wall = IN.worldPos * float3(1.6, 2.7, 1.6);
                half baseWear = 1 - smoothstep(.15,.85, frac((IN.worldPos.y + .045) / 3.08) * 3.08);
                half eroded = smoothstep(.61,.70, noise(wall) * .72 + grain * .20 + baseWear * .23);
                half exposed = smoothstep(.73,.80, noise(wall) * .72 + grain * .20 + baseWear * .23);
                albedo *= lerp(1, .76 + micro * .17, eroded * _StuccoWear);
                albedo = lerp(albedo, albedo * half3(.79,.68,.55), exposed * _StuccoWear);
            }
            if (_RoofCourses > 0)
            {
                float2 course = IN.worldPos.xz * float2(3.1, 5.8) + IN.worldPos.y * float2(.77, .94);
                course.x += fmod(floor(course.y), 2) * .5;
                float2 seam = frac(course);
                half edge = max(1 - smoothstep(.018, .082, seam.y), (1 - smoothstep(.00, .046, seam.x)) * .55);
                albedo *= lerp(.83, 1.14, hash(float3(floor(course), 7.0))) * (1 - edge * .20);
            }
            if (_Terracotta > 0)
            {
                float2 uv = IN.worldPos.xz * 3.1;
                float2 tile = frac(uv);
                float2 cell = floor(uv);
                float2 edge = min(tile, 1.0 - tile);
                half grout = 1.0 - smoothstep(.009, .028, min(edge.x, edge.y));
                half diagonal = lerp(tile.x, 1.0 - tile.x, fmod(abs(cell.x + cell.y), 2.0));
                half split = smoothstep(-.016, .016, tile.y - diagonal);
                half variation = hash(float3(cell, 14.0));
                half3 clay = lerp(half3(.51,.225,.136), half3(.67,.39,.188), split);
                albedo = lerp(clay * (.78 + .29 * variation + .12 * weather), half3(.37,.268,.206), grout);
                smoothness = lerp(.30 + variation * .13, .12, grout);
            }
            half contact = 1;
            if (_LobbyContact > 0)
            {
                float2 side = min(IN.worldPos.xz - float2(-11.88, 4.18), float2(-7.43, 9.43) - IN.worldPos.xz);
                float border = min(max(.001, side.x), max(.001, side.y));
                float height = min(IN.worldPos.y, 2.92 - IN.worldPos.y);
                float nearWall = exp(-border * 10);
                float nearTrim = exp(-max(0, height) * 10);
                float horizontal = 1 - smoothstep(.015, .18, abs(IN.worldPos.y)) +
                    1 - smoothstep(.015, .18, abs(IN.worldPos.y - 2.89));
                contact = 1 - _LobbyContact * (.16 * nearWall * horizontal + .19 * nearTrim * (1-horizontal));
                albedo *= lerp(1, contact, .51);
            }
            o.Occlusion = contact;
            o.Albedo = albedo;
            o.Emission = _EmissionColor.rgb;
            o.Metallic = _Metallic;
            o.Smoothness = saturate(smoothness);
            o.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
