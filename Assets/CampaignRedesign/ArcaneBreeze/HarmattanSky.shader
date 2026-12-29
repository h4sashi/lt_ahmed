// ARCANE BREEZE sky: the LARYNX clouds, sinking into pale dust at the horizon instead of the fog colour.
Shader "LtAhmed/Harmattan Sky"
{
    Properties
    {
        [NoScaleOffset] _Clouds ("Tiling cloud noise", 2D) = "gray" {}
        _Zenith ("Open sky", Color) = (.33,.42,.53,1)
        _Shade ("Cloud underside", Color) = (.36,.39,.44,1)
        _Lit ("Cloud lit edge", Color) = (.80,.75,.68,1)
        _Glow ("Sun behind cloud", Color) = (1,.82,.58,1)
        _Horizon ("Dust at the horizon", Color) = (.78,.68,.54,1)
        _Cover ("Cover", Range(0,1)) = .62
        _Scale ("Scale", Float) = .16
        _Wind ("Wind", Vector) = (.0035,.0018,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Clouds); SAMPLER(sampler_Clouds);
            CBUFFER_START(UnityPerMaterial)
            half4 _Zenith, _Shade, _Lit, _Glow, _Horizon; float4 _Wind; float _Cover, _Scale;
            CBUFFER_END
            struct Attributes { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 p : SV_POSITION; float3 d : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings vert(Attributes i)
            {
                Varyings o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.p = TransformObjectToHClip(i.p.xyz); o.d = i.p.xyz; return o;
            }
            half Density(float2 uv)
            {
                half a = SAMPLE_TEXTURE2D(_Clouds, sampler_Clouds, uv + _Time.y * _Wind.xy).r;
                half b = SAMPLE_TEXTURE2D(_Clouds, sampler_Clouds, uv * 2.7 + _Time.y * _Wind.xy * 1.9 + .37).g;
                return a * .74 + b * .26;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.d); float up = max(d.y, 0);
                float2 uv = d.xz / (up + .14) * _Scale;
                float3 sun = _MainLightPosition.xyz;
                half n = Density(uv), toward = Density(uv + normalize(sun.xz + 1e-4) * .035);
                half cover = smoothstep(1 - _Cover - .16, 1 - _Cover + .2, n);
                half lit = saturate(.42 + (n - toward) * 3.2);
                half toSun = saturate(dot(d, sun));
                half3 glow = _Glow.rgb * (pow(toSun, 5) * .28 + pow(toSun, 40) * .3);
                half3 open = _Zenith.rgb + glow;
                half3 cloud = lerp(_Shade.rgb, _Lit.rgb, lit * (1 - cover * .35)) + glow * (1 - cover * .55);
                half3 c = lerp(open, cloud, cover);
                // Dust hides the line between plain and sky.
                c = lerp(_Horizon.rgb, c, smoothstep(.015, .3, d.y));
                c += (InterleavedGradientNoise(i.p.xy, 0) - .5) / 255;
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
