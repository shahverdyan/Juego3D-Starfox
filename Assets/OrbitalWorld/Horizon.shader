Shader "OrbitalWorld/Horizon"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Pass
        {
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct V { float4 pos:SV_POSITION; float3 direction:TEXCOORD0; };
            V Vert(float4 p:POSITION)
            {
                V o;
                o.pos=TransformObjectToHClip(p.xyz);
                o.direction=p.xyz;
                return o;
            }
            float hash(float2 p)
            {
                float3 s=frac(p.xyx * float3(.1031,.103,.0973));
                s+=dot(s,s.yzx+33.33);
                return frac((s.x+s.y)*s.z);
            }
            float noise(float2 p)
            {
                float2 b=floor(p), f=smoothstep(0,1,frac(p));
                return lerp(lerp(hash(b),hash(b+float2(1,0)),f.x),
                    lerp(hash(b+float2(0,1)),hash(b+1),f.x),f.y);
            }
            float4 _OrbitalFlight;
            float stars(float2 v,float scale)
            {
                float2 cell=v*scale;
                float2 id=floor(cell);
                float a=hash(id);
                float2 d=frac(cell)-.15-.7*float2(hash(id+39),hash(id-51));
                return step(.84,a)*exp(-dot(d,d)*235)*(.66+.34*sin(182*a+_Time.y*2));
            }
            half4 Frag(V i):SV_Target
            {
                float3 d=normalize(i.direction);
                float2 p=d.xy/max(.3,d.z);
                float t=_Time.y;
                float progress=_OrbitalFlight.z;
                float2 v=p+float2(.002*t+.07*progress,.0007*t);
                float n=noise(v*5.2)+noise(v*12.1)*.52+noise(v*31)*.17;
                float haze=exp(-abs(p.y+.32*p.x-.21+.12*n)*6);
                float3 sky=float3(.002,.006,.026)+float3(.076,.03,.146)*n*n*haze;
                sky+=float3(.032,.128,.26)*exp(-abs(p.y+.205)*4.3);
                sky+=float3(.67,.84,1)*(stars(p,36)*1.55+stars(p,84));
                // A blue gas giant with sheared cloud belts and a sunlit atmospheric rim.
                float2 center=lerp(float2(-.73,-.345),float2(-.94,-.49),progress);
                float2 q=(p-center)/lerp(.566,.841,progress);
                float r=length(q);
                float rim=abs(r-1);
                float light=saturate(dot(q,float2(.8,.58))+.065);
                if (r<1)
                {
                    float depth=sqrt(1-r*r);
                    float2 u=float2(q.x+t*.013,q.y-.28*q.x+.33*depth);
                    u.y+=noise(u*float2(6,14))*.055+noise(u*34)*.014;
                    float clouds=noise(u*float2(7,53))*.56+noise(u*float2(17,140))*.26+noise(u*342)*.18;
                    float3 sea=lerp(float3(.003,.051,.23),float3(.45,.86,1),smoothstep(.35,.91,clouds));
                    sky=float3(.003,.011,.045)+sea*light*light*(.21+.79*exp(-rim*4));
                }
                sky+=float3(.089,.49,1.32)*light*(exp(-rim*23)*.58+exp(-rim*158)*1.38);
                sky+=float3(.65,.97,1)*light*exp(-rim*362);
                // Orbital tracks of the outer ring seen almost edge-on.
                float track=abs(q.y-.49*q.x-.028*q.x*q.x+.23);
                float ring=smoothstep(.87,1.14,r);
                sky+=ring*float3(.59,.51,.42)*(.55*exp(-abs(track-.04)*110)+.39*exp(-track*28)+.24*exp(-abs(track-.105)*380));
                return half4(sky,1);
            }
            ENDHLSL
        }
    }
}
