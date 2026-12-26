// The light of a place's lamps, fires and windows at night, without a light each (docs/DESIGN_UNITY.md: at most four real ones
// are seen; the rest is this): boxes of one mesh a cell (Game PlaceDressing), each round one lamp. Where a box covers the
// picture, what stands there is found from the depth texture and brightened in the lamp's colour by how near it is and how it
// is turned to it, so walls, things and people are lit as the ground is. Multiplied into what is drawn (dst * src + dst): it
// brings out the surfaces' own colours from the little moonlight on them, and adds nothing by day (the game leaves it out).
// Laid on each other so, two lamps of ten times the moon would make a hundred. Each knows of up to four of those before it that shine
// where it does (Core PlaceDress.Light) and gives what they make with it over what they make without it: laid on in any order, that is
// their sum, which levels off a little over one good lamp.
Shader "SecondFace/Dress Light"
{
    Properties
    {
        _Gain ("How bright", Float) = 14
    }
    SubShader
    {
        Tags { "Queue" = "Transparent-90" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Light"
            Tags { "LightMode" = "UniversalForward" }
            Blend DstColor One
            ZWrite Off
            ZTest Always
            Cull Front

            HLSLPROGRAM
            #pragma target 3.5   // (eleven things handed from corner to pixel: 3.0 promises ten)
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            float _SF_Night;
            #define NAMED 128   // (Core PlaceDress.Named)
            // (the lamps this cell's know of: middle and reach in the place, light and strength. In a block of their own: loose, their 256 numbers of four are
            // all that OpenGL ES 3 promises a vertex program, and a phone that gives no more would not draw one lamp)
            CBUFFER_START(SF_Lamps)
                float4 _SF_LampAt[NAMED], _SF_LampTint[NAMED];
            CBUFFER_END
            float4 _SF_LampWhite;   // (what takes the night's own blue out of the ground a lamp lights: SkyController; none given, none taken)
            CBUFFER_START(UnityPerMaterial)
                float _Gain;
            CBUFFER_END

            // (the lamp's middle: the corner less its own way out of the box, which the normal and the reach give)
            struct Attributes { float4 positionOS : POSITION; half3 corner : NORMAL; half4 color : COLOR; float2 reach : TEXCOORD0; float4 known : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 lamp : TEXCOORD0; half4 tint : TEXCOORD1; float4 ray : TEXCOORD2;
                nointerpolation float4 at0 : TEXCOORD3; nointerpolation float4 at1 : TEXCOORD4; nointerpolation float4 at2 : TEXCOORD5; nointerpolation float4 at3 : TEXCOORD6;
                nointerpolation half3 of0 : TEXCOORD7; nointerpolation half3 of1 : TEXCOORD8; nointerpolation half3 of2 : TEXCOORD9; nointerpolation half3 of3 : TEXCOORD10; };

            void Known(float n, out float4 at, out half3 of)
            {
                int k = (int)(n * 255.0 + 0.5); at = float4(0, 1e4, 0, 1); of = 0;   // (none: out of everything's reach)
                if (k >= NAMED) return;
                at = float4(TransformObjectToWorld(_SF_LampAt[k].xyz) - _WorldSpaceCameraPos, _SF_LampAt[k].w); of = (half3)_SF_LampTint[k].rgb;
            }

            // (how much of a lamp comes to a point turned so: Core PlaceDress.LitBy)
            half Comes(float4 lamp, float3 p, float3 n)
            {
                float3 d = lamp.xyz - p; float d2 = dot(d, d), q = saturate(1.0 - d2 / (lamp.w * lamp.w));
                return (half)(q * q * saturate(dot(n, d) * rsqrt(max(d2, 1e-8)) * 0.75 + 0.25));
            }

            // (so many times the ground's own light, laid together: Core PlaceDress.Together)
            // (by its strongest colour, and it keeps its colour: each by itself, a warm lamp went yellow and then white towards its middle)
            half3 Together(half3 t) { half m = max(t.r, max(t.g, t.b)); return m <= 7.0h ? t : t * ((12.0h - 5.0h * exp(-(m - 7.0h) * 0.2h)) / m); }

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(ws);
                // (all from the camera: put together again from the whole matrix, fifteen kilometres from the world's middle, a point of the
                // picture was a few centimetres off, more than a pixel, and one pixel in five had no facing: the light fell in dashes)
                o.ray = float4(ws - _WorldSpaceCameraPos, o.positionCS.w);
                o.lamp = float4(o.ray.xyz - sign(v.corner) * v.reach.x, v.reach.x);
                o.tint = half4(SRGBToLinear(v.color.rgb), v.color.a * 4.0h);
                Known(v.known.x, o.at0, o.of0); Known(v.known.y, o.at1, o.of1); Known(v.known.z, o.at2, o.of2); Known(v.known.w, o.at3, o.of3);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(i.positionCS);
                float3 p = i.ray.xyz * (LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams) / i.ray.w);
                float3 d = i.lamp.xyz - p;
                float q = saturate(1.0 - dot(d, d) / (i.lamp.w * i.lamp.w));
                clip(q - 0.002);
                float3 n = cross(ddy(p), ddx(p));
                n *= (dot(n, p) > 0 ? -1.0 : 1.0) * rsqrt(max(dot(n, n), 1e-20));
                half3 all = (_SF_LampWhite.w > 0.5 ? (half3)_SF_LampWhite.rgb : half3(1, 1, 1)) * (half)(saturate(_SF_Night) * _Gain);
                half3 were = 1.0h + all * (i.of0 * Comes(i.at0, p, n) + i.of1 * Comes(i.at1, p, n) + i.of2 * Comes(i.at2, p, n) + i.of3 * Comes(i.at3, p, n));
                half3 with = were + all * i.tint.rgb * (i.tint.a * Comes(i.lamp, p, n));
                return half4(max(0, Together(with) / Together(were) - 1.0h), 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
