Shader "FlameBlame/ProjectedZone"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Mask (R line, G glow, B shadow)", 2D) = "black" {}
        [NoScaleOffset] _NoiseTex ("Noise", 2D) = "gray" {}
        [HDR] _Color ("Line colour", Color) = (8, 0.9, 0.15, 1)
        [HDR] _GlowColor ("Glow colour", Color) = (3, 0.2, 0.02, 1)
        _Shadow ("Shadow opacity", Range(0, 1)) = 0.55
        _Fade ("Fade", Range(0, 1)) = 1
        _NoiseScale ("Noise scale", Float) = 2.5
        _NoiseSpeed ("Noise speed", Float) = 0.25
        _Flicker ("Glow flicker", Range(0, 1)) = 0.45
        _DissolveSoftness ("Dissolve softness", Range(0.01, 0.5)) = 0.15
        _SlopeMin ("Slope fade start (dot)", Range(0, 1)) = 0.2
        _SlopeMax ("Slope fade end (dot)", Range(0, 1)) = 0.55
        _DepthFade ("Depth fade start", Range(0, 0.5)) = 0.35
        _MaxGradient ("Max UV gradient", Float) = 0.02
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-20" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ProjectedZone"
            Tags { "LightMode" = "UniversalForward" }

            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Front

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_NoiseTex);
            SAMPLER(sampler_NoiseTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _GlowColor;
                half _Shadow;
                half _Fade;
                half _NoiseScale;
                half _NoiseSpeed;
                half _Flicker;
                half _DissolveSoftness;
                half _SlopeMin;
                half _SlopeMax;
                half _DepthFade;
                half _MaxGradient;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                #if UNITY_REVERSED_Z
                    float depth = SampleSceneDepth(screenUV);
                #else
                    float depth = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, SampleSceneDepth(screenUV));
                #endif

                float3 positionWS = ComputeWorldSpacePosition(screenUV, depth, UNITY_MATRIX_I_VP);
                float3 positionOS = TransformWorldToObject(positionWS);
                clip(0.5 - abs(positionOS));

                // the scene normal comes from the depth itself, so side faces inside the box do not get a smeared ring
                float3 normalWS = normalize(cross(ddy(positionWS), ddx(positionWS)));
                float3 axisWS = TransformObjectToWorldDir(float3(0.0, 1.0, 0.0));
                half facing = smoothstep(_SlopeMin, _SlopeMax, abs(dot(normalWS, axisWS)));
                half inDepth = 1.0 - smoothstep(_DepthFade, 0.5, abs(positionOS.y));

                float2 uv = positionOS.xz + 0.5;
                // depth edges give huge derivatives: clamped, they only cost a blurred pixel instead of a sparkling outline
                float2 gradX = clamp(ddx(uv), -_MaxGradient, _MaxGradient);
                float2 gradY = clamp(ddy(uv), -_MaxGradient, _MaxGradient);
                half3 mask = SAMPLE_TEXTURE2D_GRAD(_MainTex, sampler_MainTex, uv, gradX, gradY).rgb;

                float2 noiseUV = uv * _NoiseScale;
                float2 noiseGradX = gradX * _NoiseScale;
                float2 noiseGradY = gradY * _NoiseScale;
                half dissolve = SAMPLE_TEXTURE2D_GRAD(_NoiseTex, sampler_NoiseTex, noiseUV, noiseGradX, noiseGradY).r;
                half shimmer = SAMPLE_TEXTURE2D_GRAD(_NoiseTex, sampler_NoiseTex, noiseUV + _Time.y * _NoiseSpeed, noiseGradX, noiseGradY).r;

                half threshold = _Fade * (1.0 + 2.0 * _DissolveSoftness) - _DissolveSoftness;
                half reveal = smoothstep(dissolve - _DissolveSoftness, dissolve + _DissolveSoftness, threshold);
                half visible = reveal * facing * inDepth;
                half pulse = 1.0 + _Flicker * (shimmer * 2.0 - 1.0);

                half3 emission = (_Color.rgb * mask.r + _GlowColor.rgb * mask.g * pulse) * visible;
                half alpha = mask.b * _Shadow * visible;
                return half4(emission, alpha);
            }
            ENDHLSL
        }
    }
}
