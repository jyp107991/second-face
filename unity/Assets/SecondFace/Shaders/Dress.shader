// What lies about in a place (Game PlaceDressing makes its meshes from Core DressKit): one mesh a cell, one material, all the
// surfaces in one texture array. The vertices carry everything else, 28 bytes each: the paint (colour, sRGB; a slice of the
// array averages mid grey, so the paint is the colour seen), how much light reaches it (alpha), and in uv1 the slice, its life
// (over a half: it glows, more at night; under: it sways in the wind), its metal and its smoothness.
// _CUT: drawn with holes and from both sides (nets, grass, leaves). It is cut away with the building the player is in
// (_SF_CutMin, _SF_CutMax, _SF_CutHeight), and dissolves between the camera and the player (PlaceReveal), as the city does.
// It casts no shadow itself: the place's one mesh of boxes does (SecondFace/Shade).
Shader "SecondFace/Dress"
{
    Properties
    {
        [NoScaleOffset] _Slices ("Surfaces", 2DArray) = "grey" {}
        [Toggle(_CUT)] _Cut ("Cut out", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D_ARRAY(_Slices); SAMPLER(sampler_Slices);
        float4 _SF_CutMin, _SF_CutMax;
        float _SF_CutHeight;
        float _SF_Night;
        float4 _SF_RevealAt, _SF_RevealFrom;
        CBUFFER_START(UnityPerMaterial)
            half _Cut, _Cull;
        CBUFFER_END

        struct Attributes { float4 positionOS : POSITION; half3 normalOS : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; half4 more : TEXCOORD1; };

        float3 Stand(Attributes v)
        {
            float3 p = TransformObjectToWorld(v.positionOS.xyz);
            float sway = max(0.0, 0.5 - v.more.y) * 0.24;
            if (sway > 0.001)
            {
                float t = _Time.y; float a = v.positionOS.x * 0.7 + v.positionOS.z * 0.5;
                p.xz += sway * float2(sin(t * 1.7 + a) + 0.4 * sin(t * 4.3 + a * 3.0), 0.6 * cos(t * 1.3 + a * 1.3));
            }
            return p;
        }

        void Cut(float3 p, float4 positionCS)
        {
            if (_SF_CutMax.w > 0.5 && p.y > _SF_CutHeight + 0.5 && p.y < _SF_CutMax.y + 4.0
                && p.x > _SF_CutMin.x - 0.4 && p.x < _SF_CutMax.x + 0.4 && p.z > _SF_CutMin.z - 0.4 && p.z < _SF_CutMax.z + 0.4)
                clip(-1);
            if (_SF_RevealAt.w <= 0.0 || p.y < _SF_RevealAt.y + 0.1) return;
            float3 toPlayer = _SF_RevealAt.xyz - _SF_RevealFrom.xyz;
            float span = length(toPlayer);
            if (span < 0.5) return;
            float3 dir = toPlayer / span, d = p - _SF_RevealFrom.xyz;
            float along = dot(d, dir);
            if (along <= 0.0 || along > span - 0.4) return;
            float radius = _SF_RevealAt.w * lerp(0.45, 1.0, saturate(along / span));
            float fade = 1.0 - smoothstep(radius * 0.65, radius, length(d - dir * along));
            if (fade > frac(52.9829189 * frac(dot(positionCS.xy, float2(0.06711056, 0.00583715))))) clip(-1);
        }

        // Whether a leaf, a blade or a cord is here. A smaller copy of the picture has its holes averaged in, so what is thin falls under the cut and
        // is lost with the distance: its alpha is raised a little for every copy down. (The importer's own mend, coverage kept, is measured over the
        // whole sheet, most of it solid: it filled the leaves in, and a shrub was a cabbage.)
        void Holes(half a, float2 uv)
        {
            float2 x = ddx(uv) * 512.0, y = ddy(uv) * 512.0;
            clip(a * (1.0 + 0.09 * max(0.0, log2(max(1e-6, max(dot(x, x), dot(y, y)))))) - 0.42);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma require 2darray
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _ _CUT
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half4 paint : TEXCOORD3;
                half4 more : TEXCOORD4;   // glow, metal, smooth, fog
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = Stand(v);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = float3(v.uv, floor(v.more.x * 255.0 + 0.5));
                o.paint = half4(SRGBToLinear(v.color.rgb) * 2.0h, v.color.a);
                o.more = half4(max(0.0h, v.more.y * 255.0h - 128.0h) * (4.0h / 127.0h), v.more.zw, ComputeFogFactor(o.positionCS.z));
                return o;
            }

            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                Cut(i.positionWS, i.positionCS);
                half4 t = SAMPLE_TEXTURE2D_ARRAY(_Slices, sampler_Slices, i.uv.xy, i.uv.z);
                #if defined(_CUT)
                    Holes(t.a, i.uv.xy);
                    half3 normalWS = normalize(i.normalWS);
                #else
                    half3 normalWS = normalize(i.normalWS) * (front ? 1.0h : -1.0h);
                #endif
                #if defined(_CUT)
                    half3 albedo = t.rgb * i.paint.rgb;
                #else
                    half3 albedo = t.rgb * lerp(half3(1, 1, 1), i.paint.rgb, t.a);   // (bare metal and rust under chipped paint keep their own colour)
                #endif

                InputData input = (InputData)0;
                input.positionWS = i.positionWS;
                input.positionCS = i.positionCS;
                input.normalWS = normalWS;
                input.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                // (the boxes that cast stand a little proud of what they stand for: a step towards the light, or a thing lies in its own shade)
                input.shadowCoord = TransformWorldToShadowCoord(i.positionWS + normalWS * 0.06 + _MainLightPosition.xyz * 0.2);
                input.fogCoord = i.more.w;
                input.bakedGI = SampleSH(normalWS);
                input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                input.shadowMask = half4(1, 1, 1, 1);

                SurfaceData surface = (SurfaceData)0;
                albedo *= 0.38h / max(0.38h, max(albedo.r, max(albedo.g, albedo.b)));   // (nothing out here is whiter than 0.65 on the screen: it burnt out at noon)
                surface.albedo = saturate(albedo) * lerp(0.72h, 1.0h, i.paint.a);
                surface.metallic = i.more.y;
                surface.smoothness = i.more.z;
                surface.occlusion = i.paint.a;
                surface.normalTS = half3(0, 0, 1);
                surface.alpha = 1;
                half night = (half)saturate(_SF_Night);
                surface.emission = i.paint.rgb * t.rgb * i.more.x * lerp(saturate(i.more.x - 1.0h) * 0.35h, 1.5h, night);   // (a fire is seen by day, a lit window is not)

                half4 colour = UniversalFragmentPBR(input, surface);
                colour.rgb = MixFog(colour.rgb, i.more.w);
                return half4(colour.rgb, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma require 2darray
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _ _CUT

            struct Varyings { float4 positionCS : SV_POSITION; float3 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = Stand(v);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = float3(v.uv, floor(v.more.x * 255.0 + 0.5));
                return o;
            }

            half Frag(Varyings i) : SV_Target
            {
                Cut(i.positionWS, i.positionCS);
                #if defined(_CUT)
                    Holes(SAMPLE_TEXTURE2D_ARRAY(_Slices, sampler_Slices, i.uv.xy, i.uv.z).a, i.uv.xy);
                #endif
                return i.positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma require 2darray
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _ _CUT
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT

            struct Varyings { float4 positionCS : SV_POSITION; float3 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; half3 normalWS : TEXCOORD2; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = Stand(v);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = float3(v.uv, floor(v.more.x * 255.0 + 0.5));
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                Cut(i.positionWS, i.positionCS);
                #if defined(_CUT)
                    Holes(SAMPLE_TEXTURE2D_ARRAY(_Slices, sampler_Slices, i.uv.xy, i.uv.z).a, i.uv.xy);
                #endif
                float3 n = normalize(i.normalWS);
                #if defined(_GBUFFER_NORMALS_OCT)
                    float2 oct = PackNormalOctQuadEncode(n);
                    return half4(PackFloat2To888(saturate(oct * 0.5 + 0.5)), 0);
                #else
                    return half4(n, 0);
                #endif
            }
            ENDHLSL
        }
    }
    Fallback Off
}
