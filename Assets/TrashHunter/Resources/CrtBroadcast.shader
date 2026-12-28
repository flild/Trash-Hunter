Shader "TrashHunter/CrtBroadcast"
{
    Properties
    {
        _MainTex ("Film", 2D) = "black" {}
        _Room ("Shelter", 2D) = "black" {}
        _Visitor ("Shelter with visitor", 2D) = "black" {}
        _Elapsed ("Broadcast seconds", Float) = -1
        _Glass ("Glass projection", Vector) = (1,1,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_Room);
            SAMPLER(sampler_Room);
            TEXTURE2D(_Visitor);
            CBUFFER_START(UnityPerMaterial)
                float4 _Glass;
                float _Elapsed;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS);
                output.uv = positionOS.xz * _Glass.xy + _Glass.zw;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                if (_Elapsed < 0)
                    return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);

                half3 room = SAMPLE_TEXTURE2D(_Room, sampler_Room, uv).rgb;
                half3 visitor = SAMPLE_TEXTURE2D(_Visitor, sampler_Room, uv).rgb;
                half3 picture = lerp(room, visitor, smoothstep(1.2, 4.1, _Elapsed));
                half luminance = dot(picture, half3(.28, .62, .10));
                half3 signal = lerp(picture, luminance * half3(.74, 1.07, 1.14), .72);
                float2 offset = uv - .5;
                float sweep = frac(uv.y + _Elapsed * .36);
                float gain = 1.65 - dot(offset, offset) + .11 * smoothstep(.91, 1, sweep);
                return half4(signal * gain, 1);
            }
            ENDHLSL
        }
    }
}
