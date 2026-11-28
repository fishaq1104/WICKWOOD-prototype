// Wickwood - World Map picture: places the Mender has not explored yet are drawn in soft grey;
// explored ground shows the full colour map. _RevealTex (white = explored) is painted by WWWorldMap.
// A normal UI shader otherwise (works with masks, Canvas groups and the URP).
Shader "Wickwood/UI Map Reveal"
{
    Properties
    {
        [PerRendererData] _MainTex ("Map", 2D) = "white" {}
        _RevealTex ("Explored (white)", 2D) = "black" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Unexplored ("Unexplored tint", Color) = (0.86, 0.82, 0.76, 1)
        _Paper ("Paper wash (0-1)", Range(0,1)) = 0.35

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata_t { float4 vertex : POSITION; float4 color : COLOR; float2 texcoord : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float4 worldPosition : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };

            sampler2D _MainTex; sampler2D _RevealTex;
            fixed4 _Color; fixed4 _Unexplored; fixed4 _TextureSampleAdd; float4 _ClipRect; float _Paper;

            v2f vert (appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.worldPosition = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = (tex2D(_MainTex, i.uv) + _TextureSampleAdd) * i.color;
                float explored = saturate(tex2D(_RevealTex, i.uv).r);
                float lum = dot(c.rgb, float3(0.299, 0.587, 0.114));
                // unexplored: a soft, slightly warm grey (like a pencil sketch on felt), lifted toward the paper colour
                fixed3 grey = lerp(lum.xxx * _Unexplored.rgb * 1.08, _Unexplored.rgb, _Paper);
                c.rgb = lerp(grey, c.rgb, explored);
                #ifdef UNITY_UI_CLIP_RECT
                c.a *= UnityGet2DClipping(i.worldPosition.xy, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip (c.a - 0.001);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
