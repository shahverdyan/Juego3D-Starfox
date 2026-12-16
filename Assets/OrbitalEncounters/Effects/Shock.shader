Shader "Brecha/Shock"
{
    // Additive see-through light: strong at the rim, faint in the middle, so it never hides a threat behind it.
    Properties
    {
        [HDR] _Color("Light", Color) = (1,1,1,1)
        _Rim("Rim power (0 = solid, negative = bright centre)", Range(-6,6)) = 2
        _Fill("Fill", Range(0,1)) = .08
        _Age("Age", Range(0,1)) = 0
        [Toggle] _Gather("Brightens with age", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Rim, _Fill, _Age, _Gather;
            CBUFFER_END
            struct V { float4 pos:SV_POSITION; float3 normal:TEXCOORD0; float3 world:TEXCOORD1; nointerpolation float roll:TEXCOORD2; };
            V Vert(float4 p:POSITION, float3 n:NORMAL, float2 uv:TEXCOORD0)
            {
                V o;
                o.roll = uv.x;
                o.world = TransformObjectToWorld(p.xyz);
                o.pos = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(n);
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                float facing = abs(dot(normalize(i.normal), normalize(_WorldSpaceCameraPos - i.world)));
                float rim = pow(max(_Rim > 0 ? 1 - facing : facing, .001), abs(_Rim));
                float fade = _Gather > .5 ? _Age : pow(saturate(1 - _Age), 1.4);
                return half4(_Color.rgb * (rim + _Fill) * fade * (.75 + .5 * i.roll), 1);
            }
            ENDHLSL
        }
    }
}
