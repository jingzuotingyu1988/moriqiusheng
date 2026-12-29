
// ============================================================
// 【域】Sim/Path   【锁】新建区，未锁定（v1.0.9 同伴绕障）
// 职责：把一块平地铺成 1 米格网，标出哪些格子被挡住，然后给出绕开的路线。
// 规矩：纯 C#（不许 using UnityEngine），世界坐标一律用 float 传进来，
//       这样这一层能在纯 .NET 断言里跑，不用开 Unity。
// 说明：格子只是"判断用的地图"。建筑在哪个位置都不用动，按它的外框标格子就行。
//       代价是标出来的占用区比楼本身大一圈，同伴会多绕半步——这是可接受的。
// ============================================================
using System;
using System.Collections.Generic;

namespace Game.Sim.Path
{
    /// 一格（整数格坐标）
    public struct GridPoint
    {
        public int X;
        public int Z;

        public GridPoint(int x, int z) { X = x; Z = z; }
    }

    public class AStarGrid
    {
        public const float DefaultCell = 1f;
        /// 斜着走一步的代价（1.414）
        public const float Diag = 1.41421356f;

        readonly int _w;
        readonly int _h;
        readonly float _originX;
        readonly float _originZ;
        readonly float _cell;

        readonly bool[] _blocked;
        readonly float[] _g;
        readonly int[] _parent;
        readonly bool[] _closed;
        readonly bool[] _open;

        readonly List<int> _openList = new List<int>();
        readonly List<GridPoint> _path = new List<GridPoint>();

        /// <summary>建一张格网：左下角原点 + 宽高格数 + 每格边长（米）</summary>
        public AStarGrid(float originX, float originZ, int w, int h, float cell)
        {
            _cell = cell <= 0f ? DefaultCell : cell;
            _originX = originX;
            _originZ = originZ;
            _w = w < 4 ? 4 : w;
            _h = h < 4 ? 4 : h;

            int n = _w * _h;
            _blocked = new bool[n];
            _g = new float[n];
            _parent = new int[n];
            _closed = new bool[n];
            _open = new bool[n];
        }

        public int Width { get { return _w; } }
        public int Height { get { return _h; } }
        public float CellSize { get { return _cell; } }
        public float OriginX { get { return _originX; } }
        public float OriginZ { get { return _originZ; } }

        public void Clear()
        {
            for (int i = 0; i < _blocked.Length; i++) _blocked[i] = false;
        }

        // ---------------- 世界坐标 ↔ 格 ----------------

        public GridPoint ToCell(float wx, float wz)
        {
            int x = (int)Math.Floor((wx - _originX) / _cell);
            int z = (int)Math.Floor((wz - _originZ) / _cell);
            if (x < 0) x = 0; if (x >= _w) x = _w - 1;
            if (z < 0) z = 0; if (z >= _h) z = _h - 1;
            return new GridPoint(x, z);
        }

        /// 格中心的世界坐标
        public void ToWorld(GridPoint p, out float wx, out float wz)
        {
            wx = _originX + (p.X + 0.5f) * _cell;
            wz = _originZ + (p.Z + 0.5f) * _cell;
        }

        public bool InRange(int x, int z)
        {
            return x >= 0 && x < _w && z >= 0 && z < _h;
        }

        public int IndexOf(int x, int z) { return z * _w + x; }

        public bool IsBlocked(int x, int z)
        {
            if (!InRange(x, z)) return true;      // 出界当墙
            return _blocked[z * _w + x];
        }

        public void SetBlocked(int x, int z, bool block)
        {
            if (!InRange(x, z)) return;
            _blocked[z * _w + x] = block;
        }

        // ---------------- 标障碍 ----------------

