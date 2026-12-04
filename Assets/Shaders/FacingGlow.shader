// Recreates the Blender emission look used on the centipede boss and the hall monitor:
// color = FacingRamp(how much the surface faces away from the camera) * UVRamp(uv.x or uv.y) * Strength
// It glows by itself (unlit), so it stays visible in dark scenes.
Shader "Unraveling/FacingGlow"
{
    Properties
    {
        [NoScaleOffset] _FacingRamp ("Facing Ramp (left = facing camera, right = edges)", 2D) = "white" {}
        [NoScaleOffset] _UVRamp ("UV Ramp", 2D) = "white" {}
        [Enum(U,0,V,1)] _UVAxis ("UV Axis", Float) = 0
        _Strength ("Glow Strength", Float) = 2
        _FogAmount ("Fog Amount", Range(0, 1)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "FacingGlow"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_FacingRamp); SAMPLER(sampler_FacingRamp);
            TEXTURE2D(_UVRamp);     SAMPLER(sampler_UVRamp);

            CBUFFER_START(UnityPerMaterial)
                float _UVAxis;
                float _Strength;
                float _FogAmount;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS   : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float2 uv         : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv;
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 viewDir = normalize(GetWorldSpaceViewDir(i.positionWS));
                // Blender Layer Weight "Facing" (blend 0.5): 0 = facing the camera, 1 = edge-on
                float facing = 1.0 - abs(dot(n, viewDir));
                half3 a = SAMPLE_TEXTURE2D(_FacingRamp, sampler_FacingRamp, float2(saturate(facing), 0.5)).rgb;
                float t = _UVAxis > 0.5 ? i.uv.y : i.uv.x;
                half3 b = SAMPLE_TEXTURE2D(_UVRamp, sampler_UVRamp, float2(saturate(t), 0.5)).rgb;
                half3 color = a * b * _Strength;
                color = lerp(color, MixFog(color, i.fogFactor), _FogAmount);
                return half4(color, 1);
            }
            ENDHLSL
        }

        // shadows + depth from URP's own shaders
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
