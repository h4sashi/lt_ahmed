Shader "LtAhmed/Takedown UI Shade"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata i) { v2f o; o.vertex = UnityObjectToClipPos(i.vertex); o.uv = i.uv; return o; }
            fixed4 frag(v2f i) : SV_Target
            {
                float left = (1 - smoothstep(.08, .34, i.uv.x)) * .4;
                float edges = pow(abs(i.uv.y - .5) * 2, 5) * .5;
                return fixed4(.025, .02, .03, saturate(left + edges));
            }
            ENDCG
        }
    }
}
