// Wickwood - stylized water: depth tint, soft shoreline foam, animated ripples, sun sparkles and reflections.
Shader "Wickwood/StylizedWater"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.50, 0.82, 0.82, 0.55)
        _DeepColor ("Deep Color", Color) = (0.16, 0.42, 0.55, 0.92)
        _DepthRange ("Depth Range", Float) = 1.3
        _FoamColor ("Foam Color", Color) = (1, 1, 1, 0.9)
        _FoamWidth ("Foam Width", Float) = 0.35
        _RippleTex ("Ripple Noise", 2D) = "gray" {}
        _RippleScale ("Ripple Scale", Float) = 0.25
        _RippleStrength ("Ripple Strength", Range(0,2)) = 0.6
        _Flow ("Flow (xy) speed, z=use mesh UV", Vector) = (0.03, 0.02, 0, 0)
        _Sparkle ("Sun Sparkle", Range(0,4)) = 1.6
        _Reflect ("Reflection Strength", Range(0,1)) = 0.45
        _WaveHeight ("Wave Height", Float) = 0.025
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor, _DeepColor, _FoamColor;
                float _DepthRange, _FoamWidth, _RippleScale, _RippleStrength, _Sparkle, _Reflect, _WaveHeight;
                float4 _Flow;
                float4 _RippleTex_ST;
            CBUFFER_END
            TEXTURE2D(_RippleTex); SAMPLER(sampler_RippleTex);

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                half fogFactor : TEXCOORD2;
                float4 screenPos : TEXCOORD3;
            };

            Varyings vert (Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 pws = TransformObjectToWorld(v.positionOS.xyz);
                pws.y += (sin(_Time.y * 1.3 + pws.x * 0.7) + cos(_Time.y * 1.1 + pws.z * 0.6)) * _WaveHeight;
                o.positionWS = pws;
                o.positionCS = TransformWorldToHClip(pws);
                o.uv = v.uv;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                o.screenPos = ComputeScreenPos(o.positionCS);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float t = _Time.y;
                float2 baseUV = lerp(i.positionWS.xz * _RippleScale, i.uv * float2(1, 1) * _RippleScale * 4.0, _Flow.z);
                float2 uv1 = baseUV + _Flow.xy * t;
                float2 uv2 = baseUV * 1.7 + float2(-_Flow.y, _Flow.x) * t * 1.3 + 0.37;
                float r1 = SAMPLE_TEXTURE2D(_RippleTex, sampler_RippleTex, uv1).r;
                float r2 = SAMPLE_TEXTURE2D(_RippleTex, sampler_RippleTex, uv2).r;
                float r1x = SAMPLE_TEXTURE2D(_RippleTex, sampler_RippleTex, uv1 + float2(0.01, 0)).r;
                float r1z = SAMPLE_TEXTURE2D(_RippleTex, sampler_RippleTex, uv1 + float2(0, 0.01)).r;
                float3 n = normalize(float3((r1 - r1x) * 18 * _RippleStrength + (r2 - 0.5) * 0.3 * _RippleStrength, 1, (r1 - r1z) * 18 * _RippleStrength - (r2 - 0.5) * 0.3 * _RippleStrength));

                // water depth from the depth texture
                float2 suv = i.screenPos.xy / i.screenPos.w;
                float sceneEye = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams);
                float surfEye = i.screenPos.w;
                float depth = max(0, sceneEye - surfEye);
                float d01 = saturate(depth / _DepthRange);

                half4 col = lerp(_ShallowColor, _DeepColor, d01);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half ndl = saturate(dot(n, sun.direction));
                half3 ambient = SampleSH(float3(0, 1, 0));
                col.rgb = col.rgb * (ambient * 0.9 + sun.color * (0.35 + 0.65 * ndl) * lerp(0.6, 1, sun.shadowAttenuation));

                // reflections of the sky / probes
                half fres = pow(1 - saturate(dot(n, V)), 4);
                half3 refl = GlossyEnvironmentReflection(reflect(-V, n), 0.08, 1);
                col.rgb = lerp(col.rgb, refl, saturate(fres * 0.9 + 0.1) * _Reflect);

                // sparkles
                float3 h = normalize(sun.direction + V);
                half spec = pow(saturate(dot(n, h)), 220) * _Sparkle * sun.shadowAttenuation;
                col.rgb += sun.color * spec;

                // shoreline foam
                float foamN = r2 * 0.6 + r1 * 0.4;
                half foam = saturate(1 - depth / _FoamWidth);
                foam = smoothstep(0.35, 0.6, foam * (0.6 + foamN));
                col.rgb = lerp(col.rgb, _FoamColor.rgb, foam * _FoamColor.a);
                col.a = saturate(max(col.a + fres * 0.15, foam * _FoamColor.a));
                col.a *= saturate(depth * 6);

                col.rgb = MixFog(col.rgb, i.fogFactor);
                return col;
            }
            ENDHLSL
        }
    }
}
