// Земля, деревья, постройки, фигурки. Цвет берётся из вершин.
// Альфа вершины — насколько сильно её качает ветер.
Shader "Valkyrie/WorldLit"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _Glow ("Glow", Range(0,1)) = 0
        _SeeThrough ("Open view to hero", Range(0,1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull [_Cull]

        CGPROGRAM
        #pragma surface surf Wrap vertex:vert finalcolor:final fullforwardshadows addshadow nofog nolightmap nodynlightmap nodirlightmap nometa noforwardadd
        #pragma target 3.0
        #include "ValkyrieFog.cginc"

        fixed4 _Color;
        half _Glow;
        half _SeeThrough;
        float4 _ValkHero; // где герой: деревья между ним и камерой становятся сквозными

        struct Input
        {
            float4 color : COLOR;
            float3 worldPos;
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
            v.vertex.xz += float2(0.10, 0.06) * wave * v.color.a;
        }

        void surf(Input IN, inout SurfaceOutput o)
        {
            // Просвет к герою нужен и в карте глубины камеры: по ней накладываются тени, и невидимая крона оставляла на земле пятно.
            // В карту теней от солнца (проекция без перспективы) всё попадает целиком.
            #ifdef UNITY_PASS_SHADOWCASTER
            bool open = UNITY_MATRIX_P[3][3] < 0.5;
            #else
            bool open = true;
            #endif
            if (open && _SeeThrough > 0.5)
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
            fixed3 c = IN.color.rgb * _Color.rgb;
            o.Albedo = c * (1 - _Glow);
            o.Emission = c * _Glow;
            o.Alpha = 1;
        }

        void final(Input IN, SurfaceOutput o, inout fixed4 color)
        {
            float3 seen = ApplyValkFog(color.rgb, IN.worldPos);
            color.rgb = lerp(seen, max(seen, color.rgb), _Glow); // огонь и глаза горят в полную силу
        }
        ENDCG
    }
    Fallback "Diffuse"
}
