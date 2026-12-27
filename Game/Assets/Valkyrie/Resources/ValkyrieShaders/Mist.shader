// Чёрный туман: мягкие клубы, повёрнутые к камере.
// Все 4 вершины клуба стоят в его центре; uv — угол, uv2.x — размер, uv2.y — очередь исчезновения.
Shader "Valkyrie/Mist"
{
    Properties
    {
        _Color ("Color", Color) = (0.08,0.07,0.12,0.6)
        _Amount ("Amount", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "ValkyrieFog.cginc"

            fixed4 _Color;
            float _Amount;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float2 uv2 : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; float2 data : TEXCOORD2; };

            v2f vert(appdata v)
            {
                v2f o;
                float3 c = mul(unity_ObjectToWorld, v.vertex).xyz;
                float phase = v.uv2.y * 40.0;
                c.x += sin(_Time.y * 0.13 + phase) * 5.0;
                c.z += cos(_Time.y * 0.11 + phase * 1.7) * 3.0;
                float3 right = UNITY_MATRIX_V[0].xyz;
                float3 up = normalize(UNITY_MATRIX_V[1].xyz + float3(0, 0.6, 0));
                float size = v.uv2.x * (1.0 + 0.08 * sin(_Time.y * 0.5 + phase));
                o.world = c + right * v.uv.x * size + up * v.uv.y * size * 0.55;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.uv = v.uv;
                float shown = saturate((_Amount - v.uv2.y) * 5.0);
                o.data = float2(shown, phase);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float a = atan2(i.uv.y, i.uv.x);
                float r = length(i.uv) * (1.0 + 0.10 * sin(a * 3.0 + i.data.y + _Time.y * 0.3) + 0.06 * sin(a * 5.0 - i.data.y));
                float soft = saturate(1.0 - r);
                soft = soft * soft * (3.0 - 2.0 * soft);
                soft *= saturate(i.world.y / 2.5);                                   // без резкого среза у воды
                soft *= saturate((distance(i.world, _WorldSpaceCameraPos) - 4.0) / 10.0); // не лепим на камеру
                float3 col = ApplyValkFog(_Color.rgb, i.world);
                return fixed4(col, soft * _Color.a * i.data.x);
            }
            ENDCG
        }
    }
}
