Shader "OrbitalWorld/Starlight"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" "RenderType"="Transparent" "DisableBatching"="True" }
        Pass
        {
            Cull Off ZWrite Off ZTest LEqual
            Blend One One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _OrbitalFlight;
            struct V { float4 position:SV_POSITION; float3 stroke:TEXCOORD0; half3 color:COLOR; };

            // Seeds describe two volumes of stationary points along the rail. Recycle behind
            // the camera, out of sight. A point at half the depth expands twice as fast.
            V Vert(float3 seed:POSITION, float2 corner:TEXCOORD0, float2 size:TEXCOORD1)
            {
                V o;
                float close=size.y;
                float3 volume=lerp(float3(116,84,78),float3(41,28,24),close);
                float phase=frac(seed.z-_WorldSpaceCameraPos.z/volume.z);
                float depth=phase*volume.z;
                float3 world=float3(seed.xy*volume.xy,_WorldSpaceCameraPos.z+max(depth,1.5));
                float4 head=TransformWorldToHClip(world);
                float4 tail=TransformWorldToHClip(world+float3(0,0,.12+.065*close));
                float2 speed=(head.xy/max(head.w,.01)-tail.xy/max(tail.w,.01))*_ScaledScreenParams.xy*.5;
                float pixels=length(speed);
                float2 dir=pixels<.001 ? float2(1,0) : speed/max(pixels,.001);
                float2 side=float2(-dir.y,dir.x);
                float resol=_ScaledScreenParams.y/720;
                float radius=max(.85,resol*(.78+size.x*.85+close*.3));
                float streak=min(28*resol,pixels*(.65+.54*close+_OrbitalFlight.y));
                float2 local=float2(corner.x*(radius+.5*streak)-.5*streak,corner.y*radius);
                head.xy+=(dir*local.x+side*local.y)*(2/_ScaledScreenParams.xy)*head.w;
                o.position=head;
                o.stroke=float3(local,streak)/radius;
                float opacity=smoothstep(1.6,4,depth)*(1-smoothstep(.70,1,phase));
                opacity*=lerp(.18,.84,size.x*size.x)*_OrbitalFlight.x;
                o.color=lerp(half3(.51,.76,1),half3(.77,.94,1),close)*opacity;
                return o;
            }

            half4 Frag(V i):SV_Target
            {
                float2 d=i.stroke.xy;
                float trail=saturate(-d.x/max(.01,i.stroke.z));
                d.x+=trail*i.stroke.z;
                float core=saturate(1-dot(d,d));
                return half4(i.color*core*core*(1-.91*trail),0);
            }
            ENDHLSL
        }
    }
}
