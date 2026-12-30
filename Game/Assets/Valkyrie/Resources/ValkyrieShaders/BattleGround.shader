// Земля поля боя: цвет из вершин, поверх него мелкая фактура и неровности из одной повторяющейся текстуры.
// В текстуре: rgb — оттенок, a — высота.
Shader "Valkyrie/BattleGround"
{
    Properties
    {
        _Detail ("Detail", 2D) = "gray" {}
        _Tile ("Tiles per metre", Float) = 0.33
        _Bump ("Bump", Float) = 1.6
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }

        CGPROGRAM
        #pragma surface surf Lambert finalcolor:final fullforwardshadows nofog nolightmap nodynlightmap nodirlightmap nometa noforwardadd
        #pragma target 3.0
        #include "ValkyrieFog.cginc"

        sampler2D _Detail;
        float _Tile;
        float _Bump;

        struct Input
        {
            float4 color : COLOR;
            float3 worldPos;
        };

        void surf(Input IN, inout SurfaceOutput o)
        {
            float2 uv = IN.worldPos.xz * _Tile;
            // Второй слой крупнее и повёрнут, чтобы не было видно повтора
            float2 uv2 = float2(uv.x * 0.83 + uv.y * 0.55, uv.y * 0.83 - uv.x * 0.55) * 0.31;
            fixed4 a = tex2D(_Detail, uv);
            fixed4 b = tex2D(_Detail, uv2);
            // Мелкий слой только вблизи: издали он дал бы рябь
            float near = saturate(1.0 - (distance(IN.worldPos, _WorldSpaceCameraPos) - 6.0) / 24.0);
            fixed4 f = tex2D(_Detail, uv.yx * 3.7);
            float e = 1.0 / 256.0;
            float dx = tex2D(_Detail, uv + float2(e, 0)).a - tex2D(_Detail, uv - float2(e, 0)).a;
            float dz = tex2D(_Detail, uv + float2(0, e)).a - tex2D(_Detail, uv - float2(0, e)).a;
            dx += (tex2D(_Detail, uv.yx * 3.7 + float2(0, e)).a - tex2D(_Detail, uv.yx * 3.7 - float2(0, e)).a) * near;
            dz += (tex2D(_Detail, uv.yx * 3.7 + float2(e, 0)).a - tex2D(_Detail, uv.yx * 3.7 - float2(e, 0)).a) * near;
            float grit = lerp(1.0, saturate((f.g - 0.28) * 2.6) * 0.75 + 0.62, near);
            // На светлом песке и снегу та же крупа смотрелась бы слишком резко
            float pale = saturate(dot(IN.color.rgb, float3(0.3, 0.59, 0.11)) * 2.0 - 0.75) * 0.65;
            grit = lerp(grit, 1.0, pale);
            o.Albedo = IN.color.rgb * lerp(a.rgb + b.rgb, float3(0.95, 0.95, 0.95), pale * 0.5) * grit;
            o.Normal = normalize(float3(-dx * _Bump, -dz * _Bump, 1));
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
