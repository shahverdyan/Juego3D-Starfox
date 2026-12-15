Shader "OrbitalWorld/Alloy"
{
    Properties { [HDR] _EmissionColor("Hit flash", Color) = (0,0,0,0) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _EmissionColor;
            CBUFFER_END
            float3 _OrbitalPilot;
            float4 _OrbitalGallery;
            struct V { float4 pos:SV_POSITION; half4 color:COLOR; float3 world:TEXCOORD0; half chase:TEXCOORD1; };
            V Vert(float4 p:POSITION,float3 n:NORMAL,float4 color:COLOR,float2 uv:TEXCOORD0)
            {
                V o;
                o.world = TransformObjectToWorld(p.xyz);
                o.pos = TransformWorldToHClip(o.world);
                float3 N = TransformObjectToWorldNormal(n);
                float sun = saturate(dot(N, normalize(float3(-.6,.76,-.28))));
                float3 key = float3(.15,.206,.36) + float3(1,.907,.74)*sun;
                key += float3(.13,.25,.5)*saturate(N.x)*saturate(.6+N.y);
                half3 paint = SRGBToLinear(color.rgb);
                o.chase = uv.x;
                o.color = half4(paint * lerp(key, float3(1.7,1.65,1.5), uv.y) + _EmissionColor.rgb, uv.y);
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                float distance = length(i.world - _WorldSpaceCameraPos);
                // Fade the silhouette before the next 120-unit preload, including against open sky.
                if (distance > 89)
                {
                    float grain = frac(52.982 * frac(dot(floor(i.pos.xy),float2(.06711,.00584))));
                    clip(smoothstep(89,114,distance) < grain ? 1 : -1);
                }
                float haze = smoothstep(5,112,distance);
                half3 fog = lerp(half3(.021,.055,.135),half3(.077,.19,.36),saturate(i.world.y*.028+.51));
                // Blue bounce light falls away below the docks. Preserve the luminous strips.
                float3 w = i.world;
                float3 color = i.color.rgb;
                // Selected lamps follow a wave down the rail. UV.x is zero on the original dock.
                float phase = frac((w.z - 16 * _Time.y) / 30);
                float crest = 1 - smoothstep(.025,.24,abs(phase - .5));
                color *= lerp(1, .16 + 1.15 * crest, i.chase);
                float tunnel = _OrbitalGallery.w * smoothstep(-6,4,min(w.z-_OrbitalGallery.x, _OrbitalGallery.y-w.z));
                float span = abs(frac((w.z-_OrbitalGallery.x)/max(1,_OrbitalGallery.z)+.5)-.5);
                float lamps = exp(-span*8)*tunnel;
                float3 tint = lerp(float3(1,1,1),float3(.12,.22,.46),tunnel);
                tint += float3(.15,.55,1.15)*lamps;
                tint *= .34+.66*smoothstep(-13,2,w.y);
                color *= lerp(tint,1,i.color.a);
                if (w.y < -3.4 && abs(w.x)<6.6)
                {
                    float edge = exp(-abs(abs(w.x)-5.6)*1.32);
                    color += float3(.005,.135,.27)*edge;
                    color += float3(.004,.045,.089)*lamps;
                    float2 delta = (w.xz - _OrbitalPilot.xz - float2(.3,3.8+_OrbitalPilot.y*.58)) * float2(1.08,1.76);
                    color *= 1-.68*smoothstep(0,.63,1-dot(delta,delta));
                }
                return half4(lerp(color,fog,haze*.94),1);
            }
            ENDHLSL
        }
    }
}
