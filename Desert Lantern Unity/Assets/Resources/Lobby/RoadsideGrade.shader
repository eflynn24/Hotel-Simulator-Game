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
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            fixed4 grade(v2f_img input) : SV_Target
            {
                half3 color = tex2D(_MainTex, input.uv).rgb;
                half luma = dot(color, half3(.2126, .7152, .0722));
                half3 balanced = lerp(luma.xxx, color, 1.035);
                balanced = balanced * half3(1.025, 1.009, .981);
                half2 offset = (input.uv - .5) * 2;
                half edge = smoothstep(.45, 1.72, dot(offset, offset));
                return fixed4(saturate(balanced * (1 - .073 * edge)), 1);
            }
            ENDCG
        }
    }
}
