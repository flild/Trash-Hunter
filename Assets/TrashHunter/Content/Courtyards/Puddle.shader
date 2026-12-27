Shader "TrashHunter/Courtyard/Puddle"
{
    Properties { _Grain("Asphalt", 2D) = "gray" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Grain);
            SAMPLER(sampler_Grain);
            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                float2 uv : TEXCOORD1;
                half fog : TEXCOORD2;
            };

            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.world = TransformObjectToWorld(position);
                o.clip = TransformWorldToHClip(o.world);
                o.uv = uv*2-1;
                o.fog = ComputeFogFactor(o.clip.z);
                return o;
            }

            float Hash(float2 p)
            {
                float3 h = frac(p.xyx * float3(.1031,.11369,.13787));
                h += dot(h,h.yzx + 19.19);
                return frac((h.x+h.y)*h.z);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f*f*(3-2*f);
                return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),
                    lerp(Hash(i+float2(0,1)),Hash(i+1),f.x), f.y);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.world.xz;
                half grain = SAMPLE_TEXTURE2D(_Grain,sampler_Grain,p*.39).r;
                float level = .66 - length(i.uv) + .52*(Noise(p*2.7)-.5)
                    + .23*(Noise(p*8)-.5) + .084*(Noise(p*35)-.5) - .42*grain;
                half wet = smoothstep(-.125,.015,level);
                half depth = smoothstep(-.012,.041,level);
                float t = _Time.y;
                float2 wave = float2(Noise(p*6+t*.36), Noise(p*8-t*.31))-.5;
                float3 normal = normalize(float3(wave.x*.038,1,wave.y*.031));
                float3 view = GetWorldSpaceNormalizeViewDir(i.world);
                float3 ray = reflect(-view,normal);
                half3 sky = DecodeHDREnvironment(SAMPLE_TEXTURECUBE_LOD(unity_SpecCube0,
                    samplerunity_SpecCube0,ray, .5 + 2*(1-depth)),unity_SpecCube0_HDR);
                half fresnel = pow(1-saturate(dot(view,normal)),3);
                half3 water = half3(.014,.019,.021) + sky*(.56+fresnel*.96);
                #if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX)
                InputData inputData = (InputData)0;
                inputData.positionWS = i.world;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.clip);
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                    Light lamp = GetAdditionalLight(lightIndex, i.world);
                    half highlight = saturate(dot(ray,lamp.direction));
                    water += lamp.color*lamp.distanceAttenuation*
                        (1.7*pow(highlight,196) + .16*pow(highlight,18));
                LIGHT_LOOP_END
                #endif
                half3 result = lerp(half3(.009,.011,.012),water,depth);
                return half4(MixFog(result,i.fog),wet*(.39+.37*depth+.18*fresnel));
            }
            ENDHLSL
        }
    }
}
