Shader "TrashHunter/FuelFilm"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-5" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                float2 uv : TEXCOORD1;
                half fade : TEXCOORD2;
            };

            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Varyings o;
                o.world = TransformObjectToWorld(position);
                o.position = TransformWorldToHClip(o.world);
                o.uv = uv * 2 - 1;
                o.fade = color.a;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.world.xz;
                float ripple = sin(27*p.x + sin(p.y*43)) * sin(31*p.y + p.x*13);
                half edge = 1 - smoothstep(.65, 1, length(i.uv) + .08*ripple);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                float3 view = GetWorldSpaceNormalizeViewDir(i.world);
                float3 normal = normalize(float3(.055*ripple, 1, .04*cos(37*p.y + p.x*11)));
                half nh = saturate(dot(normal, SafeNormalize(view + sun.direction)));
                half spec = pow(nh, 95) + .15*pow(nh, 12);
                half fresnel = pow(1 - saturate(dot(view, normal)), 3);
                half3 color = half3(.019,.016,.009) + half3(.16,.21,.26)*fresnel;
                color += sun.color * sun.shadowAttenuation * (.48*spec + .022*(1+ripple));
                return half4(color, edge * i.fade * .46);
            }
            ENDHLSL
        }
    }
}
