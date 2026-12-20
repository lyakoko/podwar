Shader "Podwar/StageSkin"
{
    Properties { _Stage ("Stage intensity", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="HDRenderPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/SpaceTransforms.hlsl"
            float _Stage;
            struct Varyings
            {
                float4 position:SV_POSITION;
                float3 normal:TEXCOORD0;
                float3 world:TEXCOORD1;
                float3 color:COLOR;
                float4 rest:TEXCOORD2;
            };
            Varyings vert(float4 vertex:POSITION, float3 normal:NORMAL, float4 color:COLOR,float4 rest:TEXCOORD0)
            {
                Varyings o;
                o.world=TransformObjectToWorld(vertex.xyz);
                o.position=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(normal);
                o.color=color.rgb;
                o.rest=rest;
                return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                float3 n=normalize(i.normal);
                float3 view=normalize(GetCameraRelativePositionWS(_WorldSpaceCameraPos)-i.world);
                float3 key=normalize(float3(-.6,.68,-.88));
                float3 fill=normalize(float3(.84,.24,-.5));
                float3 rim=normalize(float3(.7,.75,.9));
                float diffuse=saturate(dot(n,key)*.68+.32);
                float3 light=.085+diffuse*float3(.88,.77,.71)+saturate(dot(n,fill))*float3(.27,.31,.4);
                light+=_Stage*(saturate(n.x)*float3(.86,.21,.08)+saturate(-n.x)*float3(.03,.52,.96));
                float3 p=i.rest.xyz;
                float id=i.rest.w;
                float3 h=normalize(key+view);
                float nh=saturate(dot(n,h));
                float nv=saturate(abs(dot(n,view)));
                float grazing=pow(1-nv,3);
                float3 albedo=i.color;
                float3 sheen=0;
                float fiber=sin(p.y*3900+p.x*300)*cos(p.x*4100+p.z*1700);
                float grain=frac(sin(dot(floor(p*1600),float3(14.1,78.2,45.1)))*4156.67)-.5;
                if(id>.5 && id<1.5)
                {
                    float warm=pow(saturate(dot(view,-key+n*.4)),3);
                    light=light*.87+float3(.12,.063,.045)+warm*float3(.16,.045,.02);
                    albedo*=1+.038*grain;
                    sheen=.024*pow(nh,18)+.017*pow(nh,96);
                }
                else if(id>1.5 && id<2.5)
                {
                    float band=pow(saturate(1-abs(n.y-h.y)*.87),7);
                    light=.15+.61*light;
                    sheen=albedo*(band*.18+grazing*.17);
                }
                else if(id>2.5 && id<4.5)
                {
                    float3 refl=reflect(-view,n);
                    float bar=pow(saturate(1-abs(refl.y-.33)*3),10);
                    sheen=float3(.82,.88,1)*(.46*bar+.7*pow(nh,140)+.24*grazing);
                }
                else if(id>4.5)
                {
                    float creases=sin(95*p.y+9*sin(25*p.x)+12*p.z);
                    albedo*=.97+.1*creases+.065*grain;
                    sheen=(.046+.012*grain)*pow(nh,22)+.04*pow(nh,85)+.055*grazing;
                }
                else
                {
                    albedo*=.85+.053*fiber+.054*grain;
                    sheen=.009*pow(nh,8)+.026*grazing;
                }
                return half4((albedo*light+sheen+grazing*saturate(dot(n,rim))*float3(.12,.17,.22))*lerp(1.46,1,saturate(_Stage)),1);
            }
            ENDHLSL
        }
    }
}
