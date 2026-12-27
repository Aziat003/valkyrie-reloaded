Shader "Valkyrie/Sky"
{
    Properties
    {
        _Top ("Top", Color) = (0.33,0.47,0.68,1)
        _Horizon ("Horizon", Color) = (0.80,0.74,0.70,1)
        _SunColor ("Sun", Color) = (1,0.86,0.62,1)
        _SunDir ("Sun direction", Vector) = (0,0.5,-1,0)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "ValkyrieFog.cginc"

            fixed4 _Top, _Horizon, _SunColor;
            float4 _SunDir;

            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.dir = vertex.xyz;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float up = saturate(d.y);
                float3 col = lerp(_Horizon.rgb, _Top.rgb, pow(up, 0.55));
                // Длинные вечерние облака
                float2 p = d.xz / (d.y + 0.25);
                float c = sin(p.x * 2.1 + _Time.y * 0.01) * sin(p.y * 5.3 + p.x * 1.4) + 0.5 * sin(p.x * 6.7 - p.y * 3.1);
                col = lerp(col, float3(0.97, 0.90, 0.84), smoothstep(0.55, 1.3, c) * 0.45 * smoothstep(0.03, 0.25, d.y));
                float sun = saturate(dot(d, normalize(_SunDir.xyz)));
                col += _SunColor.rgb * (pow(sun, 900) * 1.2 + pow(sun, 14) * 0.22);
                return fixed4(ApplyValkGrade(col), 1);
            }
            ENDCG
        }
    }
}
