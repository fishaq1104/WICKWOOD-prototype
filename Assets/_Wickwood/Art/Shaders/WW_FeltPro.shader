// Wickwood - "FeltPro": needle-felted miniature material (prototype).
// - large, visible wool fibres in two octaves, with coloured strands (warm / cool fibres mixed in)
// - fuzzy halo made from shells: each shell is a copy of the surface pushed out along the normal,
//   cut into soft strands. A shell material is this shader with Shell Index > 0.
// - soft wrapped light, velvet sheen, back-lit fuzz glow (golden hour).
Shader "Wickwood/FeltPro"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor ("Base Color", Color) = (1,1,1,1)
        _WarmTint ("Warm Fibre Tint", Color) = (1.0, 0.88, 0.55, 1)
        _CoolTint ("Cool Fibre Tint", Color) = (0.80, 0.90, 0.84, 1)
        _FeltMap ("Felt Fibres (RG normal, B fibre, A blotch)", 2D) = "bump" {}
        _StrandMap ("Fuzz Strands", 2D) = "black" {}
        _FibreScale ("Fibre Scale (tiles per metre)", Float) = 1
        _FibreBump ("Fibre Bump", Range(0,2)) = 1
        _FibreContrast ("Fibre Contrast", Range(0,1)) = 0.35
        _HueJitter ("Coloured Fibre Mix", Range(0,1)) = 0.3
        _Smoothness ("Smoothness", Range(0,1)) = 0.03
        _Wrap ("Soft Light Wrap", Range(0,1)) = 0.5
        _SheenColor ("Sheen Color", Color) = (1,0.92,0.78,1)
        _SheenStrength ("Sheen Strength", Range(0,2)) = 0.6
        _BaseAO ("Shadow Under Fuzz", Range(0,1)) = 0.15
        [HDR] _EmissionColor ("Emission", Color) = (0,0,0,1)
        [Header(Fuzz Shells)]
        _ShellIndex ("Shell Index (0 = surface)", Float) = 0
        _ShellCount ("Shell Count", Float) = 8
        _ShellLength ("Fuzz Length (m)", Float) = 0
        _StrandScale ("Strand Scale (tiles per metre)", Float) = 12
        _ShellDensity ("Fuzz Density", Range(0,1)) = 0.6
        [Header(Wind)]
        _WindStrength ("Wind Strength", Float) = 0
        _WindSpeed ("Wind Speed", Float) = 1.3
        _WindMaxHeight ("Wind Max Height", Float) = 10
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _BaseColor; half4 _WarmTint; half4 _CoolTint;
            float4 _FeltMap_ST; float4 _StrandMap_ST;
            float _FibreScale; half _FibreBump; half _FibreContrast; half _HueJitter; half _Smoothness; half _Wrap;
            half4 _SheenColor; half _SheenStrength; half _BaseAO; half4 _EmissionColor;
            float _ShellIndex; float _ShellCount; float _ShellLength; float _StrandScale; half _ShellDensity;
            float _WindStrength; float _WindSpeed; float _WindMaxHeight;
        CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_FeltMap); SAMPLER(sampler_FeltMap);
        TEXTURE2D(_StrandMap); SAMPLER(sampler_StrandMap);

        float ShellT() { return _ShellIndex / max(_ShellCount, 1.0); }

        float3 MetreOS(float3 p)
        {
            float3 sc = float3(length(UNITY_MATRIX_M._m00_m10_m20), length(UNITY_MATRIX_M._m01_m11_m21), length(UNITY_MATRIX_M._m02_m12_m22));
            return p * sc;
        }

        float3 WindWorldPos(float3 positionOS)
        {
            float3 posWS = TransformObjectToWorld(positionOS);
            if (_WindStrength <= 0.0) return posWS;
            float3 pivot = TransformObjectToWorld(float3(0, 0, 0));
            float h = clamp(positionOS.y, 0.0, _WindMaxHeight);
            float t = _Time.y * _WindSpeed;
            float phase = dot(pivot.xz, float2(0.37, 0.23));
            float gust = sin(t * 0.31 + pivot.x * 0.04 + pivot.z * 0.03) * 0.5 + 0.5;
            float2 sway = float2(sin(t + phase), cos(t * 0.83 + phase * 1.3)) * (0.55 + gust * 0.65);
            float flutter = sin(t * 3.3 + dot(posWS, float3(1.7, 1.3, 2.1))) * 0.22;
            posWS.xz += (sway + flutter) * (_WindStrength * h);
            return posWS;
        }

        float3 ShellWorldPos(float3 positionOS, float3 normalOS, out float3 nWS)
        {
            float3 pws = WindWorldPos(positionOS);
            nWS = TransformObjectToWorldNormal(normalOS);
            float t = ShellT();
            pws += nWS * (_ShellLength * t);
            pws.y -= _ShellLength * 0.3 * t * t; // fibre tips droop a little
            return pws;
        }

        float3 TriW(float3 n) { float3 w = pow(abs(n), 4.0); return w / (w.x + w.y + w.z + 1e-4); }

        // fuzz strands: sample only the dominant axis (blending noise would wash the strands out)
        half StrandMask(float3 pOS, float3 nOS)
        {
            float3 a = abs(nOS); float3 p = pOS * _StrandScale;
            float2 uv = (a.x > a.y && a.x > a.z) ? p.zy : (a.y > a.z ? p.xz : p.xy);
            return SAMPLE_TEXTURE2D_BIAS(_StrandMap, sampler_StrandMap, uv, -1.0).r;
        }

        // two octaves of felt fibres: returns bent object normal, fibre brightness and colour blotch
        float3 Felt(float3 pOS, float3 nOS, out half fiber, out half blot)
        {
            float3 no = normalize(nOS); float3 w = TriW(no);
            float3 p = pOS * _FibreScale, q = pOS * (_FibreScale * 2.63) + 0.37;
            half4 ax = SAMPLE_TEXTURE2D(_FeltMap, sampler_FeltMap, p.zy), ay = SAMPLE_TEXTURE2D(_FeltMap, sampler_FeltMap, p.xz), az = SAMPLE_TEXTURE2D(_FeltMap, sampler_FeltMap, p.xy);
            half4 bx = SAMPLE_TEXTURE2D(_FeltMap, sampler_FeltMap, q.zy), by = SAMPLE_TEXTURE2D(_FeltMap, sampler_FeltMap, q.xz), bz = SAMPLE_TEXTURE2D(_FeltMap, sampler_FeltMap, q.xy);
            half2 nx = (ax.rg + bx.rg * 0.6) * 2 - 1.6, ny = (ay.rg + by.rg * 0.6) * 2 - 1.6, nz = (az.rg + bz.rg * 0.6) * 2 - 1.6;
            float3 bent = no + _FibreBump * 0.7 * (w.x * float3(0, nx.y, nx.x) + w.y * float3(ny.x, 0, ny.y) + w.z * float3(nz.x, nz.y, 0));
            half f1 = dot(w, half3(ax.b, ay.b, az.b)), f2 = dot(w, half3(bx.b, by.b, bz.b));
            fiber = saturate(f1 * 0.7 + f2 * 0.55);
            float3 c = pOS * (_FibreScale * 0.31);
            blot = dot(w, half3(SAMPLE_TEXTURE2D(_FeltMap, sampler_FeltMap, c.zy).a, SAMPLE_TEXTURE2D(_FeltMap, sampler_FeltMap, c.xz).a, SAMPLE_TEXTURE2D(_FeltMap, sampler_FeltMap, c.xy).a));
            return normalize(bent);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            AlphaToMask On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2;
                half fogFactor : TEXCOORD3; float3 positionOS : TEXCOORD4; float3 normalOS : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert (Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o);
                float3 nws; float3 pws = ShellWorldPos(v.positionOS.xyz, v.normalOS, nws);
                o.positionWS = pws; o.positionCS = TransformWorldToHClip(pws); o.normalWS = nws;
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap); o.fogFactor = ComputeFogFactor(o.positionCS.z);
                o.positionOS = MetreOS(v.positionOS.xyz); o.normalOS = v.normalOS;
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float t = ShellT();
                half alpha = 1;
                if (t > 0)
                {
                    half s = StrandMask(i.positionOS, i.normalOS);
                    half thresh = lerp(1.0 - _ShellDensity, 0.97, pow(t, 0.8));
                    alpha = saturate((s - thresh) * 6.0 + 0.5);
                    clip(alpha - 0.02);
                }
                half fiber, blot;
                float3 nOS = Felt(i.positionOS, i.normalOS, fiber, blot);
                float3 n = normalize(TransformObjectToWorldNormal(nOS));

                half3 alb = (SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor).rgb;
                alb *= lerp(1.0 - _FibreContrast, 1.0 + _FibreContrast * 0.6, fiber);
                half warm = saturate((blot - 0.5) * 2.2) * _HueJitter, cool = saturate((0.5 - blot) * 2.2) * _HueJitter;
                alb = lerp(alb, alb * _WarmTint.rgb * 1.22, warm * (0.35 + 0.65 * fiber));
                alb = lerp(alb, alb * _CoolTint.rgb, cool * (1.0 - fiber * 0.6));
                if (_ShellLength > 0) alb *= (t > 0) ? lerp(0.82, 1.1, t) : (1.0 - _BaseAO);

                float3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                InputData id = (InputData)0;
                id.positionWS = i.positionWS; id.positionCS = i.positionCS; id.normalWS = n; id.viewDirectionWS = v;
                id.shadowCoord = TransformWorldToShadowCoord(i.positionWS); id.fogCoord = i.fogFactor;
                id.bakedGI = SampleSH(n); id.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS); id.shadowMask = half4(1,1,1,1);
                SurfaceData sd = (SurfaceData)0;
                sd.albedo = alb; sd.alpha = 1; sd.smoothness = _Smoothness; sd.occlusion = lerp(0.78, 1.0, fiber); sd.emission = _EmissionColor.rgb; sd.normalTS = half3(0,0,1);
                half4 c = UniversalFragmentPBR(id, sd);

                Light L = GetMainLight(id.shadowCoord);
                half ndl = dot(n, L.direction);
                half wrap = saturate((ndl + _Wrap) / (1 + _Wrap)) - saturate(ndl);
                c.rgb += alb * L.color * wrap * 0.45 * lerp(0.6, 1.0, L.shadowAttenuation);
                half fres = 1.0 - saturate(dot(normalize(i.normalWS), v));
                c.rgb += _SheenColor.rgb * alb * 1.5 * pow(fres, 2.0) * (0.5 + fiber) * _SheenStrength * (0.45 + 0.55 * saturate(ndl + 0.4));
                // light shining through the fuzz when the sun is behind it
                half back = pow(saturate(dot(-v, L.direction)), 3.0);
                c.rgb += alb * L.color * back * (t > 0 ? 0.9 * t : 0.15 * fres) * L.shadowAttenuation;

                c.rgb = MixFog(c.rgb, i.fogFactor);
                return half4(c.rgb, alpha);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float3 _LightDirection; float3 _LightPosition;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; };
            Varyings vert (Attributes v)
            {
                Varyings o; UNITY_SETUP_INSTANCE_ID(v);
                float3 pws = WindWorldPos(v.positionOS.xyz); float3 nws = TransformObjectToWorldNormal(v.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 ld = normalize(_LightPosition - pws);
                #else
                    float3 ld = _LightDirection;
                #endif
                float4 pcs = TransformWorldToHClip(ApplyShadowBias(pws, nws, ld));
                #if UNITY_REVERSED_Z
                    pcs.z = min(pcs.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    pcs.z = max(pcs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.positionCS = pcs; return o;
            }
            half4 frag (Varyings i) : SV_Target { if (_ShellIndex > 0.5) discard; return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; };
            Varyings vert (Attributes v) { Varyings o; UNITY_SETUP_INSTANCE_ID(v); o.positionCS = TransformWorldToHClip(WindWorldPos(v.positionOS.xyz)); return o; }
            half frag (Varyings i) : SV_Target { if (_ShellIndex > 0.5) discard; return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            Varyings vert (Attributes v) { Varyings o; UNITY_SETUP_INSTANCE_ID(v); o.positionCS = TransformWorldToHClip(WindWorldPos(v.positionOS.xyz)); o.normalWS = TransformObjectToWorldNormal(v.normalOS); return o; }
            half4 frag (Varyings i) : SV_Target { if (_ShellIndex > 0.5) discard; return half4(NormalizeNormalPerPixel(i.normalWS), 0); }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
