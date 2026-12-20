Shader "Podwar/Audience"
{
    Properties { _Rhythm ("Concert",Vector)=(0,0,0,0) }
    SubShader
    {
        Tags { "Queue"="Transparent-100" "RenderType"="Opaque" "RenderPipeline"="HDRenderPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma target 4.5
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/SpaceTransforms.hlsl"
            float4 _Rhythm, _Warm, _Cold;
            struct Attributes
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 color : COLOR;
                float2 joints:TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 position:SV_POSITION;
                float3 normal:TEXCOORD0;
                float3 world:TEXCOORD1;
                float3 rest:TEXCOORD2;
                float4 color:COLOR;
            };
            Varyings vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 origin=GetAbsolutePositionWS(TransformObjectToWorld(float3(0,0,0)));
                float seed=frac(dot(origin.xz,float2(8.745,5.343)));
                float activity=.18+.35*seed+_Rhythm.y*.6+_Rhythm.w*.28;
                float phase=6.283185*(_Rhythm.x+seed*.32);
                float3 p=input.vertex.xyz;
                float3 n=input.normal;
                float arm=input.joints.x;
                float look=input.joints.y;
                float swing=(.15*sin(phase*.5+seed*21)+.085*sin(phase+arm))*activity*abs(arm);
                float nod=.09*look*sin(phase+.4)*activity;
                float2 pivot=lerp(float2(1.379,0),float2(1.525,.025),look);
                float c=cos(swing+nod),s=sin(swing+nod);
                float2x2 rx=float2x2(c,-s,s,c);
                p.yz=mul(rx,p.yz-pivot)+pivot;
                n.yz=mul(rx,n.yz);
                float yaw=(.21*look+.055)*sin(phase*.126+seed*21)*smoothstep(.82,1.43,p.y);
                float2x2 ry=float2x2(cos(yaw),-sin(yaw),sin(yaw),cos(yaw));
                p.xz=mul(ry,p.xz);
                n.xz=mul(ry,n.xz);
                float weight=smoothstep(.15,1.8,p.y);
                p.x+=sin(phase*(.21+seed*.07)+seed*30)*activity*.108*weight;
                p.z+=cos(phase*.5+seed*22)*activity*.067*weight;
                p.y+=weight*activity*(sin(phase)*.046+.036*_Rhythm.z);
                p.y+=max(0,sin(phase))*max(0,seed-.42)*_Rhythm.y*.28;
                Varyings o;
                o.world=TransformObjectToWorld(p);
                o.position=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(n);
                o.rest=input.vertex.xyz;
                o.color=float4(pow(abs(input.color.rgb),2.2)*(.76+seed*.44),input.color.a);
                return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                float3 n=normalize(i.normal);
                float3 view=normalize(GetCameraRelativePositionWS(_WorldSpaceCameraPos)-i.world);
                float edge=pow(1-saturate(abs(dot(n,view))),3);
                float intensity=.68+.45*_Rhythm.z;
                float cold=saturate(dot(n,normalize(float3(-.72,.5,.5))));
                float warm=saturate(dot(n,normalize(float3(.82,.34,.51))));
                float3 key=_Cold.rgb*cold+_Warm.rgb*warm;
                float3 illumination=.057+.096*saturate(n.y)+key*intensity*.37;
                float face=smoothstep(1.47,1.62,i.rest.y)*smoothstep(.035,.12,i.rest.z);
                float fill=saturate(dot(n,normalize(float3(-.25,.65,.76))));
                illumination+=float3(1,.83,.76)*(.11+.27*face)*fill;
                float weave=sin(i.rest.y*1970)*sin(i.rest.x*2380+i.rest.z*1670);
                illumination*=1+.044*weave;
                float ao=1-.31*exp(-abs(i.rest.y-1.48)*26)-.12*exp(-abs(i.rest.y-.86)*28);
                float3 color=i.color.rgb*illumination*ao+edge*key*(.115+.28*_Rhythm.z)+key*.009;
                if(i.color.a<.5) color=i.color.rgb*1.8;
                return half4(color,1);
            }
            ENDHLSL
        }
    }
}
