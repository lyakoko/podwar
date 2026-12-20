Shader "Podwar/Footprint"
{
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "RenderPipeline"="HDRenderPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/SpaceTransforms.hlsl"
            struct Varyings { float4 position:SV_POSITION; float2 uv:TEXCOORD0; };
            Varyings vert(float3 position:POSITION,float2 uv:TEXCOORD0)
            {
                Varyings o;
                o.position=TransformObjectToHClip(position);
                o.uv=uv;
                return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                half a=saturate(1-dot(i.uv,i.uv));
                return half4(.004,.003,.009,.87*a*a);
            }
            ENDHLSL
        }
    }
}
