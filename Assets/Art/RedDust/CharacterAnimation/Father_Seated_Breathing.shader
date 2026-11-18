Shader "RedDust/SeatedFather"
{
    Properties
    {
        [PerRendererData] _MainTex ("Room Sprite", 2D) = "white" {}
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


            float Band(float y, float top, float bottom)
            {
                return smoothstep(top, top + 3, y) * (1.0 - smoothstep(bottom - 3, bottom, y));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // The underlying room renderer is static. This overlay copies only three
                // sub-pixel bands inside the painted shirt, neck, and newspaper.
                const float2 roomSize = float2(1672.0, 941.0);
                float2 p = float2(input.uv.x, 1.0 - input.uv.y) * roomSize;
                float left = smoothstep(770, 790, p.x);
                float right = 1.0 - smoothstep(860, 880, p.x);
                float top = 366.0 + abs(p.x - 822.0) * .43;
                float bottom = 405.0 - abs(p.x - 822.0) * .21;
                float shirt = left * right * Band(p.y, top, bottom);
                float neck = smoothstep(808, 813, p.x) * (1 - smoothstep(828, 834, p.x))
                    * Band(p.y, 370, 387);
                float paper = smoothstep(763, 778, p.x) * (1 - smoothstep(866, 883, p.x))
                    * Band(p.y, 420, 453);
                float lift = max(shirt * 1.25, max(neck * .25, paper * .18));
                clip(lift - .001);
                float cycle = .5 - .5 * cos(_Time.y * 1.7);
                float2 sourceUV = input.uv - float2(0, lift * cycle / roomSize.y);
                return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, sourceUV) * input.color;
            }
            ENDHLSL
        }
    }
}
