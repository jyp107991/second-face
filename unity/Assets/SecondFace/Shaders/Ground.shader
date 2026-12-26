// The floors of places (docs/UNITY_PRACTICES.md: one draw a surface): a library surface laid as people lay it and used
// as they use it. Over the texture, from one packed noise sheet (Textures/Dress/ground.png, tools/unity/
// dress_textures.py: R broad patches, G cracks, B stains, A grit): slabs with joints between them (_Slab), each a little
// its own shade, dirt and weeds in the joints; cracks; stains; broad and middling shade, and the texture laid a second way
// where the noise says, so nothing repeats before the eye. The vertices say what the place knows, as what is missing (white:
// nothing): 1 - R wear where people walk (paler, smoother), 1 - G grime at the foot of walls, 1 - B wet. Alpha and _Decay
// as in SecondFace/Road. The pattern lies in the mesh's own metres (uv): the world's origin moves under a place, its floor
// does not.
Shader "SecondFace/Ground"
{
    Properties
    {
        _BaseMap ("Albedo", 2D) = "white" {}
        _BumpMap ("Normal", 2D) = "bump" {}
        _MaskMap ("Mask (metallic, occlusion, height, smoothness)", 2D) = "grey" {}
        _NoiseMap ("Patches, cracks, stains, grit", 2D) = "grey" {}
        _Tile ("Metres per tile", Float) = 4
        _Decay ("Decay (holes in the surface)", Range(0, 1)) = 0
        [ToggleUI] _Laid ("Laid in its place: writes depth (nothing lies under it, or its own floor)", Float) = 0
        _Raise ("Lifted to the camera, over the terrain", Range(0, 1)) = 1
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Mean ("The texture's mean colour", Color) = (0.5, 0.5, 0.5, 1)
        _Lift ("Brightness", Float) = 1
        _Calm ("Pattern calmed towards the mean", Range(0, 1)) = 0
        _Turn ("Laid a second way", Range(0, 1)) = 1
        _Slab ("Slab (m, 0 none)", Float) = 0
        _Joint ("Joint (m)", Float) = 0.04
        _Cracks ("Cracks", Range(0, 1)) = 0.5
        _Stains ("Stains", Range(0, 1)) = 0.4
        _Patches ("Patches", Range(0, 1)) = 0.35
        _Hollow ("Dark and warm in the hollows", Range(0, 1)) = 0
        _Soil ("Soil in joints and grime", Color) = (0.27, 0.22, 0.16, 1)
        _Weeds ("Green in joints and at walls", Range(0, 1)) = 0.4
        _Path ("Trodden flat and pale on the ways", Range(0, 1)) = 0.85
        _Dust ("Dust lying off the ways", Range(0, 1)) = 0
        _Grey ("Colour gone from it (old boards)", Range(0, 1)) = 0
    }
    SubShader
    {
        // straight after the terrain (Geometry-100) and the roads (-95), before all that stands on it: it is pulled towards the
        // camera to clear the terrain, and drawn last it covered shoes, mats and sleepers up to 12 cm high
        Tags { "Queue" = "Geometry-90" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite [_Laid]
            Cull Back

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

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);
            TEXTURE2D(_MaskMap);
            TEXTURE2D(_NoiseMap); SAMPLER(sampler_NoiseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float _Tile, _Slab, _Joint, _Raise, _Laid;
                half _Decay, _Lift, _Calm, _Turn, _Cracks, _Stains, _Patches, _Weeds, _Path, _Dust, _Grey, _Hollow;
                half4 _Tint, _Mean, _Soil;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 metres : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half4 tangentWS : TEXCOORD3;
                half4 fields : TEXCOORD4;   // wear, grime, wet, alpha
                half fog : TEXCOORD5;
            };

            half Hash(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return (half)frac((p3.x + p3.y) * p3.z);
            }

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                float3 toCam = _WorldSpaceCameraPos - ws;
                float dist = length(toCam);
                o.positionWS = ws;   // (where it truly lies: a shadow looked up at the pulled place lay a shoe's width away from the shoe)
                ws += toCam / max(dist, 1e-3) * (0.04 + 0.004 * dist) * _Raise;   // (as SecondFace/Road: over the terrain's coarse mesh)
                o.positionCS = TransformWorldToHClip(ws);
                VertexNormalInputs n = GetVertexNormalInputs(v.normalOS, v.tangentOS);
                o.normalWS = n.normalWS;
                o.tangentWS = half4(n.tangentWS, v.tangentOS.w * GetOddNegativeScale());
                o.metres = v.uv;
                o.fields = half4(1.0h - v.color.rgb, v.color.a);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 m = i.metres;
                float2 uv = m / _Tile;
                half4 wide = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, m / 17.0);
                half4 close = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, float2(m.x * 0.8 - m.y * 0.6, m.x * 0.6 + m.y * 0.8) / 4.3);

                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb;
                half4 mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_BaseMap, uv);
                half3 nTS = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BaseMap, uv));

                // the edge and the decay (SecondFace/Road)
                half a = saturate((i.fields.a + (close.r - 0.5h) * 1.1h * i.fields.a * (1.0h - i.fields.a) * 2.0h - (1.0h - mask.b) * 0.55h) * 2.2h);
                UNITY_BRANCH if (_Decay > 0.001h)
                    a *= saturate((wide.r * 0.75h + close.r * 0.25h - _Decay * 0.7h + mask.b * 0.25h - 0.05h) * 6.0h);
                clip(a - 0.01h);

                // laid a second way: turned and at another scale, where the broad patches say
                UNITY_BRANCH if (_Turn > 0.01h)
                {
                    half3 other = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, float2(m.x * 0.36 + m.y * 0.93, m.y * 0.36 - m.x * 0.93) / (_Tile * 1.37)).rgb;
                    albedo = lerp(albedo, other, smoothstep(0.35h, 0.65h, close.r * 0.4h + wide.r * 0.6h) * _Turn);
                }
                albedo = lerp(albedo, _Mean.rgb, _Calm) * _Tint.rgb * _Lift;
                albedo = lerp(albedo, dot(albedo, half3(0.2126h, 0.7152h, 0.0722h)) * half3(1.04h, 1.0h, 0.93h), _Grey);

                // slabs: laid by the yard, no two yards the same way (square, long, in bond, or poured whole), each its own shade;
                // where dust lies the joints are filled with it
                // (nothing out here is whiter than 0.65 on the screen: it burnt out at noon. The bare surface first, or shade and dirt
                // on a white floor only took it down to the same white)
                albedo *= 0.36h / max(0.36h, max(albedo.r, max(albedo.g, albedo.b)));
                half3 trodden = _Mean.rgb * _Tint.rgb * _Lift * half3(1.24h, 1.14h, 1.02h); trodden *= 0.36h / max(0.36h, max(trodden.r, max(trodden.g, trodden.b)));
                half filled = close.r * 0.5h + wide.r * 0.5h;
                half joint = 0, green = 0;
                UNITY_BRANCH if (_Slab > 0.01)
                {
                    float side = _Slab * 4.0; float2 l = m; l.x += floor(m.y / side) * side * 0.37; float2 yard = floor(l / side); l -= yard * side;
                    half way = Hash(yard + 31.0); float2 size = way < 0.3h ? float2(1.0, 1.0) : way < 0.55h ? float2(1.3333, 1.0) : way < 0.8h ? float2(1.0, 0.5) : float2(4.0, 2.0);
                    float rim = min(min(l.x, l.y), side - max(l.x, l.y));
                    if (Hash(yard + 57.0) < 0.5h) l = l.yx;
                    size *= _Slab; l.x += way > 0.55h && way < 0.8h ? frac(floor(l.y / size.y) * 0.5) * size.x : 0.0;
                    float2 q = l / size; float2 cell = floor(q) + yard * 7.0; float2 e = (0.5 - abs(frac(q) - 0.5)) * size;
                    float d = min(min(e.x, e.y), rim) + (close.a - 0.5) * 0.03;
                    float w = fwidth(m.x) + fwidth(m.y);
                    joint = (half)(1.0 - smoothstep(_Joint * 0.5, _Joint * 0.5 + 0.025 + w * 0.5, d)) * (half)saturate(1.2 - w * 4.0) * (1.0h - smoothstep(0.40h, 0.56h, filled));
                    half shade = Hash(cell);
                    albedo *= 0.94h + 0.10h * shade - 0.10h * step(0.9h, shade);
                    nTS.xy *= 1.0h - joint;
                }
                // cracks run through slabs and joints alike
                half crack = saturate(wide.g * 1.3h + close.g * 0.45h * close.b) * _Cracks;
                half dirt = saturate(max(joint, crack));
                // (green only where it is damp, or in the lee of a wall)
                green = _Weeds * smoothstep(0.45h, 0.75h, close.r + (1.0h - wide.r) * 0.3h) * saturate(i.fields.y * 1.3h + i.fields.z * 1.5h);

                // broad shade, stains, the walked line and the foot of the walls
                // (a way is trodden with a ragged edge; loose ground is flat and pale there, its stones pushed to both sides, and on
                // laid floors dust lies wherever nobody walks)
                half wear = saturate((i.fields.x - 0.55h + (close.r - 0.5h) * 0.34h + (wide.r - 0.5h) * 0.22h) * 3.2h);
                half stain = smoothstep(0.0h, 1.0h, wide.b * 0.7h + close.b * 0.2h) * _Stains * (1.0h - wear * 0.5h);
                albedo *= lerp(half3(1, 1, 1), half3(0.62h, 0.56h, 0.50h), stain);
                albedo = lerp(albedo, trodden * (0.86h + 0.28h * close.a), wear * _Path * (1.0h - _Grey));
                albedo *= 1.0h - wear * (1.0h - wear) * 0.8h * _Path;
                nTS.xy *= 1.0h - 0.8h * wear * _Path;
                half dust = _Dust * (1.0h - wear) * smoothstep(0.32h, 0.80h, filled + i.fields.y * 0.25h) * 0.78h;
                albedo = lerp(albedo, half3(0.30h, 0.235h, 0.16h) * (0.75h + 0.5h * close.a), dust);
                nTS.xy *= 1.0h - 0.6h * dust;
                // the broad shade lies on all of it, dust and stones (under the dust it was gone); the hollows, where what is blown
                // and washed off the rest comes to lie, are darker and warmer, and the trodden ways stand out against them
                // (their edges run round the surface's own stones and pores: smooth ones looked like clouds' shadows out of focus)
                half grain = (mask.b - 0.5h) * 0.34h + (close.a - 0.5h) * 0.22h;
                albedo *= 1.0h + (smoothstep(0.22h, 0.78h, wide.r + grain) - 0.5h) * _Patches * 0.75h + (close.r - 0.5h) * _Patches * 0.45h + (close.a - 0.5h) * 0.10h;
                half hollow = smoothstep(0.60h, 0.26h, wide.r * 0.82h + close.r * 0.18h - i.fields.y * 0.15h + grain) * _Hollow * (1.0h - wear * _Path);
                albedo *= lerp(half3(1, 1, 1), half3(0.68h, 0.59h, 0.49h), hollow);
                half grime = saturate(i.fields.y * 1.25h - 0.35h * close.r - 0.15h);
                half3 soil = lerp(_Soil.rgb, half3(0.17h, 0.21h, 0.09h), green);
                albedo = lerp(albedo, soil * (0.75h + 0.5h * close.a), saturate(max(joint * 0.55h, crack * 0.8h) * (1.0h - wear * 0.3h) + grime * 0.72h));

                // wet: dark, and standing in the low places
                half wet = saturate(i.fields.z * 1.4h - 0.4h * close.r);
                // (in the lowest of them, with a shore of wet ground: it lay over half of a damp street, cut out like a camouflage net)
                half pool = smoothstep(0.60h, 0.84h, i.fields.z * 0.94h + (0.5h - close.r) * 0.5h + (0.5h - mask.b) * 0.2h);
                albedo *= 1.0h - 0.45h * max(wet, pool);
                nTS = normalize(lerp(nTS, half3(0, 0, 1), pool * 0.92h));

                half3 bitangent = cross(i.normalWS, i.tangentWS.xyz) * i.tangentWS.w;
                half3 normalWS = normalize(TransformTangentToWorld(nTS, half3x3(i.tangentWS.xyz, bitangent, i.normalWS)));

                InputData input = (InputData)0;
                input.positionWS = i.positionWS;
                input.positionCS = i.positionCS;
                input.normalWS = normalWS;
                input.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                // (a little up the sun's own ray, which moves no shadow: the terrain under it casts too)
                input.shadowCoord = TransformWorldToShadowCoord(i.positionWS + _MainLightPosition.xyz * (0.01 + 0.0012 * distance(_WorldSpaceCameraPos, i.positionWS)));
                input.fogCoord = i.fog;
                input.bakedGI = SampleSH(normalWS);
                input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                input.shadowMask = half4(1, 1, 1, 1);

                half covered = saturate(dirt + grime + stain * 0.3h + dust);
                SurfaceData surface = (SurfaceData)0;
                albedo *= 0.38h / max(0.38h, max(albedo.r, max(albedo.g, albedo.b)));
                surface.albedo = saturate(albedo);
                surface.metallic = mask.r * (1.0h - covered);
                surface.smoothness = lerp(mask.a * (1.0h - covered * 0.6h) + wear * 0.06h, 0.93h, max(pool, wet * 0.3h));
                surface.occlusion = mask.g * (1.0h - 0.35h * i.fields.y) * (1.0h - 0.4h * dirt) * (1.0h - 0.4h * pool);
                surface.normalTS = nTS;
                surface.alpha = a;

                half4 colour = UniversalFragmentPBR(input, surface);
                // (the sun in a puddle is bright, not a hole in the picture; nor on the damp ground round it, whose broad shine stood white about a dark puddle)
                colour.rgb = lerp(colour.rgb, min(colour.rgb, 0.75h), max(pool, wet));
                colour.rgb = MixFog(colour.rgb, i.fog);
                return half4(colour.rgb, a);
            }
            ENDHLSL
        }

        // (for a floor laid in its place alone; the builder turns these passes off on what lies over the terrain)
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float _Tile, _Slab, _Joint, _Raise, _Laid;
                half _Decay, _Lift, _Calm, _Turn, _Cracks, _Stains, _Patches, _Weeds, _Path, _Dust, _Grey, _Hollow;
                half4 _Tint, _Mean, _Soil;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; half3 normalWS : TEXCOORD0; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }
            half Frag(Varyings i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }

        // (for a floor laid in its place alone; the builder turns these passes off on what lies over the terrain)
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float _Tile, _Slab, _Joint, _Raise, _Laid;
                half _Decay, _Lift, _Calm, _Turn, _Cracks, _Stains, _Patches, _Weeds, _Path, _Dust, _Grey, _Hollow;
                half4 _Tint, _Mean, _Soil;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; half3 normalWS : TEXCOORD0; };
            Varyings Vert(Attributes v)
            {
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
