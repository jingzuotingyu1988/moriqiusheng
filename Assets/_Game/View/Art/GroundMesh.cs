// ============================================================
// 【域】View/Art   【锁】新建区，未锁定（v1.1.1 地面与道路）
// 职责：程序化地面网格——按区域上顶点色（草 / 土 / 碎石），带轻微起伏，面数受控。
// 规矩：纯算法 + 返回 Mesh，不碰场景、不碰游戏数据；高度与颜色都是纯函数，离线可验。
// 说明：贴图 0 张，颜色全靠顶点色；配套 shader 在 Resources/Shaders/VertexColorLit.shader，
//       材质一份共用（VertexColorMaterial），不克隆。
// ============================================================
using UnityEngine;

namespace Game.View.Art
{
    public static class GroundMesh
    {
        /// <summary>每边格子数：48 × 48 × 2 = 4608 个三角面（< 5000，手机友好）。</summary>
        public const int Cells = 48;
        /// <summary>每边顶点数（格子 + 1）。</summary>
        public const int Verts = Cells + 1;
        /// <summary>三角面总数。</summary>
        public const int Triangles = Cells * Cells * 2;
        /// <summary>地面起伏最大幅度（米，±）。</summary>
        public const float HeightAmp = 0.28f;

        // Build 时记下的尺寸，换区域（Recolor）时不用再传一遍
        static float _size;
        static float _bx, _bz, _br;

        // ---------------- 纯函数：高度 / 颜色 ----------------

        /// <summary>某个点地面抬多高（米）。据点圈里是平的，出了圈子慢慢起伏。</summary>
        public static float HeightAt(float x, float z, float bx, float bz, float br)
        {
            float dx = x - bx, dz = z - bz;
            float d = Mathf.Sqrt(dx * dx + dz * dz);
            float k = Mathf.Clamp01((d - br * 1.2f) / 8f);      // 据点里 = 0，出了圈子渐起
            float n = Mathf.PerlinNoise(x * 0.045f + 3.3f, z * 0.045f + 9.1f);
            return (n - 0.5f) * 2f * HeightAmp * k;
        }

        /// <summary>某个点该是什么颜色：底色 + 草斑 + 碎石斑 + 据点里踩出来的土。</summary>
        public static Color ColorAt(float x, float z, Color baseColor, float bx, float bz, float br)
        {
            Color c = baseColor;

            // 稀疏草地：噪声高的一小块一小块
            float g = Mathf.PerlinNoise(x * 0.075f + 17.3f, z * 0.075f + 31.7f);
            if (g > 0.58f) c = Color.Lerp(c, Palette.Grass, Mathf.Clamp01((g - 0.58f) * 2.6f) * 0.85f);

            // 碎石：另一层细一点的噪声
            float r = Mathf.PerlinNoise(x * 0.16f + 53.1f, z * 0.16f + 11.9f);
            if (r > 0.63f) c = Color.Lerp(c, Palette.Rubble, Mathf.Clamp01((r - 0.63f) * 2.6f) * 0.75f);

            // 据点范围：踩出来的土；边上一圈慢慢过渡回野地
            float dx = x - bx, dz = z - bz;
            float d = Mathf.Sqrt(dx * dx + dz * dz);
            float inside = Mathf.Clamp01((br * 1.15f - d) / (br * 0.6f));
            if (inside > 0f) c = Color.Lerp(c, Palette.Dirt, inside * 0.9f);

            return c;
        }

        // ---------------- 造网格 ----------------

        public static Mesh Build(float size, Color baseColor)
        {
            return Build(size, baseColor, 0f, 0f, 8f);
        }

        public static Mesh Build(float size, Color baseColor, float bx, float bz, float br)
        {
            if (size <= 0.01f) size = 100f;

            _size = size; _bx = bx; _bz = bz; _br = br;

            float half = size * 0.5f;
            float step = size / Cells;

            var vs = new Vector3[Verts * Verts];
            var cs = new Color[Verts * Verts];

            for (int iz = 0; iz < Verts; iz++)
            {
                for (int ix = 0; ix < Verts; ix++)
                {
                    float x = -half + ix * step;
                    float z = -half + iz * step;
                    int i = iz * Verts + ix;
                    vs[i] = new Vector3(x, HeightAt(x, z, bx, bz, br), z);
                    cs[i] = ColorAt(x, z, baseColor, bx, bz, br);
                }
            }

            var ts = new int[Cells * Cells * 6];
            int t = 0;
            for (int iz = 0; iz < Cells; iz++)
            {
                for (int ix = 0; ix < Cells; ix++)
                {
                    int a = iz * Verts + ix;
                    int b = a + 1;
                    int c = a + Verts;
                    int d = c + 1;
                    // 从上往下看是顺时针（正面朝上）
                    ts[t++] = a; ts[t++] = c; ts[t++] = b;
                    ts[t++] = b; ts[t++] = c; ts[t++] = d;
                }
            }

            var m = new Mesh();
            m.name = "GroundMesh";
            m.vertices = vs;
            m.colors = cs;
            m.triangles = ts;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // ---------------- 材质 / 换区域 ----------------

        static Material _mat;

        /// <summary>顶点色受光材质（全场一份，不克隆）。shader 没进包时退回普通材质，别让地面消失。</summary>
        public static Material VertexColorMaterial()
        {
            if (_mat != null) return _mat;

            Shader sh = Resources.Load<Shader>("Shaders/VertexColorLit");
            if (sh == null) sh = Shader.Find("MoRi/VertexColorLit");
            _mat = sh != null ? new Material(sh) : MatLib.Get(Palette.Ground);
            return _mat;
        }

        /// <summary>换区域：只换底色重算顶点色（尺寸、起伏、据点位置都不变）。</summary>
        public static void Recolor(GameObject go, Color baseColor)
        {
            if (go == null || _size <= 0f) return;
            var mf = go.GetComponent<MeshFilter>();
            if (mf == null) return;

            var m = Build(_size, baseColor, _bx, _bz, _br);
            mf.sharedMesh = m;

            var mc = go.GetComponent<MeshCollider>();
            if (mc != null) mc.sharedMesh = m;
        }
    }
}