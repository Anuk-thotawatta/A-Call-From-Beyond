Shader "Hidden/InsanityFullscreen"
{
    Properties
    {
        _Intensity ("Effect Intensity", Range(0, 2)) = 0
        _CAOffset ("Chromatic Offset", Range(0, 0.05)) = 0.015
        _NoiseScale ("Noise Scale", Range(1, 200)) = 45.0
        _NoiseSpeed ("Noise Speed", Range(0, 20)) = 6.0
        _NoiseStrength ("Noise Distortion", Range(0, 0.05)) = 0.01
        _GrainAmount ("Film Grain Amount", Range(0, 1)) = 0.25
        _WobbleSpeed ("Drunk Sway Speed", Range(0, 10)) = 2.5
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off Blend Off

        Pass
        {
            Name "InsanityFullscreen"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Intensity;
                float _CAOffset;
                float _NoiseScale;
                float _NoiseSpeed;
                float _NoiseStrength;
                float _GrainAmount;
                float _WobbleSpeed;
            CBUFFER_END

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float valueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1, 0));
                float c = hash21(i + float2(0, 1));
                float d = hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            half4 SceneColor(float2 uv)
            {
                return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);
                float2 uv = IN.texcoord;

                // Zero sanity damage = untouched image
                if (_Intensity <= 0.0001) return SceneColor(uv);

                float aspect = _ScreenParams.x / _ScreenParams.y;
                float t = _Time.y * _NoiseSpeed;

                float2 nUV = uv * float2(aspect, 1.0);
                float nWarp  = valueNoise(nUV * _NoiseScale + float2(t, -t * 0.7)) * 2.0 - 1.0;
                float nGrain = hash21(nUV * (_NoiseScale * 4.0) + floor(_Time.y * 24.0)) * 2.0 - 1.0;

                float2 centered = uv * 2.0 - 1.0;
                float radialDist = length(centered);
                float2 dir = radialDist > 0.0001 ? normalize(centered) : float2(0, 0);

                float sway = sin(_Time.y * _WobbleSpeed + centered.y * 3.0) * 0.005 * _Intensity;
                float2 warpUV = uv
                    + dir * (nWarp * _NoiseStrength * _Intensity)
                    + float2(sway, nWarp * _NoiseStrength * 0.5 * _Intensity);

                float ca = _CAOffset * _Intensity * (0.35 + radialDist * 0.85);

                half3 col;
                col.r = SceneColor(saturate(warpUV + dir * ca)).r;
                col.g = SceneColor(saturate(warpUV)).g;
                col.b = SceneColor(saturate(warpUV - dir * ca)).b;

                col += nGrain * _GrainAmount * 0.25 * _Intensity;

                return half4(saturate(col), 1);
            }
            ENDHLSL
        }
    }
}