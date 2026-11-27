Shader "LtAhmed/Takedown Sunset Sky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 direction : TEXCOORD0; };
            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.direction = input.positionOS.xyz;
                return output;
            }
            half4 frag(Varyings input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                float height = saturate(direction.y);
                half3 horizon = half3(.66, .29, .20);
                half3 dusk = half3(.24, .16, .27);
                half3 zenith = half3(.075, .12, .23);
                half3 sky = lerp(horizon, dusk, smoothstep(0, .32, height));
                sky = lerp(sky, zenith, smoothstep(.2, .8, height));
                float sun = saturate(dot(direction, normalize(float3(-.65, .13, -.75))));
                sky += half3(1, .52, .18) * pow(sun, 30) * .3;
                sky += half3(2.5, 1.5, .65) * smoothstep(.99965, .99985, sun);
                return half4(sky, 1);
            }
            ENDHLSL
        }
    }
}
