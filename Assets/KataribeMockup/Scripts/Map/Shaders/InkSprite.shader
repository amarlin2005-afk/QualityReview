// 「にじみ」と「色の濃さ」を変えられるスプライト用シェーダー（Melomony）
// にじみ：周りの点を混ぜてインクがにじんだように見せる／色の濃さ：0 で白黒、1 で元の色
// にじみが絵の外まで広がるように、画像には周りに透明な余白を取り、Mesh Type を Full Rect にする
Shader "Melomony/InkSprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Blur ("Blur", Range(0, 0.1)) = 0
        _Saturation ("Saturation", Range(0, 1)) = 1
        _Wobble ("Wobble", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            fixed4 _Color;
            float _Blur;
            float _Saturation;
            float _Wobble;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float t = _Time.y;
                // ゆらぎ：にじんでいる間だけ、ゆっくり揺れる
                float2 uv = i.uv + _Wobble * _Blur * 0.5 * float2(sin(t * 1.3 + i.uv.y * 9.0), cos(t * 1.1 + i.uv.x * 7.0));

                float4 s = tex2D(_MainTex, uv);
                float3 accRGB = s.rgb * s.a;
                float accA = s.a;
                float n = 1.0;
                if (_Blur > 0.0001)
                {
                    [unroll]
                    for (int k = 0; k < 16; k++)
                    {
                        float ang = k * 0.39269908 + 0.3;
                        float r = (k % 2 == 0 ? 1.0 : 0.5) * _Blur;
                        float4 c = tex2D(_MainTex, uv + float2(cos(ang), sin(ang)) * r);
                        accRGB += c.rgb * c.a;
                        accA += c.a;
                        n += 1.0;
                    }
                }
                float a = accA / n;
                float3 rgb = accRGB / max(accA, 0.0001);
                float g = dot(rgb, float3(0.299, 0.587, 0.114));
                rgb = lerp(float3(g, g, g), rgb, _Saturation);

                float4 col = float4(rgb, a) * i.color;
                col.rgb *= col.a;   // 乗算済みアルファで出す
                return col;
            }
            ENDCG
        }
    }
}
