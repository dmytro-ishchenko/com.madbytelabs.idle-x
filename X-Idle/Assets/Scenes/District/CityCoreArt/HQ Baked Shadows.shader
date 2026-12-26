Shader "AFTER/City Core/HQ Baked Shadows"
{
    Properties
    {
        [MainTexture] _BaseMap ("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1,1,1,1)
        _Brightness ("Brightness", Float) = 1
        _Saturation ("Saturation", Float) = 1
        _Contrast ("Contrast", Float) = 1
        _Smoothness ("Smoothness", Float) = 0.11
        [HDR] _EmissionColor ("Emission", Color) = (0,0,0,0)
        _ShadowMap ("Baked shadow", 2D) = "black" {}
        _Projection ("Light slope XY, center ZW", Vector) = (0,0,0,0)
        _Scale ("Inverse span, height, shadow strength, bias", Vector) = (1,1,1,0)
        [Toggle(_GROUND)] _Ground ("Ground", Float) = 0
        [Toggle(_ALPHATEST_ON)] _Cutout ("Wire mesh", Float) = 0
        [HideInInspector] _ZWrite ("Depth write", Float) = 1
        [HideInInspector] _Cull ("Cull", Float) = 2
        [HideInInspector] _SrcBlend ("Source", Float) = 1
        [HideInInspector] _DstBlend ("Destination", Float) = 0
        [HideInInspector] _MainTex ("Sprite", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            ZWrite [_ZWrite]
            Blend [_SrcBlend] [_DstBlend]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local _GROUND
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_ShadowMap); SAMPLER(sampler_ShadowMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _Projection, _Scale, _BaseMap_ST;
                half4 _BaseColor, _EmissionColor;
                half _Brightness, _Saturation, _Contrast, _Smoothness;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                half3 normal : TEXCOORD2;
            };
            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.world = TransformObjectToWorld(input.positionOS);
                o.positionCS = TransformWorldToHClip(o.world);
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.normal = TransformObjectToWorldNormal(input.normalOS);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                #if defined(_GROUND)
                    half alpha = SAMPLE_TEXTURE2D(_ShadowMap, sampler_ShadowMap, i.uv).a;
                    return half4(0.015, 0.024, 0.048, alpha);
                #else
                    half4 base = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                    #if defined(_ALPHATEST_ON)
                        clip(base.a - 0.5);
                    #endif
                    half3 normal = normalize(i.normal);
                    half3 view = GetWorldSpaceNormalizeViewDir(i.world);
                    Light sun = GetMainLight();
                    sun.distanceAttenuation = 1;
                    // RG stores the highest occluder on this ray in 16-bit fixed point.
                    float3 p = i.world + normal * _Scale.w;
                    float2 uv = (p.xz + p.y * _Projection.xy - _Projection.zw) * _Scale.x + 0.5;
                    float2 depth = SAMPLE_TEXTURE2D(_ShadowMap, sampler_ShadowMap, uv).rg;
                    float height = dot(depth, float2(1, 1.0/255.0)) * _Scale.y;
                    sun.shadowAttenuation = 1 - _Scale.z * smoothstep(0.035, 0.14, height - p.y);
                    half3 albedo = lerp(Luminance(base.rgb), base.rgb, _Saturation);
                    albedo = saturate(((albedo - 0.5h) * _Contrast + 0.5h) * _Brightness);
                    BRDFData brdf = InitializeBRDFData(albedo, 0, 0, _Smoothness, 1, false, false);
                    half3 lighting = SampleSH(normal) * brdf.diffuse;
                    lighting += LightingPhysicallyBased(brdf, sun, normal, view, true, false);
                    return half4(lighting + _EmissionColor.rgb, 1);
                #endif
            }
            ENDHLSL
        }
    }
}
