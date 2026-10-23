Shader "IOW/Ocean"
{
    // Дешёвый океан: волны считаются только в вершинном шейдере (3 синуса),
    // цвет/пена берутся из запечённой карты глубины (1 выборка), блик солнца - формулой.
    Properties
    {
        _ShallowColor ("Shallow color", Color) = (0.25, 0.78, 0.78, 1)
        _DeepColor ("Deep color", Color) = (0.05, 0.28, 0.5, 1)
        _FoamColor ("Foam color", Color) = (1, 1, 1, 1)
        _HazeColor ("Horizon haze color", Color) = (0.66, 0.84, 0.91, 1)
        _DepthTex ("Depth map (R: 0 shore .. 1 deep)", 2D) = "black" {}
        _Noise ("Noise", 2D) = "gray" {}
        _MapExtent ("Depth map half size (world)", Float) = 100
        _WaveHeight ("Wave height", Float) = 0.16
        _WaveSpeed ("Wave speed", Float) = 1
        _LightDir ("Light direction (world)", Vector) = (0.35, -0.8, 0.45, 0)
        _HazeStart ("Haze start distance", Float) = 160
        _HazeEnd ("Haze end distance", Float) = 520
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }
        LOD 100

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _ShallowColor;
            fixed4 _DeepColor;
            fixed4 _FoamColor;
            fixed4 _HazeColor;
            sampler2D _DepthTex;
            sampler2D _Noise;
            float _MapExtent;
            float _WaveHeight;
            float _WaveSpeed;
            float4 _LightDir;
            float _HazeStart;
            float _HazeEnd;

            struct appdata { float4 vertex : POSITION; };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 wpos : TEXCOORD0;
                float3 wnrm : TEXCOORD1;
            };

            v2f vert(appdata v)
            {
                v2f o;
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                float t = _Time.y * _WaveSpeed;

                // затухание волн вдали от острова
                float amp = _WaveHeight * (1.0 - saturate((length(wp.xz) - 80.0) / 200.0));

                float2 d1 = normalize(float2(1.0, 0.6));
                float2 d2 = normalize(float2(-0.4, 1.0));
                float2 d3 = normalize(float2(0.8, -0.5));
                float w1 = 0.30 * dot(d1, wp.xz) + t * 1.1;
                float w2 = 0.48 * dot(d2, wp.xz) + t * 1.5;
                float w3 = 0.80 * dot(d3, wp.xz) + t * 2.0;

                float h = sin(w1) * 0.6 + sin(w2) * 0.3 + sin(w3) * 0.15;
                float2 dh = cos(w1) * 0.6 * 0.30 * d1
                          + cos(w2) * 0.3 * 0.48 * d2
                          + cos(w3) * 0.15 * 0.80 * d3;

                wp.y += h * amp;
                o.wnrm = normalize(float3(-dh.x * amp, 1.0, -dh.y * amp));
                o.wpos = wp;
                o.pos = UnityWorldToClipPos(wp);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 muv = i.wpos.xz / (2.0 * _MapExtent) + 0.5;
                float depth = tex2D(_DepthTex, muv).r;

                float nz = tex2D(_Noise, i.wpos.xz * 0.08 + float2(_Time.y * 0.015, _Time.y * 0.01)).r;
                float nz2 = tex2D(_Noise, i.wpos.xz * 0.21 - float2(_Time.y * 0.02, -_Time.y * 0.015)).r;

                // цвет по глубине + мягкие пятна
                float3 col = lerp(_ShallowColor.rgb, _DeepColor.rgb, smoothstep(0.0, 0.75, depth));
                col *= 0.92 + 0.16 * nz;

                float3 n = normalize(i.wnrm);
                float3 V = normalize(_WorldSpaceCameraPos - i.wpos);

                // отражение неба по Френелю
                float fres = pow(1.0 - saturate(dot(n, V)), 3.0);
                col = lerp(col, _HazeColor.rgb, fres * 0.35);

                // блик солнца
                float3 L = -normalize(_LightDir.xyz);
                float3 Hv = normalize(L + V);
                float spec = pow(saturate(dot(n, Hv)), 90.0) * smoothstep(0.25, 0.8, nz2) * 0.9;
                col += spec;

                // пена: у самой кромки + бегущие к берегу полосы
                float wob = (nz - 0.5) * 0.05;
                float shoreFoam = 1.0 - smoothstep(0.015, 0.075, depth + wob);
                float band = 0.5 + 0.5 * sin(depth * 38.0 - _Time.y * 1.4 + nz * 4.0);
                float waveFoam = smoothstep(0.82, 1.0, band)
                               * (1.0 - smoothstep(0.12, 0.42, depth))
                               * smoothstep(0.03, 0.08, depth);
                float foam = saturate(shoreFoam + waveFoam * 0.55);
                col = lerp(col, _FoamColor.rgb, foam * 0.85);

                float alpha = lerp(0.55, 1.0, smoothstep(0.0, 0.6, depth));
                alpha = max(alpha, foam);

                // дымка к горизонту
                float dist = distance(_WorldSpaceCameraPos, i.wpos);
                float hz = smoothstep(_HazeStart, _HazeEnd, dist);
                col = lerp(col, _HazeColor.rgb, hz);
                alpha = lerp(alpha, 1.0, hz);

                return fixed4(col, alpha);
            }
            ENDCG
        }
    }
    FallBack Off
}
