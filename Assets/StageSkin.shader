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
            };
            Varyings vert(float4 vertex:POSITION, float3 normal:NORMAL, float4 color:COLOR)
            {
                Varyings o;
                o.world=TransformObjectToWorld(vertex.xyz);
                o.position=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(normal);
                o.color=color.rgb;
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
                float gloss=1-smoothstep(.02,.24,i.color.r);
                float spec=pow(saturate(dot(normalize(key+view),n)),32)*(.05+.13*gloss);
                float fresnel=pow(1-saturate(abs(dot(n,view))),3);
                float edge=saturate(dot(n,rim))*fresnel;
                float3 strip=pow(saturate(dot(n,normalize(view+rim))),54)*float3(.24,.62,.94);
                float thread=sin(i.world.y*2100)*sin(i.world.x*1700);
                return half4(i.color*light*(1+.035*thread)+spec+gloss*strip+edge*float3(.32,.68,.94),1);
            }
            ENDHLSL
        }
    }
}
