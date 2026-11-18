Shader "RedDust/MarketCanopies"
{
    Properties
    {
        [PerRendererData] _MainTex ("Market Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "CanUseSpriteAtlas"="False" }
        ZWrite Off
        Cull Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            Tags { "LightMode"="Universal2D" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END

            struct Attributes
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.position = TransformObjectToHClip(input.position.xyz);
                output.uv = input.uv;
                output.color = input.color * _Color;
                return output;
            }


            float roof(float2 p, float2 a, float2 b, float2 c)
            {
                float e1 = (b.x-a.x)*(p.y-a.y)-(b.y-a.y)*(p.x-a.x);
                float e2 = (c.x-b.x)*(p.y-b.y)-(c.y-b.y)*(p.x-b.x);
                float e3 = (a.x-c.x)*(p.y-c.y)-(a.y-c.y)*(p.x-c.x);
                return step(0, min(e1, min(e2, e3)));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = float2(input.uv.x, 1.0 - input.uv.y) * float2(1000, 562.5);
                float canopies =
                      roof(p, float2(0,365), float2(113,315), float2(126,402))
                    + roof(p, float2(0,365), float2(126,402), float2(0,416))
                    + roof(p, float2(113,315), float2(196,333), float2(126,402))
                    + roof(p, float2(126,402), float2(196,333), float2(347,373))
                    + roof(p, float2(196,333), float2(286,312), float2(347,373))
                    + roof(p, float2(773,365), float2(788,345), float2(838,325))
                    + roof(p, float2(773,365), float2(838,325), float2(855,379))
                    + roof(p, float2(855,379), float2(838,325), float2(893,343))
                    + roof(p, float2(855,379), float2(893,343), float2(907,371));
                clip(canopies - .5);
                return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * input.color;
            }
            ENDHLSL
        }
    }
}
