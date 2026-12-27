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
        float4 _MainTex_TexelSize;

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

        float3 Whitened(float3 c, float hair)
        {
            float lum = dot(c, float3(0.2126, 0.7152, 0.0722));
            float r = clamp(lum / max(_HairLum, 0.004), 0.08, 6.0);
            float w = saturate(_White + (min(sqrt(r), 2.0) - 1.0) * 1.4 * _White * (1.0 - _White));
            // (the library's own white heads: 0.21 linear in the middle, a warm white)
            float3 t = max(float3(0.24, 0.21, 0.178) * clamp(pow(r, 0.55), 0.3, 1.3), lum * float3(1.03, 1.0, 0.93));
            return _White > 0 ? lerp(c, t, w * hair) : c;
        }

        float Bright(float2 uv, float lod) { return dot(tex2Dlod(_MainTex, float4(uv, 0, lod)).rgb, float3(0.2126, 0.7152, 0.0722)); }

        // On the head itself the hair's edge, a brow and a short beard are part skin in the photograph, which whitened as a pale strand
        // stands round the face as a grey rim (on a dark face most): there only the hair's share of the point goes white, told by how far
        // it lies between the person's own skin and their hair. Not in full hair, by what is round the point; nor on a head of
        // fair hair, which is hardly darker than the skin (their mask alone tells it).
        float3 WhitenedOnSkin(float3 c, float2 uv, float hair)
        {
            float3 full = Whitened(c, hair);
            float coarse = max(_Lod, log2(max(_MainTex_TexelSize.z, 64.0) / 64.0)), h = max(_HairLum, 0.004);   // the photograph 64 across
            float x = Bright(float2(0.427, 0.652), coarse), y = Bright(float2(0.573, 0.652), coarse), z = Bright(float2(0.5, 0.78), coarse);
            float skin = max(min(x, y), min(max(x, y), z)), lum = dot(c, float3(0.2126, 0.7152, 0.0722)), apart = max(skin - h, 0.001);   // (the middle of two cheeks and the brow)
            float share = saturate((skin - lum) / apart);
            float edge = smoothstep(0.45, 0.7, 1.0 - h / max(skin, 0.004)) * smoothstep(1.0, 2.2, lum / h) * (1.0 - smoothstep(0.72, 0.92, saturate((skin - Bright(uv, coarse)) / apart)));
            float3 part = c + share * hair * _White * (float3(0.24, 0.21, 0.178) - c * (h / max(lum, 0.0001)));
            return _White > 0 ? lerp(full, part, edge) : c;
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
                return float4(Whitened(c.rgb, tex2Dlod(_Hair, float4(i.uv, 0, 0)).g), c.a);
            }
            ENDCG
        }
    }
    Fallback Off
}
