Shader "HueOut/Candy"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _Ambient ("Ambient", Range(0, 1)) = 0.62
        _Wrap ("Light Wrap", Range(0, 1)) = 0.5
        _SideShade ("Side Shade", Range(0, 1)) = 0.7
        _ShadowStrength ("Shadow Strength", Range(0, 1)) = 0.35
        _SpecStrength ("Specular", Range(0, 2)) = 0.6
        _Gloss ("Gloss", Range(1, 256)) = 40
        _RimStrength ("Rim", Range(0, 1)) = 0.4
        _RimPower ("Rim Power", Range(0.5, 8)) = 2.5
        _Saturation ("Saturation", Range(0, 2)) = 1.1
        _CapShade ("Cut Cap Shade", Range(0, 1)) = 0.72
        _ClipPlane ("Clip Plane", Vector) = (0, 0, 0, 1)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            Cull [_Cull]

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fwdbase
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            half4 _Color;
            half _Ambient;
            half _Wrap;
            half _SideShade;
            half _ShadowStrength;
            half _SpecStrength;
            half _Gloss;
            half _RimStrength;
            half _RimPower;
            half _Saturation;
            half _CapShade;
            float4 _ClipPlane;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldNormal : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                SHADOW_COORDS(2)
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                TRANSFER_SHADOW(o);
                return o;
            }

            half4 frag(v2f i, fixed facing : VFACE) : SV_Target
            {
                clip(_ClipPlane.w - dot(i.worldPos, _ClipPlane.xyz));

                half3 albedo = _Color.rgb;
                half luminance = dot(albedo, half3(0.2126h, 0.7152h, 0.0722h));
                albedo = max(0.0h, lerp(luminance.xxx, albedo, _Saturation));

                if (facing < 0)
                {
                    return half4(albedo * _CapShade, 1.0h);
                }

                half3 n = normalize(i.worldNormal);
                half3 l = normalize(_WorldSpaceLightPos0.xyz);
                half3 v = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);

                half shadow = lerp(1.0h, SHADOW_ATTENUATION(i), _ShadowStrength);
                half wrapped = saturate((dot(n, l) + _Wrap) / (1.0h + _Wrap));
                half3 light = _Ambient + (1.0h - _Ambient) * wrapped * shadow * _LightColor0.rgb;
                half side = lerp(_SideShade, 1.0h, saturate(n.y));

                half3 h = normalize(l + v);
                half spec = pow(saturate(dot(n, h)), _Gloss) * _SpecStrength * shadow;
                half rim = pow(1.0h - saturate(dot(n, v)), _RimPower) * _RimStrength * saturate(n.y + 0.35h);

                half3 color = albedo * light * side + (spec + rim) * _LightColor0.rgb;
                return half4(color, 1.0h);
            }
            ENDCG
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            Cull [_Cull]

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"

            float4 _ClipPlane;

            struct v2f
            {
                V2F_SHADOW_CASTER;
                float3 worldPos : TEXCOORD1;
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                clip(_ClipPlane.w - dot(i.worldPos, _ClipPlane.xyz));
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }

    Fallback "VertexLit"
}
