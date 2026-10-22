Shader "IOW/Stylized Lit"
{
    // Дешёвый стилизованный шейдер для острова: цвет вершин + детальный шум (triplanar)
    // + мягкое направленное освещение. Без теней и без зависимости от URP/Built-in.
    Properties
    {
        _Detail ("Detail noise", 2D) = "gray" {}
        _DetailScale ("Detail scale (world units)", Float) = 2.6
        _DetailStrength ("Detail strength", Range(0, 1)) = 0.3
        _LightDir ("Light direction (world)", Vector) = (0.35, -0.8, 0.45, 0)
        _LightColor ("Light color", Color) = (1, 0.95, 0.86, 1)
        _Ambient ("Ambient", Color) = (0.46, 0.54, 0.64, 1)
        _Wrap ("Wrap lighting", Range(0, 1)) = 0.3
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        LOD 100

        Pass
        {
            Cull Back

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _Detail;
            float _DetailScale;
            float _DetailStrength;
            float4 _LightDir;
            fixed4 _LightColor;
            fixed4 _Ambient;
            float _Wrap;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                fixed4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 wpos : TEXCOORD0;
                float3 wnrm : TEXCOORD1;
                fixed4 col : COLOR0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.wpos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.wnrm = UnityObjectToWorldNormal(v.normal);
                o.col = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.wnrm);

                // triplanar-детализация одной текстурой шума
                float3 bl = pow(abs(n), 4.0);
                bl /= (bl.x + bl.y + bl.z + 0.0001);
                float dn = tex2D(_Detail, i.wpos.zy / _DetailScale).r * bl.x
                         + tex2D(_Detail, i.wpos.xz / _DetailScale).r * bl.y
                         + tex2D(_Detail, i.wpos.xy / _DetailScale).r * bl.z;

                float3 albedo = i.col.rgb * (1.0 + (dn - 0.5) * 2.0 * _DetailStrength);

                float ndl = dot(n, -normalize(_LightDir.xyz));
                float lit = saturate((ndl + _Wrap) / (1.0 + _Wrap));
                float3 c = albedo * (_Ambient.rgb + _LightColor.rgb * lit);
                return fixed4(c, 1.0);
            }
            ENDCG
        }
    }
    FallBack Off
}
