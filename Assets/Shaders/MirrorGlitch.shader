// Shows the mirror's reflection (render texture from PlanarMirror) with a slow wobble, a slight color split,
// and now and then a quick glitch that shifts a few horizontal bands sideways.
// _Closeness (0..1, set by LibraryComplete as the player walks up) scales everything up toward _CloseBoost.
Shader "Unraveling/MirrorGlitch"
{
    Properties
    {
        [MainTexture] _BaseMap ("Reflection", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1, 1, 1, 1)

        [Header(Wobble)]
        _WaveAmount ("Amount", Range(0, 0.02)) = 0.0025
        _WaveFrequency ("Frequency", Float) = 10
        _WaveSpeed ("Speed", Float) = 1.2

        [Header(Color Split)]
        _ColorSplit ("Amount", Range(0, 0.02)) = 0.0018

        [Header(Glitch)]
        _GlitchChance ("Chance Per Tick", Range(0, 1)) = 0.05
        _GlitchRate ("Ticks Per Second", Float) = 10
        _GlitchStrength ("Band Shift", Range(0, 0.1)) = 0.018
        _GlitchBands ("Bands", Float) = 30

        [Header(Approach)]
        _CloseBoost ("Strength At The Mirror (x base)", Range(1, 10)) = 4
        [HideInInspector] _Closeness ("Closeness", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "MirrorGlitch"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float _WaveAmount;
                float _WaveFrequency;
                float _WaveSpeed;
                float _ColorSplit;
                float _GlitchChance;
                float _GlitchRate;
                float _GlitchStrength;
                float _GlitchBands;
                float _CloseBoost;
                float _Closeness;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453);
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv;
                float t = _Time.y;
                float boost = lerp(1.0, _CloseBoost, saturate(_Closeness));
                float wave = _WaveAmount * boost;

                uv.x += sin(uv.y * _WaveFrequency + t * _WaveSpeed) * wave;
                uv.y += sin(uv.x * _WaveFrequency * 0.7 + t * _WaveSpeed * 1.3) * wave * 0.5;

                // each tick has a small chance to glitch; while it does, some bands jump sideways
                float tick = floor(t * _GlitchRate);
                float glitching = step(1.0 - saturate(_GlitchChance * boost), Hash(float2(tick, 0.37)));
                float band = floor(uv.y * _GlitchBands);
                float bandHit = step(0.7, Hash(float2(band, tick)));
                float shift = (Hash(float2(band + 0.5, tick)) - 0.5) * 2.0 * _GlitchStrength * boost * glitching * bandHit;
                uv.x += shift;

                float split = _ColorSplit * boost + abs(shift) * 0.5;
                half r = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, saturate(uv + float2(split, 0))).r;
                half g = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, saturate(uv)).g;
                half b = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, saturate(uv - float2(split, 0))).b;
                return half4(r, g, b, 1) * _BaseColor;
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
