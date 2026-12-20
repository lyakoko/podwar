Shader "Podwar/StageSkin"
{
    Properties { _Stage ("Stage intensity", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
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
                float3 view=normalize(_WorldSpaceCameraPos-i.world);
                float3 key=normalize(float3(-.6,.68,-.88));
                float3 fill=normalize(float3(.84,.24,-.5));
                float3 rim=normalize(float3(.7,.75,.9));
                float diffuse=saturate(dot(n,key)*.68+.32);
                float3 light=.16+diffuse*float3(1.05,.94,.87)+saturate(dot(n,fill))*float3(.27,.31,.4);
                light+=_Stage*(saturate(n.x)*float3(1,.06,.12)+saturate(-n.x)*float3(.08,.2,1.3));
                float gloss=1-smoothstep(.02,.24,i.color.r);
                float spec=pow(saturate(dot(normalize(key+view),n)),32)*(.05+.13*gloss);
                float fresnel=pow(1-saturate(abs(dot(n,view))),3);
                float edge=saturate(dot(n,rim))*fresnel;
                return half4(i.color*light+spec+edge*float3(.42,.52,.7),1);
            }
            ENDHLSL
        }
    }
}