        /// <summary>
        /// 按矩形外框标障碍（中心 + 尺寸米）。
        /// **判据是"这一格的中心点落没落进矩形"**——所以楼占 1 米就只标 1 格，
        /// 不会因为楼边蹭到某格的一角就把那一整格算成墙（那会把走道堵死）。
        /// inflate = 往外再放一点点余量，**必须小于半格**，否则又会多标一整格。
        /// </summary>
        public void BlockRect(float cx, float cz, float sizeX, float sizeZ, float inflate)
        {
            float halfX = (sizeX * 0.5f) + inflate;
            float halfZ = (sizeZ * 0.5f) + inflate;
            if (halfX < 0f) halfX = 0f;
            if (halfZ < 0f) halfZ = 0f;

            float minX = cx - halfX, maxX = cx + halfX;
            float minZ = cz - halfZ, maxZ = cz + halfZ;

            int x0 = CellFloor(minX) - 1, x1 = CellFloor(maxX) + 1;
            int z0 = CellFloor(minZ) - 1, z1 = CellFloor(maxZ) + 1;

            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                {
                    if (!InRange(x, z)) continue;
                    float wx = _originX + (x + 0.5f) * _cell;   // 格中心
                    float wz = _originZ + (z + 0.5f) * _cell;
                    if (wx < minX || wx >= maxX) continue;   // 右/上边界取半开，否则 2 米的楼会标成 3 行
                    if (wz < minZ || wz >= maxZ) continue;
                    _blocked[z * _w + x] = true;
                }
        }

        /// <summary>
        /// 按圆标（石头、圆桶这类）。同样只看**格中心**离圆心多远，不做整格吞并。
        /// </summary>
        public void BlockCircle(float cx, float cz, float radius, float inflate)
        {
            float r = radius + inflate;
            if (r < 0f) r = 0f;

            int x0 = CellFloor(cx - r), x1 = CellFloor(cx + r);
            int z0 = CellFloor(cz - r), z1 = CellFloor(cz + r);

            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                {
                    if (!InRange(x, z)) continue;
                    float wx = _originX + (x + 0.5f) * _cell;
                    float wz = _originZ + (z + 0.5f) * _cell;
                    float dx = wx - cx, dz = wz - cz;
                    if (dx * dx + dz * dz <= r * r) _blocked[z * _w + x] = true;
                }
        }

        int CellFloor(float w)
        {
            return (int)Math.Floor((w - _originX) / _cell);
        }

        // ---------------- 找路 ----------------

        /// <summary>
        /// 从 (sx,sz) 走到 (tx,tz)（世界坐标）。成功返回 true，path 里是从起点下一格到终点的格子序列。
        /// 走不通返回 false（调用方自己决定是直冲还是停）。
        /// </summary>
        public bool FindPath(float sx, float sz, float tx, float tz, List<GridPoint> path)
        {
            if (path == null) return false;
            path.Clear();

            var from = ToCell(sx, sz);
            var to = ToCell(tx, tz);

            // 目标在墙里：就近找一格能站的
            if (IsBlocked(to.X, to.Z) && !NearestFree(to, out to)) return false;
            // 起点在墙里（被挤进去了）：就近找一个空邻格起步
            if (IsBlocked(from.X, from.Z) && !NearestFree(from, out from)) return false;

            if (from.X == to.X && from.Z == to.Z) return true;   // 同一格，不用动

            ResetSearch();

            int start = IndexOf(from.X, from.Z);
            int goal = IndexOf(to.X, to.Z);

            _g[start] = 0f;
            _parent[start] = -1;
            _open[start] = true;
            _openList.Clear();
            _openList.Add(start);

            while (_openList.Count > 0)
            {
                int best = 0;
                float bestF = float.MaxValue;
                for (int i = 0; i < _openList.Count; i++)
                {
                    int idx = _openList[i];
                    float f = _g[idx] + Heuristic(idx, to);
                    if (f < bestF) { bestF = f; best = i; }
                }

                int cur = _openList[best];
                _openList.RemoveAt(best);
                _open[cur] = false;

                if (cur == goal) return BuildPath(cur, start, path);

                _closed[cur] = true;
                int cx = cur % _w;
                int cz = cur / _w;

                for (int d = 0; d < 8; d++)
                {
                    int nx = cx + DirX[d];
                    int nz = cz + DirZ[d];
                    if (!InRange(nx, nz)) continue;
                    if (IsBlocked(nx, nz)) continue;

                    // 斜着走不能切角：两条正交边都得通
                    if (DirX[d] != 0 && DirZ[d] != 0)
                    {
                        if (IsBlocked(cx + DirX[d], cz)) continue;
                        if (IsBlocked(cx, cz + DirZ[d])) continue;
                    }

                    int ni = IndexOf(nx, nz);
                    if (_closed[ni]) continue;

                    float step = (DirX[d] != 0 && DirZ[d] != 0) ? Diag : 1f;
                    float ng = _g[cur] + step;

                    if (_open[ni] && ng >= _g[ni]) continue;

                    _g[ni] = ng;
                    _parent[ni] = cur;
                    if (!_open[ni]) { _open[ni] = true; _openList.Add(ni); }
                }
            }

            return false;   // 走不到
        }

