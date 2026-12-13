Shader "Brecha/OrbitalDawn"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Varyings
            {
                float4 position : SV_POSITION;
                float4 screen : TEXCOORD0;
            };

            Varyings Vert(float4 position : POSITION)
            {
                Varyings output;
                output.position = TransformObjectToHClip(position.xyz);
                output.screen = ComputeScreenPos(output.position);
                return output;
            }

            float Hash(float2 p)
            {
                float3 h = frac(p.xyx * float3(0.1031, 0.1030, 0.0973));
                h += dot(h, h.yzx + 33.33);
                return frac((h.x + h.y) * h.z);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 u = smoothstep(0, 1, frac(p));
                return lerp(lerp(Hash(i), Hash(i + float2(1,0)), u.x),
                            lerp(Hash(i + float2(0,1)), Hash(i + 1), u.x), u.y);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.screen.xy / input.screen.w;
                float2 p = (uv - 0.5) * _ScreenParams.xy / min(_ScreenParams.y, _ScreenParams.x * 0.5625);
                float2 stars = p * 96;
                float seed = Hash(floor(stars));
                float2 center = 0.2 + 0.6 * float2(Hash(floor(stars) + 1), Hash(floor(stars) - 1));
                float glow = saturate(1 - length(frac(stars) - center) * 5);
                float3 sky = float3(0.002, 0.005, 0.019) + float3(0.014, 0.038, 0.085)
                    * Noise(p * 4) * saturate(1 - abs(p.y - p.x * 0.5));
                sky += glow * glow * step(0.85, seed) * seed * float3(0.65, 0.82, 1.0);

                // Cobalt's limb and slowly drifting cloud belts.
                float2 q = p - float2(0.92, -0.84);
                float radius = 1.02;
                float h = length(q) - radius;
                float daylight = saturate(dot(normalize(q), float2(-0.85, 0.53)));
                float3 light = float3(0.09, 0.57, 1.15) * daylight;
                sky += light * (0.32 * exp(-abs(h) * 15) + 1.15 * exp(-abs(h) * 155));
                if (h < 0)
                {
                    float depth = sqrt(saturate(1 - dot(q, q) / (radius * radius)));
                    float2 surface = float2(q.x + _Time.y * 0.002, q.y - q.x * 0.26 + depth * 0.19);
                    float bands = Noise(surface * float2(12, 45)) + 0.42 * Noise(surface * 96)
                        + 0.16 * Noise(surface * 240);
                    float lit = exp(h * 6.5) * daylight;
                    sky = float3(0.003, 0.008, 0.021) + float3(0.025, 0.18, 0.52) * lit * bands
                        + light * (0.5 * exp(h * 32) + 1.25 * exp(h * 125));
                }
                sky *= 0.21 + 0.79 * smoothstep(-0.58, 0.24, p.x);
                return half4(sky, 1);
            }
            ENDHLSL
        }
    }
}
