// A person's own photographed textures some years on (Game AgedFace draws them once into textures of their own; Core Ageing says
// how far): the colour with the library's older face's fine lines, folds and spots laid over it, the normal map with their relief
// added, and the hair, brows and beard gone white strand by strand, the lighter strands first, their own light and dark
// kept. The lines are one small map for each sex, in the layout every Rocketbox head shares: R the logarithm of their light and dark,
// G and B the slopes of their relief, all about the middle; it covers the face alone (_Frame). Never a skin of its own:
// everything drawn is a photograph of the library's. A scar or a tattoo they chose or are written with is laid in with the years,
// under them (Game FaceMarks: its map, its place in the layout). The hair is told by a mask for each head (R the head's, G the cut-out cards').
Shader "Hidden/SecondFace/Aged Face"
{
    Properties
    {
        _MainTex ("The person's own texture", 2D) = "white" {}
        [NoScaleOffset] _Lines ("The years' lines (linear)", 2D) = "gray" {}
        [NoScaleOffset] _Hair ("Where the hair is (linear)", 2D) = "black" {}
        [NoScaleOffset] _Scar ("A scar: lighter or darker, its slopes, how much is scar (linear)", 2D) = "black" {}
        [NoScaleOffset] _Ink ("A tattoo's ink (linear)", 2D) = "black" {}
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        CGINCLUDE
        #include "UnityCG.cginc"
        #pragma target 3.0
        sampler2D _MainTex, _Lines, _Hair;
        sampler2D _Scar, _Ink;
        float4 _ScarAt, _InkAt;         // each one's place in the layout: its corner and its size (no size: none)
        float _ScarBare;                // how far up the face the bare skin is that shows where the scar parts a brow
        float4 _Frame;                  // the lines' place in the layout: its corner and its size
        float4 _Tint;                   // the colour the lines take
        float _Skin, _White, _HairLum;  // how much of the lines; the share gone white; the hair's own middle luminance (linear)
        float _Lod;                     // the photograph's mip that is as small as what is drawn
        float4 _MainTex_TexelSize, _Hair_TexelSize;
        float _Long;                    // 1: they have cut-out hair besides (long, or an afro)
        float _Ours;                    // 1: this texture is hair all over (grown for the story's own people), whatever the mask says

        float3 Lines(float2 uv)
        {
            float2 p = (uv - _Frame.xy) / _Frame.zw;
            float3 l = tex2Dlod(_Lines, float4(saturate(p), 0, 0)).rgb - 128.0 / 255.0;
            return all(p > 0) && all(p < 1) ? l * _Skin : 0;
        }

        static const float4 Plain = float4(128, 128, 128, 0) / 255.0;   // no scar
        float4 Mark(sampler2D map, float4 at, float2 uv, float4 none)
        {
            float2 p = (uv - at.xy) / max(at.zw, 1e-5);
            float4 m = tex2D(map, saturate(p));
            return at.z > 0 && all(p > 0) && all(p < 1) ? m : none;
        }

        // healed skin: paler and a little pinker than their own, no hair in it; old ink: blue-black, sunk into the skin, under the hair
        float3 Marked(float3 c, float2 uv, float hair)
        {
            float ink = Mark(_Ink, _InkAt, uv, 0).r;
            c = lerp(c, c * float3(0.20, 0.27, 0.33) + float3(0.004, 0.006, 0.009), ink * (1.0 - hair) * 0.86);
            float4 s = Mark(_Scar, _ScarAt, uv, Plain);
            c = lerp(c, tex2Dlod(_MainTex, float4(uv + float2(0, _ScarBare), 0, _Lod)).rgb, s.a * hair);
            c *= exp((s.r - Plain.r) * 2.0);
            float lum = dot(c, float3(0.2126, 0.7152, 0.0722));
            return lerp(c, c * float3(1.12, 1.03, 1.05) + lum * float3(0.12, 0.05, 0.065), s.a);
        }

        static const float3 Luma = float3(0.2126, 0.7152, 0.0722);
        float Bright(float2 uv, float lod) { return dot(tex2Dlod(_MainTex, float4(uv, 0, lod)).rgb, Luma); }
        float Across(float n) { return max(_Lod, log2(max(_MainTex_TexelSize.z, n) / n)); }   // the mip in which the photograph is n points across

        // A point of hair gone white: the white of the library's own old heads (0.2 linear, warm), as light or dark as the hair is
        // hereabouts, and each strand as much lighter or darker than its neighbours as real pale hair has them (the library's
        // fair heads: a spread of 0.18 to 0.28 in the logarithm; dark hair's own 0.3 to 0.6 is drawn in). Told by the hair's own middle brightness alone, every point
        // at a hairline, much brighter than that, came to the same grey: a flat painted rim with a hard edge (all 79 heads, 2026-12-28).
        // about: how bright it is hereabouts; full: how much of it is hair and how much the skin under it.
        float3 Whitened(float3 c, float hair, float3 under, float full, float about)
        {
            float h = max(_HairLum, 0.004), d = clamp(dot(c, Luma) / max(about, 0.0001), 0.3, 2.4);
            float3 tone = max(float3(0.225, 0.197, 0.167) * pow(clamp(about / h, 0.4, 3.0), 0.3), about * float3(1.03, 1.0, 0.93));
            float3 to = lerp(under, tone, full) * pow(d, 0.65);
            float w = saturate(_White + (min(sqrt(d), 1.6) - 1.0) * 1.6 * _White * (1.0 - _White));   // (the lighter strands first)
            return _White > 0 ? lerp(c, to, w * hair * smoothstep(0.0, 0.25, full)) : c;
        }

        // On the head itself the hair's edge, a brow and a short beard are part skin in the photograph: told by how far it lies, as the eye
        // sees it, between the person's own skin and their hair. Not on a head of fair hair, which is hardly darker than the skin, nor
        // inside long hair, whose lights are no skin: there the mask alone tells it.
        float3 WhitenedOnSkin(float3 c, float2 uv, float hair)
        {
            float h = max(_HairLum, 0.004), about = max(Bright(uv, Across(128.0)), 0.0001), coarse = Across(64.0);
            float x = Bright(float2(0.427, 0.652), coarse), y = Bright(float2(0.573, 0.652), coarse), z = Bright(float2(0.5, 0.78), coarse);
            float skin = max(min(x, y), min(max(x, y), z)), eye = sqrt(max(skin, 0.0001));   // (the middle of two cheeks and the brow)
            float full = saturate((eye - sqrt(about)) / max(eye - sqrt(h), 0.05));
            full = max(full, 1.0 - smoothstep(0.45, 0.7, 1.0 - h / max(skin, 0.004)));
            full = max(full, _Long * smoothstep(0.88, 0.99, tex2Dlod(_Hair, float4(uv, 0, log2(max(_Hair_TexelSize.z, 64.0) / 64.0))).r));
            float3 plain = float3(1.5, 0.9, 0.55);   // (a skin's own warmth, where the photograph is too dark to say)
            float3 under = skin * 0.5 * (c / max(dot(c, Luma), 0.0001) + plain / dot(plain, Luma));
            return Whitened(c, hair, under, full, about);
        }
        ENDCG

        Pass
        {
            Name "Colour"
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Frag
            float4 Frag(v2f_img i) : SV_Target
            {
                float4 c = tex2Dlod(_MainTex, float4(i.uv, 0, _Lod));
                float hair = tex2Dlod(_Hair, float4(i.uv, 0, 0)).r;
                c.rgb = Marked(c.rgb, i.uv, hair);
                c.rgb *= exp(Lines(i.uv).r * _Tint.rgb * (1.0 - hair));
                return float4(WhitenedOnSkin(c.rgb, i.uv, hair), c.a);
            }
            ENDCG
        }

        Pass
        {
            Name "Normal"
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Frag
            float4 Frag(v2f_img i) : SV_Target
            {
                // read and written as the platform keeps its normal maps (the render pipeline's UnpackNormal, in its order), so
                // the people's shader reads this one as it does the imported ones
                float4 p = tex2Dlod(_MainTex, float4(i.uv, 0, _Lod));
                float3 n;
                #if defined(UNITY_ASTC_NORMALMAP_ENCODING)
                n.xy = p.ag * 2.0 - 1.0; n.z = sqrt(max(1e-4, 1.0 - saturate(dot(n.xy, n.xy))));
                #elif defined(UNITY_NO_DXT5nm)
                n = p.rgb * 2.0 - 1.0;
                #else
                p.a *= p.r; n.xy = p.ag * 2.0 - 1.0; n.z = sqrt(max(1e-4, 1.0 - saturate(dot(n.xy, n.xy))));
                #endif
                float hair = tex2Dlod(_Hair, float4(i.uv, 0, 0)).r;
                float2 s = n.xy / max(n.z, 0.15) + Lines(i.uv).gb * (1.0 - hair) + (Mark(_Scar, _ScarAt, i.uv, Plain).gb - Plain.gb) * 2.0;
                n = normalize(float3(s, 1.0)) * 0.5 + 0.5;
                #if defined(UNITY_ASTC_NORMALMAP_ENCODING)
                return n.yyyx;
                #else
                return float4(n, 1.0);
                #endif
            }
            ENDCG
        }

        Pass
        {
            Name "Cards"
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Frag
            float4 Frag(v2f_img i) : SV_Target
            {
                float4 c = tex2Dlod(_MainTex, float4(i.uv, 0, _Lod));
                return float4(Whitened(c.rgb, max(_Ours, tex2Dlod(_Hair, float4(i.uv, 0, 0)).g), 0, 1, Bright(i.uv, Across(128.0))), c.a);
            }
            ENDCG
        }
    }
    Fallback Off
}
