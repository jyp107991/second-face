// A spent case (Game/Play/CombatPresenter.cs, CombatFx.Shell): twelve millimetres of brass, lit by the sun and the sky with one
// hard glint. A shader of its own, in a Resources folder: a material made in code names no asset, so a build keeps none of the
// lit shader's variants for it, and the cases came out pink or not at all on a phone.
Shader "SecondFace/Brass"
{
    Properties { _BaseColor ("Colour", Color) = (0.72, 0.55, 0.25, 1) }
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; half3 normal : TEXCOORD0; float3 ws : TEXCOORD1; half fog : TEXCOORD2; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.ws = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.ws);
                o.normal = TransformObjectToWorldNormal(v.normalOS);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normal);
                Light sun = GetMainLight();
                half3 toEye = GetWorldSpaceNormalizeViewDir(i.ws);
                half glint = pow(saturate(dot(n, normalize(sun.direction + toEye))), 24.0h);
                half3 c = _BaseColor.rgb * (SampleSH(n) + sun.color * (saturate(dot(n, sun.direction)) * 0.6h + glint * 1.5h));
                return half4(MixFog(c, i.fog), 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
