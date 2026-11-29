Shader "HueOut/FxAdditive"
{
    Properties
    {
        _Intensity ("Intensity", Range(0, 4)) = 1.4
        _Softness ("Softness", Range(0.5, 4)) = 1.8
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            half _Intensity;
            half _Softness;

            struct appdata
            {
                float4 vertex : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
#ifndef UNITY_COLORSPACE_GAMMA
                o.color.rgb = GammaToLinearSpace(o.color.rgb);
#endif
                o.uv = v.uv * 2.0 - 1.0;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half falloff = pow(saturate(1.0h - length(i.uv)), _Softness);
                return half4(i.color.rgb * _Intensity, i.color.a * falloff);
            }
            ENDCG
        }
    }
}
