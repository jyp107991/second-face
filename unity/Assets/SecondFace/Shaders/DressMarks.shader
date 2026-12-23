// What lies flat on the ground of a place (Game PlaceDressing): stains, soot, drifted dust, cracks, gravel, painted lines, the
// dark under things. Quads of one mesh a cell, cells of one sheet (Textures/Dress/marks.png, 4 x 4), blended over the floor
// and lit as it is. The vertices are SecondFace/Dress's: the tint (colour, sRGB), its strength (alpha), and in uv1 whether its ground is lifted over the terrain (z) and how wet it is (w).
Shader "SecondFace/Dress Marks"
{
    Properties
    {
        [NoScaleOffset] _Sheet ("Marks", 2D) = "black" {}
    }
    SubShader
    {
        // (straight after the ground, as it is lifted; on decks and indoor floors a second material draws them late, not lifted)
        Tags { "Queue" = "Geometry-85" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_Sheet); SAMPLER(sampler_Sheet);

            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; half4 more : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; half4 tint : TEXCOORD2; half2 wetFog : TEXCOORD3; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                float3 toCam = _WorldSpaceCameraPos - ws;
                float dist = length(toCam);
                o.positionWS = ws;   // (as SecondFace/Ground: its shadows are looked up where it truly lies)
                ws += toCam / max(dist, 1e-3) * (0.055 + 0.0055 * dist) * v.more.z;   // (over SecondFace/Ground, which is lifted as much less; indoors neither is)
                o.positionCS = TransformWorldToHClip(ws);
                o.uv = v.uv;
                o.tint = half4(SRGBToLinear(v.color.rgb), v.color.a);
                o.wetFog = half2(v.more.w, ComputeFogFactor(o.positionCS.z));
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_Sheet, sampler_Sheet, i.uv);
                half a = t.a * i.tint.a;
                clip(a - 0.004h);

                InputData input = (InputData)0;
                input.positionWS = i.positionWS;
                input.positionCS = i.positionCS;
                input.normalWS = half3(0, 1, 0);
                input.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                input.shadowCoord = TransformWorldToShadowCoord(i.positionWS + _MainLightPosition.xyz * (0.01 + 0.0012 * distance(_WorldSpaceCameraPos, i.positionWS)));
                input.fogCoord = i.wetFog.y;
                input.bakedGI = SampleSH(half3(0, 1, 0));
                input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                input.shadowMask = half4(1, 1, 1, 1);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = saturate(t.rgb * 2.0h * i.tint.rgb);
                surface.smoothness = lerp(0.12h, 0.92h, i.wetFog.x);
                surface.occlusion = 1;
                surface.normalTS = half3(0, 0, 1);
                surface.alpha = a;
                half4 colour = UniversalFragmentPBR(input, surface);
                colour.rgb = MixFog(colour.rgb, i.wetFog.y);
                return half4(colour.rgb, a);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
