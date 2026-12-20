Shader "Podwar/LightShaft"
{
    Properties { _Color ("Color", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off Cull Off Blend SrcAlpha One
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/SpaceTransforms.hlsl"
            float4 _Color;
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(float4 vertex:POSITION, float2 uv:TEXCOORD0)
            {
                Varyings o;
                o.position=TransformObjectToHClip(vertex.xyz);
                o.uv=uv;
                return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                float fade = saturate(1-abs(i.uv.x*2-1));
                return half4(_Color.rgb, (fade*fade+.26*pow(fade,12))*pow(saturate(1-i.uv.y),1.4)*.68);
            }
            ENDHLSL
        }
    }
}
