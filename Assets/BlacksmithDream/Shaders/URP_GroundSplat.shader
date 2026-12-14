Shader "BlacksmithDream/URP_GroundSplat"
{
    Properties
    {
        _GrassMap ("Grass BaseColor (Base)", 2D) = "white" {}
        _DirtMap ("Dirt BaseColor (Splat R)", 2D) = "white" {}
        _StoneMap ("Stone Plaza BaseColor (Splat G)", 2D) = "white" {}
        _SplatMap ("Splat Mask (R=Dirt, G=Stone)", 2D) = "black" {}

        _GrassTileMeters ("Grass Tile Size (m)", Float) = 3.8
        _DirtTileMeters ("Dirt Tile Size (m)", Float) = 3.4
        _StoneTileMeters ("Stone Tile Size (m)", Float) = 2.2
        _GroundWorldSize ("Ground World Size (m)", Float) = 48.0

        _GrassTint ("Grass Tint", Color) = (0.96, 0.98, 0.94, 1)
        _DirtTint ("Dirt Tint", Color) = (1, 1, 1, 1)
        _StoneTint ("Stone Tint", Color) = (1, 1, 1, 1)
        _ShadowStrength ("Shadow Strength", Range(0, 1)) = 0.72
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
            "RenderPipeline" = "UniversalPipeline"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float2 splatUV    : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
            };

            TEXTURE2D(_GrassMap); SAMPLER(sampler_GrassMap);
            TEXTURE2D(_DirtMap);  SAMPLER(sampler_DirtMap);
            TEXTURE2D(_StoneMap); SAMPLER(sampler_StoneMap);
            TEXTURE2D(_SplatMap); SAMPLER(sampler_SplatMap);

            CBUFFER_START(UnityPerMaterial)
                float _GrassTileMeters;
                float _DirtTileMeters;
                float _StoneTileMeters;
                float _GroundWorldSize;
                half4 _GrassTint;
                half4 _DirtTint;
                half4 _StoneTint;
                half  _ShadowStrength;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);

                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = NormalizeNormalPerVertex(normInputs.normalWS);
                float worldSize = max(1.0, _GroundWorldSize);
                OUT.splatUV = (posInputs.positionWS.xz / worldSize) + 0.5;
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 xz = IN.positionWS.xz;

                half3 grassCol = SAMPLE_TEXTURE2D(_GrassMap, sampler_GrassMap, xz / max(0.25, _GrassTileMeters)).rgb * _GrassTint.rgb;
                half3 dirtCol  = SAMPLE_TEXTURE2D(_DirtMap,  sampler_DirtMap,  xz / max(0.25, _DirtTileMeters)).rgb  * _DirtTint.rgb;
                half3 stoneCol = SAMPLE_TEXTURE2D(_StoneMap, sampler_StoneMap, xz / max(0.25, _StoneTileMeters)).rgb * _StoneTint.rgb;

                half4 splat = SAMPLE_TEXTURE2D(_SplatMap, sampler_SplatMap, IN.splatUV);
                half dirtW = saturate(splat.r);
                half stoneW = saturate(splat.g);

                // Blend Grass -> Dirt -> StonePlaza smoothly (no harsh 90-degree edges)
                half3 albedo = lerp(grassCol, dirtCol, dirtW);
                albedo = lerp(albedo, stoneCol, stoneW);

                half3 normalWS = normalize(IN.normalWS);

                // Main directional light + URP soft shadows
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half ndl = saturate(dot(normalWS, mainLight.direction));
                half shadowAtten = lerp(1.0h, mainLight.shadowAttenuation, _ShadowStrength);
                half3 diffuse = mainLight.color * (ndl * shadowAtten * mainLight.distanceAttenuation);

                // Ambient hemisphere lighting (matches RenderSettings.ambient*)
                half3 ambient = SampleSH(normalWS);

                // Additional point/spot lights (e.g., warm Forge hearth light)
                half3 addLight = 0;
                #if defined(_ADDITIONAL_LIGHTS)
                uint lightCount = GetAdditionalLightsCount();
                for (uint li = 0u; li < lightCount; ++li)
                {
                    Light l = GetAdditionalLight(li, IN.positionWS);
                    half addNdl = saturate(dot(normalWS, l.direction));
                    addLight += l.color * (addNdl * l.distanceAttenuation * l.shadowAttenuation);
                }
                #endif

                half3 litColor = albedo * (ambient + diffuse + addLight);
                litColor = MixFog(litColor, IN.fogFactor);
                return half4(litColor, 1.0h);
            }
            ENDHLSL
        }
    }

    Fallback "Universal Render Pipeline/Lit"
}
