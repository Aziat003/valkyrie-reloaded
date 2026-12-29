// Звери и сбруя: цвет с блеском в альфе, карта нормалей. _Cutoff > 0 — волосы карточками, тогда альфа вырезает, а блеск задаёт _Gloss.
Shader "Valkyrie/Coat"
{
    Properties
    {
        _MainTex ("Color, alpha gloss or cut", 2D) = "white" {}
        [Normal] _BumpMap ("Normal", 2D) = "bump" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Gloss ("Gloss", Range(0,1)) = 1
        _Gloss2 ("Gloss where vertex blue is 0", Range(0,1)) = 0.85
        _Cutoff ("Alpha cutoff, 0 off", Range(0,1)) = 0
        _Sheen ("Velvet edge", Range(0,1)) = 0
        _Shade ("Vertex green is shade", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        CGPROGRAM
        #pragma surface surf StandardSpecular finalcolor:final fullforwardshadows addshadow nofog nolightmap nodynlightmap nodirlightmap nometa noforwardadd
        #pragma target 3.0
        #include "ValkyrieFog.cginc"
        sampler2D _MainTex, _BumpMap;
        fixed4 _Color;
        half _Gloss, _Gloss2, _Cutoff, _Sheen, _Shade;
        struct Input { float2 uv_MainTex; float3 worldPos; float3 viewDir; float4 color : COLOR; };

        void surf(Input IN, inout SurfaceOutputStandardSpecular o)
        {
            fixed4 t = tex2D(_MainTex, IN.uv_MainTex);
            bool cut = _Cutoff > 0.001;
            if (cut) clip(t.a - _Cutoff);
            o.Normal = UnpackNormal(tex2D(_BumpMap, IN.uv_MainTex));
            half own = 1 - IN.color.b; // 1: глаза и дальний атлас, где у кусков свой блеск
            half rim = 1 - saturate(dot(normalize(IN.viewDir), o.Normal));
            o.Albedo = t.rgb * _Color.rgb * (1 + _Sheen * rim * rim * rim) * lerp(1, IN.color.g, _Shade); // ворс светлеет к краю
            o.Specular = cut ? lerp(0.012, 0.04, own) : 0.04; // волос почти не бликует, иначе грива серая
            o.Smoothness = cut ? lerp(_Gloss, _Gloss2, own) : t.a * _Gloss;
            o.Alpha = 1;
        }

        void final(Input IN, SurfaceOutputStandardSpecular o, inout fixed4 color) { color.rgb = ApplyValkFog(color.rgb, IN.worldPos); }
        ENDCG
    }
    Fallback "Transparent/Cutout/VertexLit"
}
