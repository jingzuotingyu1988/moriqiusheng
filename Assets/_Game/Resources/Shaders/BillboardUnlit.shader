// ============================================================
// 末日求生 · 立牌透明无光 shader（内置渲染管线，不用 URP、不引包）
// 用途：玩家三态立绘立牌——带透明通道的贴图，双面可见、不写深度。
// 用法：Resources.Load<Shader>("Shaders/BillboardUnlit")，由 BillboardSprite 统一取。
// 规矩：只给 View/Art 的立牌用；贴图需带 alpha。
// ============================================================
Shader "MoRi/BillboardUnlit"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "DisableBatching" = "True" }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            fixed4 _Color;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * _Color;
                clip(c.a - 0.02);
                return c;
            }
            ENDCG
        }
    }

    FallBack "Sprites/Default"
}
