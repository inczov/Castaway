Shader "Castaway/IslandTerrain"
{
    Properties
    {
        _SandMap ("Sand Albedo", 2D) = "white" {}
        _GrassMap ("Grass Albedo", 2D) = "white" {}
        _RockMap ("Rock Albedo", 2D) = "white" {}
        _SandNormal ("Sand Normal", 2D) = "bump" {}
        _GrassNormal ("Grass Normal", 2D) = "bump" {}
        _RockNormal ("Rock Normal", 2D) = "bump" {}
        _MacroNoise ("Macro Noise", 2D) = "gray" {}
        _SandTint ("Sand Tint", Color) = (1, 0.94, 0.82, 1)
        _GrassTint ("Grass Tint", Color) = (1, 1, 1, 1)
        _SandTiling ("Sand Tiling", Float) = 0.18
        _GrassTiling ("Grass Tiling", Float) = 0.14
        _RockTiling ("Rock Tiling", Float) = 0.2
        _NormalStrength ("Normal Strength", Range(0, 2)) = 0.85
        _Smoothness ("Smoothness", Range(0, 1)) = 0.18
        _Wetness ("Wetness", Range(0, 1)) = 0.7
        _RockSlope ("Rock On Slopes", Range(0, 1)) = 0.6
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
        }
        LOD 300

        Pass
        {
            Name "TerrainForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_SandMap);
            SAMPLER(sampler_SandMap);
            TEXTURE2D(_GrassMap);
            SAMPLER(sampler_GrassMap);
            TEXTURE2D(_RockMap);
            SAMPLER(sampler_RockMap);
            TEXTURE2D(_SandNormal);
            SAMPLER(sampler_SandNormal);
            TEXTURE2D(_GrassNormal);
            SAMPLER(sampler_GrassNormal);
            TEXTURE2D(_RockNormal);
            SAMPLER(sampler_RockNormal);
            TEXTURE2D(_MacroNoise);
            SAMPLER(sampler_MacroNoise);

            CBUFFER_START(UnityPerMaterial)
                half4 _SandTint;
                half4 _GrassTint;
                half _SandTiling;
                half _GrassTiling;
                half _RockTiling;
                half _NormalStrength;
                half _Smoothness;
                half _Wetness;
                half _RockSlope;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 tangentWS : TEXCOORD2;
                float2 uv : TEXCOORD3;
                half4 color : COLOR;
                float fogFactor : TEXCOORD4;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs positionInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInputs = GetVertexNormalInputs(input.normalOS, input.tangentOS);

                output.positionCS = positionInputs.positionCS;
                output.positionWS = positionInputs.positionWS;
                output.normalWS = normalInputs.normalWS;
                output.tangentWS = float4(normalInputs.tangentWS, input.tangentOS.w);
                output.uv = input.uv;
                output.color = input.color;
                output.fogFactor = ComputeFogFactor(positionInputs.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 weights = saturate(input.color.rgb);
                // The mesh has plenty of gentle slopes; treating every one
                // as rock washed the island out to grey. Keep rock for real
                // cliff faces and give that weight back to the grass.
                half rockRelease = min(weights.b, 0.35h);
                weights.b -= rockRelease;
                weights.g += rockRelease;
                half weightSum = max(0.0001, weights.r + weights.g + weights.b);
                weights /= weightSum;

                float2 sandUV = input.positionWS.xz * _SandTiling;
                float2 grassUV = input.positionWS.xz * _GrassTiling;
                float2 rockUV = input.positionWS.xz * _RockTiling;

                // The downloaded ground sets are dry grey-brown; use explicit
                // tropical palette colours and keep only their fine grain so
                // the shoreline reads as sand and the interior as green.
                half3 sandGrain = SAMPLE_TEXTURE2D(_SandMap, sampler_SandMap, sandUV).rgb;
                half3 grassGrain = SAMPLE_TEXTURE2D(_GrassMap, sampler_GrassMap, grassUV).rgb;
                half3 sand = half3(0.65f, 0.52f, 0.33f) * _SandTint.rgb * lerp(0.7f, 1.3f, sandGrain.r);
                half3 grass = half3(0.1f, 0.37f, 0.07f) * _GrassTint.rgb * lerp(0.7f, 1.3f, grassGrain.r);
                half3 rock = SAMPLE_TEXTURE2D(_RockMap, sampler_RockMap, rockUV).rgb;

                half macro = SAMPLE_TEXTURE2D(_MacroNoise, sampler_MacroNoise, input.positionWS.xz * 0.0045).r;
                half macroFine = SAMPLE_TEXTURE2D(_MacroNoise, sampler_MacroNoise, input.positionWS.xz * 0.021).r;
                half3 albedo = sand * weights.r + grass * weights.g + rock * weights.b;
                albedo *= lerp(0.78, 1.16, macro) * lerp(0.92, 1.06, macroFine);

                half3 normalWS = normalize(input.normalWS);
                half slope = 1.0 - saturate(dot(normalWS, half3(0.0, 1.0, 0.0)));
                half rockSlope = smoothstep(0.42, 0.85, slope) * _RockSlope;
                albedo = lerp(albedo, rock * 0.92, saturate(rockSlope - weights.b * 0.4) * 0.4);

                half wet = saturate(1.0 - (input.positionWS.y + 0.15) * 2.0) * weights.r * _Wetness;
                albedo *= lerp(1.0, 0.52, wet);
                half smoothness = lerp(_Smoothness, 0.72, wet);

                half3 sandN = UnpackNormalScale(SAMPLE_TEXTURE2D(_SandNormal, sampler_SandNormal, sandUV), _NormalStrength);
                half3 grassN = UnpackNormalScale(SAMPLE_TEXTURE2D(_GrassNormal, sampler_GrassNormal, grassUV), _NormalStrength);
                half3 rockN = UnpackNormalScale(SAMPLE_TEXTURE2D(_RockNormal, sampler_RockNormal, rockUV), _NormalStrength);
                half3 tangentNormal = normalize(sandN * weights.r + grassN * weights.g + rockN * weights.b);

                half3 tangentWS = normalize(input.tangentWS.xyz);
                half3 bitangentWS = normalize(cross(normalWS, tangentWS)) * input.tangentWS.w;
                normalWS = normalize(tangentWS * tangentNormal.x + bitangentWS * tangentNormal.y + normalWS * tangentNormal.z);

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = SafeNormalize(GetWorldSpaceViewDir(input.positionWS));
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                inputData.fogCoord = input.fogFactor;
                inputData.bakedGI = SampleSH(normalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = half4(1.0, 1.0, 1.0, 1.0);

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = albedo;
                surfaceData.metallic = 0.0;
                surfaceData.specular = 0.0;
                surfaceData.smoothness = smoothness;
                surfaceData.normalTS = half3(0.0, 0.0, 1.0);
                surfaceData.occlusion = 1.0;
                surfaceData.alpha = 1.0;

                half4 color = UniversalFragmentPBR(inputData, surfaceData);
                color.rgb = MixFog(color.rgb, inputData.fogCoord);
                return color;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings DepthVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 DepthFrag(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Off

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings ShadowVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDirectionWS = _LightDirection;
                #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                output.positionCS = positionCS;
                return output;
            }

            half4 ShadowFrag(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
