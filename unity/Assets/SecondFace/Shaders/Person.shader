// The people (L3, owner 2026-11-05: Rocketbox people in lore-bound clothes): a Rocketbox body's photographed texture with
// its clothes made neutral by the outfit bake (tools/unity/people/rb_outfit.py: grey whose linear luminance over 0.184 is
// the cloth's own light and dark), dyed here by the bake's mask (_DyeMask: R, G, B the three dye groups' weights; A the
// wear drawn where cloth wears, knees, elbows, cuffs, hems, the seat, the shoulders' sun) with three dyes a person is
// given (Core RbPeople.DyesFor): albedo = dye * grey / 0.184, faded by the wear towards its own pale. Skin and kept
// detail (leather, webbing, boots) are the photograph's own. Grime rises from the feet by the vertex's height on the
// body (the import's vertex colour, red: 0 at the soles, 1 at the crown). Otherwise SecondFace/Cloth (P4.10), whose
// lighting, sheen, shadows and depth passes it shares; the head and hair use it too (no mask: as photographed).
Shader "SecondFace/Person"
{
    Properties
    {
        _BaseMap ("Albedo (A cut-out)", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _BumpMap ("Normal", 2D) = "bump" {}
        _BumpScale ("Normal strength", Float) = 1
        _Smoothness ("Smoothness", Range(0, 1)) = 0.32
        _Cutoff ("Alpha cut-off", Range(0, 1)) = 0.5
        _Inflate ("Stand-off along the normals (m)", Range(0, 0.03)) = 0
        _Grime ("Grime", Range(0, 1)) = 0
        _Wear ("Sun and wear", Range(0, 1)) = 0
        _Dyed ("Dyed (the tint is a dye: the cloth takes its colour)", Float) = 0
        [NoScaleOffset] _DyeMask ("Dye groups (RGB) and wear (A), linear", 2D) = "black" {}
        _Dye0 ("Dye 1 (the upper body)", Color) = (0.5, 0.5, 0.5, 1)
        _Dye1 ("Dye 2 (the legs)", Color) = (0.3, 0.3, 0.3, 1)
        _Dye2 ("Dye 3 (a second piece, patches)", Color) = (0.4, 0.35, 0.3, 1)
        _DyeOn ("Dyes on", Float) = 0
        _PaintedHair ("The dye mask's red tells where hair is painted on this skin (a head)", Float) = 0
        [NoScaleOffset] _CoverMask ("Covered base vertices (128 x 128, by an outer garment)", 2D) = "black" {}
        [HideInInspector] _CoverRows ("Rows of the cover mask, read by the vertex's own number (0: by the base vertex)", Float) = 0
        _Recolour ("Recolour (a: how much)", Color) = (0, 0, 0, 0)
        _RecolourLum ("The texture's mean luminance", Float) = 0.2
        [Toggle] _RecolourIris ("Only the iris", Float) = 0
        _EyeYears ("The eye's years (the white yellower and duller)", Range(0, 1)) = 0
        _IrisAt ("Where the iris is painted on a head (u, v, its radius; read with _PaintedHair)", Vector) = (0.2632, 0.0679, 0.0175, 0)
        _EyeWhite ("The white against the skin, a linear multiplier (Core Looks.EyeWhite)", Vector) = (1, 1, 1, 1)
        [Toggle(_ENVIRONMENTREFLECTIONS_OFF)] _EnvironmentReflectionsOff ("No sky reflection", Float) = 0
        [Toggle(_SPECULARHIGHLIGHTS_OFF)] _SpecularHighlightsOff ("No highlight", Float) = 0
        _HairSheen ("Hair: a soft band of light along the strands (0 none)", Range(0, 1)) = 0
        _Grey ("Hair: the share of strands gone white (salt and pepper)", Range(0, 1)) = 0
        _Curls ("Hair: 0 single locks, 0.3 lit as one mass, 1 one mass broken into curls (V209), 2 the same where the picture is packed at half its size", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "AlphaTest" "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" }
        Cull [_Cull]

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        TEXTURE2D(_DyeMask); SAMPLER(sampler_DyeMask);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _Recolour;
            half4 _Dye0, _Dye1, _Dye2;
            half _DyeOn, _PaintedHair, _Curls;
            half _BumpScale, _Smoothness, _Cutoff, _Grime, _Wear, _RecolourLum, _RecolourIris, _Dyed, _HairSheen, _Grey, _EyeYears;
            half4 _EyeWhite;
            float4 _IrisAt;
            float _Inflate, _CoverRows;
        CBUFFER_END

        struct Attributes
        {
            // the vertex's nearest MakeHuman base vertex as (i % 128, i / 128) in uv1 (mh_build): an outer garment's
            // cover mask hides this one under it (a waistband under a sweater, a boot's shaft under a trouser leg)
            float2 baseIndex : TEXCOORD1;
            uint id : SV_VertexID;
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float4 tangentOS : TANGENT;
            float2 uv : TEXCOORD0;
            // the vertex's height on the body (0 soles, 1 crown), written by the import (RocketboxImportPostprocessor)
            half4 color : COLOR;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        // the garment pushed out along its normals by its layer's stand-off
        float3 Inflated(Attributes v) { return v.positionOS.xyz + normalize(v.normalOS) * _Inflate; }

        TEXTURE2D(_CoverMask); SAMPLER(sampler_cover_point_clamp);
        // 1 where an outer garment covers this vertex's body vertex (sampled per vertex, so a covered edge fades over
        // half a triangle, as the skin's hidden mask does)
        // (a Rocketbox person's by the vertex's own number: RbLayerSet.Cover, what they wear holds a copy of all it hides)
        half Covered(Attributes v)
        {
            float2 at = _CoverRows > 0.5 ? float2(v.id % 128u, v.id / 128u) : floor(v.baseIndex + 0.5);
            return SAMPLE_TEXTURE2D_LOD(_CoverMask, sampler_cover_point_clamp, (at + 0.5) / float2(128.0, _CoverRows > 0.5 ? _CoverRows : 128.0), 0).r;
        }

        // The library lays each lock of hair twice, back to back, both drawn (a few are single), and the inner copy's first row keeps the scalp's own
        // normals: turned over with the rest of that copy, the row was lit from inside the head, a hard near-black strip along the top of a fringe
        // (V33, nearly every head, 2026-12-26). A lock is lit by the side of it that is seen: where its normal stands against the surface there, or
        // has no length (half way down such a row), the surface's own takes over.
        half3 LockNormal(half3 n, float3 positionWS)
        {
            float3 g = cross(ddx(positionWS), ddy(positionWS));
            g = SafeNormalize(dot(g, GetWorldSpaceViewDir(positionWS)) < 0.0 ? -g : g);
            return (half3)lerp(g, (float3)n, saturate(dot((float3)n, g) * 1.5 - 0.25));
        }

        // a cheap value noise (for the grime's patches)
        float Hash(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
        float Noise(float3 x)
        {
            float3 i = floor(x), f = frac(x);
            f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                        lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
        }

        // V209: the library's long afro is some thirty flat strips standing round the head, their curls in the soft edge of a photograph. Each lit
        // and shaded as a lock of its own and cut off hard at one alpha, they read as the panels of a torn cap. Such hair (_Curls) is one round
        // mass: lit as one, no strip's shadow on the next, broken into curls by the texture's own place, and its edge thins out
        float CurlHash(float2 p) { float3 q = frac(p.xyx * 0.1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
        float CurlNoise(float2 x)
        {
            float2 i = floor(x), f = frac(x);
            f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(CurlHash(i), CurlHash(i + float2(1, 0)), f.x), lerp(CurlHash(i + float2(0, 1)), CurlHash(i + float2(1, 1)), f.x), f.y);
        }
        // (0 between the curls, 1 on them; where a curl is under a pixel, their middle)
        half Curl(float2 uv)
        {
            float w = max(length(ddx(uv)), length(ddy(uv)));
            float2 q = uv * 110.0 + 3.0 * float2(CurlNoise(uv * 47.0), CurlNoise(uv * 47.0 + 9.0));
            float a = 1.0 - abs(2.0 * CurlNoise(q) - 1.0), b = 1.0 - abs(2.0 * CurlNoise(q * 2.3 + 5.0) - 1.0);
            return (half)(lerp(0.5, a, saturate(1.5 - w * 110.0)) * 0.6 + lerp(0.5, b, saturate(1.5 - w * 250.0)) * 0.4);
        }
        // Hair in a studio picture (Studio.Fine: sixteen samples to a pixel; owner, 2026-12-29, "look jagged"). Cut off at one alpha, a lock's
        // photographed soft ends came out as steps however many samples were taken: each sample said yes or no at the same place. Here each of a
        // pixel's sixteen samples has a limit of its own, evenly spread, so a point of half its alpha covers half the pixel. The order is turned from one part of the
        // texture to the next, so two locks one over the other do not leave the same samples open. Elsewhere (0) the one cut stands: a single sample would only be noise
        float _FineCut;
        half Sample16(float2 uv, float2 pixel)
        {
            uint2 p = (uint2)pixel & 3u;
            uint q = p.x ^ p.y;
            float t = (float)(((q & 1u) << 3) | ((p.y & 1u) << 2) | (q & 2u) | ((p.y & 2u) >> 1));
            return (half)((fmod(t + floor(CurlHash(floor(uv * 12.0)) * 16.0), 16.0) + 0.5) / 16.0);
        }
        // what is left of a point of the texture's alpha past the cut; drawn alike in every pass
        half Left(half alpha, float2 uv, float2 pixel)
        {
            bool fine = _FineCut > 0.5 && _HairSheen > 0.001h;
            if (fine && _Curls < 0.5h) return alpha - max(0.05h, Sample16(uv, pixel));
            if (_Curls < 0.5h || _PaintedHair > 0.5h) return alpha - _Cutoff;
            half thin = fine ? Sample16(uv, pixel) : (half)frac(52.9829189 * frac(dot(floor(pixel), float2(0.06711056, 0.00583715))));
            // (never where there is no hair at all: white hair left specks over a brow, V222)
            return min(alpha - 0.12h, alpha + (Curl(uv * _Curls) - 0.5h) * 0.9h - lerp(0.3h, 0.6h, thin));
        }
        half Cut(float2 uv, float2 pixel) { return Left(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a * _BaseColor.a, uv, pixel); }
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
            #pragma shader_feature_local_fragment _ENVIRONMENTREFLECTIONS_OFF
            #pragma shader_feature_local_fragment _SPECULARHIGHLIGHTS_OFF
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half4 tangentWS : TEXCOORD3;
                float3 positionOS : TEXCOORD4;
                half fog : TEXCOORD5;
                half cover : TEXCOORD6;
                half height : TEXCOORD7;
            };

            Varyings Vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                float3 pos = Inflated(v);
                VertexPositionInputs p = GetVertexPositionInputs(pos);
                VertexNormalInputs n = GetVertexNormalInputs(v.normalOS, v.tangentOS);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = n.normalWS;
                o.tangentWS = half4(n.tangentWS, v.tangentOS.w * GetOddNegativeScale());
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.positionOS = pos;
                o.fog = ComputeFogFactor(p.positionCS.z);
                o.cover = Covered(v);
                o.height = v.color.r;
                return o;
            }

            half4 Frag(Varyings i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                clip(0.5h - i.cover);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half4 albedo = tex * _BaseColor;
                // a dye is a colour, not a tint (P4.14, the owner: too much grey): dyed cloth takes the dye's own colour
                // lit and shaded by the weave (the undyed bake is a khaki near 0.3 in linear light), so an indigo reads
                // indigo and not khaki-blue; the patches of other cloth stay as lighter or darker of the same dye
                if (_Dyed > 0.5h) albedo.rgb = _BaseColor.rgb * saturate(dot(tex.rgb, half3(0.299h, 0.587h, 0.114h)) / 0.3h);
                // the outfit bake's dye groups: the cloth's own light and dark (grey over 0.184 linear) in the person's dyes,
                // faded where the cloth wears; skin and kept detail as photographed
                if (_DyeOn > 0.5h)
                {
                    half4 mask = SAMPLE_TEXTURE2D(_DyeMask, sampler_DyeMask, i.uv);
                    half wsum = mask.r + mask.g + mask.b;
                    half grey = dot(tex.rgb, half3(0.2126h, 0.7152h, 0.0722h)) / 0.184h;
                    // (V109) who wears their clothes unworn, the megacity's rich alone (their wear comes in as 0.04 at the most, anybody else's as 0.06 at the least),
                    // has no faded knees and no patch over them: a patch is marked by its garment's dye at 0.4 beside its own (tools/unity/people/mark_patches.py),
                    // and is drawn in that dye, in the light of the cloth about it; for everybody else the mark is taken off again
                    half fresh = saturate(3.0h - 50.0h * _Wear);
                    half patch = saturate((wsum - 1.0h) * 2.5h);
                    half under = mask.r + mask.g;
                    half3 own = (mask.r * _Dye0.rgb + mask.g * _Dye1.rgb) / max(under, 0.001h);
                    half a = under + (fresh - 0.4h) * patch, b = mask.b - fresh * patch;
                    half3 dye = (a * own + b * _Dye2.rgb) / max(a + b, 0.001h);
                    grey = lerp(grey, dot(SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, i.uv, 5.0).rgb, half3(0.2126h, 0.7152h, 0.0722h)) / 0.184h, patch * fresh);
                    half3 dyed = dye * grey;
                    half worn = 0.45h * mask.a * (1.0h - fresh);
                    dyed = dyed * (1.0h - worn) + worn * grey * 0.32h;
                    albedo.rgb = lerp(albedo.rgb, dyed, saturate(wsum));
                }
                clip(Left(albedo.a, i.uv, i.positionCS.xy));
                half smoothness = _Smoothness;
                // the hair painted on a head is lit as the locks laid over it are: lit as skin it took a grey shine they have not,
                // and the locks lay on it as a hard dark edge (2026-12-26)
                half hair = _HairSheen > 0.001h ? 1.0h : 0.0h;
                if (_PaintedHair > 0.5h)
                {
                    hair = SAMPLE_TEXTURE2D(_DyeMask, sampler_DyeMask, i.uv).r;
                    smoothness = lerp(smoothness, 0.22h, hair);
                }
                // how far this point belongs to a mass of curls: all of the strips, and of the head its scalp, not the photographed brows and beard
                // (an ellipse of the texture round the face; the hairline lies just past it)
                // (0.3: the library's other hair of loose strips round a head, its curls in the photograph already: lit as one, nothing drawn on it. Each strip lit
                // by the way it faces showed its edges as pale lines over the back of a head, V222)
                half mass = 0.0h;
                if (_Curls > 0.1h)
                {
                    float2 face = (i.uv - float2(0.5, 0.55)) / float2(0.24, 0.31);
                    mass = _PaintedHair > 0.5h ? hair * (half)smoothstep(0.95, 1.1, dot(face, face)) : 1.0h;
                }
                // a chosen colour with the texture's own light and dark (hair), or for the iris alone (eyes)
                if (_Recolour.a > 0.001h)
                {
                    half lum = dot(albedo.rgb, half3(0.3h, 0.59h, 0.11h));
                    half w = _Recolour.a;
                    if (_RecolourIris > 0.5h)
                    {
                        half mx = max(albedo.r, max(albedo.g, albedo.b)), mn = min(albedo.r, min(albedo.g, albedo.b));
                        half sat = (mx - mn) / max(mx, 0.001h);
                        w *= smoothstep(0.3h, 0.5h, sat) * (1.0h - smoothstep(0.3h, 0.55h, lum));
                    }
                    half3 colour = _Recolour.rgb;
                    // the iris as photographs show it (R4c, gate/contrast.py): about L* 19 in faces whose skin reads 30-45;
                    // ours read 21-26, and on dark skin lighter than the skin. The cornea's shade and the lid over its top
                    // take part of the light a bare iris texture keeps (at 0.6 with the room's reflection occluded: 11-15)
                    if (_RecolourIris > 0.5h) colour *= 0.75h;
                    half detail = min(lum / max(_RecolourLum, 0.001h), 2.0h);
                    if (_Grey > 0.001h)
                    {
                        // salt and pepper (R5): each strand (a column of the strand atlas, about three texels) pigmented or
                        // white by the share gone white, the strands' own light and dark kept under a dull, yellowed white
                        // that never clips (a white groom recoloured whole read as a flat cap); where a strand is under a
                        // pixel, their mean (per-pixel white hairs sparkle)
                        float sx = i.uv.x * 340.0;
                        half white = step((half)Hash(float3(floor(sx), 7.3, 1.9)), _Grey);
                        // and where a strand's column stretches over a few pixels (the layer's u is a triangle wave round the
                        // flow, and where it folds back a whole 7 mm face spans a few columns: pigmented columns read as dark
                        // slots in grey hair, R5), the mix; each strand only a third of the way from the mix to its own
                        // colour (salt and pepper reads as a grey at a speaking distance; a card is many hairs), and the
                        // locks (other columns) the mix
                        white = lerp(white, _Grey, max((half)saturate(fwidth(sx) * 1.5 - 0.5), (half)saturate((0.35 - fwidth(sx)) * 6.0)));
                        white = lerp(_Grey, white, 0.35h);
                        if (i.uv.x >= 0.25) white = _Grey;
                        // (R5: at 0.46 a white head read as plaster and a white moustache as paper beside the measured skin:
                        // a head of hair shades itself, cards do not, so the white is the photographed one, not the fibre's)
                        colour = lerp(colour, half3(0.31h, 0.3h, 0.26h), white);
                    }
                    // a light hair's strands kept apart: the dark between them deeper the lighter the colour (on fair and grey
                    // hair the bake's contrast alone flattened to a cap; dark hair hides it), and never past white
                    if (_RecolourIris < 0.5h)
                        detail = min(pow(max(detail, 0.05h), 1.0h + 0.4h * saturate(dot(colour, half3(0.3h, 0.59h, 0.11h)) * 2.0h)), 0.95h / max(max(colour.r, colour.g), 0.05h));
                    albedo.rgb = lerp(albedo.rgb, colour * detail, w);
                }
                half eyeOcclusion = 1.0h;
                // an eye painted on its head's own picture, as the library's people have it (V157): lit as skin is, the room's broad reflection lay over the whole iris and a brown one
                // read a pale grey. The iris alone is lit as the older people's below: glossy, and the reflection shaded by the lids. It fades out as its radius falls from three
                // pixels to one (a small sharp light there would flicker): from the game's own height nothing changes
                if (_PaintedHair > 0.5h)
                {
                    float2 px = fwidth(i.uv);
                    half iris = (half)((1.0 - smoothstep(0.96, 1.12, distance(i.uv, _IrisAt.xy) / _IrisAt.z)) * saturate(_IrisAt.z / max(max(px.x, px.y), 1e-6) * 0.5 - 0.5));
                    smoothness = lerp(smoothness, 0.85h, iris);
                    eyeOcclusion = lerp(1.0h, 0.25h, iris);
                }
                if (_RecolourIris > 0.5h)
                {
                    // the white of the eye as photographs show it (R4): never paper white, shaded towards where the lids and
                    // lashes meet it (by the distance from the iris on each eyeball of the texture: the irises at (0.705,
                    // 0.703) and (0.289, 0.291), 0.115 across), yellower and duller with the years; the wet highlight stays
                    float d = min(distance(i.uv, float2(0.705, 0.703)), distance(i.uv, float2(0.289, 0.291)));
                    half white = (half)smoothstep(0.1, 0.13, d);
                    half shade = (half)smoothstep(0.12, 0.27, d);
                    // (measured, R4: real eye openings read a third darker than the skin round them, ours as light as it)
                    // (R4c: and as bright against the skin as photographs show it, the conjunctiva's pigment on darker skin)
                    albedo.rgb *= lerp(1.0h, half3(0.72h, 0.66h, 0.62h) * _EyeWhite.rgb * (1.0h - 0.65h * shade) * (1.0h - _EyeYears * half3(0.1h, 0.14h, 0.24h)), white);
                    // the upper lid and its lashes shade the top of the eyeball, iris and white alike (by the eyeball's
                    // normal, which looks up there; faces are upright in the portraits and the game)
                    albedo.rgb *= 1.0h - 0.7h * (half)smoothstep(-0.25, 0.4, normalize(i.normalWS).y);
                    // the iris under the cornea: a small sharp catchlight (glossy), and the room's reflection shaded by the lids
                    // and brow (occluded), not mirrored over it (the eyeball carries no cornea shell: at full gloss brown eyes
                    // read silver; dulled to 0.42 the broad reflection still outshone a dark iris and read grey, R4c: chroma 2-3
                    // where real dark irises read 6-10); the white wet
                    smoothness = lerp(0.85h, smoothness, white);
                    eyeOcclusion = lerp(0.25h, 1.0h, white);
                }
                // hair: each strand and each clump of strands a little lighter or darker than the next (a column of the strand
                // atlas, about three texels, and a band of about thirty), so the layer reads as strands and locks, not a
                // smooth shell; where they are under a pixel, their mean (R5)
                half strandFade = 1.0h, clumpFade = 1.0h, strandId = 0.5h, clumpId = 0.5h;
                // (only the strand atlas of our own first hair, whose sheen is 1, has its strands in columns: in the library's photographed hair they lie every way,
                // and where they lie across, the columns came out as bars over a woman's curls, 2026-12-29. A photograph has strands and locks of its own)
                if (_HairSheen > 0.5h)
                {
                    float sx = i.uv.x * 340.0, cx = i.uv.x * 34.0;
                    strandFade = (half)max(saturate(fwidth(sx) * 1.5 - 0.5), saturate(1.0 - fwidth(sx) * 10.0));
                    clumpFade = (half)max(saturate(fwidth(cx) * 1.5 - 0.5), saturate(1.0 - fwidth(cx) * 100.0));
                    strandId = (half)Hash(float3(floor(sx), 3.1, 8.7));
                    clumpId = (half)Hash(float3(floor(cx), 5.3, 2.9));
                    albedo.rgb *= lerp(0.72h + 0.56h * strandId, 1.0h, strandFade) * lerp(0.82h + 0.36h * clumpId, 1.0h, clumpFade);
                }
                if (mass > 0.001h && _Curls > 0.5h)
                {
                    half curl = Curl(i.uv * _Curls);
                    // (white hair shows its own light and dark: less is drawn on it)
                    half pale = 1.0h - 0.6h * saturate(dot(albedo.rgb, half3(0.3h, 0.59h, 0.11h)) * 4.0h);
                    albedo.rgb *= lerp(1.0h, lerp(0.35h, 1.75h, saturate(curl * curl * 1.3h)), mass * pale * (_PaintedHair > 0.5h ? 0.7h : 1.0h));
                }
                // sun and wear: paler and greyer
                if (_Wear > 0.001h)
                {
                    half grey = dot(albedo.rgb, half3(0.3h, 0.59h, 0.11h));
                    albedo.rgb = lerp(albedo.rgb, lerp(grey.xxx, albedo.rgb, 0.55h) * 1.08h + 0.03h, _Wear);
                }
                // grime: heaviest at the hem and the feet, in patches; dirt also dulls the cloth
                if (_Grime > 0.001h)
                {
                    // (by the vertex's height on the body: heaviest at the boots and the trousers' hems, light by the knees)
                    half hem = pow(saturate(1.0h - i.height * 2.4h), 1.5h);
                    half patch = (half)(0.55 + 0.9 * Noise(i.positionOS * 9.0) * Noise(i.positionOS * 2.3 + 7.0));
                    // over the whole piece (it is worn every day), heaviest at the hem; dull, brown, never black
                    half g = saturate(_Grime * (0.55h + 0.65h * hem) * patch);
                    albedo.rgb = lerp(albedo.rgb, albedo.rgb * 0.5h + half3(0.3h, 0.25h, 0.19h) * 0.4h, g);
                    smoothness *= 1.0h - 0.6h * g;
                }
                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), _BumpScale);
                half3 nrm = IS_FRONT_VFACE(face, i.normalWS, -i.normalWS);
                if (_HairSheen > 0.001h) nrm = LockNormal(nrm, i.positionWS);
                if (mass > 0.001h) nrm = (half3)SafeNormalize(lerp((float3)nrm, SafeNormalize(GetWorldSpaceNormalizeViewDir(i.positionWS) + float3(0, 1, 0)), (_Curls > 0.5h ? 0.8 : 0.65) * mass));
                half3 bitangent = i.tangentWS.w * cross(nrm, i.tangentWS.xyz);
                half3 normalWS = NormalizeNormalPerPixel(TransformTangentToWorld(normalTS, half3x3(i.tangentWS.xyz, bitangent, nrm)));
                if (hair > 0.001h)
                {
                    // a card's smoothed normals turn from the eye while the card is still seen, and a surface seen edge on mirrors the sky:
                    // a flat grey band lay along the roots of a dark fringe (2026-12-23). A lock is round: it has a side to the eye
                    half3 eye = GetWorldSpaceNormalizeViewDir(i.positionWS);
                    normalWS = normalize(normalWS + eye * hair * max(0.0h, 0.35h - dot(normalWS, eye)));
                }
                // skin and cloth less, but they too
                half3 seen = GetWorldSpaceNormalizeViewDir(i.positionWS);
                normalWS = normalize(normalWS + seen * max(0.0h, 0.2h - dot(normalWS, seen)));

                InputData input = (InputData)0;
                input.positionWS = i.positionWS;
                input.positionCS = i.positionCS;
                input.normalWS = normalWS;
                input.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                // (a mass of curls takes the shade of what stands beyond it, read a hand's breadth towards the sun, not of its own strips)
                input.shadowCoord = TransformWorldToShadowCoord(i.positionWS + _MainLightPosition.xyz * (0.2 * mass));
                input.fogCoord = i.fog;
                input.bakedGI = SampleSH(normalWS);
                input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                input.shadowMask = half4(1, 1, 1, 1);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo.rgb;
                surface.metallic = 0;
                // what faces the ground mirrors the body under it, never the sky: along the underside of a jaw, seen edge on, the horizon lay as a pale grey band (V191, measured:
                // 13 to 33 thousandths of full light there, 2 to 6 on the rest of the jaw, none with nothing mirrored)
                surface.smoothness = smoothness * saturate((normalWS.y + 0.85h) / 0.35h);
                surface.occlusion = eyeOcclusion;
                surface.normalTS = normalTS;
                surface.alpha = 1;

                half4 colour = UniversalFragmentPBR(input, surface);
                // sheen (P4.14 step 6): a weave's nap catches the light at grazing angles, the rougher the more
                Light mainL = GetMainLight(input.shadowCoord);
                half nv = saturate(dot(normalWS, input.viewDirectionWS));
                // (cloth's: hair has its own band below, and the nap's paler colour greyed its edges)
                half sheen = (1.0h - hair) * pow(1.0h - nv, 4.0h) * (1.0h - smoothness) * saturate(dot(normalWS, mainL.direction) + 0.4h);
                colour.rgb += (albedo.rgb * 0.5h + 0.5h) * sheen * mainL.color * mainL.shadowAttenuation * 0.3h;
                if (hair > 0.001h)
                {
                    // hair scatters light into its own shade: under a lock lifted a millimetre off the layer, the shadow map
                    // cut the light to black (R5: dark holes in a grey bun); part of it given back, the lock's shade kept
                    colour.rgb += albedo.rgb * mainL.color * saturate(dot(normalWS, mainL.direction) * 0.5h + 0.5h) * (1.0h - mainL.shadowAttenuation) * 0.45h * hair;
                }
                if (_HairSheen > 0.001h)
                {
                    // P4.15c, hair: Kajiya-Kay along the strand (the cards run root to tip along v, so the strand is the
                    // bitangent), the band tinted by the hair; broad, as on dry, dusty hair, the shift broken up by each
                    // strand and each clump (R5: one smooth band read as a plastic shell; real hair's highlight is torn along
                    // its strands). R4: the second, near-white band (0.16) lit the cards' small fragments as pale flecks over
                    // the crown and turned hanging hair grey in close-ups: only the tinted band, weaker (dull hair, the rule)
                    half3 strand = normalize(bitangent);
                    half3 h = normalize(mainL.direction + input.viewDirectionWS);
                    half jitter = (tex.r - 0.5h) * 0.6h + lerp(strandId - 0.5h, 0.0h, strandFade) * 0.5h + lerp(clumpId - 0.5h, 0.0h, clumpFade) * 0.6h;
                    half3 t2 = normalize(strand + nrm * (-0.12h + jitter));
                    half th2 = dot(t2, h);
                    half band2 = pow(saturate(sqrt(1.0h - th2 * th2)), 9.0h);
                    half lit = saturate(dot(nrm, mainL.direction) * 0.6h + 0.4h) * mainL.shadowAttenuation;
                    colour.rgb += band2 * 0.2h * albedo.rgb * mainL.color * lit * _HairSheen;
                }
                colour.rgb = MixFog(colour.rgb, i.fog);
                return half4(colour.rgb, 1);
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

            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half cover : TEXCOORD1; };

            Varyings Vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                float3 ws = TransformObjectToWorld(Inflated(v));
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
                o.positionCS = cs;
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.cover = Covered(v);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target { clip(min(Cut(i.uv, i.positionCS.xy), 0.5h - i.cover)); return 0; }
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

            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half cover : TEXCOORD1; };

            Varyings Vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                o.positionCS = TransformObjectToHClip(Inflated(v));
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.cover = Covered(v);
                return o;
            }

            half Frag(Varyings i) : SV_Target { clip(min(Cut(i.uv, i.positionCS.xy), 0.5h - i.cover)); return i.positionCS.z; }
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

            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half3 normalWS : TEXCOORD1; half cover : TEXCOORD2; float3 positionWS : TEXCOORD3; };

            Varyings Vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                o.positionWS = TransformObjectToWorld(Inflated(v));
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.cover = Covered(v);
                return o;
            }

            half4 Frag(Varyings i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                clip(min(Cut(i.uv, i.positionCS.xy), 0.5h - i.cover));
                float3 n = IS_FRONT_VFACE(face, i.normalWS, -i.normalWS);
                n = normalize(_HairSheen > 0.001h ? LockNormal((half3)n, i.positionWS) : n);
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
