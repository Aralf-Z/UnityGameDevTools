Shader "Sanmon/Hostile Danger"
{
    Properties
    {
        _Color ("Hostile red", Color) = (0.94,0.27,0.24,1)
        _Hot ("Hot edge", Color) = (1,0.74,0.45,1)
        _Dark ("Dark bed", Color) = (0.26,0.06,0.14,1)
        _Shape ("Circle / sector / lane", Float) = 0
        _Arc ("Half arc radians", Float) = 3.14159
        _Progress ("Cast progress", Range(0,1)) = 0
        _Impact ("Impact", Float) = 0
        _Symbol ("Guard / haste / mend", Float) = 0
        _Style ("Attack signature", Float) = 0
        _Count ("Projectile lanes", Float) = 1
        _Spread ("Lane spacing", Float) = 0.2
    }
    SubShader
    {
        Tags { "Queue"="Transparent+5" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Offset -1, -1
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            fixed4 _Color, _Hot, _Dark;
            float _Shape, _Arc, _Progress, _Impact, _Symbol, _Style, _Count, _Spread;
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; return o; }
            fixed4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv;
                float r = length(p);
                float angle = abs(atan2(p.x, p.y));
                float distanceToEdge = 1 - r;
                if (_Shape > 1.5) distanceToEdge = 1 - max(abs(p.x), abs(p.y));
                else if (_Shape > 0.5) distanceToEdge = min(distanceToEdge, (_Arc - angle) * max(r, 0.1));
                clip(distanceToEdge);
                float edge = 1 - smoothstep(0.018, 0.065, distanceToEdge);
                float innerEdge = (1 - smoothstep(0.065, 0.10, distanceToEdge)) * (1 - edge);
                float stripes = step(0.54, frac((p.x + p.y) * 10 - _Progress * 2));
                float fill = 1 - smoothstep(_Progress - 0.03, _Progress + 0.03, _Shape > 1.5 ? (p.y + 1) * 0.5 : r);
                float pulse = 0.72 + sin(_Progress * 24) * 0.20;
                float3 color = lerp(_Dark.rgb, _Color.rgb, stripes * 0.42 + fill * 0.35);
                color = lerp(color, _Color.rgb, innerEdge);
                color = lerp(color, lerp(_Color.rgb, _Hot.rgb, pulse * fill), edge);
                float alpha = 0.26 + stripes * 0.10 + fill * 0.18 + edge * 0.40;
                float signature = 0;
                float thetaSigned = atan2(p.x, p.y);
                if (_Style < 0.5)
                    signature = 1 - smoothstep(0.018,0.045,abs(r-0.78));
                else if (_Style < 1.5)
                    signature = (1 - smoothstep(0.012,0.035,abs(p.x))) * step(0,p.y) * smoothstep(0.1,0.3,r);
                else if (_Style > 8.5 && _Style < 9.5)
                {
                    // 轰炸：靶心与十字；与以施法者为中心的震地圈区分。
                    signature = (1 - smoothstep(0.025, 0.05, min(abs(p.x),abs(p.y)))) * smoothstep(0.2,0.35,r);
                    signature = max(signature, 1 - smoothstep(0.02,0.045,abs(r - 0.5)));
                }
                else if (_Style > 2.5 && _Style < 4.5)
                {
                    float teeth = pow(saturate(cos(thetaSigned * (_Style < 3.5 ? 6 : 12))), 16);
                    signature = teeth * smoothstep(0.7,0.9,r);
                    if (_Style > 3.5) signature = max(signature, 1 - smoothstep(0.015,0.04,abs(r-0.72)));
                }
                else if (_Style > 1.5 && _Style < 2.5)
                    signature = (1 - smoothstep(0.025,0.065,abs(abs(p.x)-abs(p.y)))) * smoothstep(0.3,0.5,r);
                else if (_Style > 5.5 && _Style < 12.5)
                {
                    float lane = floor(thetaSigned / max(0.01,_Spread) + 0.5);
                    float allowed = step(abs(lane), (_Count - 1) * 0.5 + 0.1);
                    signature = (1 - smoothstep(0.012,0.03,abs(thetaSigned-lane*_Spread)*max(r,0.2))) * allowed;
                    signature *= smoothstep(0.15,0.3,r);
                    if (_Style > 9.5 && _Style < 10.5) signature = max(signature, (1-smoothstep(0.025,0.06,abs(abs(p.x)-0.04))) * step(0,p.y));
                    if (_Style > 10.5 && _Style < 11.5) signature *= step(0.45,frac(r*7));
                    if (_Style > 7.5 && _Style < 8.5) signature = max(signature, pow(saturate(cos(thetaSigned*10 + r*12)),6) * smoothstep(0.65,0.9,r));
                }
                if (_Impact < 0.5)
                {
                    color = lerp(color, _Hot.rgb, signature * 0.85);
                    alpha = max(alpha, signature * 0.85);
                }
                if (_Shape > 1.5 && _Impact < 0.5)
                {
                    float along = frac((p.y + 1) * 2.5 - _Progress * 0.5) - 0.5;
                    float arrow = (1 - smoothstep(0.035, 0.075, abs(along + abs(p.x) * 0.35 - 0.15))) * (1 - smoothstep(0.65, 0.95, abs(p.x)));
                    color = lerp(color, _Hot.rgb, arrow * 0.85);
                    alpha = max(alpha, arrow * 0.85);
                }
                if (_Impact > 0.5)
                {
                    float theta = atan2(p.x,p.y);
                    float points = _Style < 3.5 ? 6 : _Style < 4.5 ? 14 : _Style > 10.5 && _Style < 11.5 ? 5 : 9;
                    float jaggedRadius = 0.65 + 0.30 * pow(saturate(cos(theta * points)), 3);
                    float blast = 1 - smoothstep(jaggedRadius - 0.045, jaggedRadius, r);
                    float cracks = (1 - smoothstep(0.012, 0.045, abs(sin(theta * 7)) * r)) * smoothstep(0.18, 0.28, r) * blast;
                    float wave = 1 - smoothstep(0.025, 0.065, abs(r - lerp(0.12, 0.98, _Progress)));
                    if (_Style < 1.5)
                    {
                        blast = smoothstep(0.58,0.7,r) * (1-smoothstep(0.88,0.98,r));
                        cracks = _Style < 0.5 ? 0 : (1-smoothstep(0.015,0.045,abs(p.x))) * step(0,p.y);
                        wave *= blast;
                    }
                    if (_Style > 3.5 && _Style < 4.5) wave = max(wave, 1-smoothstep(0.02,0.055,abs(r-lerp(0.1,0.7,_Progress))));
                    color = lerp(_Dark.rgb, _Color.rgb, blast * 0.60);
                    color = lerp(color, _Hot.rgb, saturate(wave * 0.70 + cracks * 0.65));
                    alpha = (blast * 0.52 + wave * 0.70 + cracks * 0.80 + edge * 0.25) * (1 - _Progress);
                }
                if (_Symbol > 0.5)
                {
                    float diamond = abs(p.x) + abs(p.y);
                    float glyph = 1 - smoothstep(0.025, 0.075, abs(diamond - 0.5));
                    if (_Symbol > 1.5 && _Symbol < 2.5) glyph = 1 - smoothstep(0.035, 0.08, abs(abs(p.x) - p.y * 0.65 - 0.12));
                    if (_Symbol > 2.5) glyph = step(min(abs(p.x), abs(p.y)), 0.08) * step(max(abs(p.x),abs(p.y)), 0.45);
                    color = lerp(_Dark.rgb, _Hot.rgb, max(edge, glyph));
                    alpha = (edge * 0.8 + glyph * 0.85 + 0.08) * (0.85 + sin(_Progress * 24) * 0.12);
                }
                return fixed4(color, saturate(alpha));
            }
            ENDCG
        }
    }
}
