Shader "FlameBlame/ShockWave"
{
    Properties
    {
        _Tint ("Front Tint", Color) = (1, 0.97, 0.92, 1)
        _RimPower ("Front Sharpness", Range(0.5, 12)) = 5
        _Opacity ("Front Opacity", Range(0, 1)) = 0.3
        _HazePower ("Haze Falloff", Range(0.5, 6)) = 1.6
        _HazeOpacity ("Haze Opacity", Range(0, 1)) = 0.06
        _ContactWidth ("Ground Ring Width", Float) = 0.45
        _ContactOpacity ("Ground Ring Opacity", Range(0, 1)) = 0.35
        [Toggle(_REFRACTION)] _Refraction ("Refract Scene", Float) = 1
        _Distortion ("Refraction Strength", Range(0, 0.2)) = 0.045
        _RefractionPower ("Refraction Falloff", Range(0.5, 6)) = 2
        _RefractionBlend ("Refraction Blend", Range(1, 8)) = 4
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "PreviewType" = "Sphere" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _REFRACTION

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _RimPower;
                half _Opacity;
                half _HazePower;
                half _HazeOpacity;
                float _ContactWidth;
                half _ContactOpacity;
                half _Distortion;
                half _RefractionPower;
                half _RefractionBlend;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float3 normalWS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float4 screenPos : TEXCOORD2;
                float eyeDepth : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                VertexPositionInputs positions = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positions.positionCS;
                output.positionWS = positions.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.screenPos = ComputeScreenPos(positions.positionCS);
                output.eyeDepth = -positions.positionVS.z;
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half fade = input.color.a;
                float3 normalWS = normalize(input.normalWS);
                float3 viewDir = normalize(GetWorldSpaceViewDir(input.positionWS));

                // a thin shell seen edge-on stacks up along the view ray: sharp outer edge, soft falloff inward
                half grazing = 1.0 - abs(dot(normalWS, viewDir));
                half front = pow(grazing, _RimPower) * _Opacity;
                half haze = pow(grazing, _HazePower) * _HazeOpacity;

                float2 screenUV = input.screenPos.xy / input.screenPos.w;
                float sceneDepth = LinearEyeDepth(SampleSceneDepth(screenUV), _ZBufferParams);
                half contact = saturate(1.0 - (sceneDepth - input.eyeDepth) / _ContactWidth);
                half white = saturate(front + haze + contact * contact * _ContactOpacity) * fade;
                half3 tint = _Tint.rgb * input.color.rgb;

            #if defined(_REFRACTION)
                half bend = pow(grazing, _RefractionPower) * fade;
                float2 offset = TransformWorldToViewDir(normalWS).xy * bend * _Distortion;
                half3 scene = SampleSceneColor(screenUV + offset);
                return half4(lerp(scene, tint, white), saturate(max(white, bend * _RefractionBlend)));
            #else
                return half4(tint, white);
            #endif
            }
            ENDHLSL
        }
    }
}
