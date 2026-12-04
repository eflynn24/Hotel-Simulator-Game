Shader "Desert Lantern/Desert Terrain"
{
    Properties
    {
        _Ground ("Dry ground photograph", 2D) = "white" {}
        _Rock ("Sandstone photograph", 2D) = "white" {}
        _Gravel ("Road shoulder gravel", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Lambert noforwardadd
        #pragma target 3.0
        sampler2D _Ground, _Rock, _Gravel;
        struct Input { float3 worldPos; float3 worldNormal; };

        void surf(Input input, inout SurfaceOutput output)
        {
            float3 world = input.worldPos;
            half slope = smoothstep(.07, .55, 1 - input.worldNormal.y);
            half distant = smoothstep(22, 78, length(world.xz));
            half3 ground = tex2D(_Ground, world.xz * .32).rgb;
            half3 broad = tex2D(_Ground, world.xz * .022).rgb;
            half shoulder = (1 - smoothstep(.45, 5.4, abs(world.z + 17) - 2.4)) * (1 - distant);
            half3 gravel = tex2D(_Gravel, world.xz * .47).rgb;
            ground = lerp(ground * (.77 + broad.r * .34), gravel * half3(.72,.64,.54), shoulder*.82);
            float axis = abs(input.worldNormal.x) > abs(input.worldNormal.z) ? world.z : world.x;
            half3 rock = tex2D(_Rock, float2(axis * .088, world.y * .12)).rgb;
            half3 sediment = lerp(half3(.51,.44,.42), half3(.83,.68,.55), broad.r);
            half3 foothill = lerp(ground * half3(.92,.86,.81), ground * half3(.62,.58,.57), distant * .66);
            output.Albedo = lerp(foothill, rock * sediment, slope * smoothstep(.7, 4.5, world.y));
            output.Emission = output.Albedo * .055;
            output.Alpha = 1;
        }
        ENDCG
    }
    FallBack "Diffuse"
}
