Shader "Custom/ShadowDisplayed"
{
    Properties
    {
        _RevealMask ("Reveal Mask", 2D) = "black" {}
        _ShadowColor ("Shadow Color", Color) = (0, 0, 0, 0.8)
        
        _PlayerUV ("Player UV", Vector) = (0.5, 0.5, 0, 0)
        _NearRadius ("Near Radius", Float) = 5
        _NearShadowAlpha ("Near Shadow Alpha", Range(0, 1)) = 0.25
        _MapSize ("Map Size", Vector) = (40, 20, 0, 0)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM

            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_RevealMask);
            SAMPLER(sampler_RevealMask);

            CBUFFER_START(UnityPerMaterial)
                float4 _RevealMask_ST;
                float4 _ShadowColor;
                float4 _PlayerUV;
                float _NearRadius;
                float _NearShadowAlpha;
                float4 _MapSize;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;

                output.positionHCS =
                    TransformObjectToHClip(
                        input.positionOS.xyz);

                output.uv = TRANSFORM_TEX(
                    input.uv,
                    _RevealMask);

                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                 // 지나간 길을 저장한 마스크를 읽습니다.
    float mask = SAMPLE_TEXTURE2D(
        _RevealMask,
        sampler_RevealMask,
        input.uv
    ).r;

    // 현재 픽셀과 플레이어 사이의 UV 거리입니다.
    float2 uvDifference =
        input.uv - _PlayerUV.xy;

    // UV 거리를 실제 월드 거리로 바꿉니다.
    float2 worldDifference =
        uvDifference * _MapSize.xy;

    float distanceToPlayer =
        length(worldDifference);

    // 플레이어와 아주 가까운 범위까지는 그림자를 연하게 유지합니다.
    float fadeStart =
        _NearRadius * 0.5;

    // 가까우면 0, 멀어지면 1이 됩니다.
    float distanceFade = smoothstep(
        fadeStart,
        _NearRadius,
        distanceToPlayer
    );

    // 가까운 곳은 Near Shadow Alpha,
    // 먼 곳은 1의 값을 사용합니다.
    float playerShadowMultiplier = lerp(
        _NearShadowAlpha,
        1.0,
        distanceFade
    );

    // 기존 Reveal Mask와 플레이어 주변 밝기를 함께 적용합니다.
    float shadowAlpha =
        _ShadowColor.a
        * (1.0 - mask)
        * playerShadowMultiplier;

    return half4(
        _ShadowColor.rgb,
        shadowAlpha
    );
            }

            ENDHLSL
        }
    }
}