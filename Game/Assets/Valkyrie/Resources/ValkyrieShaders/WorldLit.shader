// Земля, деревья, постройки, фигурки. Цвет берётся из вершин.
// Альфа вершины — насколько сильно её качает ветер.
Shader "Valkyrie/WorldLit"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _Glow ("Glow", Range(0,1)) = 0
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
            fixed3 c = IN.color.rgb * _Color.rgb;
            o.Albedo = c * (1 - _Glow);
            o.Emission = c * _Glow;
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
