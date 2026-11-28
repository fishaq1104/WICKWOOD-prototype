// Wickwood - stylized gradient skybox with soft sun glow (URP compatible)
Shader "Wickwood/GradientSky"
{
    Properties
    {
        _TopColor ("Top Color", Color) = (0.42, 0.55, 0.72, 1)
        _MidColor ("Mid Color", Color) = (0.93, 0.74, 0.58, 1)
        _HorizonColor ("Horizon Color", Color) = (1.0, 0.82, 0.6, 1)
        _BottomColor ("Bottom Color", Color) = (0.45, 0.42, 0.32, 1)
        _MidHeight ("Mid Height", Range(0,1)) = 0.25
        _HorizonSharpness ("Horizon Sharpness", Range(0.5,10)) = 3
        _SunColor ("Sun Glow Color", Color) = (1.0, 0.75, 0.45, 1)
        _SunGlowSize ("Sun Glow Size", Range(1,64)) = 6
        _SunGlowIntensity ("Sun Glow Intensity", Range(0,4)) = 0.9
        _SunDiscSize ("Sun Disc Size", Range(100,5000)) = 1800
        _Exposure ("Exposure", Range(0,3)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
            half4 _TopColor, _MidColor, _HorizonColor, _BottomColor, _SunColor;
            float _MidHeight, _HorizonSharpness, _SunGlowSize, _SunGlowIntensity, _SunDiscSize, _Exposure;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings vert (Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float y = d.y;
                half3 col;
                if (y >= 0)
                {
                    float h = saturate(pow(saturate(y), 1.0 / _HorizonSharpness));
                    half3 lower = lerp(_HorizonColor.rgb, _MidColor.rgb, saturate(h / max(_MidHeight, 0.001)));
                    col = lerp(lower, _TopColor.rgb, saturate((h - _MidHeight) / max(1 - _MidHeight, 0.001)));
                }
                else
                {
                    col = lerp(_HorizonColor.rgb, _BottomColor.rgb, saturate(-y * 4));
                }
                Light sun = GetMainLight();
                float s = saturate(dot(d, sun.direction));
                col += _SunColor.rgb * pow(s, _SunGlowSize) * _SunGlowIntensity;
                col += _SunColor.rgb * smoothstep(0.0, 1.0, pow(s, _SunDiscSize)) * 2;
                return half4(col * _Exposure, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
