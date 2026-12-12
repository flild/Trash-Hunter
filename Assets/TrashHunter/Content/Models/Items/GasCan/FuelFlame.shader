Shader "TrashHunter/FuelFlame"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+5" "RenderType"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Varyings
            {
                float4 position : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float phase : TEXCOORD1;
            };

            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Varyings o;
                o.position = TransformObjectToHClip(position);
                o.color = color;
                o.uv = uv;
                o.phase = dot(TransformObjectToWorld(position).xz, float2(13, 11)) + _Time.y * 9;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float h = i.uv.y;
                float wave = sin(8*h - i.phase) + .4*sin(17*h - 1.4*i.phase);
                float x = (i.uv.x - .5) * 2.0 + wave * h * .28;
                half width = (.24 + .55 * (1 - h)) * (1 - h*h);
                half edge = 1 - smoothstep(.15, 1, abs(x) / max(.01, width));
                half alpha = edge * smoothstep(0, .23, h) * (1 - h*h);
                return half4(i.color.rgb * half3(1, .48, .15), alpha * i.color.a * .55);
            }
            ENDHLSL
        }
    }
}
