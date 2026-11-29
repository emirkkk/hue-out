Shader "HueOut/FxChunk"
{
    Properties
    {
        _Ambient ("Ambient", Range(0, 1)) = 0.62
        _Wrap ("Light Wrap", Range(0, 1)) = 0.5
        _SideShade ("Side Shade", Range(0, 1)) = 0.58
        _SpecStrength ("Specular", Range(0, 2)) = 0.45
        _Gloss ("Gloss", Range(1, 256)) = 40
        _Saturation ("Saturation", Range(0, 2)) = 1.1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            half _Ambient;
            half _Wrap;
            half _SideShade;
            half _SpecStrength;
            half _Gloss;
            half _Saturation;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                half4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldNormal : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                half4 color : COLOR;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.color = v.color;
#ifndef UNITY_COLORSPACE_GAMMA
                o.color.rgb = GammaToLinearSpace(o.color.rgb);
#endif
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half3 n = normalize(i.worldNormal);
                half3 l = normalize(_WorldSpaceLightPos0.xyz);
                half3 v = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);

                half3 albedo = i.color.rgb;
                half luminance = dot(albedo, half3(0.2126h, 0.7152h, 0.0722h));
                albedo = max(0.0h, lerp(luminance.xxx, albedo, _Saturation));

                half wrapped = saturate((dot(n, l) + _Wrap) / (1.0h + _Wrap));
                half3 light = _Ambient + (1.0h - _Ambient) * wrapped * _LightColor0.rgb;
                half side = lerp(_SideShade, 1.0h, saturate(n.y));
                half spec = pow(saturate(dot(n, normalize(l + v))), _Gloss) * _SpecStrength;

                return half4(albedo * light * side + spec * _LightColor0.rgb, 1.0h);
            }
            ENDCG
        }
    }

    Fallback "VertexLit"
}
