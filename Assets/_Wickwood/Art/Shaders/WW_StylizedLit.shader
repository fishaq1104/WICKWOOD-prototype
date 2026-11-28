// Wickwood - needle-felt storybook shader (URP). Reads the felt settings written by WWMat.Felt().
// Soft wrapped lighting + procedural wool fibres (object-space triplanar, so fibres stay put when things sway)
// + fuzzy edge sheen + gentle handmade colour variation + optional wind. One shader for the whole world.
Shader "Wickwood/StylizedLit"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor ("Base Color", Color) = (1,1,1,1)
        _Smoothness ("Smoothness", Range(0,1)) = 0.05
        [HDR] _EmissionColor ("Emission", Color) = (0,0,0,1)
        _RimColor ("Sheen Color", Color) = (1.0, 0.9, 0.76, 1)
        _RimStrength ("Sheen Strength", Range(0,1)) = 0.35
        _Wrap ("Soft Light Wrap", Range(0,1)) = 0.45
        [Header(Felt)]
        _FeltMap ("Felt Fibres (RG normal, B fibre, A blotch)", 2D) = "bump" {}
        _FeltScale ("Fibre Scale", Float) = 22
        _FeltStrength ("Fibre Visibility", Range(0,1.5)) = 0.6
        _FeltBump ("Fibre Bumpiness", Range(0,1.5)) = 0.6
        _ColorVariation ("Handmade Colour Variation", Range(0,0.3)) = 0.08
        [Header(Fuzzy Shell)]
        _HueJitter ("Coloured Fibre Mix", Range(0,1)) = 0
        _WarmTint ("Warm Fibre Tint", Color) = (1, 0.88, 0.55, 1)
        _CoolTint ("Cool Fibre Tint", Color) = (0.8, 0.9, 0.84, 1)
        _FuzzLength ("Fuzz Length (m, 0 = off)", Float) = 0
        _FuzzCutoff ("Fuzz Sparseness", Range(0,1)) = 0.65
        [Header(Wind)]
        _WindStrength ("Wind Strength (per metre height)", Float) = 0
        _WindSpeed ("Wind Speed", Float) = 1.3
        _WindMaxHeight ("Wind Max Height", Float) = 10
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _Smoothness;
            half4 _EmissionColor;
            half4 _RimColor;
            half _RimStrength;
            half _Wrap;
            float4 _FeltMap_ST;
            float _FeltScale;
            half _FeltStrength;
            half _FeltBump;
            half _ColorVariation;
            half _HueJitter;
            half4 _WarmTint;
            half4 _CoolTint;
            float _FuzzLength;
            half _FuzzCutoff;
            float _WindStrength;
            float _WindSpeed;
            float _WindMaxHeight;
        CBUFFER_END

        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_FeltMap); SAMPLER(sampler_FeltMap);

        // object-space position scaled to metres (fibres stay the same size on big and small objects)
        float3 MetreOS(float3 positionOS)
        {
            float3 sc = float3(length(UNITY_MATRIX_M._m00_m10_m20), length(UNITY_MATRIX_M._m01_m11_m21), length(UNITY_MATRIX_M._m02_m12_m22));
            return positionOS * sc;
        }

        // triplanar felt sample: xyz = bent object normal, w = fibre brightness
        // triplanar felt sample, two octaves of fibres: xyz = bent object normal, w = fibre brightness
        float4 FeltSample(float3 pOS, float3 nOS, out half blot)
        {
            float3 no = normalize(nOS);
            float3 w = pow(abs(no), 4.0); w /= (w.x + w.y + w.z + 1e-4);
            float3 p = pOS * (_FeltScale * 0.22), q = p * 2.63 + 0.37;
            half4 fx = SAMPLE_TEXTURE2D(_FeltMap, sampler_FeltMap, p.zy);
            half4 fy = SAMPLE_TEXTURE2D(_FeltMap, sampler_FeltMap, p.xz);
            half4 fz = SAMPLE_TEXTURE2D(_FeltMap, sampler_FeltMap, p.xy);
            half4 gx = SAMPLE_TEXTURE2D(_FeltMap, sampler_FeltMap, q.zy);
            half4 gy = SAMPLE_TEXTURE2D(_FeltMap, sampler_FeltMap, q.xz);
            half4 gz = SAMPLE_TEXTURE2D(_FeltMap, sampler_FeltMap, q.xy);
            half2 nx = (fx.rg + gx.rg * 0.6) * 2 - 1.6, ny = (fy.rg + gy.rg * 0.6) * 2 - 1.6, nz = (fz.rg + gz.rg * 0.6) * 2 - 1.6;
            float3 bent = no + _FeltBump * 0.8 * (w.x * float3(0, nx.y, nx.x) + w.y * float3(ny.x, 0, ny.y) + w.z * float3(nz.x, nz.y, 0));
            float3 pb = pOS * 0.35;
            blot = w.x * SAMPLE_TEXTURE2D(_FeltMap, sampler_FeltMap, pb.zy).a + w.y * SAMPLE_TEXTURE2D(_FeltMap, sampler_FeltMap, pb.xz).a + w.z * SAMPLE_TEXTURE2D(_FeltMap, sampler_FeltMap, pb.xy).a;
            half fib = saturate(dot(w, half3(fx.b, fy.b, fz.b)) * 0.62 + dot(w, half3(gx.b, gy.b, gz.b)) * 0.45);
            return float4(normalize(bent), fib);
        }

        // multi-coloured wool: warm and cool fibres mixed into the base colour (handmade, never flat)
        half3 WoolColour(half3 alb, half fiber, half blot)
        {
            half warm = saturate((blot - 0.5) * 2.2) * _HueJitter, cool = saturate((0.5 - blot) * 2.2) * _HueJitter;
            alb = lerp(alb, alb * _WarmTint.rgb * 1.22, warm * (0.35 + 0.65 * fiber));
            alb = lerp(alb, alb * _CoolTint.rgb, cool * (1.0 - fiber * 0.6));
            return alb;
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
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                half fogFactor : TEXCOORD3;
                float3 positionOS : TEXCOORD4;
                float3 normalOS : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings vert (Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                float3 pws = WindWorldPos(v.positionOS.xyz);
                o.positionWS = pws;
                o.positionCS = TransformWorldToHClip(pws);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                o.positionOS = MetreOS(v.positionOS.xyz);
                o.normalOS = v.normalOS;
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;

                // ---- felt fibres (object-space triplanar)
                half blot;
                float4 felt = FeltSample(i.positionOS, i.normalOS, blot);
                float3 n = normalize(TransformObjectToWorldNormal(felt.xyz));
                half fiber = felt.w;
                half contrast = _FeltStrength * 0.35;
                albedo.rgb *= (1.0 - contrast) + contrast * 2.0 * saturate(fiber * 1.6);
                albedo.rgb *= 1.0 + (blot - 0.5) * 2.0 * _ColorVariation;
                albedo.rgb = WoolColour(albedo.rgb, fiber, blot);

                float3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                InputData id = (InputData)0;
                id.positionWS = i.positionWS;
                id.positionCS = i.positionCS;
                id.normalWS = n;
                id.viewDirectionWS = v;
                id.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                id.fogCoord = i.fogFactor;
                id.bakedGI = SampleSH(n);
                id.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                id.shadowMask = half4(1, 1, 1, 1);

                SurfaceData sd = (SurfaceData)0;
                sd.albedo = albedo.rgb;
                sd.alpha = 1;
                sd.smoothness = _Smoothness;
                sd.occlusion = lerp(1.0 - 0.2 * _FeltStrength, 1.0, saturate(fiber * 1.5)); // tiny dark gaps between fibres // tiny dark gaps between fibres
                sd.emission = _EmissionColor.rgb;
                sd.normalTS = half3(0, 0, 1);

                half4 c = UniversalFragmentPBR(id, sd);

                // soft wrap: light bleeds gently round the dark side (wool scatters light)
                Light mainLight = GetMainLight(id.shadowCoord);
                half ndl = dot(n, mainLight.direction);
                half wrap = saturate((ndl + _Wrap) / (1 + _Wrap)) - saturate(ndl);
                c.rgb += albedo.rgb * mainLight.color * wrap * 0.4 * lerp(0.6, 1.0, mainLight.shadowAttenuation);

                // fuzzy sheen at grazing angles, broken up by the fibres (velvet / wool halo)
                half fres = 1.0 - saturate(dot(normalize(i.normalWS), v));
                half fuzz = pow(fres, 2.2) * (0.55 + 0.9 * fiber);
                half lit = 0.45 + 0.55 * saturate(ndl + 0.4);
                c.rgb += _RimColor.rgb * albedo.rgb * 1.6 * fuzz * _RimStrength * lit;

                c.rgb = MixFog(c.rgb, i.fogFactor);
                return half4(c.rgb, 1);
            }
            ENDHLSL
        }

        // A single short shell just outside the surface, cut into wisps by the fibre texture: the soft wool halo.
        // Enabled per material (WWMat.Felt turns this pass on when Fuzz Length > 0). Costs one extra draw, no shadows.
        Pass
        {
            Name "FeltFuzz"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings
            {
                float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2;
                half fogFactor : TEXCOORD3; float3 positionOS : TEXCOORD4; float3 normalOS : TEXCOORD5;
            };
            Varyings vert (Attributes v)
            {
                Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(v);
                float3 pws = WindWorldPos(v.positionOS.xyz);
                float3 nws = TransformObjectToWorldNormal(v.normalOS);
                pws += nws * _FuzzLength;
                o.positionWS = pws; o.positionCS = TransformWorldToHClip(pws); o.normalWS = nws;
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap); o.fogFactor = ComputeFogFactor(o.positionCS.z);
                o.positionOS = MetreOS(v.positionOS.xyz); o.normalOS = v.normalOS;
                return o;
            }
            half4 frag (Varyings i) : SV_Target
            {
                if (_FuzzLength <= 0.0) discard;
                half blot; float4 felt = FeltSample(i.positionOS * 1.7, i.normalOS, blot);
                float3 v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half facing = saturate(dot(normalize(i.normalWS), v));
                // sparse wisps, a little denser at grazing angles (where real fuzz shows)
                clip(felt.w * (1.15 - facing * 0.35) - _FuzzCutoff);
                half3 albedo = (SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor).rgb;
                albedo *= 1.0 + (blot - 0.5) * 2.0 * _ColorVariation;
                albedo = WoolColour(albedo, felt.w, blot);
                float3 n = normalize(TransformObjectToWorldNormal(felt.xyz));
                Light L = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half ndl = saturate((dot(n, L.direction) + _Wrap) / (1 + _Wrap));
                half3 c = albedo * (SampleSH(n) + L.color * ndl * lerp(0.55, 1.0, L.shadowAttenuation));
                c *= 1.06; // fuzz catches a little extra light
                c = MixFog(c, i.fogFactor);
                return half4(c, 1);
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
            float3 _LightDirection;
            float3 _LightPosition;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; };
            Varyings vert (Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 pws = WindWorldPos(v.positionOS.xyz);
                float3 nws = TransformObjectToWorldNormal(v.normalOS);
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
                o.positionCS = pcs;
                return o;
            }
            half4 frag (Varyings i) : SV_Target { return 0; }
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
            half frag (Varyings i) : SV_Target { return 0; }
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
            Varyings vert (Attributes v)
            {
                Varyings o; UNITY_SETUP_INSTANCE_ID(v);
                o.positionCS = TransformWorldToHClip(WindWorldPos(v.positionOS.xyz));
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }
            half4 frag (Varyings i) : SV_Target { return half4(NormalizeNormalPerPixel(i.normalWS), 0); }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
