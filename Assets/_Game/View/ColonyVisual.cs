// ============================================================
// 【域】View   【锁】新建区，未锁定（v0.82 人物表现）
// 职责：把"据点里有几个人、各干什么"变成场上会走的人。
// 规矩：只读 b.Base.Residents，绝不改人数/岗位；人数变了重建，岗位变了重建。
// 说明：每隔 1.5 秒对一次账，不做每帧全量比对——人不多，但别浪费。
// ============================================================
using System.Collections.Generic;
using UnityEngine;
using Game.Core.Bootstrap;
using Game.Core.Events;

namespace Game.View
{
    public class ColonyVisual : MonoBehaviour
    {
        public Transform Root;

        readonly List<ResidentView> _views = new List<ResidentView>();
        readonly List<string> _jobs = new List<string>();

        float _timer = 99f;   // 开局先对一次

        void OnEnable() { EventBus.Subscribe<BaseChangedEvent>(OnBaseChanged); }
        void OnDisable() { EventBus.Unsubscribe<BaseChangedEvent>(OnBaseChanged); }

        void OnBaseChanged(BaseChangedEvent e) { _timer = 99f; }

        void Update()
        {
            GameBootstrap b = GameBootstrap.I;
            if (b == null || b.Base == null) return;

            _timer += Time.deltaTime;
            if (_timer < 1.5f) return;
            _timer = 0f;

            Sync(b);
        }

        void Sync(GameBootstrap b)
        {
            var people = b.Base.Residents;
            if (people == null) return;

            bool needRebuild = people.Count != _views.Count;
            if (!needRebuild)
            {
                for (int i = 0; i < people.Count; i++)
                {
                    if (_jobs[i] != people[i].Job) { needRebuild = true; break; }
                }
            }
            if (!needRebuild) return;

            Rebuild(b);
        }

        void Rebuild(GameBootstrap b)
        {
            Clear();

            var people = b.Base.Residents;
            for (int i = 0; i < people.Count; i++)
            {
                var r = people[i];
                if (r == null) continue;

                var kind = ResidentBrain.KindOf(r.Job);
                Vector3 home = HomeOf(b, kind, i);
                Vector3 spawn = home + Scatter(i);

                var go = new GameObject("Resident_" + (string.IsNullOrEmpty(r.Name) ? i.ToString() : r.Name));
                if (Root != null) go.transform.SetParent(Root, true);
                go.transform.position = spawn;

                var view = go.AddComponent<ResidentView>();
                view.Init(r.Name, r.Job, home, spawn);

                _views.Add(view);
                _jobs.Add(r.Job);
            }
        }

        void Clear()
        {
            for (int i = 0; i < _views.Count; i++)
                if (_views[i] != null) Destroy(_views[i].gameObject);
            _views.Clear();
            _jobs.Clear();
        }

        /// <summary>这个岗位该待在哪儿：优先找对应建筑，没有就按据点几何推一个点。</summary>
        static Vector3 HomeOf(GameBootstrap b, ActKind kind, int index)
        {
            string anchor = ResidentBrain.AnchorBuilding(kind);
            if (!string.IsNullOrEmpty(anchor))
            {
                var list = b.Base.Buildings;
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i] != null && list[i].Id == anchor)
                        return new Vector3(list[i].X, 0f, list[i].Z);
                }
            }

            Vector3 c = b.BaseCenter;
            float rad = b.BaseRadius;

            switch (kind)
            {
                case ActKind.Guard:
                    // 大门在 -Z 那一侧
                    return new Vector3(c.x, 0f, c.z - rad * 0.72f);

                case ActKind.Scavenge:
                    // 贴着围墙待命
                    {
                        float a = 0.6f + index * 1.1f;
                        return new Vector3(c.x + Mathf.Cos(a) * rad * 0.7f, 0f, c.z + Mathf.Sin(a) * rad * 0.7f);
                    }

                default:
                    // 没岗位的围在火堆（据点中心）边上
                    {
                        float a = index * 2.1f;
                        return new Vector3(c.x + Mathf.Cos(a) * 2.2f, 0f, c.z + Mathf.Sin(a) * 2.2f);
                    }
            }
        }

        static Vector3 Scatter(int index)
        {
            float a = index * 1.7f;
            return new Vector3(Mathf.Cos(a) * 0.7f, 0f, Mathf.Sin(a) * 0.7f);
        }
    }
}
