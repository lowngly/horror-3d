Shader "HorrorGame/PS1Lit"
{
    Properties
    {
        [MainTexture] _BaseMap("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor("Color", Color) = (1,1,1,1)
        _EmissionColor("Emission Color", Color) = (0,0,0,1)
        _EmissionMap("Emission Map", 2D) = "white" {}
        _Cutoff("Alpha Cutoff", Range(0, 1)) = 0.0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull Mode", Float) = 2
        [Header(PS1 Authentic Effects)]
        _VertexSnapX("Vertex Snap Grid X (0=Off)", Range(0, 640)) = 0.0
        _VertexSnapY("Vertex Snap Grid Y (0=Off)", Range(0, 480)) = 0.0
        _AffineIntensity("Affine Texture Warp", Range(0, 1)) = 0.0
        _WorldUVScale("World-Space UV Scale (0=Mesh UV)", Range(0, 2)) = 0.0
        _AmbientBoost("PS1 Ambient Floor", Range(0, 0.5)) = 0.095
        _LightGain("PS1 Light Gain", Range(0.5, 4.0)) = 1.35
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }

            Cull [_Cull]
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_EmissionMap);
            SAMPLER(sampler_EmissionMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _EmissionColor;
                half _Cutoff;
                float _VertexSnapX;
                float _VertexSnapY;
                float _AffineIntensity;
                float _WorldUVScale;
                half _AmbientBoost;
                half _LightGain;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uvPersp    : TEXCOORD0;
                noperspective float2 uvAffine : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                float3 normalWS   : TEXCOORD3;
                float fogCoord    : TEXCOORD4;
                float viewDist    : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);

                // Optional PS1 Clip-Space Vertex Snapping (OFF on flat walls/floors so zero edge/depth blinking!)
                float4 clipPos = posInputs.positionCS;
                if (_VertexSnapX > 1.0 && _VertexSnapY > 1.0 && clipPos.w > 0.6)
                {
                    float snapFade = smoothstep(0.6, 2.8, clipPos.w);
                    float2 ndc = clipPos.xy / clipPos.w;
                    float2 grid = float2(_VertexSnapX, _VertexSnapY);
                    float2 snappedNdc = floor(ndc * grid + 0.5) / grid;
                    clipPos.xy = lerp(ndc, snappedNdc, snapFade) * clipPos.w;
                }

                OUT.positionCS = clipPos;
                float2 transformedUV = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.uvPersp = transformedUV;
                OUT.uvAffine = transformedUV;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normInputs.normalWS;
                OUT.fogCoord = ComputeFogFactor(clipPos.z);
                OUT.viewDist = max(clipPos.w, 0.0);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                float3 normalWS = normalize(IN.normalWS);

                // Seamless World-Space Box UV for walls, headers, floors & ceilings
                float2 uv;
                if (_WorldUVScale > 0.001)
                {
                    float3 an = abs(normalWS);
                    if (an.y >= an.x && an.y >= an.z)
                        uv = IN.positionWS.xz * _WorldUVScale;
                    else if (an.x >= an.z)
                        uv = IN.positionWS.zy * _WorldUVScale;
                    else
                        uv = IN.positionWS.xy * _WorldUVScale;
                }
                else
                {
                    float safeAffine = _AffineIntensity * smoothstep(1.5, 5.0, IN.viewDist);
                    uv = lerp(IN.uvPersp, IN.uvAffine, safeAffine);
                }

                half4 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv) * _BaseColor;

                if (_Cutoff > 0.001)
                {
                    clip(texCol.a - _Cutoff);
                }

                InputData inputData = (InputData)0;
                inputData.positionWS = IN.positionWS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(IN.positionWS);
                inputData.shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(IN.positionCS);

                Light mainLight = GetMainLight(inputData.shadowCoord);
                half NdotL = saturate(dot(normalWS, mainLight.direction));
                half3 lighting = SampleSH(normalWS) + half3(_AmbientBoost, _AmbientBoost, _AmbientBoost);
                lighting += mainLight.color * (NdotL * mainLight.distanceAttenuation * mainLight.shadowAttenuation) * _LightGain;

                #if defined(_ADDITIONAL_LIGHTS)
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light addLight = GetAdditionalLight(lightIndex, inputData.positionWS, half4(1, 1, 1, 1));
                    half addNdotL = saturate(dot(normalWS, addLight.direction));
                    half wrapped = saturate((dot(normalWS, addLight.direction) + 0.20) / 1.20);
                    lighting += addLight.color * (max(addNdotL, wrapped * 0.80) * addLight.distanceAttenuation * addLight.shadowAttenuation) * _LightGain;
                LIGHT_LOOP_END
                #endif

                half3 emission = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, uv).rgb * _EmissionColor.rgb;
                half3 finalRGB = texCol.rgb * lighting + emission;

                finalRGB = MixFog(finalRGB, IN.fogCoord);
                return half4(finalRGB, 1.0);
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
            Cull Back

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            // Exact same UnityPerMaterial CBUFFER as UniversalForward so SRP Batcher stays 100% valid!
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _EmissionColor;
                half _Cutoff;
                float _VertexSnapX;
                float _VertexSnapY;
                float _AffineIntensity;
                float _WorldUVScale;
                half _AmbientBoost;
                half _LightGain;
            CBUFFER_END

            float3 _LightDirection;
            float3 _LightPosition;

            struct ShadowAttr
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct ShadowVary
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            ShadowVary ShadowVert(ShadowAttr IN)
            {
                ShadowVary OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 normWS = TransformObjectToWorldNormal(IN.normalOS);

                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirWS = normalize(_LightPosition - posWS);
                #else
                    float3 lightDirWS = _LightDirection;
                #endif

                float4 posCS = TransformWorldToHClip(ApplyShadowBias(posWS, normWS, lightDirWS));
                #if UNITY_REVERSED_Z
                    posCS.z = min(posCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    posCS.z = max(posCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                OUT.positionCS = posCS;
                return OUT;
            }

            half4 ShadowFrag(ShadowVary IN) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