        static readonly int[] DirX = { 1, -1, 0, 0, 1, 1, -1, -1 };
        static readonly int[] DirZ = { 0, 0, 1, -1, 1, -1, 1, -1 };

        void ResetSearch()
        {
            for (int i = 0; i < _g.Length; i++)
            {
                _g[i] = float.MaxValue;
                _parent[i] = -1;
                _closed[i] = false;
                _open[i] = false;
            }
            _openList.Clear();
        }

        float Heuristic(int idx, GridPoint to)
        {
            int x = idx % _w;
            int z = idx / _w;
            int dx = Math.Abs(x - to.X);
            int dz = Math.Abs(z - to.Z);
            int mn = dx < dz ? dx : dz;
            int mx = dx < dz ? dz : dx;
            return (mx - mn) + Diag * mn;
        }

        bool BuildPath(int goal, int start, List<GridPoint> path)
        {
            var rev = new List<GridPoint>();
            int cur = goal;
            int guard = 0;
            while (cur >= 0 && cur != start)
            {
                rev.Add(new GridPoint(cur % _w, cur / _w));
                cur = _parent[cur];
                if (++guard > _w * _h + 8) return false;   // 防坏链
            }

            for (int i = rev.Count - 1; i >= 0; i--) path.Add(rev[i]);
            return path.Count > 0;
        }

        /// 就近找一格能站的（按圆环往外找，最多找 3 圈）
        bool NearestFree(GridPoint p, out GridPoint free)
        {
            free = p;
            if (!IsBlocked(p.X, p.Z)) return true;

            for (int r = 1; r <= 3; r++)
                for (int dz = -r; dz <= r; dz++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (Math.Abs(dx) != r && Math.Abs(dz) != r) continue;
                        int x = p.X + dx, z = p.Z + dz;
                        if (!IsBlocked(x, z)) { free = new GridPoint(x, z); return true; }
                    }
            return false;
        }

        /// 两点之间有没有直线通路（用来把路的中间转折点省掉，走起来更直）
        public bool LineClear(float ax, float az, float bx, float bz)
        {
            var a = ToCell(ax, az);
            var b = ToCell(bx, bz);

            int dx = Math.Abs(b.X - a.X), dz = Math.Abs(b.Z - a.Z);
            int sx = a.X < b.X ? 1 : -1;
            int sz = a.Z < b.Z ? 1 : -1;
            int err = dx - dz;
            int x = a.X, z = a.Z;
            int guard = 0;

            while (true)
            {
                if (IsBlocked(x, z)) return false;
                if (x == b.X && z == b.Z) return true;

                int e2 = err * 2;
                if (e2 > -dz) { err -= dz; x += sx; }
                if (e2 < dx) { err += dx; z += sz; }

                if (++guard > 4096) return false;
            }
        }
    }
}
