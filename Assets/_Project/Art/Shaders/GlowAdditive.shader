// The glow cards built in code (GlowDecal.Additive: strike marks, shock rings, flashes, glow pools, range rings, the
// liquid's glow sheet): the texture in the emission colour, added to what is behind. It replaces the stock lit shader
// set to additive, which mixed the scene fog INTO the card: where the texture was black the card still added the fog
// colour, a pale square round every effect on a level with a light fog (Ironback Pass, 2026-11-28). Here fog only
// dims the glow towards nothing. The property names are the lit shader's, so property blocks and texture scales
// written for it keep working.
Shader "Game/GlowAdditive"
{
    Properties
    {
        [MainTexture] _BaseMap ("Texture (its scale and offset)", 2D) = "black" {}
        [MainColor] _BaseColor ("Unused (kept for the lit shader's callers)", Color) = (0, 0, 0, 1)
        _EmissionMap ("Glow texture", 2D) = "black" {}
        [HDR] _EmissionColor ("Glow colour", Color) = (1, 1, 1, 1)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Blend One One
        ZWrite Off
        Cull [_Cull]

        Pass
        {
            Name "GlowAdditive"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex GlowVertex
            #pragma fragment GlowFragment
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);

            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _EmissionMap_ST;
            half4 _BaseColor;
            half4 _EmissionColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };

            Varyings GlowVertex(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                // The lit shader samples its emission with the base map's scale and offset; so does this one.
                output.uv = input.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                return output;
            }

            half4 GlowFragment(Varyings input) : SV_Target
            {
                half3 glow = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, input.uv).rgb * _EmissionColor.rgb;
                // Fog takes light away from an additive card and adds none of its own. Per pixel from the view depth, as
                // the lit shader did: the vertex factor is wrong under an orthographic camera.
                glow = MixFogColor(glow, half3(0, 0, 0), InitializeInputDataFog(float4(input.positionWS, 1.0), 0.0));
                return half4(glow, 0);
            }
            ENDHLSL
        }
    }
}
