// Кожа героев. Свойства те же, что у Standard, поэтому материал модели переводится на этот шейдер как есть (SkinLight.cs).
// Свет уходит в кожу и рассеивается: переход к тени широкий и тёплый, красный заходит в тень дальше остальных цветов.
Shader "Valkyrie/Skin"
{
    Properties
    {
        _MainTex ("Color", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [Normal] _BumpMap ("Normal", 2D) = "bump" {}
        _BumpScale ("Normal strength", Float) = 1
        _MetallicGlossMap ("Gloss in alpha", 2D) = "black" {}
        _GlossMapScale ("Gloss", Range(0,1)) = 1
        _Scatter ("How far light goes into shade, by color", Color) = (0.34, 0.24, 0.20, 0)
        _Shade ("Light left in a cast shadow, by color", Color) = (0.24, 0.18, 0.16, 0)
        _Smooth ("Diffuse ignores small relief", Range(0,1)) = 0.55
        _Pale ("Color toward grey", Range(0,1)) = 0.3
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        CGPROGRAM
        #pragma surface surf Skin fullforwardshadows addshadow nolightmap nodynlightmap nodirlightmap nometa
        #pragma target 3.0
        #include "UnityPBSLighting.cginc"

        sampler2D _MainTex, _BumpMap, _MetallicGlossMap;
        fixed4 _Color;
        half _BumpScale, _GlossMapScale, _Smooth, _Pale;
        half4 _Scatter, _Shade;

        struct Input { float2 uv_MainTex; float3 worldNormal; INTERNAL_DATA };

        struct SkinOutput
        {
            fixed3 Albedo;
            float3 Normal;  // с порами и морщинами: для блеска
            float3 Soft;    // почти гладкая: для рассеянного света
            half3 Emission;
            half Smoothness;
            fixed Alpha;
        };

        void surf(Input IN, inout SkinOutput o)
        {
            o.Albedo = tex2D(_MainTex, IN.uv_MainTex).rgb * _Color.rgb;
            o.Albedo = lerp(o.Albedo, Luminance(o.Albedo), _Pale); // тёплый свет сам добавляет цвета, иначе лицо кирпичное рядом с кистями
            float3 relief = UnpackScaleNormal(tex2D(_BumpMap, IN.uv_MainTex), _BumpScale);
            o.Normal = relief;
            o.Soft = WorldNormalVector(IN, normalize(lerp(relief, float3(0, 0, 1), _Smooth)));
            o.Smoothness = tex2D(_MetallicGlossMap, IN.uv_MainTex).a * _GlossMapScale;
            o.Alpha = 1;
        }

        half4 LightingSkin(SkinOutput s, half3 viewDir, UnityGI gi)
        {
            float3 n = normalize(s.Normal), l = gi.light.dir, h = Unity_SafeNormalize(l + viewDir);
            half facing = dot(normalize(s.Soft), l);
            half3 diffuse = saturate((facing + _Scatter.rgb) / (1 + _Scatter.rgb));
            diffuse *= lerp(diffuse, 1, 0.5); // к самому краю гаснет плавно, без видимой черты

            // Блеск кожи слабый: четыре сотых света на прямом взгляде, больше к краю
            half nl = saturate(dot(n, l)), nv = saturate(dot(n, viewDir)), nh = saturate(dot(n, h)), lh = saturate(dot(l, h));
            half rough = max(SmoothnessToRoughness(s.Smoothness), 0.02);
            half shine = SmithJointGGXVisibilityTerm(nl, nv, rough) * GGXTerm(nh, rough) * UNITY_PI;
            half3 gloss = max(0, shine * nl) * FresnelTerm(0.028, lh);

            half4 c;
            c.rgb = s.Albedo * (diffuse * gi.light.color + gi.indirect.diffuse) + gloss * gi.light.color;
            c.a = 1;
            return c;
        }

        void LightingSkin_GI(SkinOutput s, UnityGIInput data, inout UnityGI gi)
        {
            // Тень бровей и носа не глухая: сквозь кожу доходит немного тёплого света
            half3 light = lerp(_Shade.rgb, 1, data.atten);
            data.atten = 1;
            gi = UnityGlobalIllumination(data, 1, normalize(s.Soft));
            gi.light.color *= light;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
