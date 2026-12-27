Shader "TrashHunter/Courtyard/Wind"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _ADDITIONAL_LIGHTS _ADDITIONAL_LIGHTS_VERTEX
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Varyings
            {
                float4 clip : SV_POSITION;
                half3 color : COLOR0;
                half fog : TEXCOORD0;
            };

            Varyings Vert(float3 position : POSITION, float3 normal : NORMAL, half4 color : COLOR, float2 uv : TEXCOORD0)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(position);
                // The first UV component is zero at the pins and on loose leaves.
                float phase = _Time.y*2.65 + world.x*1.35 - uv.x*1.9;
                float gust = sin(phase) + .43*sin(phase*1.83 + world.x*6);
                world.z += gust*uv.x*.104;
                world.y += abs(gust)*uv.x*.023;
                o.clip = TransformWorldToHClip(world);
                o.fog = ComputeFogFactor(o.clip.z);
                half3 n = TransformObjectToWorldNormal(normal);
                Light sun = GetMainLight();
                half3 light = SampleSH(half3(0,1,0)) + sun.color*(.17+.54*abs(dot(n,sun.direction)));
                #if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX)
                for (uint j=0; j<GetAdditionalLightsCount(); ++j)
                {
                    Light lamp = GetAdditionalLight(j,world);
                    light += lamp.color*lamp.distanceAttenuation*(.2+.65*abs(dot(n,lamp.direction)));
                }
                #endif
                o.color = color.rgb * light;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target { return half4(MixFog(i.color,i.fog),1); }
            ENDHLSL
        }
    }
}
