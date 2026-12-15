Shader "TacoTorto/AimLine"
{
    // Linha de mira: fio claro e fino sobre o feltro, com contorno escuro muito leve (contraste no azul).
    // uv.x vem em metros (LineTextureMode.Tile); uv.y atravessa a fita.
    Properties
    {
        _Color ("Cor", Color) = (0.97, 0.95, 0.88, 1)
        _Core ("Largura do fio", Range(0.1, 0.9)) = 0.42
        _Dash ("Periodo do tracejado (m, 0 = continuo)", Float) = 0
        _Flow ("Pulso que corre pela linha", Range(0, 1)) = 0
        _Fade ("Fade", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Core;
                float _Dash;
                float _Flow;
                float _Fade;
            CBUFFER_END
            float _TT_AimOpacity;   // ajuste do jogador (Configurações)

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.uv = i.uv;
                o.color = i.color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float e = abs(i.uv.y * 2.0 - 1.0);
                float aa = max(fwidth(e), 0.001);
                float core = 1.0 - smoothstep(_Core - aa, _Core + aa, e);
                float edge = (1.0 - smoothstep(_Core, 1.0, e)) * (1.0 - core);    // sombra ao redor do fio

                float dash = 1.0;
                if (_Dash > 0.0)
                {
                    float p = abs(frac(i.uv.x / _Dash) - 0.5) * 2.0;
                    float w = max(fwidth(i.uv.x / _Dash) * 2.0, 0.001);
                    dash = 1.0 - smoothstep(0.55 - w, 0.55 + w, p);
                }
                float pulse = pow(saturate(1.0 - abs(frac(i.uv.x * 1.6 - _Time.y * 0.45) - 0.5) * 4.0), 2.0) * _Flow;

                float3 rgb = lerp(float3(0.0, 0.01, 0.02), _Color.rgb * (1.0 + 0.35 * pulse), core);
                float a = core * (0.88 + 0.12 * pulse) + edge * 0.28;
                return half4(rgb * lerp(float3(1, 1, 1), i.color.rgb, core), a * dash * i.color.a * _Color.a * _Fade * _TT_AimOpacity);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
