Shader "TacoTorto/BubbleGlass"
{
    Properties
    {
        _TintColor ("Tint", Color) = (0.45, 0.85, 1.0, 1)
        _Alpha ("Body Alpha", Range(0, 1)) = 0.28
        _BackAlpha ("Back Face Alpha", Range(0, 1)) = 0.12
        _RimColor ("Rim Color", Color) = (0.85, 1.0, 1.0, 1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 2.4
        _RimStrength ("Rim Strength", Range(0, 3)) = 1.0
        _SpecStrength ("Specular Strength", Range(0, 3)) = 1.1
        _Gloss ("Gloss", Range(8, 256)) = 96
        _Irid ("Iridescence", Range(0, 1)) = 0.35
        _MinGlow ("Minimum Self Glow", Range(0, 1)) = 0.35
        _GlowColor ("Glow (additive, a = min alpha)", Color) = (0, 0, 0, 0)
        _StencilRef ("Stencil Ref (um valor por personagem)", Float) = 41
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        // Faces da frente: tom azul/ciano, brilho de borda (fresnel), reflexo da luz principal e leve iridescência.
        Pass
        {
            Name "BubbleFront"
            Tags { "LightMode" = "UniversalForward" }
            Stencil { Ref [_StencilRef] Comp NotEqual Pass Replace }
            Cull Back
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fragFront
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TintColor;
                half _Alpha;
                half _BackAlpha;
                half4 _RimColor;
                half _RimPower;
                half _RimStrength;
                half _SpecStrength;
                half _Gloss;
                half _Irid;
                half _MinGlow;
                half4 _GlowColor;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 positionWS : TEXCOORD1; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                return o;
            }

            half4 fragFront(Varyings i) : SV_Target
            {
                half3 N = normalize(i.normalWS);
                half3 V = normalize(GetCameraPositionWS() - i.positionWS);
                half ndv = saturate(dot(N, V));
                half fres = pow(saturate(1.0h - ndv), _RimPower);

                Light mainLight = GetMainLight();
                half3 L = mainLight.direction;
                half3 H = normalize(L + V);
                half spec = pow(saturate(dot(N, H)), _Gloss) * _SpecStrength;
                half diffuse = saturate(dot(N, L)) * 0.5h + 0.5h;
                half3 ambient = SampleSH(N);

                half3 irid = 0.5h + 0.5h * cos(6.2831h * (fres * 1.1h + half3(0.0h, 0.33h, 0.67h) + i.positionWS.y * 0.6h));

                half3 col = _TintColor.rgb * (_MinGlow + diffuse * mainLight.color.rgb * 0.35h + ambient * 0.5h);
                col = lerp(col, irid, saturate(_Irid * fres * 1.4h));
                col += _RimColor.rgb * fres * _RimStrength;
                col += mainLight.color.rgb * spec;
                col += _GlowColor.rgb;

                half a = _Alpha + fres * _RimStrength * 0.55h + spec * 0.6h;
                a = max(a, _GlowColor.a);
                a = clamp(a, 0.0h, 0.92h);
                return half4(col, a);
            }
            ENDHLSL
        }

        // Sombra (usada também quando o corpo está em "somente sombra" na primeira pessoa).
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TintColor;
                half _Alpha;
                half _BackAlpha;
                half4 _RimColor;
                half _RimPower;
                half _RimStrength;
                half _SpecStrength;
                half _Gloss;
                half _Irid;
                half _MinGlow;
                half4 _GlowColor;
            CBUFFER_END

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings vertShadow(Attributes i)
            {
                Varyings o;
                float3 positionWS = TransformObjectToWorld(i.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(i.normalOS);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirectionWS = _LightDirection;
            #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                o.positionCS = positionCS;
                return o;
            }

            half4 fragShadow(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
    FallBack Off
}
