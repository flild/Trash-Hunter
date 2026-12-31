Shader "TrashHunter/CrtBroadcast"
{
    Properties
    {
        _MainTex ("Film", 2D) = "black" {}
        _Room ("Shelter", 2D) = "black" {}
        _Visitor ("Shelter with visitor", 2D) = "black" {}
        _Elapsed ("Broadcast seconds", Float) = -1
        _TestCard ("Home test card", Float) = 0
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
                float _TestCard;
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

            // A simplified 4:3 alignment chart. Keep the line pairs readable as the set recedes.
            half3 TestCard(float2 uv)
            {
                float2 p = (uv - .5) * float2(24, 18);
                float2 a = abs(p);
                float2 pixel = max(fwidth(p), .001);
                float2 grid = smoothstep(0, .055 + pixel, abs(frac(p + .5) - .5));
                half3 ink = lerp(.68, .14, min(grid.x, grid.y));
                float radius = length(p);
                if (a.x > 11 || a.y > 8)
                    ink = frac((floor(p.x) + floor(p.y)) * .5) > .25 ? .82 : .01;
                else if (length(a - float2(9, 6)) < 1.65)
                {
                    float2 target = a - float2(9, 6);
                    float axis = abs(target.x) > abs(target.y) ? target.x : target.y;
                    ink = length(target) > 1.48 ? .84 : .37 + .35 * cos(axis * 18) * saturate(1 - pixel.x * 3);
                }
                else if (radius < 7.65)
                {
                    if (radius > 7.45) ink = .92;
                    else if (radius > 7.18) ink = .012;
                    else if (p.y > 5) ink = a.x < .06 || abs(p.y - 6) < .06 ? .9 : .02;
                    else if (p.y > 1 || p.y < -4 && p.y > -6)
                    {
                        float bar = clamp(floor(p.x / 1.7 + 4), 0, 7);
                        if (p.y < 0) bar = 7 - bar;
                        ink = lerp(.012, .76, 1 - step(.5, frac(bar / float3(4, 8, 2))));
                    }
                    else if (a.y < 1)
                        ink = a.x < .055 || a.y < .055 ? .02 : .84;
                    else if (p.y > -2.5)
                        ink = .012 + .09 * clamp(floor(p.x / 1.4 + 5), 0, 9);
                    else if (p.y > -4)
                    {
                        float frequency = 2 + floor((p.x + 7) * .5);
                        ink = .36 + .35 * cos(p.x * frequency * 3.14) * saturate(1 - frequency * pixel.x);
                    }
                    else ink = .02;
                }
                float lines = 1 - .09 * cos(p.y * 78) * saturate(1 - pixel.y * 10);
                return ink * lines * (1 - dot(p, p) * .0016);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                if (_TestCard > .5)
                    return half4(TestCard(uv), 1);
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
