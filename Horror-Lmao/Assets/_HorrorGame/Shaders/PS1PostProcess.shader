Shader "HorrorGame/PS1PostProcess"
{
    Properties
    {
        [PerRendererData] _MainTex("Render Texture", 2D) = "white" {}
        _Color("Tint", Color) = (1,1,1,1)
        _ColorLevels("PS1 Color Depth Levels", Range(8, 64)) = 32.0
        _DitherStrength("Bayer 4x4 Dither Strength", Range(0, 1)) = 0.35
        _ScanlineIntensity("CRT Scanline Intensity", Range(0, 0.5)) = 0.08
        _VignetteStrength("PS1 Vignette", Range(0, 1)) = 0.20
        _VhsBleed("VHS RGB Bleed", Range(0, 0.02)) = 0.0014
        _VhsNoise("VHS Static Grain", Range(0, 0.2)) = 0.018
        _VhsTracking("VHS Tracking Glitch", Range(0, 1)) = 0.08
        _TerrorIntensity("Dynamic Chase Terror", Range(0, 1)) = 0.0
        _BrightnessBoost("Shadow Visibility Lift", Range(0.5, 2.0)) = 1.12
        _PixelRes("Virtual Resolution", Vector) = (480, 270, 0, 0)
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _ColorLevels;
                float _DitherStrength;
                float _ScanlineIntensity;
                float _VignetteStrength;
                float _VhsBleed;
                float _VhsNoise;
                float _VhsTracking;
                float _TerrorIntensity;
                float _BrightnessBoost;
                float4 _PixelRes;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                half4 color       : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                half4 color       : COLOR;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                OUT.color = IN.color * _Color;
                return OUT;
            }

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Bayer4x4(int2 p)
            {
                int x = p.x & 3;
                int y = p.y & 3;
                int idx = y * 4 + x;
                static const float bayer[16] =
                {
                     0.0/16.0,  8.0/16.0,  2.0/16.0, 10.0/16.0,
                    12.0/16.0,  4.0/16.0, 14.0/16.0,  6.0/16.0,
                     3.0/16.0, 11.0/16.0,  1.0/16.0,  9.0/16.0,
                    15.0/16.0,  7.0/16.0, 13.0/16.0,  5.0/16.0
                };
                return bayer[idx] - 0.5;
            }

            float3 LinearToSRGBApprox(float3 lin)
            {
                return pow(max(lin, 0.0), 1.0 / 2.2);
            }

            float3 SRGBToLinearApprox(float3 srgb)
            {
                return pow(max(srgb, 0.0), 2.2);
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float t = _Time.y;
                float terror = saturate(_TerrorIntensity);

                // Subtle VHS horizontal tracking band (calm during exploration, spikes during chase!)
                float2 uv = IN.uv;
                float trackY = frac(t * (0.10 + terror * 0.42));
                float band = smoothstep(0.032 + terror * 0.04, 0.0, abs(uv.y - trackY));
                float jitterLine = (Hash21(float2(floor(uv.y * 120.0), floor(t * 24.0))) - 0.5);
                uv.x += band * jitterLine * (0.004 + terror * 0.022) * (_VhsTracking + terror);

                // Subtle bottom VHS tape head-switch edge
                float bottomTear = smoothstep(0.015, 0.0, uv.y);
                uv.x += bottomTear * sin(t * 36.0 + uv.y * 160.0) * 0.003;

                // Snap UV to virtual PS1 resolution
                float2 res = max(_PixelRes.xy, float2(64.0, 64.0));
                float2 pixelCoord = floor(uv * res);
                float2 snappedUV = (pixelCoord + 0.5) / res;

                // Subtle VHS RGB chromatic bleed
                float bleed = _VhsBleed * (1.0 + terror * 3.0) + band * terror * 0.003;
                float r = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, saturate(snappedUV + float2(bleed, 0.0))).r;
                float g = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, saturate(snappedUV)).g;
                float b = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, saturate(snappedUV - float2(bleed, 0.0))).b;

                // Convert Linear -> perceptual sRGB BEFORE applying PS1 quantization, Bayer dither, scanlines & VHS grain!
                // This prevents dark horror shadows from crushing to pure #000000 black!
                float3 srgb = LinearToSRGBApprox(float3(r, g, b) * IN.color.rgb);

                // Gentle visibility lift so unlit walls/furniture remain readable in dark rooms
                srgb = saturate(srgb * _BrightnessBoost + 0.018);

                // Clean monochrome VHS tape grain
                float snow = (Hash21(pixelCoord + floor(t * 24.0) * 17.3) - 0.5);
                srgb += snow * (_VhsNoise + terror * 0.05);
                srgb += band * saturate(snow) * (0.03 + terror * 0.14);

                // Gentle CRT scanlines
                float scan = sin(IN.uv.y * res.y * 3.14159265) * 0.5 + 0.5;
                srgb *= lerp(1.0, 1.0 - _ScanlineIntensity, scan);

                // Gentle corner vignette
                float2 centered = IN.uv * 2.0 - 1.0;
                float vig = 1.0 - dot(centered, centered) * (_VignetteStrength + terror * 0.12);
                srgb *= saturate(vig);

                // Authentic PS1 5-bit (32-level) perceptual color quantization + Bayer 4x4 ordered dithering
                float dither = Bayer4x4(int2(pixelCoord)) * (_DitherStrength / _ColorLevels);
                srgb = floor(saturate(srgb + dither) * _ColorLevels + 0.5) / _ColorLevels;

                // Convert back sRGB -> Linear for Unity's Linear Render Pipeline output!
                float3 finalLinear = SRGBToLinearApprox(srgb);
                return half4(finalLinear, 1.0);
            }
            ENDHLSL
        }
    }
}
