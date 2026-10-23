Shader "IOW/Zone Overlay"
{
    // Полупрозрачная подсветка территории: цвет задаёт _Color (ZoneVisual через MaterialPropertyBlock),
    // прозрачность берётся из альфы вершин (у границ зоны ярче).
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _Strength ("Strength", Range(0, 2)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+1" "IgnoreProjector" = "True" }

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Offset -2, -2

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            float _Strength;

            struct appdata
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed a : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.a = v.color.a;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                return fixed4(_Color.rgb, saturate(i.a * _Color.a * _Strength));
            }
            ENDCG
        }
    }
    FallBack Off
}
