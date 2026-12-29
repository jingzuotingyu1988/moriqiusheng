// ============================================================
// 【域】View/Art   【锁】新建区，未锁定（v1.1.1 地面与道路）
// 职责：路面条带——沿着路点摆一条窄带网格；据点土路、出门的柏油残路都用它。
// 规矩：纯算法 + 返回 Mesh，不碰场景；路面贴着地面高度 +3cm，不跟地面打架。
// ============================================================
using System.Collections.Generic;
using UnityEngine;

namespace Game.View.Art
{
    public static class RoadStrip
    {
        /// <summary>路面抬高多少（米）：压在地面上，别 z-fighting。</summary>
        public const float Lift = 0.03f;

        /// <summary>据点里的土路：据点中心 → 南边出口（据点圆边）。3 个路点。</summary>
        public static Vector3[] DirtPath(float cx, float cz, float radius)
        {
            return new Vector3[]
            {
                new Vector3(cx, 0f, cz),
                new Vector3(cx, 0f, cz - radius * 0.45f),
                new Vector3(cx + 0.4f, 0f, cz - radius)
            };
        }

        /// <summary>出门的柏油残路：从据点南口一路往地图南边，带点弯。7 个路点。</summary>
        public static Vector3[] AsphaltPath(float cx, float cz, float radius, float half)
        {
            float z0 = cz - radius;
            float z1 = -half + 1f;
            float span = z0 - z1;
            return new Vector3[]
            {
                new Vector3(cx + 0.4f, 0f, z0),
                new Vector3(cx + 1.2f, 0f, z0 - span * 0.18f),
                new Vector3(cx + 0.6f, 0f, z0 - span * 0.36f),
                new Vector3(cx - 0.8f, 0f, z0 - span * 0.54f),
                new Vector3(cx - 1.5f, 0f, z0 - span * 0.72f),
                new Vector3(cx - 0.5f, 0f, z0 - span * 0.88f),
                new Vector3(cx + 0.2f, 0f, z1)
            };
        }

        /// <summary>条带总段数（路点数 - 1）。</summary>
        public static int SegmentCount(int pointCount)
        {
            return pointCount >= 2 ? pointCount - 1 : 0;
        }

        /// <summary>broken = true 时，每 4 段挖掉第 3 段（下标 % 4 == 2），看着像断掉的旧柏油。</summary>
        public static bool KeepSegment(int segIndex, bool broken)
        {
            return !broken || (segIndex % 4) != 2;
        }

        /// <summary>按路点生成条带网格（顶点色 = color）。点少于 2 个返回 null。</summary>
        public static Mesh Build(IList<Vector3> points, float width, Color color, bool broken,
                                 float bx, float bz, float br)
        {
            if (points == null || points.Count < 2) return null;

            float halfW = Mathf.Max(0.2f, width) * 0.5f;
            int n = points.Count;

            var vs = new Vector3[n * 2];
            var cs = new Color[n * 2];

            for (int i = 0; i < n; i++)
            {
                Vector3 p = points[i];
                Vector3 prev = points[i > 0 ? i - 1 : i];
                Vector3 next = points[i < n - 1 ? i + 1 : i];

                float dx = next.x - prev.x;
                float dz = next.z - prev.z;
                float len = Mathf.Sqrt(dx * dx + dz * dz);
                if (len < 0.0001f) { dx = 0f; dz = 1f; len = 1f; }

                // 走向的法线方向 = (-dz, dx)
                float nx = -dz / len;
                float nz = dx / len;

                float lx = p.x + nx * halfW, lz = p.z + nz * halfW;
                float rx = p.x - nx * halfW, rz = p.z - nz * halfW;

                int l = i * 2, r = l + 1;
                vs[l] = new Vector3(lx, GroundMesh.HeightAt(lx, lz, bx, bz, br) + Lift, lz);
                vs[r] = new Vector3(rx, GroundMesh.HeightAt(rx, rz, bx, bz, br) + Lift, rz);
                cs[l] = color;
                cs[r] = color;
            }

            int segs = n - 1;
            int keep = 0;
            for (int i = 0; i < segs; i++)
                if (KeepSegment(i, broken)) keep++;

            var ts = new int[keep * 6];
            int t = 0;
            for (int i = 0; i < segs; i++)
            {
                if (!KeepSegment(i, broken)) continue;

                int l = i * 2, r = l + 1;
                int l2 = l + 2, r2 = l + 3;

                // 从上往下看顺时针（正面朝上）
                ts[t++] = l; ts[t++] = l2; ts[t++] = r;
                ts[t++] = r; ts[t++] = l2; ts[t++] = r2;
            }

            var m = new Mesh();
            m.name = "RoadStrip";
            m.vertices = vs;
            m.colors = cs;
            m.triangles = ts;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}