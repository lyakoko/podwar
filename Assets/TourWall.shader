Shader "Podwar/TourWall"
{
    Properties { _Tint("Ink",Color)=(1,1,1,1)
            _Color("Light",Color)=(1,1,1,1)
 _MainTex("Font",2D)="white"{} }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "RenderPipeline"="HDRenderPipeline" }
        Pass
        {

            ZWrite On
            ZTest LEqual
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/SpaceTransforms.hlsl"
            float4 _Tint, _Color;
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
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
                float3 ink=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb;
                float red=max(0,ink.r-max(ink.g,ink.b));
                ink.r-=red;
                return half4((ink+red*_Tint.rgb)*_Color.rgb,1);
            }
            ENDHLSL
        }
    }
}
