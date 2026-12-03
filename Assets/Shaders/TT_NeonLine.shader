Shader "TacoTorto/NeonLine"
{
    Properties
    {
        [HDR] _Color ("Cor", Color) = (1, 0.04, 0.06, 1)
        _Intensity ("Intensidade", Float) = 1.8
        _Core ("Largura do núcleo", Range(0.02, 1)) = 0.22
        _Halo ("Brilho do halo", Range(0, 1)) = 0.6
        _Fade ("Fade", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Neon"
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
                float _Intensity;
                float _Core;
                float _Halo;
                float _Fade;
            CBUFFER_END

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
                float e = abs(i.uv.y * 2.0 - 1.0);                 // 0 no eixo da linha, 1 na borda
                float core = 1.0 - smoothstep(_Core * 0.6, _Core, e);
                float halo = pow(saturate(1.0 - e), 2.2) * _Halo;
                float a = saturate(core + halo);
                float3 rgb = _Color.rgb * _Intensity * (0.55 + 0.9 * core);
                rgb = lerp(rgb, rgb + float3(0.25, 0.0, 0.0), core); // miolo mais intenso, sempre vermelho (sem estourar para branco)
                return half4(rgb * i.color.rgb, a * i.color.a * _Color.a * _Fade);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
