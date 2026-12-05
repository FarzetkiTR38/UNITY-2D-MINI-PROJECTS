Shader "ArrowSwarm/UI/DefenseHudPalette"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _RimPalette ("Rim Hue / Saturation", Vector) = (0.58,0.8,0,0)
        _RimSoftening ("Rim Softening", Range(0,1)) = 0
        _InkPalette ("Ink Hue / Saturation", Vector) = (0.66,0.95,0,0)
        _PauseArtwork ("Pause Artwork", Float) = 0
        _DarkFill ("Dark Appearance", Float) = 0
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
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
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
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata { float4 vertex:POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; float4 localUV:TEXCOORD1; };
            struct v2f { float4 vertex:SV_POSITION; fixed4 color:COLOR; float2 uv:TEXCOORD0; float2 localUV:TEXCOORD1; float2 position:TEXCOORD2; };
            sampler2D _MainTex;
            fixed4 _Color, _TextureSampleAdd;
            float4 _ClipRect, _RimPalette, _InkPalette;
            half _PauseArtwork, _DarkFill, _RimSoftening;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.color = v.color * _Color;
                o.uv = v.uv;
                o.localUV = v.localUV.xy;
                o.position = v.vertex.xy;
                return o;
            }

            half3 ToHsv(half3 rgb)
            {
                half4 k = half4(0, -1.0 / 3.0, 2.0 / 3.0, -1);
                half4 p = lerp(half4(rgb.bg, k.wz), half4(rgb.gb, k.xy), step(rgb.b, rgb.g));
                half4 q = lerp(half4(p.xyw, rgb.r), half4(rgb.r, p.yzx), step(p.x, rgb.r));
                half d = q.x - min(q.w, q.y);
                return half3(abs(q.z + (q.w - q.y) / max(6 * d, 0.001)), d / max(q.x, 0.001), q.x);
            }

            half3 ToRgb(half3 hsv)
            {
                half3 p = abs(frac(hsv.xxx + half3(1, 2.0 / 3.0, 1.0 / 3.0)) * 6 - 3);
                return hsv.z * lerp(half3(1, 1, 1), saturate(p - 1), hsv.y);
            }

            half InsideRoundRect(half2 uv, half2 edge, half2 corner)
            {
                half2 q = max(abs(uv - 0.5) - edge + corner, 0) / corner;
                return 1 - smoothstep(0.94, 1.04, length(q));
            }

            fixed4 frag(v2f i):SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) + _TextureSampleAdd;
                half3 rgb = c.rgb;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                rgb = LinearToGammaSpace(rgb);
                #endif

                half3 hsv = ToHsv(rgb);
                half colored = smoothstep(0.40, 0.49, hsv.x) * (1 - smoothstep(0.72, 0.77, hsv.x))
                    * smoothstep(0.08, 0.31, hsv.y) * smoothstep(0.12, 0.28, hsv.z);
                half panelInterior = InsideRoundRect(i.localUV, half2(0.467, 0.33), half2(0.07, 0.22));
                half pauseInterior = InsideRoundRect(i.localUV, half2(0.28, 0.34), half2(0.12, 0.14));
                half pauseBars = _PauseArtwork * pauseInterior * smoothstep(0.58, 0.66, hsv.x);
                half2 palette = lerp(_RimPalette.xy, _InkPalette.xy, pauseBars);
                half hue = frac(palette.x + (hsv.x - lerp(0.59, 0.66, pauseBars)) * 0.24);
                half saturation = hsv.y * (0.52 + palette.y * 0.24);
                half value = saturate(hsv.z * lerp(0.93, 0.75, pauseBars) + 0.012);
                rgb = lerp(rgb, ToRgb(half3(hue, saturation, value)),
                    colored * lerp(1 - panelInterior, 1, _PauseArtwork));

                if (_RimSoftening > 0)
                {
                    // Lift the darkest channel slightly while dimming colored chrome.
                    // Neutral highlights, the panel fill and the pause glyph retain their artwork.
                    half peak = max(rgb.r, max(rgb.g, rgb.b));
                    half chroma = peak - min(rgb.r, min(rgb.g, rgb.b));
                    half tint = saturate((chroma / max(peak, 0.001) - 0.09) / 0.14);
                    half bright = saturate((peak - 0.48) / 0.18);
                    half rim = colored * lerp(1 - panelInterior, 1 - pauseInterior, _PauseArtwork);
                    half3 softened = lerp(rgb, peak.xxx, 0.60 * _RimSoftening) * (1 - _RimSoftening);
                    rgb = lerp(rgb, softened, rim * tint * bright);
                }

                half3 darkPanel = ToRgb(half3(_RimPalette.x, 0.25, lerp(0.19, 0.32, i.localUV.y)));
                half pale = 1 - smoothstep(0.35, 0.70, hsv.y);
                rgb = lerp(rgb, darkPanel, _DarkFill * (1 - _PauseArtwork) * panelInterior * pale);
                rgb = lerp(rgb, ToRgb(half3(_RimPalette.x, 0.17, 0.95)), _DarkFill * pauseBars * colored);

                #if !defined(UNITY_COLORSPACE_GAMMA)
                rgb = GammaToLinearSpace(rgb);
                #endif
                c.rgb = rgb;
                c *= i.color;
                #ifdef UNITY_UI_CLIP_RECT
                c.a *= UnityGet2DClipping(i.position, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(c.a - 0.001);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
