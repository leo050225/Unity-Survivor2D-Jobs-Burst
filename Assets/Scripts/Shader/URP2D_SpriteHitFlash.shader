Shader "Custom/URP2D_SpriteHitFlash"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _FlashColor ("Flash Color", Color) = (1, 1, 1, 1)
        _FlashAmount ("Flash Amount", Range(0, 1)) = 0

        // 補回 SpriteRenderer 內建屬性，讓 flipX / flipY 與染色正常生效
        [HideInInspector] [PerRendererData] _RendererColor ("RendererColor", Color) = (1, 1, 1, 1)
        [HideInInspector] [PerRendererData] _Flip ("Flip", Vector) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "CanUseSpriteAtlas" = "True"
        }

        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

        Pass
        {
            Name "Sprite Unlit"
            Tags { "LightMode" = "Universal2D" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float3 positionOS : POSITION;
                float4 color      : COLOR;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4  color      : COLOR;
                float2 uv         : TEXCOORD0;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _FlashColor;
                half  _FlashAmount;
            CBUFFER_END

            // 由 SpriteRenderer 每個物件獨立傳入
            half4 _RendererColor;
            half4 _Flip;

            Varyings vert(Attributes IN)
            {
                Varyings OUT;

                // 套用 SpriteRenderer.flipX / flipY
                float3 posOS = IN.positionOS;
                posOS.xy *= _Flip.xy;

                OUT.positionCS = TransformObjectToHClip(posOS);
                OUT.uv = IN.uv;
                OUT.color = IN.color * _Color * _RendererColor;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 texColor = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv) * IN.color;
                // 依據 _FlashAmount 將貼圖顏色線性插值為目標顏色，同時保留原始透明度
                texColor.rgb = lerp(texColor.rgb, _FlashColor.rgb, _FlashAmount);
                return texColor;
            }
            ENDHLSL
        }
    }
}