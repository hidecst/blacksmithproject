Shader "BlacksmithDream/SkyboxGradient"
{
    Properties
    {
        _TopColor ("Sky Zenith Color", Color) = (0.31, 0.65, 0.93, 1)
        _HorizonColor ("Horizon Color", Color) = (0.80, 0.93, 0.99, 1)
        _BottomColor ("Ground Horizon Haze", Color) = (0.58, 0.77, 0.48, 1)
        _TopExponent ("Sky Falloff", Range(0.2, 4.0)) = 0.85
        _BottomExponent ("Bottom Falloff", Range(0.2, 4.0)) = 1.2
        _SunColor ("Sun Glow Color", Color) = (1.0, 0.96, 0.82, 1)
        _SunGlowStrength ("Sun Glow Strength", Range(0, 1)) = 0.28
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Background"
            "RenderType" = "Background"
            "PreviewType" = "Skybox"
            "RenderPipeline" = "UniversalPipeline"
        }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dirWS      : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _HorizonColor;
                half4 _BottomColor;
                half  _TopExponent;
                half  _BottomExponent;
                half4 _SunColor;
                half  _SunGlowStrength;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.dirWS = normalize(IN.positionOS.xyz);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 dir = normalize(IN.dirWS);
                float h = dir.y;

                half3 col;
                if (h >= 0.0)
                {
                    float t = pow(saturate(h), _TopExponent);
                    col = lerp(_HorizonColor.rgb, _TopColor.rgb, t);
                }
                else
                {
                    float t = pow(saturate(-h), _BottomExponent);
                    col = lerp(_HorizonColor.rgb, _BottomColor.rgb, t);
                }

                // Subtle warm sun halo aligned with main directional light
                Light mainLight = GetMainLight();
                float sunDot = saturate(dot(dir, normalize(mainLight.direction)));
                float halo = pow(sunDot, 20.0) * _SunGlowStrength;
                col += _SunColor.rgb * halo;

                return half4(col, 1.0h);
            }
            ENDHLSL
        }
    }
}
