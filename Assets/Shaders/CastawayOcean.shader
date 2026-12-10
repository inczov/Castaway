Shader "Castaway/Ocean"
{
    Properties
    {
        _ShallowColor ("Shallow Water", Color) = (0.08, 0.46, 0.5, 1)
        _DeepColor ("Deep Water", Color) = (0.006, 0.045, 0.11, 1)
        _HorizonColor ("Horizon Tint", Color) = (0.3, 0.5, 0.6, 1)
        _FoamColor ("Foam", Color) = (0.9, 0.95, 0.94, 1)
        _NormalMap1 ("Ripple Normal A", 2D) = "bump" {}
        _NormalMap2 ("Ripple Normal B", 2D) = "bump" {}
        _FoamMap ("Foam / Noise", 2D) = "white" {}
        _NormalStrength ("Ripple Strength", Range(0, 2)) = 0.85
        _WaveHeight ("Swell Height", Range(0, 2)) = 0.7
        _WaveSpeed ("Swell Speed", Range(0, 2)) = 1
        _Smoothness ("Smoothness", Range(0, 1)) = 0.92
        _ReflectionStrength ("Sky Reflection", Range(0, 2)) = 1
        _SkyReflectionScale ("Sky Panorama Scale", Float) = 0.95
        _SkyRotation ("Sky Panorama Rotation", Range(0, 1)) = 0.18
        _SunSpecular ("Sun Glitter", Range(0, 5)) = 1.8
        _FoamDepth ("Shore Foam Depth", Range(0, 5)) = 1.3
        _FoamStrength ("Foam Strength", Range(0, 2)) = 1
        _DepthRange ("Depth Color Range", Range(1, 40)) = 16
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }
        LOD 300

        Pass
        {
            Name "OceanForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            // Transparent so the sand under shallow water shows through;
            // depth is copied after opaques, so this surface never pollutes
            // the depth texture used for the shore foam.
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/GlobalIllumination.hlsl"

            TEXTURE2D(_NormalMap1);
            SAMPLER(sampler_NormalMap1);
            TEXTURE2D(_NormalMap2);
            SAMPLER(sampler_NormalMap2);
            TEXTURE2D(_FoamMap);
            SAMPLER(sampler_FoamMap);

            // Filled by DayNightCycle with the panorama currently used by the
            // skybox, so the sea reflects the real clouds instead of a flat tint.
            TEXTURE2D(_CastawaySkyMap);
            SAMPLER(sampler_CastawaySkyMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _HorizonColor;
                half4 _FoamColor;
                half _NormalStrength;
                half _WaveHeight;
                half _WaveSpeed;
                half _Smoothness;
                half _ReflectionStrength;
                half _SkyReflectionScale;
                half _SkyRotation;
                half _SunSpecular;
                half _FoamDepth;
                half _FoamStrength;
                half _DepthRange;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 tangentWS : TEXCOORD2;
                float2 uv : TEXCOORD3;
                float eyeDepth : TEXCOORD4;
                float waveHeight : TEXCOORD5;
                float fogFactor : TEXCOORD6;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float3 GerstnerWave(float2 positionXZ, float2 waveDir, float amplitude, float wavelength, float speed, float time)
            {
                float2 dir = normalize(waveDir);
                float k = 2.0 * PI / wavelength;
                float c = sqrt(9.81 / k);
                float phase = k * (dot(dir, positionXZ) - c * speed * time);
                float a = amplitude;
                float s = sin(phase);
                float co = cos(phase);
                return float3(dir.x * a * co, a * s, dir.y * a * co);
            }

            float3 WaveOffset(float2 positionXZ, float time)
            {
                float3 offset = 0;
                offset += GerstnerWave(positionXZ, float2(1.0, 0.35), 0.3, 43.0, 0.72, time);
                offset += GerstnerWave(positionXZ, float2(-0.5, 1.0), 0.2, 27.0, 0.97, time);
                offset += GerstnerWave(positionXZ, float2(0.8, -0.45), 0.12, 16.0, 1.25, time);
                offset += GerstnerWave(positionXZ, float2(-0.35, -1.0), 0.07, 9.0, 1.6, time);
                offset += GerstnerWave(positionXZ, float2(0.95, -0.8), 0.05, 6.0, 1.85, time);
                offset += GerstnerWave(positionXZ, float2(-0.8, 0.6), 0.035, 4.2, 2.1, time);
                return offset * _WaveHeight;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 baseWS = TransformObjectToWorld(input.positionOS.xyz);
                float time = _Time.y * _WaveSpeed;
                float3 p0 = baseWS + WaveOffset(baseWS.xz, time);

                const float eps = 0.6;
                float2 pxz = baseWS.xz + float2(eps, 0);
                float2 pzz = baseWS.xz + float2(0, eps);
                float3 px = float3(pxz.x, baseWS.y, pxz.y) + WaveOffset(pxz, time);
                float3 pz = float3(pzz.x, baseWS.y, pzz.y) + WaveOffset(pzz, time);

                float3 tangent = normalize(px - p0);
                float3 bitangent = normalize(pz - p0);
                float3 normal = normalize(cross(bitangent, tangent));

                output.positionWS = p0;
                output.positionCS = TransformWorldToHClip(p0);
                output.normalWS = normal;
                output.tangentWS = float4(tangent, 1.0);
                output.uv = input.uv;
                output.eyeDepth = -TransformWorldToView(p0).z;
                output.waveHeight = saturate(p0.y - baseWS.y);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                float rawDepth = SampleSceneDepth(screenUV);
                float sceneEye = LinearEyeDepth(rawDepth, _ZBufferParams);
                float waterDepth = max(0.0, sceneEye - input.eyeDepth);

                float2 flowA = input.positionWS.xz * 0.085 + _Time.y * float2(0.010, 0.007);
                float2 flowB = input.positionWS.xz * 0.25 + _Time.y * float2(-0.015, 0.011);
                float2 flowC = input.positionWS.xz * 0.72 + _Time.y * float2(0.026, -0.021);
                float viewDistance = distance(input.positionWS, _WorldSpaceCameraPos);
                half normalFade = lerp(0.42, 1.0, saturate(1.0 - viewDistance / 220.0));
                half rippleStrength = _NormalStrength * normalFade;
                half3 normalA = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap1, sampler_NormalMap1, flowA), rippleStrength);
                half3 normalB = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap2, sampler_NormalMap2, flowB), rippleStrength * 0.62);
                half3 normalC = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap2, sampler_NormalMap2, flowC), rippleStrength * 0.34);
                half3 tangentNormal = normalize(normalA + normalB + normalC);

                // Long-crested swells produce perfectly straight specular
                // bands. Softening the vertex normal toward up keeps the
                // silhouettes but lets the organic normal maps break the bands.
                half3 swellNormal = normalize(lerp(half3(0.0, 1.0, 0.0), normalize(input.normalWS), 0.34));
                half3 tangentWS = normalize(input.tangentWS.xyz);
                half3 bitangentWS = normalize(cross(swellNormal, tangentWS)) * input.tangentWS.w;
                half3 normalWS = normalize(swellNormal + tangentWS * tangentNormal.x + bitangentWS * tangentNormal.y);

                half3 viewDir = SafeNormalize(GetWorldSpaceViewDir(input.positionWS));
                half depthT = saturate(waterDepth / max(0.1, _DepthRange));
                half3 waterColor = lerp(_ShallowColor.rgb, _DeepColor.rgb, depthT);

                // Contact shadows from the raft and islands ground the water.
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half shadow = mainLight.shadowAttenuation;
                waterColor *= lerp(0.74, 1.0, shadow);

                // Large-scale colour variation at a 660 m period used to read
                // as dirty patches across the foreground. Keep only a gentle
                // sun/sky mottling.
                half macro = SAMPLE_TEXTURE2D(_FoamMap, sampler_FoamMap, input.positionWS.xz * 0.0015 + _Time.y * 0.002).r;
                waterColor *= lerp(0.91, 1.07, macro);
                waterColor = lerp(waterColor, _HorizonColor.rgb, saturate(1.0 - depthT) * 0.09);

                half fresnel = pow(1.0 - saturate(dot(normalWS, viewDir)), 5.0);
                fresnel = lerp(0.045, 1.0, fresnel);

                // Reflection normals use a calmer normal than the specular
                // ones, otherwise a ripple tilt smears the whole cloudscape
                // into high-contrast grey stains.
                half3 reflectionNormal = normalize(lerp(half3(0.0, 1.0, 0.0), normalWS, 0.4));
                half3 reflectDir = reflect(-viewDir, reflectionNormal);

                half3 ambientSky = SampleSH(half3(0.0, 1.0, 0.0)) * 1.35;
                waterColor = lerp(waterColor, ambientSky * 0.75, 0.08);

                // Panoramic sky reflection: real clouds and horizon haze,
                // sampled at a high mip so the ripples scatter it softly.
                float2 skyUV;
                skyUV.x = atan2(reflectDir.z, reflectDir.x) * 0.15915494 + 0.5 + _SkyRotation;
                skyUV.y = asin(clamp(reflectDir.y, -1.0, 1.0)) * 0.31830989 + 0.5;
                half3 panorama = SAMPLE_TEXTURE2D_LOD(_CastawaySkyMap, sampler_CastawaySkyMap, skyUV, 3.6).rgb;
                // Lift the dark undersides of clouds toward the horizon tint
                // and cap the HDR values so reflections never blow out.
                panorama = lerp(panorama, _HorizonColor.rgb * 1.2, 0.16);
                panorama = min(panorama, half3(1.8, 1.8, 1.8));
                half3 cloudReflection = panorama * _SkyReflectionScale;
                half3 skyReflection = lerp(_HorizonColor.rgb * 1.05, cloudReflection, smoothstep(0.0, 0.48, reflectDir.y));
                half3 color = lerp(waterColor, skyReflection * _ReflectionStrength, saturate(fresnel * _ReflectionStrength * 0.92));

                half3 lightDir = normalize(mainLight.direction);
                half3 halfDir = normalize(lightDir + viewDir);
                half roughness = 1.0 - _Smoothness;
                half specPower = lerp(500.0, 40.0, roughness);
                half specular = pow(saturate(dot(normalWS, halfDir)), specPower) * _SunSpecular * 0.35;
                half broad = pow(saturate(dot(normalWS, halfDir)), 20.0) * 0.05;

                // Sun glitter follows the real sun reflection direction
                // instead of a hard-coded fake path, and the foam noise
                // breaks the highlight into sparkles rather than a white blob.
                half3 glitterDir = normalize(-lightDir);
                half sunAlignment = saturate(dot(reflectDir, glitterDir));
                half sparkleNoise = SAMPLE_TEXTURE2D(_FoamMap, sampler_FoamMap, input.positionWS.xz * 0.9 + _Time.y * float2(0.015, -0.02)).r;
                half glitter = pow(sunAlignment, 720.0) * _SunSpecular * (0.12 + sparkleNoise * 0.85) * 0.55;
                half sunGlow = pow(sunAlignment, 20.0) * 0.03;
                color += mainLight.color * (specular + broad + glitter + sunGlow) * lerp(0.5, 1.0, shadow);

                // Two noise octaves stop the shoreline foam from reading as
                // a solid painted ring around every island.
                half shoreNoise = SAMPLE_TEXTURE2D(_FoamMap, sampler_FoamMap, input.positionWS.xz * 0.11 + _Time.y * float2(0.02, -0.015)).r;
                half shoreDetail = SAMPLE_TEXTURE2D(_FoamMap, sampler_FoamMap, input.positionWS.xz * 0.37 - _Time.y * float2(0.012, 0.018)).r;
                half shore = 1.0 - smoothstep(0.0, max(0.05, _FoamDepth), waterDepth);
                shore *= smoothstep(0.34, 0.78, shoreNoise * 0.68 + shoreDetail * 0.32 + 0.05);
                half crestNoise = SAMPLE_TEXTURE2D(_FoamMap, sampler_FoamMap, input.positionWS.xz * 0.48 + _Time.y * float2(0.03, -0.035)).r;
                half crest = smoothstep(0.28, 0.55, input.waveHeight) * smoothstep(0.38, 0.72, crestNoise);
                half foam = saturate(shore * 1.05 + crest * 0.42) * _FoamStrength;
                color = lerp(color, _FoamColor.rgb, foam);

                color = MixFog(color, input.fogFactor);
                // Shallow water becomes translucent, letting the island's
                // sand show through. Foam and deep water stay opaque.
                half alpha = lerp(0.52f, 1.0f, saturate(waterDepth / 5.0f));
                alpha = saturate(alpha + foam * 0.6f);
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
