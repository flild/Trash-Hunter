Shader "TrashHunter/ItemGrime"
{
    Properties
    {
        [NoScaleOffset] _GrimeMask ("Dirt and wet contacts", 2D) = "black" {}
        _GrimeU ("Local projection U", Vector) = (1, 0, 0, 0)
        _GrimeV ("Local projection V", Vector) = (0, 1, 0, 0)
        _GrimeNormal ("Local projection normal", Vector) = (0, 0, 1, 0)
        _GrimeDensity ("Dirt density", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha
            Offset -1, -1
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _GrimeU;
                float4 _GrimeV;
                float4 _GrimeNormal;
                float _GrimeDensity;
            CBUFFER_END
            TEXTURE2D(_GrimeMask);
            SAMPLER(sampler_GrimeMask);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half facing : TEXCOORD3;
                half fog : TEXCOORD4;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = float2(dot(input.positionOS, _GrimeU), dot(input.positionOS, _GrimeV));
                output.facing = dot(output.normalWS, TransformObjectToWorldNormal(_GrimeNormal.xyz));
                output.fog = ComputeFogFactor(position.positionCS.z);
                return output;
            }

            half Grain(float2 cell)
            {
                float3 hash = frac(float3(cell.xyx) * 0.1031);
                hash += dot(hash, hash.yzx + 33.33);
                return frac((hash.x + hash.y) * hash.z);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                clip(input.facing - 0.22h);
                clip(min(input.uv, 1 - input.uv));

                // The coarse grain stays attached to the object and softens at a distance.
                float2 grainUV = input.uv * 45;
                half grain = lerp(Grain(floor(grainUV)), 0.5h, saturate(length(fwidth(grainUV)) - 0.45));
                float2 uv = input.uv + (grain - 0.5h) * float2(0.033, 0.047);
                float3 mask = SAMPLE_TEXTURE2D(_GrimeMask, sampler_GrimeMask, uv).rgb;
                half dirt = smoothstep(0.27h, 0.8h, mask.r + (grain - 0.5h) * 0.33h) * _GrimeDensity;
                float wetSince = mask.g / max(mask.b, 0.001);
                half wet = mask.b * saturate(1 - (_Time.y - wetSince) / 4.0) * (1 - mask.r);
                float2 edge = min(input.uv, 1 - input.uv);
                half opacity = max(dirt, wet * 0.44h) * smoothstep(0.22h, 0.48h, input.facing) *
                    smoothstep(0, 0.065, min(edge.x, edge.y));
                clip(opacity - 0.008h);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = lerp(half3(0.046h, 0.032h, 0.023h), half3(0.16h, 0.117h, 0.079h), grain);
                surface.albedo *= lerp(1, 0.43h, wet);
                surface.smoothness = lerp(0.11h, 0.72h, wet);
                surface.occlusion = 1;
                surface.alpha = opacity;

                InputData lighting = (InputData)0;
                lighting.positionWS = input.positionWS;
                lighting.positionCS = input.positionCS;
                lighting.normalWS = normalize(input.normalWS);
                lighting.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                lighting.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                lighting.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                lighting.bakedGI = SampleSH(lighting.normalWS);
                lighting.shadowMask = 1;
                half4 color = UniversalFragmentPBR(lighting, surface);
                return half4(MixFog(color.rgb, input.fog), opacity);
            }
            ENDHLSL
        }
    }
}
