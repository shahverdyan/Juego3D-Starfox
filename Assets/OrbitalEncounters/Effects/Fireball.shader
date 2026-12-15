Shader "Brecha/Fireball"
{
    // Opaque low-poly fire: every face cools from white-hot to smoke at its own pace, drifts out and drops off.
    Properties
    {
        [HDR] _Hot("Hot", Color) = (4,2.2,.8,1)
        [HDR] _Fire("Fire", Color) = (2,.3,.03,1)
        _Smoke("Smoke", Color) = (.05,.03,.045,1)
        _Scatter("Scatter", Range(0,1)) = .25
        _Age("Age", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Hot, _Fire, _Smoke;
                float _Scatter, _Age;
            CBUFFER_END
            struct V { float4 pos:SV_POSITION; float3 normal:TEXCOORD0; float3 world:TEXCOORD1; nointerpolation float roll:TEXCOORD2; };
            V Vert(float4 p:POSITION, float3 n:NORMAL, float2 uv:TEXCOORD0)
            {
                V o;
                o.roll = uv.x;
                o.world = TransformObjectToWorld(p.xyz + n * uv.x * _Scatter * _Age);
                o.pos = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(n);
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                clip(1.45 * (1 - _Age) - .5 * i.roll - .01);
                float facing = abs(dot(normalize(i.normal), normalize(_WorldSpaceCameraPos - i.world)));
                float heat = 1.15 - 1.45 * _Age - .4 * i.roll + .25 * facing;
                half3 c = lerp(_Smoke.rgb, _Fire.rgb, smoothstep(.05,.45,heat));
                return half4(lerp(c, _Hot.rgb, smoothstep(.6,1.1,heat)), 1);
            }
            ENDHLSL
        }
    }
}
