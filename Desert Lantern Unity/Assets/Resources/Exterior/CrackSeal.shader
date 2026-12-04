Shader "Desert Lantern/Crack Seal"
{
    Properties { _RoadTex ("Aggregate", 2D) = "gray" {} }
    SubShader
    {
        Tags { "Queue"="Transparent-12" "RenderType"="Transparent" }
        ZWrite Off Offset -1, -1 Cull Off
        CGPROGRAM
        #pragma surface surf Lambert alpha:fade noforwardadd
        #pragma target 3.0
        sampler2D _RoadTex;
        struct Input { float2 uv_RoadTex; float3 worldPos; };

        void surf(Input input, inout SurfaceOutput output)
        {
            float2 uv = input.uv_RoadTex;
            half noise = tex2D(_RoadTex, input.worldPos.xz * .77).r;
            half center = .50 + sin(uv.y*25.0)*.108 + sin(uv.y*83.0)*.063;
            half width = .050 + .080 * noise;
            half seam = 1 - smoothstep(width*.38, width+.022, abs(uv.x-center));
            half fade = smoothstep(.00,.10,uv.y)*smoothstep(.00,.10,1-uv.y);
            output.Albedo = half3(.077,.064,.055) * (.74 + noise*.45);
            output.Alpha = seam * fade * .52;
        }
        ENDCG
    }
}
