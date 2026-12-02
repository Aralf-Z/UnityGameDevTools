Shader "Sanmon/Enemy Facets"
{
    Properties
    {
        _Color ("Body tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                fixed4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                half3 normal : TEXCOORD1;
                fixed4 color : COLOR;
                SHADOW_COORDS(2)
                UNITY_FOG_COORDS(3)
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            fixed4 _Color;

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color;
                TRANSFER_SHADOW(o);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half3 normal = normalize(i.normal);
                half diffuse = saturate(dot(normal, normalize(UnityWorldSpaceLightDir(i.worldPos))));
                half band = lerp(0.48, 1.0, smoothstep(0.24, 0.38, diffuse));
                half shadow = SHADOW_ATTENUATION(i);
                half3 ambient = max(half3(0.27, 0.32, 0.36), ShadeSH9(half4(normal, 1)) * 0.55);
                half3 tint = lerp(i.color.rgb, i.color.rgb * _Color.rgb, i.color.a);
                half3 lit = tint * (ambient + _LightColor0.rgb * band * shadow * 0.65);
                half rim = pow(1 - saturate(dot(normal, normalize(_WorldSpaceCameraPos - i.worldPos))), 3);
                lit += tint * rim * 0.13;
                // 固定面具/金色眼睛保留自身颜色；亮色部位略自发光，俯视时仍能识别。
                lit += i.color.rgb * (1 - i.color.a) * saturate(dot(i.color.rgb, half3(0.3, 0.59, 0.11)) - 0.45) * 0.35;
                fixed4 result = fixed4(lit, 1);
                UNITY_APPLY_FOG(i.fogCoord, result);
                return result;
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
    Fallback "Diffuse"
}
