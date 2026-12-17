Shader "WaveProject/Courier Palette Lit"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [PerRendererData] _CourierMask ("Shade, region + reference UV, flash protection", 2D) = "black" {}
        _Palette ("Outfit colors", 2D) = "white" {}
        [HideInInspector] _MaskTex ("Lighting mask", 2D) = "white" {}
        [HideInInspector] _NormalMap ("Normal", 2D) = "bump" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [PerRendererData] _Outfit ("Hat, jacket, bag, pants", Vector) = (0,0,0,0)
        [PerRendererData] _Boots ("Boots", Float) = 0
        [PerRendererData] _Blood ("Blood", Range(0,1)) = 0
        [PerRendererData] _BloodMap ("Local blood splashes", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "CanUseSpriteAtlas"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
        TEXTURE2D(_Palette);
        SAMPLER(sampler_Palette);
        TEXTURE2D(_CourierMask);
        SAMPLER(sampler_CourierMask);
        TEXTURE2D(_BloodMap);
        SAMPLER(sampler_BloodMap);
        CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            float4 _Outfit;
            float _Boots;
            float _Blood;
        CBUFFER_END

        half4 Recolor(half4 source, float2 uv)
        {
            half4 data = SAMPLE_TEXTURE2D(_CourierMask, sampler_CourierMask, uv);
            // The point-filtered linear mask doubles as the frame's UV map.
            // See CourierBloodUVBaker. Region zero protects hands, weapons and outlines.
            float2 packedUV = round((float2)data.gb * 255.0);
            float columnPair = packedUV.x + 20.0;
            int region = (int)floor(columnPair / 40.0);
            if (region == 0) return source;
            float choice = region == 1 ? _Outfit.x : region == 2 ? _Outfit.y :
                           region == 3 ? _Outfit.z : region == 4 ? _Outfit.w : _Boots;
            float row = choice - 1 + (region == 1 ? 0 : region == 2 ? 3 :
                                      region == 3 ? 6 : region == 4 ? 9 : 11);
            half3 color = source.rgb;
            if (choice > 0.5)
                color = SAMPLE_TEXTURE2D(_Palette, sampler_Palette, float2(data.r, (row + 0.5) / 16.0)).rgb;

            half4 mark = 0;
            if (_Blood > 0)
            {
                // G stores 40 column pairs per region. B stores row * 2 + column parity.
                float rowIndex = floor(packedUV.y * 0.5);
                float column = (columnPair - region * 40.0) * 2.0 + packedUV.y - rowIndex * 2.0;
                float2 bloodUV = (float2(column, rowIndex) + 0.5) / 80.0;
                mark = SAMPLE_TEXTURE2D(_BloodMap, sampler_BloodMap, bloodUV);
            }
            if (mark.a > .5h && _Blood >= mark.b)
            {
                half density = mark.r;
                half layers = saturate(mark.g + (_Blood - mark.b) * (.55h + density * 1.15h));
                half3 stain = lerp(half3(.16,.012,.024), half3(.56,.044,.044), data.r);
                stain *= 1.0h - half3(.61h, .65h, .52h) * layers;
                #ifndef UNITY_COLORSPACE_GAMMA
                    stain = SRGBToLinear(stain);
                #endif
                half opacity = lerp(lerp(.58h, .94h, density), lerp(.98h, 1.0h, density), layers);
                color = lerp(color, stain, opacity);
            }
            source.rgb = lerp(source.rgb, color, data.a);
            return source;
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/ShapeLightShared.hlsl"
            struct Attributes { COMMON_2D_INPUTS half4 color : COLOR; };
            struct Varyings { COMMON_2D_LIT_OUTPUTS half4 color : COLOR; };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Lit2DCommon.hlsl"

            Varyings Vertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings o = CommonLitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half4 pixel = Recolor(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv), input.uv) * input.color;
                SurfaceData2D surface;
                InputData2D lighting;
                InitializeSurfaceData(pixel.rgb, pixel.a, half4(1,1,1,1), half3(0,0,1), surface);
                InitializeInputData(input.uv, input.lightingUV, lighting);
                return CombinedShapeLightShared(surface, lighting);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="NormalsRendering" }
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            struct Attributes { COMMON_2D_NORMALS_INPUTS half4 color : COLOR; };
            struct Varyings { COMMON_2D_NORMALS_OUTPUTS half4 color : COLOR; };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Normals2DCommon.hlsl"

            Varyings Vertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings o = CommonNormalsVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                return CommonNormalsFragment(input, input.color);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            struct Attributes { COMMON_2D_INPUTS half4 color : COLOR; };
            struct Varyings { COMMON_2D_OUTPUTS half4 color : COLOR; };
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"

            Varyings Vertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);
                Varyings o = CommonUnlitVertex(input);
                o.color = input.color * _Color * unity_SpriteColor;
                return o;
            }
            half4 Fragment(Varyings input) : SV_Target
            {
                return Recolor(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv), input.uv) * input.color;
            }
            ENDHLSL
        }
    }
}
