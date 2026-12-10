Shader "Castaway/Sky"
{
    Properties
    {
        _TexDay ("Day Panorama", 2D) = "white" {}
        _TexSunset ("Sunset Panorama", 2D) = "white" {}
        _TexNight ("Night Panorama", 2D) = "white" {}
        _Sunset ("Sunset Blend", Range(0, 1)) = 0
        _Night ("Night Blend", Range(0, 1)) = 0
        _Exposure ("Exposure", Float) = 1
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Rotation ("Rotation", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Background"
            "RenderType" = "Background"
            "PreviewType" = "Skybox"
        }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _TexDay;
            sampler2D _TexSunset;
            sampler2D _TexNight;
            half _Sunset;
            half _Night;
            half _Exposure;
            half4 _Tint;
            half _Rotation;

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            v2f Vert(appdata input)
            {
                v2f output;
                output.positionCS = UnityObjectToClipPos(input.vertex);
                output.direction = input.vertex.xyz;
                return output;
            }

            half4 Frag(v2f input) : SV_Target
            {
                float3 direction = normalize(input.direction);
                float u = atan2(direction.z, direction.x) * (1.0 / 6.2831853) + 0.5 + _Rotation;
                float v = asin(clamp(direction.y, -1.0, 1.0)) * (1.0 / 3.14159265) + 0.5;
                float2 uv = float2(u, v);

                half3 day = tex2D(_TexDay, uv).rgb;
                half3 sunset = tex2D(_TexSunset, uv).rgb;
                half3 night = tex2D(_TexNight, uv).rgb;

                half3 color = lerp(day, sunset, saturate(_Sunset));
                color = lerp(color, night, saturate(_Night));
                color *= _Tint.rgb * _Exposure;
                return half4(color, 1.0);
            }
            ENDCG
        }
    }
    FallBack Off
}
