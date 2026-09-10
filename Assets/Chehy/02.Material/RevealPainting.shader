Shader "Hidden/RevealPainting"
{
    Properties
    {
        _MainTex ("Previous Mask", 2D) = "black" {}
        _BrushUV ("Brush UV", Vector) = (0.5, 0.5, 0, 0)
        _BrushRadius ("Brush Radius", Float) = 2
        _BrushSoftness ("Brush Softness", Float) = 0.5
        _MapSize ("Map Size", Vector) = (40, 20, 0, 0)
    }

    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM

            #pragma vertex vert_img
            #pragma fragment frag

            #include "UnityCG.cginc"

            sampler2D _MainTex;

            float4 _BrushUV;
            float _BrushRadius;
            float _BrushSoftness;
            float4 _MapSize;

            fixed4 frag(v2f_img input) : SV_Target
            {
                // 이전 프레임까지 누적된 마스크입니다.
                float oldMask =
                    tex2D(_MainTex, input.uv).r;

                // UV 좌표 차이를 월드 거리로 변환합니다.
                float2 worldOffset =
                    (input.uv - _BrushUV.xy) *
                    _MapSize.xy;

                float distanceFromBrush =
                    length(worldOffset);

                float innerRadius = max(
                    0,
                    _BrushRadius - _BrushSoftness);

                // 중심은 1, 바깥은 0인 부드러운 원입니다.
                float brush = 1.0 - smoothstep(
                    innerRadius,
                    _BrushRadius,
                    distanceFromBrush);

                // 기존 마스크와 새 원 중 더 밝은 값을 저장합니다.
                // 따라서 지나간 경로가 다시 검게 돌아가지 않습니다.
                float newMask = max(
                    oldMask,
                    brush);

                return fixed4(
                    newMask,
                    newMask,
                    newMask,
                    1);
            }

            ENDCG
        }
    }
}