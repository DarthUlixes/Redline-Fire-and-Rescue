Shader "Hidden/Redline/MenuGaussianBlur"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _BlurSize ("Blur Size", Float) = 1.0
    }

    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex;
    float4 _MainTex_TexelSize;
    float _BlurSize;

    struct appdata
    {
        float4 vertex : POSITION;
        float2 uv : TEXCOORD0;
    };

    struct v2f
    {
        float4 pos : SV_POSITION;
        float2 uv : TEXCOORD0;
    };

    v2f vert(appdata v)
    {
        v2f o;
        o.pos = UnityObjectToClipPos(v.vertex);
        o.uv = v.uv;
        return o;
    }

    // 9-tap Gaussian weights (approx σ≈2): 0.05 0.09 0.12 0.15 0.16 0.15 0.12 0.09 0.05
    fixed4 Blur1D(float2 uv, float2 dir)
    {
        float2 step = dir * _MainTex_TexelSize.xy * _BlurSize;
        fixed4 c = tex2D(_MainTex, uv) * 0.16;
        c += tex2D(_MainTex, uv + step * 1.0) * 0.15;
        c += tex2D(_MainTex, uv - step * 1.0) * 0.15;
        c += tex2D(_MainTex, uv + step * 2.0) * 0.12;
        c += tex2D(_MainTex, uv - step * 2.0) * 0.12;
        c += tex2D(_MainTex, uv + step * 3.0) * 0.09;
        c += tex2D(_MainTex, uv - step * 3.0) * 0.09;
        c += tex2D(_MainTex, uv + step * 4.0) * 0.05;
        c += tex2D(_MainTex, uv - step * 4.0) * 0.05;
        return c;
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        // Pass 0 — horizontal
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragH
            fixed4 fragH(v2f i) : SV_Target
            {
                return Blur1D(i.uv, float2(1, 0));
            }
            ENDCG
        }

        // Pass 1 — vertical
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragV
            fixed4 fragV(v2f i) : SV_Target
            {
                return Blur1D(i.uv, float2(0, 1));
            }
            ENDCG
        }
    }

    FallBack Off
}
