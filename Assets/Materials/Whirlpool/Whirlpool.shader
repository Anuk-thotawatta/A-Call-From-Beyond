Shader "Custom/Whirlpool"
{
    Properties
    {
        _DeepColor  ("Center Color", Color) = (0.01, 0.03, 0.05, 1)
        _WaterColor ("Edge Color",   Color) = (0.05, 0.25, 0.30, 1)
        _FoamColor  ("Foam Color",   Color) = (0.85, 0.95, 1.0, 1)
        [IntRange] _Arms ("Spiral Arms", Range(1, 8)) = 4
        _Tightness  ("Tightness", Range(0, 15)) = 6
        _Speed      ("Spin Speed", Range(-2, 2)) = 0.3
        _NoiseScale ("Foam Noise Scale", Range(1, 20)) = 8
        _FoamAmount ("Foam Amount", Range(0, 2)) = 1
        _EdgeFade   ("Edge Fade Start", Range(0, 0.99)) = 0.6
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+10" }

        Pass
        {
            Name "Unlit"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor;
                half4 _WaterColor;
                half4 _FoamColor;
                float _Arms;
                float _Tightness;
                float _Speed;
                float _NoiseScale;
                float _FoamAmount;
                float _EdgeFade;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings   { float4 positionCS : SV_POSITION; float2 p : TEXCOORD0; float ny : TEXCOORD1; };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.p = IN.positionOS.xz;      // cylinder radius is 0.5, so this is already -0.5..0.5
                OUT.ny = IN.normalOS.y;
                return OUT;
            }

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float vnoise(float2 p)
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

            half4 frag(Varyings IN) : SV_Target
            {
                clip(IN.ny - 0.5);                            // throw away the side wall and bottom cap
                float2 p = IN.p;
                float r = length(p) * 2.0;                    // 0 at center, 1 at disc edge
                float a = atan2(p.y, p.x) / 6.2831853;        // -0.5 .. 0.5
                float t = _Time.y * _Speed;

                // Spiral stripes (integer arm count keeps the seam invisible)
                float s = frac(a * _Arms + r * _Tightness - t);
                float band = pow(1.0 - s, 3.0);               // sharp edge, soft tail

                // Noise sampled in a twisted frame so streaks follow the spiral
                float rot = r * _Tightness * 0.5 - t * 6.2831853 / max(_Arms, 1.0);
                float sn, cs;
                sincos(rot, sn, cs);
                float2 rp = float2(p.x * cs - p.y * sn, p.x * sn + p.y * cs);
                float n = vnoise(rp * _NoiseScale);

                float foam = saturate(band * (0.3 + n * 1.2)) * _FoamAmount;
                foam *= smoothstep(0.05, 0.3, r);             // no foam in the very center

                half3 baseCol = lerp(_DeepColor.rgb, _WaterColor.rgb, smoothstep(0.0, 0.8, r));
                half3 col = lerp(baseCol, _FoamColor.rgb, saturate(foam));

                float alpha = 1.0 - smoothstep(_EdgeFade, 1.0, r);   // fades into the ocean
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}