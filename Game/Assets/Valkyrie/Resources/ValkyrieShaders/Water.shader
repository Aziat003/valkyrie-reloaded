// Вода озера и реки. uv.x — глубина в метрах (меньше нуля — суша).
Shader "Valkyrie/Water"
{
    Properties
    {
        _Shallow ("Shallow", Color) = (0.36,0.62,0.62,1)
        _Deep ("Deep", Color) = (0.07,0.19,0.30,1)
        _SkyTint ("Sky", Color) = (0.72,0.74,0.80,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "ValkyrieFog.cginc"

            fixed4 _Shallow, _Deep, _SkyTint;
            fixed4 _LightColor0;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float depth : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.world.y += 0.05 * sin(_Time.y * 1.1 + o.world.x * 0.21 + o.world.z * 0.17);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.depth = v.uv.x;
                return o;
            }

            float2 Ripple(float2 p, float2 dir, float freq, float speed, float amp)
            {
                return dir * cos(dot(p, dir) * freq + _Time.y * speed) * amp;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = i.world.xz;
                float dist = distance(i.world, _WorldSpaceCameraPos);
                float2 bend = float2(sin(p.y * 0.23 + _Time.y * 0.4), cos(p.x * 0.19 - _Time.y * 0.3)) * 1.6;
                p += bend;
                float2 s = Ripple(p, float2(0.80, 0.60), 0.7, 1.2, 0.07)
                         + Ripple(p, float2(-0.45, 0.89), 1.3, 1.7, 0.06)
                         + Ripple(p, float2(0.96, -0.28), 2.6, 2.3, 0.05)
                         + Ripple(p, float2(0.20, 0.98), 4.7, 3.1, 0.04);
                s *= saturate(1.2 - dist / 260.0);
                float3 n = normalize(float3(-s.x, 1, -s.y));
                float3 v = normalize(_WorldSpaceCameraPos - i.world);
                float3 l = normalize(_WorldSpaceLightPos0.xyz);

                float depth01 = saturate(i.depth / 3.2);
                float3 col = lerp(_Shallow.rgb, _Deep.rgb, sqrt(depth01));
                float fresnel = 0.05 + 0.75 * pow(1 - saturate(dot(n, v)), 4);
                col = lerp(col, _SkyTint.rgb, fresnel);

                float3 h = normalize(l + v);
                col += _LightColor0.rgb * pow(saturate(dot(n, h)), 180) * 0.9;

                // Пена ходит вдоль берега
                float edge = i.depth - 0.10 - 0.08 * sin(_Time.y * 0.9 + p.x * 0.5 + p.y * 0.4);
                float foam = saturate(1 - abs(edge) / 0.09) * 0.55;
                col = lerp(col, float3(0.93, 0.95, 0.95), foam);

                float alpha = saturate(lerp(0.45, 0.96, depth01) + foam * 0.4 + fresnel * 0.4);
                return fixed4(ApplyValkFog(col, i.world), alpha);
            }
            ENDCG
        }
    }
}
