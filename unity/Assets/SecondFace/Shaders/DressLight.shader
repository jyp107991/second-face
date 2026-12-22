// The light of a place's lamps, fires and windows at night, without a light each (docs/DESIGN_UNITY.md: at most four real ones
// are seen; the rest is this): boxes of one mesh a cell (Game PlaceDressing), each round one lamp. Where a box covers the
// picture, what stands there is found from the depth texture and brightened in the lamp's colour by how near it is and how it
// is turned to it, so walls, things and people are lit as the ground is. Multiplied into what is drawn (dst * src + dst): it
// brings out the surfaces' own colours from the little moonlight on them, and adds nothing by day (the game leaves it out).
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
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            float _SF_Night;
            float4 _SF_LampWhite;   // (what takes the night's own blue out of the ground a lamp lights: SkyController; none given, none taken)
            CBUFFER_START(UnityPerMaterial)
                float _Gain;
            CBUFFER_END

            // (the lamp's middle: the corner less its own way out of the box, which the normal and the reach give)
            struct Attributes { float4 positionOS : POSITION; half3 corner : NORMAL; half4 color : COLOR; float2 reach : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 lamp : TEXCOORD0; half4 tint : TEXCOORD1; float4 ray : TEXCOORD2; };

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
                half facing = (half)saturate(dot(n, normalize(d)) * 0.75 + 0.25);
                half night = (half)saturate(_SF_Night);
                return half4(i.tint.rgb * (_SF_LampWhite.w > 0.5 ? (half3)_SF_LampWhite.rgb : half3(1, 1, 1)) * (half)(q * q * _Gain) * facing * i.tint.a * night, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
