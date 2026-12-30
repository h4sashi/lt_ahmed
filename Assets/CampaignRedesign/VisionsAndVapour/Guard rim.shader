// A thin cold edge, added over a guard's own look so he can be told from the dark behind him.
Shader "Cold State/Guard Rim"
{
    Properties { _Color("Colour", Color) = (.35,.6,.85,1) _Power("Narrow", Range(.5,8)) = 2.6 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend One One ZWrite Off ZTest LEqual
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) half4 _Color; half _Power; CBUFFER_END
            struct A { float4 p:POSITION; float3 n:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p:SV_POSITION; half3 n:TEXCOORD0; float3 w:TEXCOORD1; };
            V vert(A i){ V o; UNITY_SETUP_INSTANCE_ID(i); o.w=TransformObjectToWorld(i.p.xyz); o.p=TransformWorldToHClip(o.w); o.n=TransformObjectToWorldNormal(i.n); return o; }
            half4 frag(V i):SV_Target{ half3 v=GetWorldSpaceNormalizeViewDir(i.w); half r=pow(1-saturate(dot(normalize(i.n),v)),_Power); return half4(_Color.rgb*r,0); }
            ENDHLSL
        }
    }
}
