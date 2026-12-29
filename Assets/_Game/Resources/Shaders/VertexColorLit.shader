// ============================================================
// 末日求生 · 顶点色受光 shader（内置渲染管线，不用 URP、不引包）
// 用途：程序化地面 / 路面——一个网格按顶点色分区，省掉贴图。
// 用法：Resources.Load<Shader>("Shaders/VertexColorLit")，由 GroundMesh.VertexColorMaterial() 统一取。
// 规矩：只给 View/Art 的地面、路面用；其它物体仍走 MatLib 的 Standard 材质。
// ============================================================
Shader "MoRi/VertexColorLit"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Lambert
        #pragma target 3.0

        struct Input
        {
            float4 color : COLOR;   // 顶点色（Unity 内建输入：插值后的顶点颜色）
        };

        void surf (Input IN, inout SurfaceOutput o)
        {
            o.Albedo = IN.color.rgb;
            o.Alpha = 1;
        }
        ENDCG
    }

    FallBack "Diffuse"
}