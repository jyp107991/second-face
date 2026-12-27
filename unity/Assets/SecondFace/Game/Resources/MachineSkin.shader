// A machine's plating, its sheath, its brass and its glass (Game/Play/MachineShell.cs, Core Machines): the colour, the bare edges, the metal and the
// gloss are the mesh's own, point by point (tools/unity/people/machine.py), so one material draws all of it. What time has done lies over them by the
// place on the body at rest: edges rubbed to the steel, scratches, rust in patches, dirt heaviest at the feet. Lit as the people are (Shaders/Person).
// In a Resources folder: a material made in code names no asset, and a build would keep none of its variants.
Shader "SecondFace/Machine"
{
    Properties
    {
        _Grime ("Grime", Range(0, 1)) = 0
        _Wear ("Wear", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half _Grime;
            half _Wear;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            half4 color : COLOR;       // the colour's square root (linear light), the bare edge
            float3 stuff : TEXCOORD0;  // metal, smoothness, glass
            float3 rest : TEXCOORD1;   // the place on the body at rest (m)
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        float Hash(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
        float Noise(float3 x)
        {
            float3 i = floor(x), f = frac(x);
            f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                        lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float3 rest : TEXCOORD2;
                half4 color : TEXCOORD3;
                half4 stuff : TEXCOORD4;   // metal, smoothness, glass, fog
            };

            Varyings Vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.rest = v.rest;
                o.color = v.color;
                o.stuff = half4(v.stuff, ComputeFogFactor(o.positionCS.z));
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 albedo = i.color.rgb * i.color.rgb;
                half metal = i.stuff.x, smoothness = i.stuff.y, glass = i.stuff.z;
                half solid = 1.0h - saturate(glass * 2.0h);
                half fine = (half)Noise(i.rest * 160.0), broad = (half)Noise(i.rest * 21.0 + 3.1), wide = (half)Noise(i.rest * 7.0 + 9.7);
                // the edges, rubbed to the steel (a new one has them only just lighter), and scratches along the plates
                half scratch = saturate(((half)Noise(i.rest * float3(310.0, 24.0, 310.0)) - 0.86h) * 9.0h) * saturate(broad * 2.0h - 0.7h) * solid;
                half bare = saturate(i.color.a * (0.25h + 1.4h * _Wear * (0.35h + fine)) + scratch * _Wear * 0.8h);
                albedo = lerp(albedo, half3(0.44h, 0.43h, 0.42h), bare);
                metal = lerp(metal, 0.9h, bare);
                smoothness = lerp(smoothness, 0.55h, bare);
                // the paint gone dull and uneven, and rust where it broke
                albedo *= 1.0h - 0.22h * _Wear * (wide - 0.3h) * solid;
                half rust = saturate((broad * 0.7h + fine * 0.3h - (0.98h - 0.42h * _Wear)) * 7.0h) * solid * saturate(i.stuff.x * 4.0h);
                albedo = lerp(albedo, half3(0.115h, 0.05h, 0.022h) * (0.6h + 0.8h * fine), rust);
                metal *= 1.0h - rust;
                smoothness *= 1.0h - 0.75h * rust;
                // dirt, heaviest at the feet, in patches; the glass is wiped
                half hem = pow(saturate(1.0h - (half)i.rest.y * 1.4h), 1.5h);
                half g = saturate(_Grime * (0.5h + 0.7h * hem) * (0.45h + 0.9h * wide)) * (0.3h + 0.7h * solid);
                albedo = lerp(albedo, albedo * 0.5h + half3(0.3h, 0.25h, 0.19h) * 0.3h, g * solid);
                smoothness *= 1.0h - 0.55h * g;
                metal *= 1.0h - 0.6h * g;

                InputData input = (InputData)0;
                input.positionWS = i.positionWS;
                input.positionCS = i.positionCS;
                input.normalWS = NormalizeNormalPerPixel(i.normalWS);
                input.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                input.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                input.fogCoord = i.stuff.w;
                input.bakedGI = SampleSH(input.normalWS);
                input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                input.shadowMask = half4(1, 1, 1, 1);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo;
                surface.metallic = metal;
                surface.smoothness = smoothness;
                surface.occlusion = 1;
                surface.normalTS = half3(0, 0, 1);
                surface.alpha = 1;
                half4 colour = UniversalFragmentPBR(input, surface);
                return half4(MixFog(colour.rgb, i.stuff.w), 1);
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

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            float4 Vert(Attributes v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                float3 n = TransformObjectToWorldNormal(v.normalOS);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 l = normalize(_LightPosition - ws);
                #else
                    float3 l = _LightDirection;
                #endif
                float4 cs = TransformWorldToHClip(ApplyShadowBias(ws, n, l));
                #if UNITY_REVERSED_Z
                    cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return cs;
            }

            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            float4 Vert(Attributes v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); return TransformObjectToHClip(v.positionOS.xyz); }
            half Frag(float4 at : SV_POSITION) : SV_Target { return at.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT

            struct Varyings { float4 positionCS : SV_POSITION; half3 normalWS : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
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
