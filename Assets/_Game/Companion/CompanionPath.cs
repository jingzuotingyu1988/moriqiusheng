
// ============================================================
// 【域】Companion/Path   【锁】新建区，未锁定（v1.0.9 同伴绕障）
// 职责：把场景里的障碍扫进格网，给同伴算一条绕开它们的路线。
// 规矩：这里只跟 Unity 打交道（Transform / Collider），算路的活全在 Sim/Path/AStarGrid。
//       不改任何建筑的坐标——障碍是按"它现在在哪"往里标的。
// 说明：扫障碍用 transform.position + localScale 而不是 renderer.bounds，
//       因为方块是 CreatePrimitive 造的，localScale 就是它的实际尺寸，够准也省一次遍历。
// ============================================================
using System.Collections.Generic;
using UnityEngine;
using Game.Core.Bootstrap;
using Game.Core.Events;
using Game.Sim.Path;

namespace Game.Companion
{
    public class CompanionPath : MonoBehaviour
    {
        [Header("格子边长（米）——别改小")]
        // 为什么锁 1 米：同伴胶囊半径 0.32 米，1 米格的中心离楼边至少 0.5 米，不蹭墙。
        // 改成 0.5 米的话中心离楼边只剩 0.25 米，比身体半径还近，同伴会一路贴墙蹭着走。
        public float Cell = 1f;

        [Header("标障碍时往外留的余量（米）——必须小于半格，否则会多标一整格")]
        public float BodyRadius = 0.15f;

        [Header("多久重算一次路（秒）")]
        public float RecalcInterval = 0.45f;

        [Header("目标挪动超过多少米就立刻重算")]
        public float GoalMoveTolerance = 0.9f;

        [Header("比这个矮的东西不算障碍（米）")]
        public float MinObstacleHeight = 0.3f;

        AStarGrid _grid;
        readonly List<GridPoint> _cells = new List<GridPoint>();
        readonly List<Vector3> _points = new List<Vector3>();

        Vector3 _goal;
        float _timer;
        int _cursor;
        bool _needRebuild;
        bool _noPath;

        /// <summary>上一次算路没找到路（同伴会退回直冲）</summary>
        public bool NoPath { get { return _noPath; } }
        public int PointCount { get { return _points.Count; } }

        void Awake()
        {
            BuildGrid();
        }

        void OnEnable() { EventBus.Subscribe<BaseChangedEvent>(OnBaseChanged); }
        void OnDisable() { EventBus.Unsubscribe<BaseChangedEvent>(OnBaseChanged); }

        /// 盖了/升了/拆了建筑就重扫一次，别让同伴撞着新墙走
        void OnBaseChanged(BaseChangedEvent e) { _needRebuild = true; }

        void Update()
        {
            if (_needRebuild) { _needRebuild = false; BuildGrid(); }
        }

        /// <summary>建筑变了 / 换片区了，叫一次这个，下一帧重扫</summary>
        public void MarkDirty() { _needRebuild = true; }

        // ---------------- 建格网 ----------------

        public void BuildGrid()
        {
            float cx = 0f, cz = 6f, r = 8f;
            var game = GameBootstrap.I;
            if (game != null)
            {
                cx = game.BaseCenter.x;
                cz = game.BaseCenter.z;
                if (game.BaseRadius > 0f) r = game.BaseRadius;
            }

            float half = r + 6f;                     // 据点外再留 6 米活动余地
            float cell = Cell <= 0f ? 1f : Cell;
            int n = Mathf.CeilToInt(half * 2f / cell) + 2;

            _grid = new AStarGrid(cx - half, cz - half, n, n, cell);
            _grid.Clear();
            ScanObstacles();

            _points.Clear();
            _cursor = 0;
            _noPath = false;
            _timer = 0f;
        }

        void ScanObstacles()
        {
            if (_grid == null) return;

            var cols = FindObjectsOfType<BoxCollider>();
            if (cols == null) return;

            for (int i = 0; i < cols.Length; i++)
            {
                var c = cols[i];
                if (c == null) continue;
                if (c.transform == transform) continue;                       // 自己
                if (c.GetComponent<CharacterController>() != null) continue;   // 会走的（玩家/同伴/怪）

                Vector3 p = c.transform.position;
                Vector3 s = c.transform.localScale;
                if (s.y < MinObstacleHeight) continue;                        // 地上的薄片不算

                _grid.BlockRect(p.x, p.z, s.x, s.z, BodyRadius);
            }
        }

        // ---------------- 走路 ----------------

        /// <summary>
        /// 给一个"该往哪个方向走"的单位向量。返回 false = 这帧不用动（到了 / 没路）。
        /// </summary>
        public bool TryStep(Vector3 from, Vector3 to, out Vector3 dir)
        {
            dir = Vector3.zero;
            if (_grid == null) return false;

            _timer += Time.deltaTime;
            bool recalc = _timer >= RecalcInterval || (_goal - to).sqrMagnitude > GoalMoveTolerance * GoalMoveTolerance || _points.Count == 0;
            if (recalc)
            {
                Recalc(from, to);
                _timer = 0f;
            }

            // 走到当前路点就换下一个
            while (_cursor < _points.Count)
            {
                Vector3 d = _points[_cursor] - from;
                d.y = 0f;
                if (d.magnitude > 0.3f) break;
                _cursor++;
            }

            if (_cursor >= _points.Count) return false;

            Vector3 v = _points[_cursor] - from;
            v.y = 0f;
            if (v.sqrMagnitude < 0.0001f) return false;

            dir = v.normalized;
            return true;
        }

        void Recalc(Vector3 from, Vector3 to)
        {
            _goal = to;
            _points.Clear();
            _cursor = 0;
            _noPath = false;

            if (!_grid.FindPath(from.x, from.z, to.x, to.z, _cells))
            {
                _noPath = true;
                return;
            }

            // 把路的中间转折点省掉：能一条直线走到的，就不要绕格子中心
            Vector3 cur = from;
            int i = 0;
            int guard = 0;
            while (i < _cells.Count && guard++ < 4096)
            {
                int j = _cells.Count - 1;
                for (; j > i; j--)
                {
                    float wx, wz;
                    _grid.ToWorld(_cells[j], out wx, out wz);
                    if (_grid.LineClear(cur.x, cur.z, wx, wz)) break;
                }

                float px, pz;
                _grid.ToWorld(_cells[j], out px, out pz);

                var pt = new Vector3(px, from.y, pz);
                _points.Add(pt);
                cur = pt;
                i = j + 1;
            }

            // 最后一格不落在格中心，直接怼到真实目标点——不然会先走到格中心再折回来
            if (_points.Count > 0)
            {
                var last = _points[_points.Count - 1];
                float dx = last.x - to.x, dz = last.z - to.z;
                if (dx * dx + dz * dz < 4f)    // 终点就在这一格附近，换成精确坐标
                    _points[_points.Count - 1] = new Vector3(to.x, from.y, to.z);
            }
        }
    }
}
