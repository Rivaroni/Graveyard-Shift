Shader "Custom/UIFadedEdgesShader"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _FadeAmount ("Fade Amount", Range(0,1)) = 0.5
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" }
        LOD 100

        CGPROGRAM
        #pragma surface surf Lambert alpha:fade

        sampler2D _MainTex;
        float _FadeAmount;

        struct Input
        {
            float2 uv_MainTex;
            float4 color : COLOR; // This will get the vertex color including the alpha
        };

        void surf (Input IN, inout SurfaceOutput o)
        {
            half4 c = tex2D(_MainTex, IN.uv_MainTex);
            float alpha = 1.0 - smoothstep(0.0, _FadeAmount, length(IN.uv_MainTex - 0.5));
            o.Albedo = c.rgb;
            o.Alpha = c.a * alpha * IN.color.a; // Multiply with vertex alpha
        }
        ENDCG
    }
    FallBack "Diffuse"
}
