// Готовые деревья и валуны: цвет из текстуры, хвоя и листья вырезаны по альфе.
// Красный канал вершины — насколько сильно её качает ветер, 0 у ствола. Зелёный — затенение в глубине кроны.
// Нормали листвы смотрят наружу от кроны с обеих сторон, поэтому изнанку не переворачиваем.
// В материале должен быть включён GPU Instancing, иначе сборка вырежет нужный вариант.
Shader "Valkyrie/ReadyTree"
{
    Properties
    {
        _MainTex ("Color, alpha cuts", 2D) = "white" {}
        [Normal] _BumpMap ("Normal", 2D) = "bump" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Snow ("Snow on top", Range(0,1)) = 0
        _Cutoff ("Alpha cutoff", Range(0,1)) = 0.4
        _Sway ("Wind", Range(0,1)) = 1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull [_Cull]

        CGPROGRAM
        #pragma surface surf Wrap vertex:vert finalcolor:final fullforwardshadows addshadow nofog nolightmap nodynlightmap nodirlightmap nometa noforwardadd
        #pragma target 3.0
        #include "ValkyrieFog.cginc"

        sampler2D _MainTex;
        sampler2D _BumpMap;
        half _Cutoff;
        half _Sway;
        UNITY_INSTANCING_BUFFER_START(Props)
            UNITY_DEFINE_INSTANCED_PROP(fixed4, _Color)
            UNITY_DEFINE_INSTANCED_PROP(half, _Snow)
        UNITY_INSTANCING_BUFFER_END(Props)
        float4 _ValkHero; // где герой: деревья между ним и камерой становятся сквозными

        struct Input
        {
            float2 uv_MainTex;
            float3 worldPos;
            float3 worldNormal;
            float4 color : COLOR;
            INTERNAL_DATA
        };

        half4 LightingWrap(SurfaceOutput s, half3 lightDir, half atten)
        {
            half d = saturate(dot(s.Normal, lightDir) * 0.8 + 0.2);
            half4 c;
            c.rgb = s.Albedo * _LightColor0.rgb * (d * atten);
            c.a = 1;
            return c;
        }

        void vert(inout appdata_full v)
        {
            float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
            float wave = sin(_Time.y * 1.7 + wp.x * 0.35 + wp.z * 0.27) + 0.5 * sin(_Time.y * 3.1 + wp.x * 0.9);
            wp.xz += float2(0.10, 0.06) * wave * v.color.r * _Sway; // в мировых осях: деревья повёрнуты по-разному
            v.vertex.xyz = mul(unity_WorldToObject, float4(wp, 1)).xyz;
        }

        void surf(Input IN, inout SurfaceOutput o)
        {
            fixed4 t = tex2D(_MainTex, IN.uv_MainTex);
            clip(t.a - _Cutoff);
            // Просвет к герою нужен и в карте глубины камеры: по ней накладываются тени, и невидимая крона оставляла на земле пятно.
            // В карту теней от солнца (проекция без перспективы) всё попадает целиком.
            #ifdef UNITY_PASS_SHADOWCASTER
            bool open = UNITY_MATRIX_P[3][3] < 0.5;
            #else
            bool open = true;
            #endif
            if (open)
            {
                float3 toHero = _ValkHero.xyz - _WorldSpaceCameraPos;
                float3 toPoint = IN.worldPos - _WorldSpaceCameraPos;
                float along = saturate(dot(toPoint, toHero) / max(0.01, dot(toHero, toHero)));
                float aside = distance(toPoint, toHero * min(along, 0.92));
                float solid = saturate((aside - 1.3) / 1.6);
                float4 spot = ComputeScreenPos(mul(UNITY_MATRIX_VP, float4(IN.worldPos, 1))); // IN.screenPos в проходе теней пустой
                float2 cell = floor(spot.xy / spot.w * _ScreenParams.xy);
                float grain = frac(52.9829189 * frac(dot(cell, float2(0.06711056, 0.00583715))));
                clip(solid - grain * 0.98 - 0.01);
            }
            o.Normal = UnpackNormal(tex2D(_BumpMap, IN.uv_MainTex));
            float up = saturate(WorldNormalVector(IN, o.Normal).y * 1.6);
            o.Albedo = lerp(t.rgb * IN.color.g * UNITY_ACCESS_INSTANCED_PROP(Props, _Color).rgb, fixed3(0.72, 0.76, 0.82), up * UNITY_ACCESS_INSTANCED_PROP(Props, _Snow));
            o.Alpha = 1;
        }

        void final(Input IN, SurfaceOutput o, inout fixed4 color)
        {
            color.rgb = ApplyValkFog(color.rgb, IN.worldPos);
        }
        ENDCG
    }
    Fallback "Diffuse"
}
