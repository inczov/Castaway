Shader "Castaway/Cloth"
{
    Properties
    {
        _BaseMap ("Cloth Albedo", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (0.92, 0.88, 0.78, 1)
        _NormalMap ("Normal", 2D) = "bump" {}
        _NormalStrength ("Normal Strength", Range(0, 2)) = 0.6
        _Smoothness ("Smoothness", Range(0, 1)) = 0.12
        _WindStrength ("Wind Strength", Range(0, 1)) = 0.14
        _WindSpeed ("Wind Speed", Range(0, 4)) = 1.7
        _RippleScale ("Ripple Scale", Range(0, 4)) = 1.4
        _FlutterHorizontal ("Flutter From Left Edge", Range(0, 1)) = 0
        _Belly ("Sail Belly", Range(0, 1)) = 0.24
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
        }
        LOD 250
        Cull Off

        Pass
        {
            Name "ClothForward"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_NormalMap);
            SAMPLER(sampler_NormalMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _NormalStrength;
                half _Smoothness;
                half _WindStrength;
                half _WindSpeed;
                half _RippleScale;
                half _FlutterHorizontal;
                half _Belly;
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
                float fogFactor : TEXCOORD4;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 positionOS = input.positionOS.xyz;
                // Sails are pinned along the yard (top), pennants along the
                // mast (left). Pick the correct free edge for the flutter.
                float heightMask = lerp(saturate(1.0 - input.uv.y), saturate(input.uv.x), _FlutterHorizontal);
                float wave = sin(_Time.y * _WindSpeed + positionOS.x * _RippleScale + positionOS.y * 1.7);
                float wave2 = sin(_Time.y * (_WindSpeed * 1.37) - positionOS.y * 2.1 + positionOS.x * 0.7);
                positionOS.z += (wave * 0.7 + wave2 * 0.3) * _WindStrength * heightMask;
                positionOS.x += wave2 * _WindStrength * 0.25 * heightMask;

                // Belly of the sail: the canvas is not a flat card in the wind.
                float belly = sin(saturate(input.uv.x) * PI) * sin(saturate(input.uv.y) * PI);
                positionOS.z += belly * _Belly;

                VertexPositionInputs positionInputs = GetVertexPositionInputs(positionOS);
                VertexNormalInputs normalInputs = GetVertexNormalInputs(input.normalOS, input.tangentOS);
                output.positionCS = positionInputs.positionCS;
                output.positionWS = positionInputs.positionWS;
                output.normalWS = normalInputs.normalWS;
                output.tangentWS = float4(normalInputs.tangentWS, input.tangentOS.w);
                output.uv = input.uv;
                output.fogFactor = ComputeFogFactor(positionInputs.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input, half facing : VFACE) : SV_Target
            {
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, input.uv), _NormalStrength);
                half3 normalWS = normalize(input.normalWS);
                half3 tangentWS = normalize(input.tangentWS.xyz);
                half3 bitangentWS = normalize(cross(normalWS, tangentWS)) * input.tangentWS.w;
                normalWS = normalize(tangentWS * normalTS.x + bitangentWS * normalTS.y + normalWS * normalTS.z);
                if (facing < 0)
                {
                    normalWS = -normalWS;
                }

                Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half3 lightDir = normalize(mainLight.direction);
                half ndl = saturate(dot(normalWS, lightDir));
                half3 diffuse = mainLight.color * ndl;

                // Sails glow when the sun is behind them: a cheap translucency
                // term keeps the canvas warm and readable against the sea.
                half3 backlight = saturate(dot(-normalWS, lightDir)) * 0.32;
                half3 ambient = SampleSH(normalWS) * 1.35 + 0.04;
                half3 viewDir = SafeNormalize(GetWorldSpaceViewDir(input.positionWS));
                half3 halfDir = normalize(lightDir + viewDir);
                half spec = pow(saturate(dot(normalWS, halfDir)), 32.0) * _Smoothness * 0.22;
                half3 color = albedo * (diffuse + ambient + backlight) + mainLight.color * spec;
                color = MixFog(color, input.fogFactor);
                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
